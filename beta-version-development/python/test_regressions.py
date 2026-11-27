"""Logic regression checks; Rhino test doubles do not validate native geometry."""

import importlib
import math
import sys
import types
import unittest
from unittest.mock import patch


class XYZ:
    def __init__(self, x=0, y=0, z=0):
        self.X, self.Y, self.Z = x, y, z

    @property
    def IsValid(self):
        return all(math.isfinite(v) for v in (self.X, self.Y, self.Z))

    @property
    def Length(self):
        return math.sqrt(self.X ** 2 + self.Y ** 2 + self.Z ** 2)

    def Unitize(self):
        length = self.Length
        if not self.IsValid or not length:
            return False
        self.X, self.Y, self.Z = self.X / length, self.Y / length, self.Z / length
        return True

    def __add__(self, other):
        return XYZ(self.X + other.X, self.Y + other.Y, self.Z + other.Z)

    def __mul__(self, scale):
        return XYZ(self.X * scale, self.Y * scale, self.Z * scale)

    def DistanceTo(self, other):
        return XYZ(self.X - other.X, self.Y - other.Y, self.Z - other.Z).Length


class Geometry:
    IsValid = True


class Brep(Geometry):
    def __init__(self, hits=()):
        self.hits = list(hits)
        self.Faces = []
        self.Vertices = []
        self.inside = False
        self.closest_point = None

    def GetBoundingBox(self, accurate):
        return types.SimpleNamespace(IsValid=True, Min=XYZ(1, -2, -2), Max=XYZ(8, 2, 2))

    def IsPointInside(self, point, tolerance, strictly_in):
        return self.inside

    def ClosestPoint(self, point):
        return self.closest_point


class Box:
    IsValid = True

    def __init__(self):
        self.conversions = 0

    def ToBrep(self):
        self.conversions += 1
        return Brep([XYZ(4, 0, 0)])


class Mesh(Geometry):
    def __init__(self, distance=-1):
        self.distance = distance
        self.inside = False
        self.closest_point = None
        self.Vertices = types.SimpleNamespace(items=[], Add=lambda point: self._add_vertex(point))
        self.Faces = types.SimpleNamespace(items=[], AddFace=lambda *indices: self._add_face(indices))
        self.Normals = types.SimpleNamespace(ComputeNormals=lambda: None)
        self.VertexColors = types.SimpleNamespace(items=[], Add=lambda color: self.VertexColors.items.append(color))

    def IsPointInside(self, point, tolerance, strictly_in):
        return self.inside

    def ClosestPoint(self, point):
        return self.closest_point

    def Compact(self):
        pass

    def _add_vertex(self, point):
        self.Vertices.items.append(point)
        return len(self.Vertices.items) - 1

    def _add_face(self, indices):
        self.Faces.items.append(indices)
        return len(self.Faces.items) - 1


class Line:
    def __init__(self, start, end):
        self.From, self.To = start, end


class Ray:
    def __init__(self, origin, direction):
        self.origin, self.direction = origin, direction

    def PointAt(self, distance):
        return self.origin + self.direction * distance


class NetList(list):
    def Add(self, item):
        self.append(item)


class Polyline(list):
    def ToPolylineCurve(self):
        return self


class Circle:
    def __init__(self, point, radius):
        self.point, self.radius = point, radius

    def ToNurbsCurve(self):
        return self


def install_test_doubles():
    rg = types.ModuleType("Rhino.Geometry")
    rg.GeometryBase, rg.Brep, rg.Mesh, rg.Box = Geometry, Brep, Mesh, Box
    rg.BoundingBox = type("BoundingBox", (), {})
    rg.Extrusion = type("Extrusion", (Geometry,), {})
    rg.Surface = type("Surface", (Geometry,), {})
    rg.BrepFace = type("BrepFace", (rg.Surface,), {})
    rg.Point3d = rg.Vector3d = XYZ
    rg.Line, rg.LineCurve, rg.Ray3d = Line, lambda line: line, Ray
    rg.Polyline, rg.Circle = Polyline, Circle
    rg.PointContainment = types.SimpleNamespace(Inside=1, Coincident=2, Outside=3, Unset=0)
    intersection = types.SimpleNamespace(
        CurveBrep=lambda curve, brep, tolerance: (True, [], brep.hits),
        CurveBrepFace=lambda curve, face, tolerance: (True, [], []),
        MeshRay=lambda mesh, ray: mesh.distance,
    )
    intersect = types.ModuleType("Rhino.Geometry.Intersect")
    intersect.Intersection = intersection
    rhino = types.ModuleType("Rhino")
    rhino.Geometry, rhino.RhinoDoc = rg, types.SimpleNamespace(ActiveDoc=None)
    generic = types.ModuleType("System.Collections.Generic")
    generic.List = NetList
    drawing = types.ModuleType("System.Drawing")
    drawing.Color = types.SimpleNamespace(FromArgb=lambda *args: args)
    modules = {
        "Rhino": rhino, "Rhino.Geometry": rg, "Rhino.Geometry.Intersect": intersect,
        "System": types.ModuleType("System"),
        "System.Collections": types.ModuleType("System.Collections"),
        "System.Collections.Generic": generic, "System.Drawing": drawing,
    }
    return modules


class RegressionTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.module_patch = patch.dict(sys.modules, install_test_doubles())
        cls.module_patch.start()
        names = (
            "obstacle", "building_obstacle", "tree_obstacle", "fov1d", "fov2d",
            "point_observer", "grid_observer", "environment", "isovist_result",
            "isovist_solver", "isovist_1d_solver", "isovist_2d_solver",
            "isovist_2d_compact", "isovist_metrics", "grid_metrics", "heatmap", "read_isovist_result",
            "read_isovist_geometry", "read_custom_result", "read_observer_data",
            "get_observer", "read_grid_metric_data", "read_heatmap_data",
        )
        for name in names:
            setattr(cls, name, importlib.import_module(name))

    @classmethod
    def tearDownClass(cls):
        cls.module_patch.stop()

    def observer(self, fov=None):
        return self.point_observer.PointObserver(
            XYZ(), fov=fov or self.fov1d.FOV1D(XYZ(1, 0, 0)), observer_id="observer"
        )

    def solve(self, geometry, observer=None):
        item = types.SimpleNamespace(geometry=geometry, obstacle_id="wall")
        env = self.environment.Environment([observer or self.observer()], [item])
        return self.isovist_solver.IsovistSolver(env)

    def test_resolve_wrapped_geometry(self):
        brep = Brep()
        wrapper = types.SimpleNamespace(Value=types.SimpleNamespace(Geometry=lambda: brep))
        self.assertIs(self.building_obstacle.BuildingObstacle(wrapper).geometry, brep)
        self.assertIs(self.tree_obstacle.TreeObstacle(wrapper).geometry, brep)

    def test_resolver_handles_self_reference(self):
        wrapper = types.SimpleNamespace()
        wrapper.Value = wrapper
        with self.assertRaises(ValueError):
            self.obstacle.Obstacle(wrapper)

    def test_ids_resolve_in_current_then_active_document(self):
        import Rhino
        current, active = object(), object()
        context = types.SimpleNamespace(doc=current)
        brep = Brep([XYZ(4, 0, 0)])
        calls = []

        def coerce(value):
            calls.append(context.doc)
            return brep if context.doc is active else None

        with patch.object(Rhino.RhinoDoc, "ActiveDoc", active), patch.dict(sys.modules, {
            "scriptcontext": context,
            "rhinoscriptsyntax": types.SimpleNamespace(coercegeometry=coerce),
        }):
            self.assertIs(self.obstacle.Obstacle("object-id").geometry, brep)
            self.assertEqual(calls, [current, active])
            self.assertIs(context.doc, current)
            self.assertEqual(self.solve("object-id").results[0].distances, [4])

    def test_current_document_geometry_is_not_lost(self):
        context, brep = types.SimpleNamespace(doc=object()), Brep()
        with patch.dict(sys.modules, {
            "scriptcontext": context,
            "rhinoscriptsyntax": types.SimpleNamespace(coercegeometry=lambda value: brep),
        }):
            self.assertIs(self.obstacle.Obstacle("temporary-id").geometry, brep)

    def test_bbox_does_not_override_surface_hit(self):
        result = self.solve(Brep([XYZ(5, 0, 0)])).results[0]
        self.assertEqual(result.distances, [5])
        self.assertEqual(result.obstacle_ids, ["wall"])

    def test_bbox_miss_stays_miss(self):
        result = self.solve(Brep()).results[0]
        self.assertEqual(result.hit_flags, [False])
        self.assertEqual(result.distances, [10])

    def test_mesh_near_origin_hit_is_not_discarded(self):
        result = self.solve(Mesh(0.0005)).results[0]
        self.assertEqual(result.hit_flags, [True])
        self.assertEqual(result.distances, [0.0005])

    def test_brep_origin_hit_is_not_discarded(self):
        self.assertEqual(self.solve(Brep([XYZ()])).results[0].distances, [0])

    def test_hits_beyond_depth_are_rejected(self):
        for geo in (Brep([XYZ(10.0005, 0, 0)]), Mesh(10.0005)):
            self.assertEqual(self.solve(geo).results[0].hit_flags, [False])

    def test_nearest_obstacle_wins(self):
        items = [types.SimpleNamespace(geometry=Mesh(d), obstacle_id=str(d)) for d in (8, 2, 5)]
        env = self.environment.Environment([self.observer()], items)
        result = self.isovist_solver.IsovistSolver(env).results[0]
        self.assertEqual(result.distances, [2])
        self.assertEqual(result.obstacle_ids, ["2"])

    def test_hit_obstacle_type_is_stored_and_read_as_metric(self):
        items = [
            types.SimpleNamespace(geometry=Mesh(4), obstacle_id="b", obstacle_type="building"),
            types.SimpleNamespace(geometry=Mesh(2), obstacle_id="t", obstacle_type="tree"),
        ]
        env = self.environment.Environment([self.observer()], items)
        solved = self.isovist_solver.IsovistSolver(env).result_set
        result = solved.results[0]
        reader = self.read_isovist_result.IsovistResultReader(solved)
        geometry_reader = self.read_isovist_geometry.IsovistGeometryReader(solved)
        self.assertEqual(result.obstacle_ids, ["t"])
        self.assertEqual(result.obstacle_types, ["tree"])
        self.assertEqual(result.hit_counts_by_obstacle_type, {"tree": 1})
        self.assertEqual(reader.tree_hit_counts, [1])
        self.assertEqual(reader.building_hit_counts, [0])
        self.assertEqual(reader.hit_counts_by_obstacle_type, [{"tree": 1}])
        self.assertEqual(geometry_reader.obstacle_types_by_result, [["tree"]])

    def test_boundary_refinement_adds_obstacle_edge_between_hit_and_miss(self):
        origin = XYZ()
        brep = Brep([XYZ(4, 4, 0)])
        brep.Vertices = [types.SimpleNamespace(Location=XYZ(4, 4, 3))]
        fov = types.SimpleNamespace(
            depth=10,
            is_omnidirectional=False,
            directions=[XYZ(1, 0, 0), XYZ(0, 1, 0)],
        )
        observer = types.SimpleNamespace(eye=origin)
        rays = [
            self.isovist_result.RayResult(
                Line(origin, XYZ(4, 0, 0)), XYZ(4, 0, 0), 4, True, XYZ(4, 0, 0), "wall"
            ),
            self.isovist_result.RayResult(
                Line(origin, XYZ(0, 10, 0)), XYZ(0, 10, 0), 10, False, None, None
            ),
        ]

        points = self.isovist_solver._refine_boundary_points(
            observer, fov, rays, [("wall", brep, None)], 0.001
        )

        self.assertIn(
            (4, 4, 0),
            [(point.X, point.Y, point.Z) for point in points]
        )
        self.assertGreater(len(points), 3)

    def test_boundary_refinement_adds_corner_between_hits_on_same_obstacle(self):
        origin = XYZ()
        brep = Brep([XYZ(4, 4, 0)])
        brep.Vertices = [types.SimpleNamespace(Location=XYZ(4, 4, 3))]
        fov = types.SimpleNamespace(
            depth=10,
            is_omnidirectional=False,
            directions=[XYZ(1, 0, 0), XYZ(0, 1, 0)],
        )
        observer = types.SimpleNamespace(eye=origin)
        rays = [
            self.isovist_result.RayResult(
                Line(origin, XYZ(4, 0, 0)), XYZ(4, 0, 0), 4, True, XYZ(4, 0, 0), "wall"
            ),
            self.isovist_result.RayResult(
                Line(origin, XYZ(0, 4, 0)), XYZ(0, 4, 0), 4, True, XYZ(0, 4, 0), "wall"
            ),
        ]

        points = self.isovist_solver._refine_boundary_points(
            observer, fov, rays, [("wall", brep, None)], 0.001
        )

        self.assertIn(
            (4, 4, 0),
            [(point.X, point.Y, point.Z) for point in points]
        )
        self.assertGreater(len(points), 3)

    def test_boundary_refinement_adds_local_samples_between_hit_rays(self):
        origin = XYZ()
        fov = types.SimpleNamespace(
            depth=10,
            is_omnidirectional=False,
            directions=[XYZ(1, 0, 0), XYZ(0, 1, 0)],
        )
        observer = types.SimpleNamespace(eye=origin)
        rays = [
            self.isovist_result.RayResult(
                Line(origin, XYZ(4, 0, 0)), XYZ(4, 0, 0), 4, True, XYZ(4, 0, 0), "curve"
            ),
            self.isovist_result.RayResult(
                Line(origin, XYZ(0, 4, 0)), XYZ(0, 4, 0), 4, True, XYZ(0, 4, 0), "curve"
            ),
        ]

        points = self.isovist_solver._refine_boundary_points(
            observer, fov, rays, [("curve", None, Mesh(4))], 0.001
        )

        self.assertEqual(len(points), 9)
        self.assertTrue(points[1].X > 0)
        self.assertTrue(points[1].Y > 0)

    def test_conversion_once_per_solve(self):
        box = Box()
        observer = self.observer(self.fov2d.FOV2D())
        self.solve(box, observer)
        self.assertEqual(box.conversions, 1)

    def test_brep_face_keeps_trims(self):
        import Rhino.Geometry as rg
        face = rg.BrepFace()
        trimmed = Brep([XYZ(4, 0, 0)])
        face.DuplicateFace = lambda meshes: trimmed
        face.ToBrep = lambda: self.fail("must preserve face trims")
        self.assertIs(self.isovist_solver._to_brep(face), trimmed)

    def test_convertible_geometry_is_resolved(self):
        brep = Brep()
        geometry = types.SimpleNamespace(ToBrep=lambda: brep)
        self.assertIs(self.obstacle.Obstacle(geometry).geometry, brep)

    def test_current_doc_failure_still_tries_active_doc(self):
        import Rhino
        current, active = object(), object()
        context, brep = types.SimpleNamespace(doc=current), Brep()

        def coerce(value):
            if context.doc is current:
                raise ValueError("not in script document")
            return brep

        with patch.object(Rhino.RhinoDoc, "ActiveDoc", active), patch.dict(sys.modules, {
            "scriptcontext": context,
            "rhinoscriptsyntax": types.SimpleNamespace(coercegeometry=coerce),
        }):
            self.assertIs(self.obstacle.Obstacle("object-id").geometry, brep)
            self.assertIs(context.doc, current)

    def test_unsupported_geometry_raises(self):
        with self.assertRaises(TypeError):
            self.solve(Geometry())

    def test_point_observer_inside_obstacle_raises(self):
        brep = Brep()
        brep.inside = True
        with self.assertRaises(ValueError):
            self.solve(brep)

    def test_grid_observer_inside_obstacle_is_skipped(self):
        brep = Brep()
        brep.inside = True
        observer = self.observer()
        observer.observer_set_id = "grid"
        result = self.solve(brep, observer)
        self.assertEqual(len(result.results), 0)
        self.assertEqual(result.result_set.status, "empty")

    def test_environment_tags_grid_cells_inside_obstacles(self):
        plane = types.SimpleNamespace(PointAt=lambda x, y: XYZ(x, y, 0))
        boundary = types.SimpleNamespace(
            IsClosed=True, IsValid=True, TryGetPlane=lambda tolerance: (True, plane),
            GetBoundingBox=lambda used_plane: types.SimpleNamespace(Min=XYZ(), Max=XYZ(1, 1)),
            Contains=lambda point, used_plane, tolerance: 1,
        )
        grid = self.grid_observer.GridObserver(boundary, 1)
        brep = Brep()
        brep.inside = True
        obstacle = types.SimpleNamespace(
            geometry=brep,
            obstacle_id="tree",
            obstacle_type="tree",
        )
        self.environment.Environment(grid, [obstacle])
        cell = grid.mesh_cells[0]
        self.assertTrue(cell["blocked"])
        self.assertEqual(cell["blocked_obstacle_id"], "tree")
        self.assertEqual(cell["blocked_obstacle_type"], "tree")

    def test_grid_observer_near_obstacle_clearance_is_skipped(self):
        brep = Brep()
        brep.closest_point = XYZ(0.25, 0, 0)
        observer = self.observer()
        observer.observer_set_id = "grid"
        item = types.SimpleNamespace(geometry=brep, obstacle_id="wall")
        env = self.environment.Environment([observer], [item], grid_observer_clearance=0.5)
        result = self.isovist_solver.IsovistSolver(env)
        self.assertEqual(len(result.results), 0)
        self.assertEqual(result.result_set.status, "empty")

    def test_point_observer_near_obstacle_clearance_is_not_skipped(self):
        brep = Brep()
        brep.closest_point = XYZ(0.25, 0, 0)
        observer = self.observer()
        item = types.SimpleNamespace(geometry=brep, obstacle_id="wall")
        env = self.environment.Environment([observer], [item], grid_observer_clearance=0.5)
        result = self.isovist_solver.IsovistSolver(env)
        self.assertEqual(len(result.results), 1)

    def test_unresolved_id_raises(self):
        with self.assertRaises(ValueError):
            self.solve("missing-id")

    def test_invalid_geometry_raises(self):
        brep = Brep()
        brep.IsValid = False
        with self.assertRaises(ValueError):
            self.solve(brep)

    def test_1d_preview(self):
        observer = self.observer()
        self.assertEqual(observer.show_fov().To.X, 10)

    def test_fov_rejects_nonfinite_values(self):
        for value in (float("nan"), float("inf"), 0, -1):
            with self.assertRaises(ValueError):
                self.fov1d.FOV1D(XYZ(1, 0, 0), value)
            for keyword in ("depth", "resolution", "angle"):
                with self.assertRaises(ValueError):
                    self.fov2d.FOV2D(**{keyword: value})

    def test_coarse_fov_still_has_polygon(self):
        self.assertGreaterEqual(self.fov2d.FOV2D(resolution=400).ray_count, 3)
        fov = self.fov2d.FOV2D(270, 400, direction=XYZ(1, 0, 0))
        self.assertLess(fov.actual_resolution, 180)

    def test_invalid_tolerance_raises(self):
        env = self.environment.Environment([self.observer()])
        for value in (float("nan"), float("inf"), 0, -1):
            with self.assertRaises(ValueError):
                self.isovist_solver.IsovistSolver(env, value)

    def test_invalid_and_empty_result_set_status(self):
        env = self.environment.Environment([self.observer()])
        env.observers[0].fov = None
        self.assertEqual(self.isovist_solver.IsovistSolver(env).result_set.status, "invalid")
        env.observers = []
        self.assertEqual(self.isovist_solver.IsovistSolver(env).result_set.status, "empty")

    def test_unsupported_fov_needs_no_directions(self):
        env = self.environment.Environment([self.observer(object())])
        self.assertEqual(self.isovist_solver.IsovistSolver(env).results[0].status, "unsupported_fov")

    def test_explicit_solvers_reject_wrong_fov(self):
        env = self.environment.Environment([self.observer()])
        with self.assertRaises(TypeError):
            self.isovist_2d_solver.Isovist2DSolver(env)
        self.assertEqual(self.isovist_1d_solver.Isovist1DSolver(env).results[0].status, "valid_1d")

    def test_metrics_unwrap_single_result(self):
        solved = self.solve(Mesh(4))
        metrics = self.isovist_metrics.IsovistMetrics(solved.result_set)
        self.assertEqual(metrics.mean_distance, 4)
        solved.result_set.results *= 2
        with self.assertRaises(ValueError):
            self.isovist_metrics.IsovistMetrics(solved.result_set)

    def test_grid_metric_name_is_validated(self):
        with self.assertRaises(ValueError):
            self.grid_metrics.GridMetrics(self.solve(Mesh(4)).result_set, "typo")

    def test_polygon_metrics_compute_convex_deficiency_and_elongation(self):
        rectangle = Polyline([
            XYZ(0, 0, 0),
            XYZ(4, 0, 0),
            XYZ(4, 2, 0),
            XYZ(0, 2, 0),
        ])
        result = self.isovist_result.IsovistResult(
            observer_id="rect",
            eye=XYZ(0, 0, 0),
            boundary=rectangle,
            rays=[],
        )
        metrics = self.isovist_metrics.IsovistMetrics(result)
        self.assertAlmostEqual(metrics.area, 8)
        self.assertAlmostEqual(metrics.perimeter, 12)
        self.assertAlmostEqual(metrics.convex_deficiency, 0)
        self.assertAlmostEqual(metrics.area_moment_elongation, 2)

        concave = Polyline([
            XYZ(0, 0, 0),
            XYZ(2, 0, 0),
            XYZ(2, 2, 0),
            XYZ(1, 1, 0),
            XYZ(0, 2, 0),
        ])
        result.boundary = concave
        metrics = self.isovist_metrics.IsovistMetrics(result)
        self.assertAlmostEqual(metrics.area, 3)
        self.assertAlmostEqual(metrics.convex_deficiency, 0.25)

    def test_compact_2d_solver_returns_standard_result_set(self):
        obstacle = types.SimpleNamespace(
            geometry=Mesh(4),
            obstacle_id="tree",
            obstacle_type="tree",
        )
        compact = self.isovist_2d_compact.Isovist2DCompact(
            observer_points=XYZ(),
            obstacles=[obstacle],
            resolution=180,
            depth=10,
        )
        self.assertTrue(hasattr(compact.results, "results"))
        self.assertEqual(compact.results.count, 1)
        self.assertEqual(compact.results.results[0].hit_count, 3)
        self.assertEqual(len(compact.end_points), 3)

    def test_grid_metrics_reader_preserve_order(self):
        solved = self.solve(Mesh(4))
        metrics = self.grid_metrics.GridMetrics(solved.result_set, "mean_distance")
        reader = self.read_isovist_geometry.IsovistGeometryReader(solved.result_set)
        numeric_reader = self.read_isovist_result.IsovistResultReader(solved.result_set)
        self.assertEqual(metrics.values, [4])
        self.assertEqual(reader.distances_by_result, [[4]])
        self.assertEqual(numeric_reader.mean_distances, [4])
        self.assertEqual(metrics.observer_ids, reader.observer_ids)

    def test_grid_metric_data_is_object_for_heatmap_and_readers(self):
        solved = self.solve(Mesh(4))
        metrics = self.grid_metrics.GridMetrics(solved.result_set, "mean_distance")
        metric_reader = self.read_grid_metric_data.GridMetricDataReader(metrics)
        observer = solved.results[0]
        grid = types.SimpleNamespace(
            observer_ids=[observer.observer_id],
            observers=[types.SimpleNamespace(
                observer_id=observer.observer_id,
                position=observer.position,
            )],
            mesh_cells=[{
                "cell_index": 0,
                "center": observer.position,
                "corner_points": [
                    XYZ(0, 0, 0),
                    XYZ(1, 0, 0),
                    XYZ(1, 1, 0),
                    XYZ(0, 1, 0),
                ],
                "corner_observer_ids": [observer.observer_id, None, None, None],
            }],
        )
        heatmap = self.heatmap.Heatmap(grid, metrics)
        heatmap_reader = self.read_heatmap_data.HeatmapDataReader(heatmap)
        self.assertEqual(metrics.value_by_observer_id, {observer.observer_id: 4})
        self.assertEqual(metric_reader.values, [4])
        self.assertEqual(heatmap.cell_values, [4])
        self.assertEqual(heatmap_reader.cell_indices, [0])
        self.assertEqual(heatmap_reader.cell_values, [4])

    def test_grid_uses_boundary_plane_and_rejects_unset(self):
        plane = types.SimpleNamespace(PointAt=lambda x, y: XYZ(x, y, 5 + x))
        contains_planes = []

        def contains(point, used_plane, tolerance):
            contains_planes.append(used_plane)
            return 1 if point.X == 0 else 0

        boundary = types.SimpleNamespace(
            IsClosed=True, IsValid=True, TryGetPlane=lambda tolerance: (True, plane),
            GetBoundingBox=lambda used_plane: types.SimpleNamespace(Min=XYZ(), Max=XYZ(1, 1)),
            Contains=contains,
        )
        grid = self.grid_observer.GridObserver(boundary, 1)
        self.assertEqual(len(grid), 2)
        self.assertTrue(all(p is plane for p in contains_planes))
        self.assertTrue(all(p.Z == 5 for p in grid.points))
        boundary.TryGetPlane = lambda tolerance: (False, None)
        with self.assertRaises(ValueError):
            self.grid_observer.GridObserver(boundary, 1)

    def test_grid_outputs_topology_and_mesh(self):
        plane = types.SimpleNamespace(PointAt=lambda x, y: XYZ(x, y, 0))
        boundary = types.SimpleNamespace(
            IsClosed=True, IsValid=True, TryGetPlane=lambda tolerance: (True, plane),
            GetBoundingBox=lambda used_plane: types.SimpleNamespace(Min=XYZ(), Max=XYZ(1, 1)),
            Contains=lambda point, used_plane, tolerance: 1,
        )
        grid = self.grid_observer.GridObserver(boundary, 1)
        self.assertEqual(grid.rows, [0, 1, 0, 1])
        self.assertEqual(grid.columns, [0, 0, 1, 1])
        self.assertEqual(len(grid.cells), 1)
        self.assertEqual(len(grid.mesh.Vertices.items), 4)
        self.assertEqual(len(grid.mesh.Faces.items), 1)

    def test_grid_redistributes_spacing_to_boundary_extents(self):
        plane = types.SimpleNamespace(PointAt=lambda x, y: XYZ(x, y, 0))
        boundary = types.SimpleNamespace(
            IsClosed=True, IsValid=True, TryGetPlane=lambda tolerance: (True, plane),
            GetBoundingBox=lambda used_plane: types.SimpleNamespace(Min=XYZ(), Max=XYZ(10, 4)),
            Contains=lambda point, used_plane, tolerance: 1,
        )
        grid = self.grid_observer.GridObserver(boundary, 3)
        self.assertAlmostEqual(grid.actual_spacing_x, 10.0 / 3.0)
        self.assertAlmostEqual(grid.actual_spacing_y, 4.0 / 1.0)
        self.assertAlmostEqual(max(point.X for point in grid.points), 10.0)
        self.assertAlmostEqual(max(point.Y for point in grid.points), 4.0)

    def test_observer_data_reader_unpacks_grid_and_point_observers(self):
        observers = [
            types.SimpleNamespace(
                observer_id="a",
                observer_set_id="grid",
                position=XYZ(0, 0, 0),
                eye=XYZ(0, 0, 1),
                fov="fov",
                grid_row=0,
                grid_column=1,
                grid_index=2,
            ),
            types.SimpleNamespace(
                observer_id="b",
                observer_set_id="grid",
                position=XYZ(1, 0, 0),
                eye=XYZ(1, 0, 1),
                fov="fov",
                grid_row=0,
                grid_column=2,
                grid_index=3,
            ),
        ]
        grid = types.SimpleNamespace(observers=observers)
        reader = self.read_observer_data.ObserverDataReader(grid)
        self.assertEqual(reader.observer_ids, ["a", "b"])
        self.assertEqual(reader.rows, [0, 0])
        self.assertEqual(reader.columns, [1, 2])
        self.assertEqual(reader.indices, [2, 3])
        self.assertEqual(len(reader.records), 2)

    def test_get_observer_selects_by_id_index_or_nearest_point(self):
        observers = [
            types.SimpleNamespace(observer_id="a", position=XYZ(0, 0, 0), eye=XYZ(0, 0, 1)),
            types.SimpleNamespace(observer_id="b", position=XYZ(3, 0, 0), eye=XYZ(3, 0, 1)),
        ]
        grid = types.SimpleNamespace(observers=observers)
        self.assertIs(self.get_observer.ObserverSelector(grid, observer_id="b").observer, observers[1])
        self.assertIs(self.get_observer.ObserverSelector(grid, index=0).observer, observers[0])
        self.assertIs(
            self.get_observer.ObserverSelector(grid, point=XYZ(2.8, 0, 0)).observer,
            observers[1]
        )
        self.assertIsNone(self.get_observer.ObserverSelector(grid).observer)

    def test_heatmap_skips_nonfinite_values(self):
        observers = [
            types.SimpleNamespace(observer_id="a", position=XYZ()),
            types.SimpleNamespace(observer_id="b", position=XYZ()),
            types.SimpleNamespace(observer_id="c", position=XYZ()),
        ]
        grid = types.SimpleNamespace(observer_ids=["a", "b", "c"], observers=observers, mesh=None)
        heatmap = self.heatmap.Heatmap(grid, [1, float("nan"), float("inf")])
        self.assertEqual(len(heatmap.points), 1)
        self.assertEqual(len(heatmap.colors), 1)
        self.assertTrue(heatmap.warnings)

    def test_heatmap_mesh_uses_only_cells_with_all_values(self):
        observers = [
            types.SimpleNamespace(observer_id="a", position=XYZ(0, 0, 0)),
            types.SimpleNamespace(observer_id="b", position=XYZ(1, 0, 0)),
            types.SimpleNamespace(observer_id="c", position=XYZ(1, 1, 0)),
            types.SimpleNamespace(observer_id="d", position=XYZ(0, 1, 0)),
        ]
        grid = types.SimpleNamespace(
            observer_ids=["a", "b", "c", "d"],
            observers=observers,
            cells=[["a", "b", "c", "d"]],
        )
        heatmap = self.heatmap.Heatmap(grid, {"a": 1, "b": 2, "c": 3, "d": 4})
        self.assertEqual(len(heatmap.mesh.Vertices.items), 4)
        self.assertEqual(len(heatmap.mesh.Faces.items), 1)

        heatmap = self.heatmap.Heatmap(grid, {"a": 1, "b": 2, "c": 3})
        self.assertEqual(len(heatmap.mesh.Faces.items), 1)
        self.assertEqual(heatmap.cell_values, [2])

    def test_heatmap_keeps_center_inside_mesh_cells_with_outside_corners(self):
        observers = [
            types.SimpleNamespace(observer_id="a", position=XYZ(0, 0, 0)),
            types.SimpleNamespace(observer_id="b", position=XYZ(1, 0, 0)),
        ]
        grid = types.SimpleNamespace(
            observer_ids=["a", "b"],
            observers=observers,
            mesh_cells=[{
                "corner_points": [
                    XYZ(0, 0, 0),
                    XYZ(1, 0, 0),
                    XYZ(1, 1, 0),
                    XYZ(0, 1, 0),
                ],
                "corner_observer_ids": ["a", "b", None, None],
            }],
        )
        heatmap = self.heatmap.Heatmap(grid, {"a": 1, "b": 3})
        self.assertEqual(len(heatmap.mesh.Vertices.items), 4)
        self.assertEqual(len(heatmap.mesh.Faces.items), 1)
        self.assertEqual(heatmap.cell_values, [2])
        self.assertEqual(len(heatmap.cell_colors), 1)

    def test_heatmap_computes_center_inside_mesh_cells_with_partial_values(self):
        observers = [
            types.SimpleNamespace(observer_id="a", position=XYZ(0, 0, 0)),
            types.SimpleNamespace(observer_id="b", position=XYZ(1, 0, 0)),
            types.SimpleNamespace(observer_id="c", position=XYZ(1, 1, 0)),
        ]
        grid = types.SimpleNamespace(
            observer_ids=["a", "b", "c"],
            observers=observers,
            mesh_cells=[{
                "corner_points": [
                    XYZ(0, 0, 0),
                    XYZ(1, 0, 0),
                    XYZ(1, 1, 0),
                    XYZ(0, 1, 0),
                ],
                "corner_observer_ids": ["a", "b", "c", None],
            }],
        )
        heatmap = self.heatmap.Heatmap(grid, {"a": 1, "b": 3})
        self.assertEqual(len(heatmap.mesh.Faces.items), 1)
        self.assertEqual(heatmap.cell_values, [2])

    def test_heatmap_uses_nearest_value_when_mesh_cell_has_no_corner_observers(self):
        observers = [
            types.SimpleNamespace(observer_id="a", position=XYZ(0, 0, 0)),
            types.SimpleNamespace(observer_id="b", position=XYZ(10, 0, 0)),
        ]
        grid = types.SimpleNamespace(
            observer_ids=["a", "b"],
            observers=observers,
            mesh_cells=[{
                "center": XYZ(0.25, 0.25, 0),
                "corner_points": [
                    XYZ(0, 0, 0),
                    XYZ(1, 0, 0),
                    XYZ(1, 1, 0),
                    XYZ(0, 1, 0),
                ],
                "corner_observer_ids": [None, None, None, None],
            }],
        )
        heatmap = self.heatmap.Heatmap(grid, {"a": 7, "b": 3})
        self.assertEqual(len(heatmap.mesh.Faces.items), 1)
        self.assertEqual(heatmap.cell_values, [7])

    def test_heatmap_skips_blocked_mesh_cells(self):
        observers = [
            types.SimpleNamespace(observer_id="a", position=XYZ(0, 0, 0)),
        ]
        grid = types.SimpleNamespace(
            observer_ids=["a"],
            observers=observers,
            mesh_cells=[{
                "cell_index": 12,
                "blocked": True,
                "center": XYZ(0.5, 0.5, 0),
                "corner_points": [
                    XYZ(0, 0, 0),
                    XYZ(1, 0, 0),
                    XYZ(1, 1, 0),
                    XYZ(0, 1, 0),
                ],
                "corner_observer_ids": ["a", None, None, None],
            }],
        )
        heatmap = self.heatmap.Heatmap(grid, {"a": 7})
        self.assertEqual(len(heatmap.mesh.Faces.items), 0)
        self.assertEqual(heatmap.cell_values, [])
        self.assertEqual(heatmap.blocked_cell_indices, [12])

    def test_heatmap_rejects_reversed_domain(self):
        observer = types.SimpleNamespace(observer_id="a", position=XYZ())
        grid = types.SimpleNamespace(observer_ids=["a"], observers=[observer], mesh=None)
        with self.assertRaises(ValueError):
            self.heatmap.Heatmap(grid, [1], min_value=2, max_value=0)


if __name__ == "__main__":
    unittest.main()
