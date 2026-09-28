import Rhino.Geometry as rg
from Rhino.Geometry.Intersect import Intersection
from System.Collections.Generic import List

import importlib
import isovist_result

importlib.reload(isovist_result)

from isovist_result import IsovistResult, RayResult


class _ResultSet:

    def __init__(
        self,
        results=None,
        status="valid",
        warnings=None
    ):
        self.results = list(results or [])
        self.status = status
        self.warnings = list(warnings or [])


    @property
    def count(self):
        return len(self.results)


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


    def __len__(self):
        return self.count


    def __iter__(self):
        return iter(
            self.results
        )


    def __repr__(self):
        return (
            "IsovistResultSet("
            "count={}, "
            "status={!r}"
            ")"
        ).format(
            self.count,
            self.status
        )


def _as_list(value):
    if value is None:
        return []
    if isinstance(value, (list, tuple)):
        return list(value)
    return [value]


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


def _bbox(geometry):
    try:
        bbox = geometry.GetBoundingBox(
            True
        )

        if bbox.IsValid:
            return bbox

    except Exception:
        pass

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

        if points:
            hits.extend(points)

        if overlap_curves:
            for curve in overlap_curves:
                hits.append(curve.PointAtStart)
                hits.append(curve.PointAtEnd)

    return hits


def _mesh_from_brep(brep):
    meshes = rg.Mesh.CreateFromBrep(
        brep,
        rg.MeshingParameters.Default
    )

    if not meshes:
        return None

    joined = rg.Mesh()

    for mesh in meshes:
        joined.Append(mesh)

    joined.Normals.ComputeNormals()
    joined.Compact()

    return joined


def _bbox_ray_distance(origin, unit, bbox, depth, tolerance):
    t_min = 0.0
    t_max = depth

    axes = [
        (origin.X, unit.X, bbox.Min.X, bbox.Max.X),
        (origin.Y, unit.Y, bbox.Min.Y, bbox.Max.Y),
        (origin.Z, unit.Z, bbox.Min.Z, bbox.Max.Z),
    ]

    for origin_value, direction_value, min_value, max_value in axes:
        if abs(direction_value) <= tolerance:
            if origin_value < min_value - tolerance:
                return None
            if origin_value > max_value + tolerance:
                return None
            continue

        inv = 1.0 / direction_value
        t1 = (min_value - origin_value) * inv
        t2 = (max_value - origin_value) * inv

        if t1 > t2:
            t1, t2 = t2, t1

        if t1 > t_min:
            t_min = t1

        if t2 < t_max:
            t_max = t2

        if t_min > t_max:
            return None

    if t_max <= tolerance:
        return None

    if t_min > tolerance:
        return t_min

    return t_max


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

    for obstacle in obstacles:
        geometry = getattr(
            obstacle,
            "geometry",
            obstacle
        )

        obstacle_id = getattr(
            obstacle,
            "obstacle_id",
            None
        )

        brep = _to_brep(
            geometry
        )

        mesh = _to_mesh(
            geometry
        )

        bbox = _bbox(
            geometry
        )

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

                if distance <= tolerance:
                    continue

                if distance > depth + tolerance:
                    continue

                if closest_distance is None or distance < closest_distance:
                    closest_point = point
                    closest_distance = distance
                    closest_obstacle_id = obstacle_id

            mesh_from_brep = _mesh_from_brep(
                brep
            )

            if mesh_from_brep is not None:
                distance = Intersection.MeshRay(
                    mesh_from_brep,
                    ray
                )

                if (
                    distance >= 0
                    and distance > tolerance
                    and distance <= depth + tolerance
                ):
                    if closest_distance is None or distance < closest_distance:
                        closest_point = ray.PointAt(
                            distance
                        )
                        closest_distance = distance
                        closest_obstacle_id = obstacle_id

        elif mesh is not None:
            distance = Intersection.MeshRay(
                mesh,
                ray
            )

            if distance < 0:
                continue

            if distance <= tolerance:
                continue

            if distance > depth + tolerance:
                continue

            if closest_distance is None or distance < closest_distance:
                closest_point = ray.PointAt(
                    distance
                )
                closest_distance = distance
                closest_obstacle_id = obstacle_id

        if bbox is not None:
            distance = _bbox_ray_distance(
                origin,
                unit,
                bbox,
                depth,
                tolerance
            )

            if distance is not None:
                if closest_distance is None or distance < closest_distance:
                    closest_point = ray.PointAt(
                        distance
                    )
                    closest_distance = distance
                    closest_obstacle_id = obstacle_id

    if closest_point is None:
        end_point = origin + unit * depth
        return RayResult(
            ray=rg.Line(origin, end_point),
            end_point=end_point,
            distance=depth,
            hit=False,
            hit_point=None,
            obstacle_id=None
        )

    return RayResult(
        ray=rg.Line(origin, closest_point),
        end_point=closest_point,
        distance=closest_distance,
        hit=True,
        hit_point=closest_point,
        obstacle_id=closest_obstacle_id
    )


def _make_boundary(observer, ray_results, close_to_eye):
    if not ray_results:
        return None

    points = List[rg.Point3d]()

    if close_to_eye:
        points.Add(
            observer.eye
        )

    for ray_result in ray_results:
        points.Add(
            ray_result.end_point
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

    fov_type = _fov_type(
        fov
    )

    if fov_type == "1d":
        boundary = None
        status = "valid_1d"

    elif fov_type == "2d":
        boundary = _make_boundary(
            observer,
            ray_results,
            fov.is_directional
        )
        status = "valid_2d"

    else:
        boundary = None
        status = "unsupported_fov"
        return IsovistResult(
            observer=observer,
            fov=fov,
            boundary=None,
            rays=ray_results,
            status=status,
            warnings=["unsupported fov type"]
        )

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

        for observer in observers:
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

        self.result_set = _ResultSet(
            results=self.results,
            status="valid",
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
        warnings = solver.warnings
        out = solver
    else:
        result = None
        results = None
        raw_results = []
        boundaries = []
        rays = []
        hit_count = 0
        miss_count = 0
        warnings = []
        out = None
