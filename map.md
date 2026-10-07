# Project Map

## Current Focus

Beta version for 2D isovist analysis in Rhino/GhPython.

## Working Folder

```text
beta-version-development/
  python/
  csharp/
```

## C# Plugin Direction

Plugin name: `CALAGO`.

Use a core/wrapper structure:

- Core: `beta-version-development/csharp/src/Calago.Core`
  contains analysis objects and solvers, independent from Grasshopper component
  UI.
- Wrappers: `beta-version-development/csharp/src/Calago.Grasshopper`
  contains Grasshopper components that convert inputs, call core, and expose
  user-friendly outputs.
- Assets: `beta-version-development/csharp/assets/calago_icon_24.png` is the
  current 24px toolbar icon.
- Build entrypoint: `beta-version-development/csharp/CALAGO.sln`.
- Current output: `Calago.Grasshopper` builds `CALAGO.dll`.
- Grasshopper package target copies installable files to
  `beta-version-development/csharp/artifacts/CALAGO/`:
  `CALAGO.gha`, `Calago.Core.dll`, and `assets/calago_icon_24.png`.

Implemented C# beta components:

- `CALAGO HUB`
- `FOV 1D`
- `FOV 2D`
- `Point Observer`
- `Grid Observer`
- `Building Obstacle`
- `Tree Obstacle`
- `Environment`
- `Isovist 2D Solver`
- `Isovist 2D Compact`
- `Read Isovist Result`
- `Grid Metrics`
- `Heatmap`

Do not port incomplete Python experiments blindly. Treat the Python beta as the
behavioral reference, then migrate stable contracts into C# core classes.
Current C# build is compile-verified, but Rhino/Grasshopper loading and runtime
behavior still require manual host testing.

## Python Components

Setup and wrappers:

- `../component_paths.py`: helper component next to the Grasshopper file that outputs paths to beta Python scripts.
- `fov1d.py`: one direction and depth.
- `fov2d.py`: horizontal ray fan for full or limited FOV.
- `point_observer.py`: one observer with eye point and FOV.
- `grid_observer.py`: generates point observers from a planar boundary.
- `read_observer_data.py`: unpacks a point or grid observer into observer IDs,
  points, eyes, FOVs, grid rows/columns, indices, and records.
- `get_observer.py`: selects one point observer from a point/grid observer by
  observer ID, index, or nearest point.
- `obstacle.py`: shared obstacle logic plus `BuildingObstacle` and `TreeObstacle`.
- `building_obstacle.py`: thin GhPython wrapper for `BuildingObstacle`.
- `tree_obstacle.py`: thin GhPython wrapper for `TreeObstacle`.
- `environment.py`: groups observers and obstacles.

Obstacle wrappers must store resolved Rhino geometry in `.geometry`, not a GUID,
ID, or Grasshopper reference. If a document object ID is supplied, resolve it
through `rhinoscriptsyntax.coercegeometry` or `RhinoDoc.ActiveDoc` during wrapper
creation. `geometry_type` is a debug output and should show a geometry type, not
`Guid` or `str`.

Solvers:

- `isovist_solver.py`: generic solver; dispatches by `FOV1D` or `FOV2D`.
- `isovist_1d_solver.py`: explicit solver for environments containing only `FOV1D` observers.
- `isovist_2d_solver.py`: explicit solver for environments containing only `FOV2D` observers.
- `isovist_2d_compact.py`: ready workflow wrapper that creates a default
  `FOV2D`, attaches it to raw points or observer sources when needed, builds
  the environment, runs the 2D solver, and returns the same `IsovistResultSet`
  used by the advanced workflow.
- Solvers return the shared `IsovistResultSet` from `isovist_result.py`.
- Solver geometry support currently includes `Brep`, `Box`, `BoundingBox`,
  `Extrusion`, `Surface`, `Mesh`, and objects with `ToBrep()`.
- Solvers resolve geometry and convert supported obstacles once per solve.
  Breps use curve/surface intersections and meshes use mesh/ray intersections.
  Bounding boxes never substitute for actual geometry. Invalid or unsupported
  obstacles raise an error instead of producing an unobstructed result.
- 2D boundaries use sampled ray endpoints plus visible obstacle-edge refinement
  at hit/miss transitions, so coarse resolution is less likely to draw through
  simple Brep/Box obstacles.
- Solver also adds local angular samples between adjacent hit rays near obstacles.
  This improves curved obstacle boundaries without raising global FOV resolution.
- Obstacle IDs are resolved against the current script document first, then the
  active Rhino document. Legacy wrappers containing IDs are resolved at solve time.
- Grid sampling uses the boundary plane and accepts only inside/on-boundary points.
  Eye height remains a world-Z offset, and FOV2D remains horizontal.
- Grid spacing is redistributed across the boundary bounding-box extents. If the
  requested spacing does not divide the extent evenly, the remaining length is
  spread across existing cells so the grid mesh reaches the boundary edge.
- Grid mesh topology keeps cells whose cell center is inside/on the boundary,
  even when some cell corners are outside. Those outside corners do not become
  observers; they are display topology only.
- Observer containment is handled at solve time. A standalone point observer
  inside an obstacle raises an error. Grid-generated observers inside obstacles
  are skipped before solving so the remaining grid observers can still run.
- Environment tags grid mesh cells whose centers fall inside obstacles. Heatmap
  uses that `blocked` flag to hide obstacle cells instead of recomputing
  obstacle containment.
- `Environment.grid_observer_clearance` can also skip grid-generated observers
  that are outside obstacles but closer than the requested clearance distance.
  This clearance policy does not remove standalone point observers.

Results and readers:

- `isovist_result.py`: `RayResult`, `IsovistResult`, and `IsovistResultSet`
  raw result classes. Ray results store hit obstacle ID and obstacle type so
  downstream metrics do not need to read the environment again.
- `read_isovist_result.py`: reads numeric result metrics such as area,
  perimeter, distances, circularity, total hit counts, and hit counts by
  obstacle type such as building/tree.
- `read_isovist_geometry.py`: reads result geometry such as boundaries, rays,
  endpoints, hit points, hit flags, obstacle IDs, and obstacle types.
- `read_custom_result.py`: selects one result by observer ID or nearest observer
  point and returns that observer's result/geometry payload.
- `read_grid_metric_data.py`: unpacks `GridMetrics` / metric data objects into
  observer IDs, points, values, dictionaries, and obstacle-type hit counts.
- `read_heatmap_data.py`: unpacks heatmap output into visible cell indices,
  cell values, cell colors, blocked cell indices, and mesh.
- `TESTING.md`: manual Grasshopper test checklist for the Python beta.
- `test_regressions.py`: standalone logic checks using Rhino test doubles;
  these do not validate Rhino's native intersection engine.

Metrics and display:

- `isovist_metrics.py`: global metrics for one result. Beta metrics currently
  include area, perimeter, min/mean/max distance, radial spread, circularity,
  inverse circularity, drift magnitude/angle, hit/miss/ray counts, hit ratio,
  hit counts by obstacle type, convex deficiency, and area moment elongation
  for polygonal boundaries.
- `grid_metrics.py`: per-observer metric data object for grid workflows.
  This object is the preferred input to `Heatmap`; raw value lists are debug
  outputs only.
- `heatmap.py`: maps grid metric values onto `GridObserver` mesh/topology.
  It keeps one value per grid mesh face. Center-inside boundary cells can use
  the available observer corner values, so every heatmap face receives one
  aggregated value. If a center-inside face has no observer-valued corners,
  heatmap uses the nearest available observer value to the face center. Cells
  tagged as blocked by `Environment` are skipped and returned as
  `blocked_cell_indices`.

## Architecture Rule

Solvers produce one `IsovistResultSet` object. Each item inside it is an
`IsovistResult`. A result must be self-contained: it stores observer ID,
observer set ID, position, eye, FOV metadata, rays, boundary, status, and
warnings. Metrics, readers, preview, and heatmap consume stored results. They
must not read back into environment objects and must not repeat visibility
calculations. Heatmap may consume `GridObserver` topology for display only.

Container components should preserve objects:

- `Grid Observer` outputs a `GridObserver` object, not a raw observer list.
- `Grid Observer` stores row/column/index metadata and a grid mesh for heatmap
  display.
- Observer IDs remain stable join keys, but detailed observer fields should be
  unpacked through `Read Observer Data` instead of crowding setup components.
- Use `Get Observer` when a workflow needs one observer from a grid by ID,
  index, or nearest location.
- Solver components output an `IsovistResultSet` object, not a raw result list.
- Reader components unpack objects only when the user explicitly asks for raw
  Grasshopper data.
- `Grid Metrics` should pass its metric data object to `Heatmap`; avoid wiring
  raw value lists into production heatmap workflows.

Observer components may output preview geometry, but those outputs must be named
as preview data. Solved rays should come from `Read Isovist Geometry`, not from
`Point Observer` or `Grid Observer`.

At Grasshopper component boundaries, prefer duck-typing over `isinstance` checks
for local classes. GhPython objects can come from separate script contexts, so
class identity may not match even when the object has the expected shape.

Avoid hard imports of newly added container classes in downstream components.
GhPython can keep older modules cached. Downstream components should accept any
object with the expected attributes, such as `.results`, instead of requiring a
specific class import.

When one GhPython component imports another local Python file, reload that local
module with `importlib.reload(...)` before importing symbols from it. Do not
reload Rhino, System, or other external modules.

Every GhPython script must end with a simple `# Inputs` / `# Outputs` block.
Use a `run` input only for solvers or heavy processing components. Do not add
`run` to lightweight setup/read components.

Keep two user-facing paths:

- Ready components: fewer inputs, opinionated defaults, fast Grasshopper use.
- Advanced components: expose more settings and let users assemble the workflow
  explicitly when they need control.

Both paths must use the same core classes and solver functions. Avoid duplicating
calculation logic in wrappers.

Use explicit solvers when possible:

- Use `Isovist 1D Solver` for `FOV1D`.
- Use `Isovist 2D Solver` for `FOV2D`.
- Use generic `Isovist Solver` only as a convenience wrapper or for mixed FOV
  environments.

## Next Work

Research direction: [docs/12-Research-Plan.md](docs/12-Research-Plan.md) defines
proposed capabilities, benchmarks and a lobby-layout study. These are planned,
not implemented or scientifically validated. The Python solver is the initial
study reference; the current C# solver does not include its boundary refinement.

1. Re-run `Isovist 2D Solver` with a Box obstacle and inspect `hit_count`.
2. If `hit_count` remains zero, verify eye height, obstacle height, and FOV depth.
3. Run `TESTING.md` T01 and T02 in Grasshopper.
4. Fix solver/result bugs before adding features.
5. Connect metrics and heatmap only after T01-T03 pass.

## Cleanup Notes

- Root-level duplicate design notes and canvas files were removed. Use `docs/`
  for stable documentation and `map.md` for current implementation state.
- Generated Python cache files and accidental Windows cache folders are not part
  of the project.
