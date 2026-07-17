"""RhinoCommon implementation of a one-dimensional isovist."""

from __future__ import annotations

from dataclasses import dataclass
from typing import Optional

import Rhino
import Rhino.Geometry as rg
from Rhino.Geometry.Intersect import Intersection
from System.Collections.Generic import List


@dataclass(frozen=True)
class Isovist1DResult:
    sight_line: rg.Line
    hit_point: Optional[rg.Point3d]
    distance: float
    hit: bool
    skipped: int
    obstacle_index: Optional[int]
    obstacle_geometry: Optional[rg.GeometryBase]

    @property
    def message(self) -> str:
        state = "hit" if self.hit else "no hit"
        return "1D isovist: {0}; distance={1:.3f}; skipped={2}".format(
            state, self.distance, self.skipped
        )


def _flatten_environment(value):
    if value is None:
        return
    if isinstance(value, rg.GeometryBase):
        yield value
        return
    if isinstance(value, (list, tuple)):
        for item in value:
            for geometry in _flatten_environment(item):
                yield geometry
        return
    yield value


def _coerce_geometry(value):
    if isinstance(value, (rg.Brep, rg.Mesh)):
        return value
    if isinstance(value, rg.Extrusion):
        return value.ToBrep()
    if isinstance(value, rg.Surface):
        return value.ToBrep()
    if isinstance(value, rg.SubD):
        return value.ToBrep()

    try:
        rhino_object = Rhino.RhinoDoc.ActiveDoc.Objects.FindId(value)
        if rhino_object is not None:
            return _coerce_geometry(rhino_object.Geometry)
    except Exception:
        pass
    return None


def _apply_eye_height(observer, eye_height):
    height = 0.0 if eye_height is None else float(eye_height)
    offset = rg.Vector3d(0.0, 0.0, height)

    if isinstance(observer, rg.Point3d):
        return observer + offset
    if isinstance(observer, rg.Line):
        return rg.Line(observer.From + offset, observer.To + offset)
    if isinstance(observer, rg.Ray3d):
        return rg.Ray3d(observer.Position + offset, observer.Direction)
    if isinstance(observer, rg.Plane):
        moved_plane = rg.Plane(observer)
        moved_plane.Origin = moved_plane.Origin + offset
        return moved_plane
    return observer


def _observer_and_direction(observer, direction):
    if isinstance(observer, rg.Ray3d):
        return rg.Point3d(observer.Position), rg.Vector3d(observer.Direction)
    if isinstance(observer, rg.Line):
        return rg.Point3d(observer.From), rg.Vector3d(observer.Direction)
    if isinstance(observer, rg.Plane):
        selected_direction = direction if direction is not None else observer.XAxis
        return rg.Point3d(observer.Origin), rg.Vector3d(selected_direction)
    if isinstance(observer, rg.Point3d):
        if direction is None:
            raise ValueError("Connect a direction vector, or provide a Line/Ray.")
        return rg.Point3d(observer), rg.Vector3d(direction)
    raise TypeError("Position must be a Point3d, Line, Ray3d, or Plane.")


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


def _first_ray_hit(origin, direction, environment, max_distance, zero_tolerance):
    unit_direction = rg.Vector3d(direction)
    if not unit_direction.Unitize():
        raise ValueError("Direction vector must have a non-zero length.")
    ray = rg.Ray3d(origin, unit_direction)
    finite_line = rg.LineCurve(origin, origin + unit_direction * max_distance)

    obstacles = []
    skipped = 0
    for obstacle_index, item in enumerate(_flatten_environment(environment)):
        geometry = _coerce_geometry(item)
        if isinstance(geometry, (rg.Brep, rg.Mesh)):
            obstacles.append((obstacle_index, geometry))
        else:
            skipped += 1

    closest_point = None
    closest_distance = None
    closest_obstacle_index = None
    closest_obstacle_geometry = None

    for obstacle_index, geometry in obstacles:
        candidate = None
        candidate_distance = None
        if isinstance(geometry, rg.Brep):
            points = _curve_brep_points(finite_line, geometry, zero_tolerance)
            for point in points:
                distance = origin.DistanceTo(point)
                if distance <= zero_tolerance or distance > max_distance + zero_tolerance:
                    continue
                if candidate_distance is None or distance < candidate_distance:
                    candidate = point
                    candidate_distance = distance
        else:
            parameter = Intersection.MeshRay(geometry, ray)
            if parameter >= zero_tolerance:
                candidate = ray.PointAt(parameter)
                candidate_distance = parameter

        if candidate_distance is None or candidate_distance <= zero_tolerance:
            continue
        if closest_distance is None or candidate_distance < closest_distance:
            closest_point = candidate
            closest_distance = candidate_distance
            closest_obstacle_index = obstacle_index
            closest_obstacle_geometry = geometry

    return (
        unit_direction,
        closest_point,
        closest_distance,
        skipped,
        closest_obstacle_index,
        closest_obstacle_geometry,
    )


def solve_isovist_1d(
    position,
    height,
    direction,
    environment,
    max_distance=1000.0,
    zero_tolerance=1e-9,
) -> Isovist1DResult:
    """Calculate the visible segment from an observer to the first obstacle."""

    limit = 1000.0 if max_distance is None else float(max_distance)
    if limit <= zero_tolerance:
        raise ValueError("max_distance must be greater than zero.")
    if zero_tolerance < 0.0:
        raise ValueError("zero_tolerance must be non-negative.")

    elevated_observer = _apply_eye_height(position, height)
    origin, raw_direction = _observer_and_direction(elevated_observer, direction)
    (
        unit_direction,
        point,
        hit_distance,
        skipped,
        obstacle_index,
        obstacle_geometry,
    ) = _first_ray_hit(
        origin, raw_direction, environment, limit, zero_tolerance
    )

    did_hit = point is not None and hit_distance <= limit
    if did_hit:
        end = point
        visible_distance = hit_distance
    else:
        end = origin + unit_direction * limit
        point = None
        visible_distance = limit
        obstacle_index = None
        obstacle_geometry = None

    return Isovist1DResult(
        sight_line=rg.Line(origin, end),
        hit_point=point,
        distance=visible_distance,
        hit=did_hit,
        skipped=skipped,
        obstacle_index=obstacle_index,
        obstacle_geometry=obstacle_geometry,
    )
