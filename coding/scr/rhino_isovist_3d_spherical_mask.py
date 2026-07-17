"""Perspective obstacle masks projected radially onto a NURBS sphere."""

from __future__ import annotations

from dataclasses import dataclass

import Rhino
import Rhino.Geometry as rg
from Rhino.Geometry.Intersect import Intersection
from System.Collections.Generic import List

from .rhino_isovist_3d_mesh import _cast_mesh_scene, _prepare_mesh_scene


@dataclass(frozen=True)
class SphericalMaskRecord:
    obstacle_index: int
    obstacle: rg.GeometryBase
    silhouette_curves: tuple
    mask_curves: tuple


@dataclass(frozen=True)
class SphericalMaskData:
    radius: float
    records: tuple

    def __str__(self):
        curve_count = sum(len(record.mask_curves) for record in self.records)
        return "SphericalMaskData(obstacles={0}, curves={1})".format(
            len(self.records), curve_count
        )


@dataclass(frozen=True)
class SphericalMaskResult:
    agent_eye: rg.Point3d
    sphere: rg.Brep
    sphere_patches: tuple
    visible_patches: tuple
    shadow_patches: tuple
    shadow_obstacle_indices: tuple
    silhouette_curves: tuple
    mask_curves: tuple
    projected_mask_curves: tuple
    mask_data: SphericalMaskData


def _flatten_environment(value):
    if value is None:
        return
    if isinstance(value, rg.GeometryBase):
        yield value
        return
    if isinstance(value, (str, bytes)):
        yield value
        return
    try:
        iterator = iter(value)
    except TypeError:
        yield value
        return
    for item in iterator:
        for geometry in _flatten_environment(item):
            yield geometry


def _coerce_geometry(value):
    if isinstance(value, (rg.Brep, rg.Mesh, rg.Extrusion, rg.Surface, rg.SubD)):
        return value
    try:
        rhino_object = Rhino.RhinoDoc.ActiveDoc.Objects.FindId(value)
        return rhino_object.Geometry if rhino_object is not None else None
    except Exception:
        return None


def _document_tolerances():
    document = Rhino.RhinoDoc.ActiveDoc
    if document is None:
        return 1e-6, 0.017453292519943295
    return document.ModelAbsoluteTolerance, document.ModelAngleToleranceRadians


def _within_radius(geometry, eye, radius, tolerance):
    box = geometry.GetBoundingBox(True)
    return box.IsValid and box.ClosestPoint(eye).DistanceTo(eye) <= radius + tolerance


def _perspective_silhouettes(geometry, eye, tolerance, angle_tolerance):
    types = (
        rg.SilhouetteType.Tangent
        | rg.SilhouetteType.Crease
        | rg.SilhouetteType.Boundary
        | rg.SilhouetteType.Projecting
    )
    silhouettes = rg.Silhouette.Compute(
        geometry, types, eye, tolerance, angle_tolerance
    )
    curves = [item.Curve.DuplicateCurve() for item in silhouettes if item.Curve is not None]
    if not curves:
        return []
    joined = rg.Curve.JoinCurves(curves, tolerance)
    return list(joined) if joined else curves


def _connected_components(geometry):
    if isinstance(geometry, rg.Brep):
        pieces = geometry.GetConnectedComponents()
        return list(pieces) if pieces else [geometry]
    if isinstance(geometry, rg.Mesh):
        pieces = geometry.SplitDisjointPieces()
        return list(pieces) if pieces else [geometry]
    return [geometry]


def _minimum_curve_distance(curve, eye, sample_count):
    parameters = curve.DivideByCount(max(8, int(sample_count)), True)
    if not parameters:
        return curve.PointAtStart.DistanceTo(eye)
    return min(curve.PointAt(parameter).DistanceTo(eye) for parameter in parameters)


def _radial_shadow_cutter(curve, eye, radius, sample_count, tolerance):
    """Create a seam-independent radial sheet through a silhouette curve."""

    inner = curve.DuplicateCurve()
    minimum_distance = _minimum_curve_distance(inner, eye, sample_count)
    if minimum_distance <= tolerance:
        return None

    # The duplicate has the same parameterization and knot vector as the source,
    # so corresponding points on this ruled surface lie on the same eye ray.
    scale = max(1.25, (radius * 1.5) / minimum_distance)
    outer = inner.DuplicateCurve()
    outer.Transform(rg.Transform.Scale(eye, scale))

    try:
        surface = rg.NurbsSurface.CreateRuledSurface(inner, outer)
        if surface is not None and surface.IsValid:
            return surface.ToBrep()
    except Exception:
        pass

    sections = List[rg.Curve]()
    sections.Add(inner)
    sections.Add(outer)
    try:
        breps = rg.Brep.CreateFromLoft(
            sections,
            rg.Point3d.Unset,
            rg.Point3d.Unset,
            rg.LoftType.Straight,
            False,
        )
        if breps:
            return next((brep for brep in breps if brep is not None and brep.IsValid), None)
    except Exception:
        pass
    return None


def _intersect_shadow_cutter(sphere, cutter, tolerance):
    if cutter is None:
        return []
    try:
        success, curves, _ = Intersection.BrepBrep(sphere, cutter, tolerance)
        if not success or not curves:
            return []
        return [curve for curve in curves if curve is not None and curve.IsValid]
    except Exception:
        return []


def _split_sphere(sphere, mask_curves, tolerance):
    if not mask_curves:
        return (sphere,)
    curves = List[rg.Curve]()
    for curve in mask_curves:
        curves.Add(curve)
    try:
        pieces = sphere.Split(curves, tolerance)
        if pieces:
            valid = tuple(piece for piece in pieces if piece is not None and piece.IsValid)
            if valid:
                return valid
    except Exception:
        pass
    return (sphere,)


def _patch_direction(patch, eye, tolerance):
    properties = rg.AreaMassProperties.Compute(patch)
    if properties is not None:
        point = properties.Centroid
        properties.Dispose()
    else:
        point = patch.GetBoundingBox(True).Center
    direction = point - eye
    if direction.Length <= tolerance or not direction.Unitize():
        return None
    return direction


def _classify_patches(patches, eye, scene, radius, tolerance):
    visible = []
    shadows = []
    shadow_indices = []
    for patch in patches:
        direction = _patch_direction(patch, eye, tolerance)
        if direction is None:
            continue
        hit_point, obstacle_index, _ = _cast_mesh_scene(
            eye, direction, scene, radius, tolerance
        )
        if hit_point is None:
            visible.append(patch)
        else:
            shadows.append(patch)
            shadow_indices.append(obstacle_index)
    return tuple(visible), tuple(shadows), tuple(shadow_indices)


def _join_valid_curves(curves, tolerance):
    if not curves:
        return ()
    joined = rg.Curve.JoinCurves(curves, tolerance)
    return tuple(
        curve for curve in (joined or curves) if curve is not None and curve.IsValid
    )


def solve_spherical_mask(
    position,
    height,
    environment,
    radius=100.0,
    curve_samples=64,
) -> SphericalMaskResult:
    """Project perspective obstacle silhouettes radially onto a NURBS sphere."""

    if position is None:
        raise ValueError("Connect a position point.")
    radius = float(radius)
    if radius <= 0.0:
        raise ValueError("radius must be greater than zero.")

    tolerance, angle_tolerance = _document_tolerances()
    eye = rg.Point3d(position) + rg.Vector3d(0.0, 0.0, float(height or 0.0))
    sphere_geometry = rg.Sphere(eye, radius)
    sphere = sphere_geometry.ToBrep()

    records = []
    all_silhouettes = []
    all_masks = []

    for obstacle_index, item in enumerate(_flatten_environment(environment)):
        obstacle = _coerce_geometry(item)
        if obstacle is None or not _within_radius(
            obstacle, eye, radius, tolerance
        ):
            continue

        silhouettes = []
        for component in _connected_components(obstacle):
            silhouettes.extend(
                _perspective_silhouettes(
                    component, eye, tolerance, angle_tolerance
                )
            )
        raw_masks = []
        for silhouette in silhouettes:
            cutter = _radial_shadow_cutter(
                silhouette,
                eye,
                radius,
                curve_samples,
                tolerance,
            )
            raw_masks.extend(_intersect_shadow_cutter(sphere, cutter, tolerance))
        masks = _join_valid_curves(raw_masks, tolerance)

        if silhouettes or masks:
            records.append(
                SphericalMaskRecord(
                    obstacle_index=obstacle_index,
                    obstacle=obstacle,
                    silhouette_curves=tuple(silhouettes),
                    mask_curves=tuple(masks),
                )
            )
            all_silhouettes.extend(silhouettes)
            all_masks.extend(masks)

    patches = _split_sphere(sphere, all_masks, tolerance)
    scene = _prepare_mesh_scene(environment)
    visible_patches, shadow_patches, shadow_obstacle_indices = _classify_patches(
        patches, eye, scene, radius, tolerance
    )
    clean_mask_curves = _join_valid_curves(all_masks, tolerance)
    clean_records = tuple(records)
    return SphericalMaskResult(
        agent_eye=eye,
        sphere=sphere,
        sphere_patches=patches,
        visible_patches=visible_patches,
        shadow_patches=shadow_patches,
        shadow_obstacle_indices=shadow_obstacle_indices,
        silhouette_curves=tuple(all_silhouettes),
        mask_curves=clean_mask_curves,
        projected_mask_curves=tuple(all_masks),
        mask_data=SphericalMaskData(radius=radius, records=clean_records),
    )
