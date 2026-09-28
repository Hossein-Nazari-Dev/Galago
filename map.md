# Project Map

## Current Focus

Beta version for 2D isovist analysis in Rhino/GhPython.

## Working Folder

```text
beta-version-development/
  python/
```

## Python Components

Setup:

- `fov1d.py`: one direction and depth.
- `fov2d.py`: horizontal ray fan for full or limited FOV.
- `point_observer.py`: one observer with eye point and FOV.
- `grid_observer.py`: generates point observers from a planar boundary.
- `obstacle.py`: base obstacle wrapper.
- `building_obstacle.py`: building obstacle wrapper.
- `tree_obstacle.py`: tree obstacle wrapper.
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
- Solver geometry support currently includes `Brep`, `Box`, `BoundingBox`,
  `Extrusion`, `Surface`, `Mesh`, and objects with `ToBrep()`.
- Solver intersection order is Rhino intersection first, then bounding-box ray
  fallback. The bbox fallback is acceptable for beta box/building obstacles but
  should not be treated as final precision behavior for complex shapes.

Results and readers:

- `isovist_result.py`: `RayResult`, `IsovistResult`, and `IsovistResultSet`
  raw result classes.
- `read_isovist_result.py`: unpacks result objects for Grasshopper outputs.
- `TESTING.md`: manual Grasshopper test checklist for the Python beta.

Metrics and display:

- `isovist_metrics.py`: global metrics for one result.
- `grid_metrics.py`: per-observer metric values for grid workflows.
- `heatmap.py`: creates heatmap geometry and colors from points and values.

## Architecture Rule

Solvers produce one `IsovistResultSet` object. Each item inside it is an
`IsovistResult`. A result must be self-contained: it stores observer ID,
observer set ID, position, eye, FOV metadata, rays, boundary, status, and
warnings. Metrics, readers, preview, and heatmap consume stored results. They
must not read back into grid, observer, or environment objects and must not
repeat visibility calculations.

Container components should preserve objects:

- `Grid Observer` outputs a `GridObserver` object, not a raw observer list.
- Solver components output an `IsovistResultSet` object, not a raw result list.
- Reader components unpack objects only when the user explicitly asks for raw
  Grasshopper data.

Observer components may output preview geometry, but those outputs must be named
as preview data. Solved rays should come from `Read Isovist Result`, not from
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

1. Re-run `Isovist 2D Solver` with a Box obstacle and inspect `hit_count`.
2. If `hit_count` remains zero, verify eye height, obstacle height, and FOV depth.
3. Run `TESTING.md` T01 and T02 in Grasshopper.
4. Fix solver/result bugs before adding features.
5. Connect metrics and heatmap only after T01-T03 pass.
