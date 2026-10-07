import math
import Rhino.Geometry as rg
from Rhino.Geometry.Intersect import Intersection
from System.Collections.Generic import List

import importlib
import isovist_result
import obstacle

importlib.reload(isovist_result)
importlib.reload(obstacle)

from isovist_result import IsovistResult, IsovistResultSet, RayResult


def _as_list(value):
    if value is None:
        return []
    if isinstance(value, (list, tuple)):
        return list(value)
    return [value]


def validate_environment_fov(environment, expected_fov_type, component_name):
    observers = _as_list(
        getattr(
            environment,
            "observers",
            []
        )
    )

    if not observers:
        raise ValueError(
            "environment has no observers"
        )

    for observer in observers:
        fov = getattr(
            observer,
            "fov",
            None
        )

        if _fov_type(fov) != expected_fov_type:
            other_solver = (
                "Isovist 2D Solver"
                if expected_fov_type == "1d"
                else "Isovist 1D Solver"
            )
            raise TypeError(
                "This environment is not valid for {}. "
                "Use {} for the other FOV type, or use "
                "Isovist Solver for mixed environments."
                .format(component_name, other_solver)
            )


def _to_brep(geometry):
    if isinstance(geometry, rg.Brep):
        return geometry
    if isinstance(geometry, rg.Box):
        return geometry.ToBrep()
    if isinstance(geometry, rg.BoundingBox):
        return rg.Brep.CreateFromBox(
            geometry.GetCorners()
        )
    if isinstance(geometry, rg.Extrusion):
        return geometry.ToBrep()
    if isinstance(geometry, rg.BrepFace):
        return geometry.DuplicateFace(False)
    if isinstance(geometry, rg.Surface):
        return geometry.ToBrep()
    if hasattr(geometry, "ToBrep"):
        brep = geometry.ToBrep()
        if brep is not None:
            return brep
    return None


def _to_mesh(geometry):
    if isinstance(geometry, rg.Mesh):
        return geometry
    return None


def _fov_type(fov):
    value = getattr(
        fov,
        "fov_type",
        None
    )

    if value in ("1d", "2d"):
        return value

    name = type(fov).__name__.lower()

    if name == "fov1d":
        return "1d"

    if name == "fov2d":
        return "2d"

    if hasattr(fov, "is_omnidirectional") or hasattr(fov, "is_directional"):
        return "2d"

    if getattr(fov, "ray_count", None) == 1:
        return "1d"

    return None


def _curve_brep_hits(line_curve, brep, tolerance):
    success, overlap_curves, points = Intersection.CurveBrep(
        line_curve,
        brep,
        tolerance
    )

    hits = []

    if points:
        hits.extend(points)

    if overlap_curves:
        for curve in overlap_curves:
            hits.append(curve.PointAtStart)
            hits.append(curve.PointAtEnd)

    if success or hits:
        return hits

    return []


def _face_hits(line_curve, brep, tolerance):
    hits = []

    for face in brep.Faces:
        success, overlap_curves, points = Intersection.CurveBrepFace(
            line_curve,
            face,
            tolerance
        )

        if not success:
            raise RuntimeError("Rhino could not complete a curve/face intersection")

        if points:
            hits.extend(points)

        if overlap_curves:
            for curve in overlap_curves:
                hits.append(curve.PointAtStart)
                hits.append(curve.PointAtEnd)

    return hits


def _prepare_obstacles(obstacles):
    prepared = []
    for item in obstacles:
        obstacle_id = getattr(item, "obstacle_id", None)
        obstacle_type = getattr(item, "obstacle_type", None) or "obstacle"
        geometry = obstacle.Obstacle(
            getattr(item, "geometry", item),
            obstacle_id=obstacle_id
        ).geometry
        if not geometry.IsValid:
            raise ValueError("invalid obstacle geometry: {}".format(obstacle_id))
        brep = _to_brep(geometry)
        mesh = _to_mesh(geometry)
        if brep is not None and not brep.IsValid:
            raise ValueError("invalid converted obstacle: {}".format(obstacle_id))
        if brep is None and mesh is None:
            raise TypeError(
                "unsupported obstacle geometry: {} ({})".format(
                    type(geometry).__name__, obstacle_id
                )
            )
        prepared.append((obstacle_id, obstacle_type, brep, mesh))
    return prepared


def _unpack_obstacle(prepared_obstacle):
    if len(prepared_obstacle) == 4:
        return prepared_obstacle

    obstacle_id, brep, mesh = prepared_obstacle
    return obstacle_id, "obstacle", brep, mesh


def _point_inside_geometry(point, geometry, tolerance):
    if geometry is None or point is None:
        return False

    is_point_inside = getattr(
        geometry,
        "IsPointInside",
        None
    )

    if callable(is_point_inside):
        try:
            return bool(
                is_point_inside(
                    point,
                    tolerance,
                    True
                )
            )
        except TypeError:
            try:
                return bool(
                    is_point_inside(
                        point
                    )
                )
            except Exception:
                return False
        except Exception:
            return False

    return False


def _point_inside_obstacle(point, obstacles, tolerance):
    for item in obstacles:
        obstacle_id, obstacle_type, brep, mesh = _unpack_obstacle(item)
        if _point_inside_geometry(point, brep, tolerance):
            return obstacle_id

        if _point_inside_geometry(point, mesh, tolerance):
            return obstacle_id

    return None


def _closest_point_on_geometry(point, geometry):
    if geometry is None or point is None:
        return None

    closest_point = getattr(
        geometry,
        "ClosestPoint",
        None
    )

    if not callable(closest_point):
        return None

    try:
        result = closest_point(
            point
        )
    except Exception:
        return None

    if result is None:
        return None

    if hasattr(result, "X") and hasattr(result, "Y") and hasattr(result, "Z"):
        return result

    if isinstance(result, (list, tuple)):
        for item in result:
            if hasattr(item, "X") and hasattr(item, "Y") and hasattr(item, "Z"):
                return item

    candidate = getattr(
        result,
        "Point",
        None
    )

    if candidate is not None:
        return candidate

    return None


def _distance_to_geometry(point, geometry):
    closest = _closest_point_on_geometry(
        point,
        geometry
    )

    if closest is None:
        return None

    return point.DistanceTo(
        closest
    )


def _distance_to_obstacles(point, obstacles):
    closest_distance = None

    for item in obstacles:
        obstacle_id, obstacle_type, brep, mesh = _unpack_obstacle(item)
        for geometry in (brep, mesh):
            distance = _distance_to_geometry(
                point,
                geometry
            )

            if distance is None:
                continue

            if closest_distance is None or distance < closest_distance:
                closest_distance = distance

    return closest_distance


def _is_grid_observer(observer):
    return getattr(
        observer,
        "observer_set_id",
        None
    ) is not None


def _observer_inside_obstacle(observer, obstacles, tolerance):
    point = getattr(
        observer,
        "eye",
        None
    )

    return _point_inside_obstacle(
        point,
        obstacles,
        tolerance
    )


def _observer_clearance_distance(observer, obstacles):
    point = getattr(
        observer,
        "eye",
        None
    )

    return _distance_to_obstacles(
        point,
        obstacles
    )


def _point_xy_at_eye(point, eye):
    return rg.Point3d(
        point.X,
        point.Y,
        eye.Z
    )


def _point_angle(origin, point):
    return math.atan2(
        point.Y - origin.Y,
        point.X - origin.X
    )


def _direction_from_angle(angle):
    return rg.Vector3d(
        math.cos(angle),
        math.sin(angle),
        0
    )


def _normalize_angle(angle):
    while angle < 0:
        angle += 2.0 * math.pi

    while angle >= 2.0 * math.pi:
        angle -= 2.0 * math.pi

    return angle


def _ccw_delta(start, end):
    delta = _normalize_angle(end) - _normalize_angle(start)

    if delta < 0:
        delta += 2.0 * math.pi

    return delta


def _angle_between_ccw(start, end, target, tolerance=1e-9):
    span = _ccw_delta(start, end)
    offset = _ccw_delta(start, target)
    return offset > tolerance and offset < span - tolerance


def _geometry_vertices(geometry):
    vertices = getattr(
        geometry,
        "Vertices",
        None
    )

    if vertices is None:
        return []

    points = []

    try:
        iterator = iter(vertices)
    except TypeError:
        return []

    for vertex in iterator:
        point = getattr(
            vertex,
            "Location",
            vertex
        )

        if point is not None:
            points.append(
                point
            )

    return points


def _edge_candidates(origin, obstacles, depth):
    candidates = []
    seen = set()

    for item in obstacles:
        obstacle_id, obstacle_type, brep, mesh = _unpack_obstacle(item)
        geometry = brep or mesh

        for point in _geometry_vertices(geometry):
            candidate = _point_xy_at_eye(
                point,
                origin
            )

            if not candidate.IsValid:
                continue

            distance = origin.DistanceTo(
                candidate
            )

            if distance <= 0 or distance > depth:
                continue

            key = (
                obstacle_id,
                round(candidate.X, 9),
                round(candidate.Y, 9),
                round(candidate.Z, 9)
            )

            if key in seen:
                continue

            seen.add(
                key
            )

            candidates.append(
                {
                    "obstacle_id": obstacle_id,
                    "obstacle_type": obstacle_type,
                    "point": candidate,
                    "angle": _point_angle(origin, candidate),
                    "distance": distance,
                }
            )

    return candidates


def _transition_obstacle_ids(first, second):
    ids = set()

    for ray_result in (first, second):
        obstacle_id = getattr(
            ray_result,
            "obstacle_id",
            None
        )

        if obstacle_id is not None:
            ids.add(
                obstacle_id
            )

    return ids


def _needs_local_refinement(first, second):
    if first.hit or second.hit:
        return True

    if first.obstacle_id != second.obstacle_id:
        return True

    return False


def _local_refinement_candidates(
    origin,
    start_angle,
    end_angle,
    depth,
    obstacles,
    tolerance,
    levels=3
):
    span = _ccw_delta(
        start_angle,
        end_angle
    )

    if span <= tolerance:
        return []

    sample_count = (2 ** levels) - 1
    candidates = []

    for index in range(
        1,
        sample_count + 1
    ):
        t = index / float(
            sample_count + 1
        )

        angle = start_angle + span * t
        direction = _direction_from_angle(
            angle
        )

        result = _first_hit(
            origin,
            direction,
            depth,
            obstacles,
            tolerance
        )

        candidates.append(
            {
                "obstacle_id": result.obstacle_id,
                "point": result.end_point,
                "angle": angle,
                "distance": result.distance,
                "kind": "ray_sample",
            }
        )

    return candidates


def _refine_boundary_points(observer, fov, ray_results, obstacles, tolerance):
    points = []

    if not ray_results:
        return points

    candidates = _edge_candidates(
        observer.eye,
        obstacles,
        fov.depth
    )

    directions = list(
        fov.directions
    )

    count = len(
        ray_results
    )

    for index, ray_result in enumerate(ray_results):
        points.append(
            ray_result.end_point
        )

        next_index = (
            index + 1
        ) % count

        if not fov.is_omnidirectional and next_index == 0:
            continue

        next_result = ray_results[next_index]

        if not _needs_local_refinement(
            ray_result,
            next_result
        ):
            continue

        obstacle_ids = _transition_obstacle_ids(
            ray_result,
            next_result
        )

        start_angle = math.atan2(
            directions[index].Y,
            directions[index].X
        )

        end_angle = math.atan2(
            directions[next_index].Y,
            directions[next_index].X
        )

        edge_candidates = [
            candidate
            for candidate in candidates
            if candidate["obstacle_id"] in obstacle_ids
            and _angle_between_ccw(
                start_angle,
                end_angle,
                candidate["angle"]
            )
            and _candidate_is_visible(
                observer.eye,
                candidate,
                obstacles,
                tolerance
            )
        ]

        interval_candidates = edge_candidates + _local_refinement_candidates(
            observer.eye,
            start_angle,
            end_angle,
            fov.depth,
            obstacles,
            tolerance
        )

        interval_candidates.sort(
            key=lambda candidate: _ccw_delta(
                start_angle,
                candidate["angle"]
            )
        )

        for candidate in interval_candidates:
            points.append(
                candidate["point"]
            )

    return points


def _candidate_is_visible(origin, candidate, obstacles, tolerance):
    point = candidate["point"]
    direction = rg.Vector3d(
        point.X - origin.X,
        point.Y - origin.Y,
        point.Z - origin.Z
    )
    distance = candidate["distance"]

    if distance <= tolerance:
        return False

    result = _first_hit(
        origin,
        direction,
        distance + tolerance,
        obstacles,
        tolerance
    )

    if not result.hit:
        return False

    if result.obstacle_id != candidate["obstacle_id"]:
        return False

    return abs(result.distance - distance) <= max(
        tolerance * 10.0,
        distance * 1e-6
    )


def _first_hit(origin, direction, depth, obstacles, tolerance):
    unit = rg.Vector3d(
        direction.X,
        direction.Y,
        direction.Z
    )

    if not unit.Unitize():
        raise ValueError(
            "ray direction is invalid"
        )

    ray = rg.Ray3d(
        origin,
        unit
    )

    limit_line = rg.Line(
        origin,
        origin + unit * depth
    )

    limit_curve = rg.LineCurve(
        limit_line
    )

    closest_point = None
    closest_distance = None
    closest_obstacle_id = None
    closest_obstacle_type = None

    for item in obstacles:
        obstacle_id, obstacle_type, brep, mesh = _unpack_obstacle(item)
        if brep is not None:
            points = _curve_brep_hits(
                limit_curve,
                brep,
                tolerance
            )

            if not points:
                points = _face_hits(
                    limit_curve,
                    brep,
                    tolerance
                )

            for point in points:
                distance = origin.DistanceTo(
                    point
                )

                if distance > depth:
                    continue

                if closest_distance is None or distance < closest_distance:
                    closest_point = point
                    closest_distance = distance
                    closest_obstacle_id = obstacle_id
                    closest_obstacle_type = obstacle_type

        elif mesh is not None:
            distance = Intersection.MeshRay(
                mesh,
                ray
            )

            if distance < 0:
                continue

            if distance > depth:
                continue

            if closest_distance is None or distance < closest_distance:
                closest_point = ray.PointAt(
                    distance
                )
                closest_distance = distance
                closest_obstacle_id = obstacle_id
                closest_obstacle_type = obstacle_type

    if closest_point is None:
        end_point = origin + unit * depth
        return RayResult(
            ray=rg.Line(origin, end_point),
            end_point=end_point,
            distance=depth,
            hit=False,
            hit_point=None,
            obstacle_id=None,
            obstacle_type=None
        )

    return RayResult(
        ray=rg.Line(origin, closest_point),
        end_point=closest_point,
        distance=closest_distance,
        hit=True,
        hit_point=closest_point,
        obstacle_id=closest_obstacle_id,
        obstacle_type=closest_obstacle_type
    )


def _make_boundary(observer, fov, ray_results, obstacles, tolerance, close_to_eye):
    if not ray_results:
        return None

    points = List[rg.Point3d]()

    if close_to_eye:
        points.Add(
            observer.eye
        )

    for point in _refine_boundary_points(
        observer,
        fov,
        ray_results,
        obstacles,
        tolerance
    ):
        points.Add(
            point
        )

    points.Add(
        points[0]
    )

    return rg.Polyline(
        points
    ).ToPolylineCurve()


def _solve_observer(observer, obstacles, tolerance):
    fov = getattr(
        observer,
        "fov",
        None
    )

    if fov is None:
        return IsovistResult(
            observer=observer,
            fov=None,
            boundary=None,
            rays=[],
            status="invalid",
            warnings=["observer has no fov"]
        )

    fov_type = _fov_type(fov)
    if fov_type not in ("1d", "2d"):
        return IsovistResult(
            observer=observer, fov=fov, status="unsupported_fov",
            warnings=["unsupported fov type"]
        )

    ray_results = [
        _first_hit(
            observer.eye,
            direction,
            fov.depth,
            obstacles,
            tolerance
        )
        for direction in fov.directions
    ]

    if fov_type == "1d":
        boundary = None
        status = "valid_1d"

    elif fov_type == "2d":
        boundary = _make_boundary(
            observer,
            fov,
            ray_results,
            obstacles,
            tolerance,
            fov.is_directional
        )
        status = "valid_2d"

    return IsovistResult(
        observer=observer,
        fov=fov,
        boundary=boundary,
        rays=ray_results,
        status=status,
        warnings=[]
    )


class IsovistSolver:

    def __init__(
        self,
        environment,
        tolerance=0.001
    ):
        if environment is None:
            raise ValueError(
                "environment is required"
            )

        self.environment = environment
        self.tolerance = float(tolerance)
        if not math.isfinite(self.tolerance) or self.tolerance <= 0:
            raise ValueError("tolerance must be finite and greater than zero")
        self.results = []
        self.warnings = []
        self.result_set = None

        self._solve()


    def _solve(self):
        observers = _as_list(
            getattr(
                self.environment,
                "observers",
                []
            )
        )

        obstacles = _as_list(
            getattr(
                self.environment,
                "obstacles",
                []
            )
        )

        obstacles = _prepare_obstacles(obstacles)
        grid_observer_clearance = float(
            getattr(
                self.environment,
                "grid_observer_clearance",
                0.0
            ) or 0.0
        )

        for observer in observers:
            is_grid_observer = _is_grid_observer(
                observer
            )

            inside_obstacle_id = _observer_inside_obstacle(
                observer,
                obstacles,
                self.tolerance
            )

            if inside_obstacle_id is not None:
                observer_id = getattr(
                    observer,
                    "observer_id",
                    None
                )

                if is_grid_observer:
                    self.warnings.append(
                        "skipped grid observer inside obstacle: {} ({})".format(
                            observer_id,
                            inside_obstacle_id
                        )
                    )
                    continue

                raise ValueError(
                    "point observer is inside obstacle: {} ({})".format(
                        observer_id,
                        inside_obstacle_id
                    )
                )

            if is_grid_observer and grid_observer_clearance > 0:
                clearance_distance = _observer_clearance_distance(
                    observer,
                    obstacles
                )

                if (
                    clearance_distance is not None
                    and clearance_distance < grid_observer_clearance
                ):
                    self.warnings.append(
                        "skipped grid observer near obstacle: {} ({:.3f} < {:.3f})".format(
                            getattr(observer, "observer_id", None),
                            clearance_distance,
                            grid_observer_clearance
                        )
                    )
                    continue

            result = _solve_observer(
                observer,
                obstacles,
                self.tolerance
            )

            self.results.append(
                result
            )

            self.warnings.extend(
                result.warnings
            )

        valid_count = sum(
            result.status in ("valid_1d", "valid_2d")
            for result in self.results
        )
        status = "valid" if valid_count == len(self.results) else "partial"
        if not self.results:
            status = "empty"
        elif valid_count == 0:
            status = "invalid"

        self.result_set = IsovistResultSet(
            results=self.results,
            status=status,
            warnings=self.warnings
        )


    @property
    def boundaries(self):
        return [
            result.boundary
            for result in self.results
            if result.boundary is not None
        ]


    @property
    def rays(self):
        items = []

        for result in self.results:
            items.extend(
                result.ray_lines
            )

        return items


    @property
    def hit_count(self):
        return sum(
            result.hit_count
            for result in self.results
        )


    @property
    def miss_count(self):
        return sum(
            result.miss_count
            for result in self.results
        )


    def __repr__(self):
        result_set = getattr(
            self,
            "result_set",
            None
        )

        count = len(result_set) if result_set is not None else len(self.results)

        return (
            "IsovistSolver("
            "result_set={}, "
            "warnings={}"
            ")"
        ).format(
            count,
            len(self.warnings)
        )


if __name__ == "__main__":
    # Inputs: environment, tolerance, run
    if run:
        # Outputs
        solver = IsovistSolver(
            environment,
            tolerance
        )

        result = solver.result_set
        results = solver.result_set
        raw_results = solver.results
        boundaries = solver.boundaries
        rays = solver.rays
        hit_count = solver.hit_count
        miss_count = solver.miss_count
        out = solver
    else:
        result = None
        results = None
        raw_results = []
        boundaries = []
        rays = []
        hit_count = 0
        miss_count = 0
        out = None
