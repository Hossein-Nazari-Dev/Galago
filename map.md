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

Plugin display name: `Galago`. Assembly/file names remain `CALAGO` for compatibility.

Use a core/wrapper structure:

- Core: `beta-version-development/csharp/src/Calago.Core`
  contains analysis objects and solvers, independent from Grasshopper component
  UI.
- Wrappers: `beta-version-development/csharp/src/Calago.Grasshopper`
  contains Grasshopper components that convert inputs, call core, and expose
  user-friendly outputs.
- Assets: `beta-version-development/csharp/assets/calago_icon_24.png` is the
  fallback 24px toolbar icon. Component-specific icons are stored beside it
  for clear mappings such as FOV, observer, obstacle, environment, solver, and
  compact 2D isovist components.
- Build entrypoint: `beta-version-development/csharp/CALAGO.sln`.
- Current output: `Calago.Grasshopper` builds `CALAGO.dll`.
- Packaging compiles `Calago.Core` source into the Grasshopper assembly, so the
  installable plugin does not require a separate `Calago.Core.dll`.
- The solution default build targets the Grasshopper project only. `Calago.Core`
  remains buildable as a separate project for contract checks, but it is not a
  runtime dependency of the `.gha` package.
- Grasshopper package target copies installable files to
  `beta-version-development/csharp/artifacts/CALAGO/`:
  `CALAGO.gha` and `assets/calago_icon_24.png`.
- Core code and icon assets are embedded in `CALAGO.gha`; copied `assets/`
  files are fallback/dev artifacts, not required for normal install.

Implemented C# beta components:

- FOV: `Single Ray FOV`, `Horizontal FOV`
- Observer: `Point Observer`, `Observer Grid`
- Obstacles: `Building Obstacle`, `Tree Obstacle`
- Solve: `Visibility Scene`, `Ray Visibility Solver`, `Isovist 2D Solver`
- Compact: `Quick Isovist 2D`
- Results: `Isovist Metrics`, `Isovist Geometry`, `Metric Keys`,
  `Select Metric`, `Heatmap`
- Help: `Galago HUB`

Current icon mapping:

- `fov_1d.png`: `Single Ray FOV`
- `fov_2d.png`: `Horizontal FOV`
- `point_observer.png`: `Point Observer`
- `grid_observer.png`: `Observer Grid`
- `building_obstacle.png`: `Building Obstacle`
- `tree_obstacle.png`: `Tree Obstacle`
- `environment.png`: `Visibility Scene`
- `isovist_2d_solver.png`: `Isovist 2D Solver`
- `isovist_2d_compact.png`: `Quick Isovist 2D`
- `calago_icon_24.png`: fallback icon for Help and result components until
  clearer dedicated icons are designed.

Planned C# components:

- Solve: `Solver Settings` for tolerance and carefully tested execution options.
- Compact: `Legacy Isovist` as a compatibility/reference component only. It may
  implement the simple native-style algorithm inside its wrapper, but it must
  not enter `Calago.Core` or become the recommended solver path.
- Help: `Sample Loader` for opening bundled examples and tutorial scripts after
  real sample files exist in the package.

Do not port incomplete Python experiments blindly. Treat the Python beta as the
behavioral reference, then migrate stable contracts into C# core classes.
Current C# build is compile-verified, but Rhino/Grasshopper loading and runtime
behavior still require manual host testing.

## C# Interface and Diagnostics (2026-11-18)

- Existing component GUIDs, input/output order, types, and access modes are
  preserved. New outputs are appended. Saved-document loading still needs host QA.
- `Depth` is displayed as `View Distance`; `Resolution` as `Ray Spacing (deg)`;
  `Eye Height` as `Eye Offset Z` (world Z, not height above terrain).
- Quick Isovist 2D accepts **Eye Points** and raw **Obstacle Geometry**;
  Visibility Scene accepts observer objects and typed obstacle objects.
  Empty obstacles are allowed for free-space analysis.
- `Horizontal FOV` adds Ray Count and Actual Ray Spacing (deg). ActualResolution
  now reports the actual limited-fan spacing; ray sampling itself is unchanged.
- `Select Metric` adds Missing Value Observer IDs. `Heatmap` adds Missing Data
  Cell Indices, separate from Excluded Cell Indices (obstacle/exclusion/no observer).
- Debug / `Inspect Observers` accepts one point observer, grid, or scene. It
  exposes IDs, base points, eye points, ray counts, distances and input warnings.
- Debug / `Inspect Results` exposes recorded status, per-observer ray/hit counts,
  exclusions, invalid IDs and warnings, including duplicate IDs. It reads stored
  results only and does not certify geometric accuracy or repeat intersection tests.
- The unused Grid Clearance input remains in its original slot, marked unavailable.
  Nonzero values are rejected explicitly instead of silently having no effect.
- HUB's `Project Page` label replaces `Check Update`; it opens the repository and
  does not perform a version check. UI branding is Galago; namespaces and package
  filename remain unchanged.
- Python scripts and existing GH/GHX canvas labels remain the legacy beta interface.

## Heatmap Styling (C#, 2026-11-18)

- Ready palettes: Blue - Yellow - Red (existing default), Blues, Greens, Heat,
  Blue - White - Red, and Grayscale. These are built-in color-stop designs, not
  claims of perceptual uniformity. Select via **right-click Heatmap Style > Palette**.
  Custom Palette Colors override the selected preset; Reverse applies to both.
- Preset selection is stored in the GH document and records an undo event.
  The component caption and appended Active Palette output show the effective
  palette (Custom when overridden), including reversal. Old documents without a
  stored preset use the unchanged default. Host save/reload/undo testing is pending.
- `HeatmapPalettes` in Core/Display owns the shared read-only palette catalog;
  HeatmapStyle's default uses that catalog as well. Existing ports/GUID stay intact.


- `Display / Heatmap Style` creates immutable `HeatmapStyle` settings in Core/Display.
  Inputs: optional **Color Range** (Construct Domain), optional **Palette Colors**
  (two or more Color Swatches via Merge, or sampled Gradient colors), and
  **Reverse Palette**. Stops are evenly spaced from low to high; interpolation
  is linear in RGBA channels. Default palette remains blue-yellow-red.
- Connect Style to Heatmap's appended **Style** input. Share a fixed range and
  palette across maps of the same metric and units for consistent comparisons.
- Empty Color Range means automatic min/max of the **visible cell averages**,
  not all observer values. Excluded and missing cells do not affect the range.
  A shared automatic style still resolves independently on each heatmap.
- Existing Min/Max ports remain in place. Without Style they support legacy
  manual/partial bounds; with Style, supplying either legacy bound is an error.
  There is no silent precedence between the two controls.
- Out-of-range values retain their numeric values and use endpoint colors.
  Constant data retains its actual equal-ended range and uses the middle color;
  no synthetic +1 range is added. An empty automatic map has no range/legend.
  A complete fixed range can still produce a legend for an empty map.
- Appended Heatmap outputs: **Used Color Range**, **Legend Values**, **Legend Colors**.
  These are matched legend data (11 samples, or one for a constant range), not
  a viewport legend widget. Mesh and legend use the same color-mapping function.
- Styling consumes stored metric data only. It rebuilds display geometry without
  rerunning visibility. Existing result, cell/exclusion/missing index outputs and
  component GUIDs are preserved. HeatmapData stores resolved limits and legend data.
- `csharp/tests/Test-HeatmapStyle.ps1` checks mapping, range policies, reversal,
  palette ownership and invalid inputs without native Rhino geometry.
  `Test-ObstacleBoundary.py` also checks styled mesh/value alignment in Rhino;
  native host execution and saved-canvas reload remain pending.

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
- `isovist_2d_compact.py`: ready workflow wrapper for simple 360-degree 2D
  isovist. It accepts observer points and obstacle geometry, creates a default
  `FOV2D`, builds internal point observers/environment, runs the 2D solver, and
  returns the same `IsovistResultSet` used by the advanced workflow.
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
- `Grid Observer` preview rays are grouped by observer. Python exposes nested
  lists; the C# plugin exposes a Grasshopper data tree.
- Observer IDs remain stable join keys, but detailed observer fields should be
  unpacked through `Read Observer Data` instead of crowding setup components.
- Use `Get Observer` when a workflow needs one observer from a grid by ID,
  index, or nearest location.
- Solver components output an `IsovistResultSet` object, not a raw result list.
- Reader components unpack objects only when the user explicitly asks for raw
  Grasshopper data.
- Geometry readers should group rays, hit rays, endpoints, and hit points by
  observer as Grasshopper data trees so users can extract one observer branch.
- `Grid Metrics` should pass its metric data object to `Heatmap`; avoid wiring
  raw value lists into production heatmap workflows.

Observer components may output preview geometry, but those outputs must be named
as preview data. Solved rays should come from `Read Isovist Geometry`, not from
`Point Observer` or `Grid Observer`.

At Grasshopper component boundaries, prefer duck-typing over `isinstance` checks
for local classes. GhPython objects can come from separate script contexts, so
class identity may not match even when the object has the expected shape.
In the C# wrapper, generic Grasshopper inputs must be unwrapped before they enter
core. For example, `Environment` accepts only actual `PointObserver` or
`GridObserver` objects after wrapper/Goo unwrapping; it should not accept raw
grid meshes or arbitrary objects as observer sources. Solver components must
apply the same unwrapping to their `Environment` input before calling core;
otherwise Grasshopper may pass a Goo wrapper and the solver will silently
produce no output.
The same rule applies to nested generic inputs: `Point Observer` and `Grid
Observer` must unwrap their `FOV` input before casting it to `IFov`. Required
generic inputs must fail at the receiving component, not create a partially
valid core object and fail later in a solver.

All C# components receiving a Grasshopper `Generic` object must call
`GrasshopperValue.Unwrap(...)` before type validation. This includes solvers,
result readers, grid-metric mapping, and heatmap display; a panel showing a
core object's `ToString()` does not mean a direct C# cast will succeed.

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
`Isovist 2D Compact` is intentionally stricter than the advanced path: it accepts
only observer points, Brep/Mesh obstacles, resolution, depth, tolerance, and run.
It always uses 360-degree FOV and uses each point directly as the eye point.

Use explicit solvers when possible:

- Use `Isovist 1D Solver` for `FOV1D`.
- Use `Isovist 2D Solver` for `FOV2D`.
- Use generic `Isovist Solver` only as a convenience wrapper or for mixed FOV
  environments.

## Next Work

Grid metrics preserve unavailable numeric values as null, aligned with observer
IDs, and report the affected IDs as a warning. Heatmaps omit cells if any assigned
corner observer has missing data; they do not substitute zero or a nearest value.
`HeatmapData.MissingCellIndices` tracks these separately from blocked cells.
An entirely unavailable metric produces an empty mesh with a warning. This does
not repair the underlying isovist boundary or its area calculation.

Obstacle containment now includes surface contact within solver tolerance.
Grid cell centers are tested at eye height, using the same prepared obstacle
check as observers (including converted surfaces/extrusions). Grid observers
inside/on obstacles are skipped; point observers there are rejected. Consecutive
boundary points within tolerance are merged; unusable area produces `invalid_2d`.
Heatmap assignment remains by observer ID, not result/mesh list position.
Solver exclusions are carried explicitly as `ExcludedObserverIds` through
`IsovistResultSet` and `GridMetricData`. Cells touching excluded observers are
omitted silently and included in `Blocked Indices`; they are not missing-data
warnings. Null corner IDs represent outside-grid locations, not missing results.
Unexpected missing IDs and unavailable metrics still produce warnings.
`csharp/tests/Test-ObstacleBoundary.py` covers this in Rhino; host execution is
still required. Managed metric tests are in `Test-GridMetricData.ps1`.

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
