"""Ray-sampled horizontal 2D isovist for Rhino and Grasshopper."""

from __future__ import annotations

from dataclasses import dataclass
from math import cos, pi, sin
from typing import Optional

import Rhino.Geometry as rg
from System.Collections.Generic import List

from .rhino_intersection_data import IsovistIntersectionData, RayIntersectionRecord
from .rhino_isovist_1d import solve_isovist_1d


@dataclass(frozen=True)
class Isovist2DResult:
    boundary: rg.PolylineCurve
    rays: tuple
    boundary_points: tuple
    hit_points: tuple
    hit_mask: tuple
    distances: tuple
    area: float
    perimeter: float
    is_full_circle: bool
    intersection_data: "IsovistIntersectionData"


def _horizontal_unit_direction(direction, tolerance):
    if direction is None:
        return rg.Vector3d.XAxis

    horizontal = rg.Vector3d(direction.X, direction.Y, 0.0)
    if horizontal.Length <= tolerance or not horizontal.Unitize():
        raise ValueError("Direction must have a non-zero XY component.")
    return horizontal


def _sample_angles(field_of_view, ray_count, tolerance):
    fov = float(field_of_view)
    count = int(ray_count)
    if not 0.0 < fov <= 360.0:
        raise ValueError("field_of_view must be greater than 0 and at most 360 degrees.")

    full_circle = abs(fov - 360.0) <= tolerance
    minimum_count = 3 if full_circle else 2
    if count < minimum_count:
        raise ValueError("ray_count must be at least {0}.".format(minimum_count))

    fov_radians = fov * pi / 180.0
    if full_circle:
        step = 2.0 * pi / count
        return tuple(index * step for index in range(count)), True

    # For a limited view, direction is the first ray and the field of view
    # expands counter-clockwise around the positive world Z axis.
    start = 0.0
    step = fov_radians / (count - 1)
    return tuple(start + index * step for index in range(count)), False


def _rotate_xy(vector, angle):
    cosine = cos(angle)
    sine = sin(angle)
    return rg.Vector3d(
        vector.X * cosine - vector.Y * sine,
        vector.X * sine + vector.Y * cosine,
        0.0,
    )


def _closed_polyline(points):
    net_points = List[rg.Point3d]()
    for point in points:
        net_points.Add(point)
    net_points.Add(points[0])
    return rg.Polyline(net_points).ToPolylineCurve()


def _boundary_metrics(boundary):
    perimeter = boundary.GetLength()
    properties = rg.AreaMassProperties.Compute(boundary)
    area = properties.Area if properties is not None else 0.0
    if properties is not None:
        properties.Dispose()
    return area, perimeter


def solve_isovist_2d(
    position,
    height,
    direction,
    environment,
    max_distance=1000.0,
    ray_count=360,
    field_of_view=360.0,
    zero_tolerance=1e-9,
) -> Isovist2DResult:
    """Sample a horizontal isovist boundary around an observer.

    A full 360-degree isovist closes directly between consecutive ray endpoints.
    A limited field of view starts at ``direction``, expands counter-clockwise
    around world Z, and closes the visible sector through the eye point.
    """

    base_direction = _horizontal_unit_direction(direction, zero_tolerance)
    angles, full_circle = _sample_angles(
        field_of_view, ray_count, zero_tolerance
    )

    rays = []
    endpoints = []
    hit_points = []
    hit_mask = []
    distances = []
    intersection_records = []
    eye_point: Optional[rg.Point3d] = None

    for ray_index, angle in enumerate(angles):
        sample_direction = _rotate_xy(base_direction, angle)
        sample = solve_isovist_1d(
            position=position,
            height=height,
            direction=sample_direction,
            environment=environment,
            max_distance=max_distance,
            zero_tolerance=zero_tolerance,
        )
        rays.append(sample.sight_line)
        endpoints.append(sample.sight_line.To)
        hit_mask.append(sample.hit)
        distances.append(sample.distance)
        if sample.hit_point is not None:
            hit_points.append(sample.hit_point)
            intersection_records.append(
                RayIntersectionRecord(
                    ray_index=ray_index,
                    obstacle_index=sample.obstacle_index,
                    obstacle=sample.obstacle_geometry,
                    ray=sample.sight_line,
                    hit_point=sample.hit_point,
                    distance=sample.distance,
                )
            )
        if eye_point is None:
            eye_point = sample.sight_line.From

    polygon_points = endpoints if full_circle else [eye_point] + endpoints
    boundary = _closed_polyline(polygon_points)
    area, perimeter = _boundary_metrics(boundary)

    return Isovist2DResult(
        boundary=boundary,
        rays=tuple(rays),
        boundary_points=tuple(endpoints),
        hit_points=tuple(hit_points),
        hit_mask=tuple(hit_mask),
        distances=tuple(distances),
        area=area,
        perimeter=perimeter,
        is_full_circle=full_circle,
        intersection_data=IsovistIntersectionData(
            ray_count=len(rays), records=tuple(intersection_records)
        ),
    )
