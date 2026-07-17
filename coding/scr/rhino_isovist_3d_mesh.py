"""Mesh-raycast 3D isovist for Rhino and Grasshopper."""

from __future__ import annotations

from dataclasses import dataclass
from math import cos, pi, sin

import Rhino
import Rhino.Geometry as rg
from Rhino.Geometry.Intersect import Intersection

from .rhino_intersection_data import IsovistIntersectionData, RayIntersectionRecord


@dataclass(frozen=True)
class Isovist3DResult:
    agent_eye: rg.Point3d
    isovist: rg.Mesh
    rays: tuple
    hit_points: tuple
    boundary_points: tuple
    intersection_data: IsovistIntersectionData
    volume: object
    surface_area: float
    ray_count: int
    hit_count: int
    is_closed: bool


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


def _coerce_scene_geometry(value):
    if isinstance(value, (rg.Mesh, rg.Brep)):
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
            return _coerce_scene_geometry(rhino_object.Geometry)
    except Exception:
        pass
    return None


def _prepare_mesh_scene(environment):
    """Create trim-aware analysis meshes once, before casting spherical rays."""

    scene = []
    parameters = rg.MeshingParameters.DefaultAnalysisMesh
    for obstacle_index, item in enumerate(_flatten_environment(environment)):
        geometry = _coerce_scene_geometry(item)
        if geometry is None:
            continue

        if isinstance(geometry, rg.Mesh):
            analysis_mesh = geometry
        else:
            parts = rg.Mesh.CreateFromBrep(geometry, parameters)
            if not parts:
                continue
            analysis_mesh = rg.Mesh()
            for part in parts:
                analysis_mesh.Append(part)
            analysis_mesh.Normals.ComputeNormals()
            analysis_mesh.Compact()

        if analysis_mesh is not None and analysis_mesh.Faces.Count:
            scene.append((obstacle_index, geometry, analysis_mesh))
    return scene


def _cast_mesh_scene(origin, direction, scene, max_distance, tolerance):
    ray = rg.Ray3d(origin, direction)
    closest_distance = None
    closest_obstacle_index = None
    closest_obstacle = None

    for obstacle_index, obstacle, analysis_mesh in scene:
        parameter = Intersection.MeshRay(analysis_mesh, ray)
        if parameter < tolerance or parameter > max_distance + tolerance:
            continue
        if closest_distance is None or parameter < closest_distance:
            closest_distance = parameter
            closest_obstacle_index = obstacle_index
            closest_obstacle = obstacle

    if closest_distance is None:
        return None, None, None
    return (
        ray.PointAt(closest_distance),
        closest_obstacle_index,
        closest_obstacle,
    )


def _horizontal_direction(direction, tolerance):
    if direction is None:
        return rg.Vector3d.XAxis
    vector = rg.Vector3d(direction.X, direction.Y, 0.0)
    if vector.Length <= tolerance or not vector.Unitize():
        raise ValueError("Direction must have a non-zero XY component.")
    return vector


def _horizontal_angles(field_of_view, count, tolerance):
    fov = float(field_of_view)
    count = int(count)
    if not 0.0 < fov <= 360.0:
        raise ValueError("horizontal_fov must be in the range (0, 360].")
    full = abs(fov - 360.0) <= tolerance
    minimum = 3 if full else 2
    if count < minimum:
        raise ValueError("azimuth_count must be at least {0}.".format(minimum))
    radians = fov * pi / 180.0
    if full:
        return tuple(2.0 * pi * index / count for index in range(count)), True
    return tuple(radians * index / (count - 1) for index in range(count)), False


def _vertical_angles(field_of_view, count, tolerance):
    fov = float(field_of_view)
    count = int(count)
    if not 0.0 < fov <= 180.0:
        raise ValueError("vertical_fov must be in the range (0, 180].")
    if count < 2:
        raise ValueError("elevation_count must be at least 2.")
    radians = fov * pi / 180.0
    start = -0.5 * radians
    return tuple(start + radians * index / (count - 1) for index in range(count)), (
        abs(fov - 180.0) <= tolerance
    )


def _rotate_xy(vector, angle):
    cosine = cos(angle)
    sine = sin(angle)
    return rg.Vector3d(
        vector.X * cosine - vector.Y * sine,
        vector.X * sine + vector.Y * cosine,
        0.0,
    )


def _spherical_direction(horizontal, elevation):
    horizontal_scale = cos(elevation)
    return rg.Vector3d(
        horizontal.X * horizontal_scale,
        horizontal.Y * horizontal_scale,
        sin(elevation),
    )


def _add_triangle(mesh, a, b, c):
    start = mesh.Vertices.Count
    mesh.Vertices.Add(a)
    mesh.Vertices.Add(b)
    mesh.Vertices.Add(c)
    mesh.Faces.AddFace(start, start + 1, start + 2)


def _add_grid_surface(mesh, rows, full_horizontal):
    row_count = len(rows)
    column_count = len(rows[0])
    vertex_indices = []
    for row in rows:
        indices = []
        for point in row:
            indices.append(mesh.Vertices.Add(point))
        vertex_indices.append(indices)

    horizontal_pairs = column_count if full_horizontal else column_count - 1
    for row_index in range(row_count - 1):
        for column_index in range(horizontal_pairs):
            next_column = (column_index + 1) % column_count
            a = vertex_indices[row_index][column_index]
            b = vertex_indices[row_index][next_column]
            c = vertex_indices[row_index + 1][next_column]
            d = vertex_indices[row_index + 1][column_index]
            mesh.Faces.AddFace(a, b, c, d)
    return vertex_indices


def _cap_to_eye(mesh, rows, eye, full_horizontal, full_vertical):
    row_count = len(rows)
    column_count = len(rows[0])

    if not full_vertical:
        horizontal_pairs = column_count if full_horizontal else column_count - 1
        for column_index in range(horizontal_pairs):
            next_column = (column_index + 1) % column_count
            _add_triangle(mesh, eye, rows[0][next_column], rows[0][column_index])
            _add_triangle(mesh, eye, rows[-1][column_index], rows[-1][next_column])

    if not full_horizontal:
        for row_index in range(row_count - 1):
            _add_triangle(
                mesh, eye, rows[row_index][0], rows[row_index + 1][0]
            )
            _add_triangle(
                mesh, eye, rows[row_index + 1][-1], rows[row_index][-1]
            )


def _build_mesh(rows, eye, full_horizontal, full_vertical):
    mesh = rg.Mesh()
    _add_grid_surface(mesh, rows, full_horizontal)
    _cap_to_eye(mesh, rows, eye, full_horizontal, full_vertical)
    mesh.Vertices.CombineIdentical(True, True)
    mesh.Faces.CullDegenerateFaces()
    mesh.UnifyNormals()
    mesh.Normals.ComputeNormals()
    mesh.Compact()
    return mesh


def _mesh_metrics(mesh):
    area_properties = rg.AreaMassProperties.Compute(mesh)
    surface_area = area_properties.Area if area_properties is not None else 0.0
    if area_properties is not None:
        area_properties.Dispose()

    volume = None
    if mesh.IsClosed:
        volume_properties = rg.VolumeMassProperties.Compute(mesh)
        if volume_properties is not None:
            volume = abs(volume_properties.Volume)
            volume_properties.Dispose()
    return volume, surface_area


def solve_isovist_3d(
    position,
    height,
    direction,
    environment,
    max_distance=100.0,
    azimuth_count=36,
    elevation_count=19,
    horizontal_fov=360.0,
    vertical_fov=180.0,
    zero_tolerance=1e-9,
) -> Isovist3DResult:
    """Compute a star-shaped 3D visibility volume by spherical ray sampling."""

    if position is None:
        raise ValueError("Connect a position point.")
    limit = float(max_distance)
    if limit <= zero_tolerance:
        raise ValueError("max_distance must be greater than zero.")
    eye = rg.Point3d(position) + rg.Vector3d(0.0, 0.0, float(height or 0.0))
    scene = _prepare_mesh_scene(environment)
    if not scene:
        raise ValueError("Environment contains no valid Mesh or meshable Brep obstacles.")
    base_direction = _horizontal_direction(direction, zero_tolerance)
    azimuths, full_horizontal = _horizontal_angles(
        horizontal_fov, azimuth_count, zero_tolerance
    )
    elevations, full_vertical = _vertical_angles(
        vertical_fov, elevation_count, zero_tolerance
    )

    rows = []
    rays = []
    hit_points = []
    boundary_points = []
    records = []
    ray_index = 0

    for elevation in elevations:
        row = []
        for azimuth in azimuths:
            horizontal = _rotate_xy(base_direction, azimuth)
            sample_direction = _spherical_direction(horizontal, elevation)
            hit_point, obstacle_index, obstacle = _cast_mesh_scene(
                eye,
                sample_direction,
                scene,
                limit,
                zero_tolerance,
            )
            endpoint = (
                hit_point
                if hit_point is not None
                else eye + sample_direction * limit
            )
            sight_line = rg.Line(eye, endpoint)
            row.append(endpoint)
            rays.append(sight_line)
            boundary_points.append(endpoint)

            if hit_point is not None:
                distance = eye.DistanceTo(hit_point)
                hit_points.append(hit_point)
                records.append(
                    RayIntersectionRecord(
                        ray_index=ray_index,
                        obstacle_index=obstacle_index,
                        obstacle=obstacle,
                        ray=sight_line,
                        hit_point=hit_point,
                        distance=distance,
                    )
                )
            ray_index += 1
        rows.append(row)

    isovist = _build_mesh(rows, eye, full_horizontal, full_vertical)
    volume, surface_area = _mesh_metrics(isovist)
    intersection_data = IsovistIntersectionData(
        ray_count=len(rays), records=tuple(records)
    )

    return Isovist3DResult(
        agent_eye=eye,
        isovist=isovist,
        rays=tuple(rays),
        hit_points=tuple(hit_points),
        boundary_points=tuple(boundary_points),
        intersection_data=intersection_data,
        volume=volume,
        surface_area=surface_area,
        ray_count=len(rays),
        hit_count=len(records),
        is_closed=isovist.IsClosed,
    )
