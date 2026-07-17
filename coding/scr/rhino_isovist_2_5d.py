"""Terrain-based 2.5D isovist (viewshed) for Rhino and Grasshopper."""

from __future__ import annotations

from dataclasses import dataclass
from math import atan2, cos, pi, sin

import Rhino
import Rhino.Geometry as rg
from Rhino.Geometry.Intersect import Intersection
from System.Collections.Generic import List


@dataclass(frozen=True)
class ViewshedSample:
    azimuth_index: int
    radial_index: int
    point: rg.Point3d
    distance: float
    elevation_angle: float
    visible: bool
    obstacle_index: int
    obstacle: rg.GeometryBase


@dataclass(frozen=True)
class Isovist2_5DData:
    """Opaque sample payload for a future Grasshopper unpack component."""

    azimuth_count: int
    radial_count: int
    samples: tuple

    def __str__(self):
        visible_count = sum(1 for sample in self.samples if sample.visible)
        return "Isovist2_5DData(samples={0}, visible={1})".format(
            len(self.samples), visible_count
        )


@dataclass(frozen=True)
class Isovist2_5DResult:
    agent_eye: rg.Point3d
    viewsheds: tuple
    viewshed_obstacles: tuple
    horizons: tuple
    horizon_obstacles: tuple
    rays: tuple
    visible_points: tuple
    hidden_points: tuple
    visibility_ratio: float
    data: Isovist2_5DData


def _flatten(value):
    if value is None:
        return
    if isinstance(value, rg.GeometryBase):
        yield value
        return
    if isinstance(value, (list, tuple)):
        for item in value:
            for geometry in _flatten(item):
                yield geometry
        return
    yield value


def _coerce_terrain(value):
    if isinstance(value, (rg.Mesh, rg.Brep)):
        return value
    if isinstance(value, rg.Extrusion):
        return value.ToBrep()
    if isinstance(value, rg.Surface):
        return value.ToBrep()
    if isinstance(value, rg.SubD):
        return value.ToBrep()
    return None


def _prepare_terrain(terrain):
    geometries = []
    bounding_box = rg.BoundingBox.Empty
    for obstacle_index, item in enumerate(_flatten(terrain)):
        geometry = _coerce_terrain(item)
        if geometry is None:
            continue
        geometries.append((obstacle_index, geometry))
        bounding_box.Union(geometry.GetBoundingBox(True))
    if not geometries or not bounding_box.IsValid:
        raise ValueError("Terrain must contain at least one valid Mesh or Brep.")
    margin = max(bounding_box.Diagonal.Length, 1.0)
    return (
        geometries,
        bounding_box.Max.Z + margin,
        bounding_box.Min.Z - margin,
    )


def _curve_brep_points(line_curve, brep, tolerance):
    if Rhino.RhinoDoc.ActiveDoc is not None:
        tolerance = max(tolerance, Rhino.RhinoDoc.ActiveDoc.ModelAbsoluteTolerance)
    success, overlap_curves, intersection_points = Intersection.CurveBrep(
        line_curve, brep, tolerance
    )
    candidates = list(intersection_points) if intersection_points else []
    if overlap_curves:
        for overlap in overlap_curves:
            candidates.append(overlap.PointAtStart)
            candidates.append(overlap.PointAtEnd)
    return candidates if success or candidates else []


def _terrain_point(x, y, geometries, cast_height, cast_bottom, tolerance):
    origin = rg.Point3d(x, y, cast_height)
    ray = rg.Ray3d(origin, -rg.Vector3d.ZAxis)
    finite_line = rg.LineCurve(origin, rg.Point3d(x, y, cast_bottom))
    highest = None
    highest_obstacle_index = None
    highest_obstacle = None

    for obstacle_index, geometry in geometries:
        candidate = None
        if isinstance(geometry, rg.Mesh):
            parameter = Intersection.MeshRay(geometry, ray)
            if parameter >= tolerance:
                candidate = ray.PointAt(parameter)
        else:
            points = _curve_brep_points(finite_line, geometry, tolerance)
            if points:
                candidate = max(points, key=lambda point: point.Z)

        if candidate is not None and (highest is None or candidate.Z > highest.Z):
            highest = candidate
            highest_obstacle_index = obstacle_index
            highest_obstacle = geometry
    return highest, highest_obstacle_index, highest_obstacle


def _horizontal_direction(direction, tolerance):
    if direction is None:
        return rg.Vector3d.XAxis
    vector = rg.Vector3d(direction.X, direction.Y, 0.0)
    if vector.Length <= tolerance or not vector.Unitize():
        raise ValueError("Direction must have a non-zero XY component.")
    return vector


def _angles(field_of_view, azimuth_count, tolerance):
    fov = float(field_of_view)
    count = int(azimuth_count)
    if not 0.0 < fov <= 360.0:
        raise ValueError("field_of_view must be in the range (0, 360].")
    full_circle = abs(fov - 360.0) <= tolerance
    minimum = 3 if full_circle else 2
    if count < minimum:
        raise ValueError("azimuth_count must be at least {0}.".format(minimum))
    radians = fov * pi / 180.0
    if full_circle:
        return tuple(2.0 * pi * index / count for index in range(count)), True
    # For a limited view, direction is the first azimuth and the field of view
    # expands counter-clockwise around the positive world Z axis.
    return (
        tuple(radians * index / (count - 1) for index in range(count)),
        False,
    )


def _rotate_xy(vector, angle):
    cosine = cos(angle)
    sine = sin(angle)
    return rg.Vector3d(
        vector.X * cosine - vector.Y * sine,
        vector.X * sine + vector.Y * cosine,
        0.0,
    )


def _add_triangle(mesh, a, b, c):
    start = mesh.Vertices.Count
    mesh.Vertices.Add(a)
    mesh.Vertices.Add(b)
    mesh.Vertices.Add(c)
    mesh.Faces.AddFace(start, start + 1, start + 2)


def _add_quad(mesh, a, b, c, d):
    start = mesh.Vertices.Count
    mesh.Vertices.Add(a)
    mesh.Vertices.Add(b)
    mesh.Vertices.Add(c)
    mesh.Vertices.Add(d)
    mesh.Faces.AddFace(start, start + 1, start + 2, start + 3)


def _build_viewshed_meshes(
    rows, ground_point, ground_obstacle_index, full_circle, obstacle_lookup
):
    meshes_by_obstacle = {}

    def obstacle_mesh(obstacle_index):
        if obstacle_index not in meshes_by_obstacle:
            meshes_by_obstacle[obstacle_index] = rg.Mesh()
        return meshes_by_obstacle[obstacle_index]

    pair_count = len(rows) if full_circle else len(rows) - 1
    for azimuth_index in range(pair_count):
        next_index = (azimuth_index + 1) % len(rows)
        current = rows[azimuth_index]
        following = rows[next_index]

        if current[0] is not None and following[0] is not None:
            if (
                ground_obstacle_index is not None
                and current[0].visible
                and following[0].visible
                and current[0].obstacle_index == ground_obstacle_index
                and following[0].obstacle_index == ground_obstacle_index
            ):
                _add_triangle(
                    obstacle_mesh(ground_obstacle_index),
                    ground_point,
                    current[0].point,
                    following[0].point,
                )

        for radial_index in range(1, min(len(current), len(following))):
            corners = (
                current[radial_index - 1],
                current[radial_index],
                following[radial_index],
                following[radial_index - 1],
            )
            if (
                all(sample is not None and sample.visible for sample in corners)
                and len({sample.obstacle_index for sample in corners}) == 1
            ):
                obstacle_index = corners[0].obstacle_index
                _add_quad(
                    obstacle_mesh(obstacle_index),
                    *(sample.point for sample in corners)
                )

    meshes = []
    obstacles = []
    for obstacle_index in sorted(meshes_by_obstacle):
        mesh = meshes_by_obstacle[obstacle_index]
        if mesh.Faces.Count == 0:
            continue
        mesh.Normals.ComputeNormals()
        mesh.Compact()
        meshes.append(mesh)
        obstacles.append(obstacle_lookup[obstacle_index])
    return tuple(meshes), tuple(obstacles)


def _cross_xy(origin, a, b):
    return (a.X - origin.X) * (b.Y - origin.Y) - (a.Y - origin.Y) * (
        b.X - origin.X
    )


def _convex_hull_xy(points):
    unique = {}
    for point in points:
        unique[(point.X, point.Y)] = point
    ordered = sorted(unique.values(), key=lambda point: (point.X, point.Y))
    if len(ordered) <= 2:
        return ordered

    lower = []
    for point in ordered:
        while len(lower) >= 2 and _cross_xy(lower[-2], lower[-1], point) <= 0.0:
            lower.pop()
        lower.append(point)

    upper = []
    for point in reversed(ordered):
        while len(upper) >= 2 and _cross_xy(upper[-2], upper[-1], point) <= 0.0:
            upper.pop()
        upper.append(point)
    return lower[:-1] + upper[:-1]


def _polyline_curve(points, close):
    if len(points) < 2:
        return None
    net_points = List[rg.Point3d]()
    for point in points:
        net_points.Add(point)
    if close and len(points) >= 3:
        net_points.Add(points[0])
    curve = rg.Polyline(net_points).ToPolylineCurve()
    return curve if curve is not None and curve.IsValid else None


def _build_obstacle_horizons(visible_samples):
    samples_by_obstacle = {}
    for sample in visible_samples:
        samples_by_obstacle.setdefault(sample.obstacle_index, []).append(sample)

    horizons = []
    obstacles = []
    for obstacle_index in sorted(samples_by_obstacle):
        samples = samples_by_obstacle[obstacle_index]
        hull = _convex_hull_xy([sample.point for sample in samples])
        curve = _polyline_curve(hull, close=True)
        if curve is not None:
            horizons.append(curve)
            obstacles.append(samples[0].obstacle)
    return tuple(horizons), tuple(obstacles)


def solve_isovist_2_5d(
    position,
    height,
    direction,
    terrain,
    max_distance=100.0,
    azimuth_count=72,
    radial_count=50,
    field_of_view=360.0,
    angle_tolerance=1e-9,
    zero_tolerance=1e-9,
) -> Isovist2_5DResult:
    """Compute a polar viewshed on terrain with one Z value per XY location.

    For a limited field of view, ``direction`` is the first azimuth and the
    remaining samples expand counter-clockwise around world Z.
    """

    limit = float(max_distance)
    rings = int(radial_count)
    if limit <= zero_tolerance:
        raise ValueError("max_distance must be greater than zero.")
    if rings < 1:
        raise ValueError("radial_count must be at least 1.")

    geometries, cast_height, cast_bottom = _prepare_terrain(terrain)
    ground_point, ground_obstacle_index, ground_obstacle = _terrain_point(
        position.X,
        position.Y,
        geometries,
        cast_height,
        cast_bottom,
        zero_tolerance,
    )
    if ground_point is None:
        ground_point = rg.Point3d(position)
    eye_point = ground_point + rg.Vector3d(0.0, 0.0, float(height or 0.0))

    base_direction = _horizontal_direction(direction, zero_tolerance)
    angles, full_circle = _angles(field_of_view, azimuth_count, zero_tolerance)
    radial_step = limit / rings

    rows = []
    all_samples = []
    visible_points = []
    hidden_points = []
    visible_samples = []
    horizon_points = []

    for azimuth_index, angle in enumerate(angles):
        sample_direction = _rotate_xy(base_direction, angle)
        maximum_angle = float("-inf")
        row = []
        farthest_visible = None

        for radial_index in range(1, rings + 1):
            distance = radial_index * radial_step
            x = ground_point.X + sample_direction.X * distance
            y = ground_point.Y + sample_direction.Y * distance
            point, obstacle_index, obstacle = _terrain_point(
                x,
                y,
                geometries,
                cast_height,
                cast_bottom,
                zero_tolerance,
            )
            if point is None:
                row.append(None)
                continue

            elevation_angle = atan2(point.Z - eye_point.Z, distance)
            visible = elevation_angle > maximum_angle + angle_tolerance
            if visible:
                maximum_angle = elevation_angle
                visible_points.append(point)
                farthest_visible = point
            else:
                hidden_points.append(point)

            sample = ViewshedSample(
                azimuth_index=azimuth_index,
                radial_index=radial_index,
                point=point,
                distance=distance,
                elevation_angle=elevation_angle,
                visible=visible,
                obstacle_index=obstacle_index,
                obstacle=obstacle,
            )
            row.append(sample)
            all_samples.append(sample)
            if visible:
                visible_samples.append(sample)

        rows.append(row)
        if farthest_visible is not None:
            horizon_points.append(farthest_visible)

    obstacle_lookup = {
        sample.obstacle_index: sample.obstacle for sample in all_samples
    }
    if ground_obstacle_index is not None:
        obstacle_lookup[ground_obstacle_index] = ground_obstacle

    viewsheds, viewshed_obstacles = _build_viewshed_meshes(
        rows,
        ground_point,
        ground_obstacle_index,
        full_circle,
        obstacle_lookup,
    )
    horizons, horizon_obstacles = _build_obstacle_horizons(visible_samples)
    rays = tuple(
        rg.Line(eye_point, point)
        for point in horizon_points
        if eye_point.DistanceTo(point) > zero_tolerance
    )
    total_count = len(visible_points) + len(hidden_points)
    visibility_ratio = len(visible_points) / total_count if total_count else 0.0

    return Isovist2_5DResult(
        agent_eye=eye_point,
        viewsheds=viewsheds,
        viewshed_obstacles=viewshed_obstacles,
        horizons=horizons,
        horizon_obstacles=horizon_obstacles,
        rays=rays,
        visible_points=tuple(visible_points),
        hidden_points=tuple(hidden_points),
        visibility_ratio=visibility_ratio,
        data=Isovist2_5DData(
            azimuth_count=len(angles), radial_count=rings, samples=tuple(all_samples)
        ),
    )
