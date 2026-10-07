# Python Beta Testing

Run these tests in Grasshopper. Keep scenes simple and verify one behavior at a
time.

## Automated Logic Checks

Run `python -B test_regressions.py` from this folder with Python 3.9 or newer.
The suite imports all components with Rhino test doubles. It checks geometry
resolution, nearest-hit selection, validation, previews, and result consumers.
It does not prove native Rhino intersections or Grasshopper component wiring.

## T01 Empty 2D Isovist

Setup:

- `FOV2D`: angle `360`, depth `10`, resolution `10`.
- `Point Observer`: one point, no obstacles.
- `Environment`: one observer, no obstacles.
- `Isovist 2D Solver`.
- `Read Isovist Geometry`.

Expected:

- One result.
- Boundary exists.
- Ray count equals FOV ray count.
- All hit flags are `False`.
- All distances equal depth.

## T02 One Obstacle

Setup:

- Same observer and FOV.
- One simple Brep or Mesh wall in front of the observer.
- Use `Building Obstacle`.

Expected:

- Some rays hit.
- Hit distances are less than depth.
- Obstacle ID is preserved for hit rays.
- Rays with no hit still end at depth.

## T03 Grid Observers

Setup:

- `Grid Observer` inside a small closed boundary.
- `Environment` with grid observers and one obstacle.
- `Isovist 2D Solver`.
- `Read Isovist Geometry`.

Expected:

- Result count equals observer count.
- One boundary per observer.
- `rays_by_result` has one branch/list per observer.
- `distances_by_result` has one branch/list per observer.
- Grid observers whose eye point is inside an obstacle are skipped before solving.

## T03-B Observer Inside Obstacle

- Place a single `Point Observer` inside a building obstacle and run the solver.
- Expected: solver raises a clear component error.
- Place a `Grid Observer` over the same obstacle and run the solver.
- Expected: grid points inside the obstacle are filtered/skipped, and remaining
  observers still solve.
- Set `Environment.grid_observer_clearance` to a positive value.
- Expected: grid points closer than that distance to obstacles are skipped.
- Expected: standalone point observers near, but outside, obstacles are not
  removed by the grid clearance setting.

## T04 Metrics

Setup:

- Feed solver results to `Isovist Metrics`.
- Feed all results to `Grid Metrics`.

Expected:

- One global metric object per tested result.
- Grid metric values count equals result count.
- Area and perimeter are not null for 2D results.

## T05 Heatmap

Setup:

- Feed `Grid Observer.out` and `Grid Metrics.out` or `Grid Metrics.values` to
  `Heatmap`.

Expected:

- Heatmap mesh comes from the Grid Observer topology.
- Color count equals number of valid non-null metric values.
- Constant values do not crash. Any warning stays inside the returned object or component message.

## T06 Geometry References

- Pass a Rhino object GUID, a GUID string, direct geometry, and a Grasshopper
  geometry wrapper to Building Obstacle and Tree Obstacle.
- Repeat with an ID from the current GhPython document.
- `geometry_type` must show resolved geometry, never Guid or str.
- Delete the referenced object and recompute: resolution must fail clearly.
- A legacy obstacle object containing an ID must resolve when passed to a solver.

## T07 Exact Intersections

- Use a rotated box and a concave Brep. Cast rays through empty parts of their
  world bounding boxes: those rays must miss.
- Compare hit points with Rhino's curve/Brep intersections. Bounding boxes and
  render meshes must not shorten a surface hit.
- Repeat with Mesh, Extrusion, Surface, Box, and BoundingBox inputs.
- Check obstacles just before, at, and beyond the FOV depth. No ray may exceed depth.
- An intersection at the eye or within tolerance must block the ray, not disappear.
- Unsupported geometry must raise an error, not act as empty space.

## T08 Previews and Grid Plane

- Point Observer and Grid Observer must preview FOV1D without errors.
- Sample elevated and tilted planar boundaries. Points must lie on the boundary
  plane, with only inside/on-boundary points accepted.
- Nonplanar boundaries must fail clearly. Eye height remains a world-Z offset.
- Coarse FOV2D resolution must still produce at least three full-circle rays,
  with directional steps below 180 degrees.

## T09 Result Consumers

- `Read Isovist Result` outputs numeric metrics.
- `Read Isovist Geometry` outputs boundaries, rays, hit points, and ray data.
- `Read Custom Result` selects one observer by ID or nearest user point.
- Isovist Metrics accepts one result or a result set containing exactly one item.
- Multiple results require Grid Metrics; unknown metric names must raise an error.
- Missing/unsupported FOVs must not produce a result set marked valid.
- NaN/infinite numeric inputs must be rejected. Heatmap skips nonfinite values
  without crashing and rejects reversed color domains.

## Stop Conditions

Fix these before adding features:

- Solver crashes on valid empty environment.
- Result count differs from observer count.
- Reader loses observer grouping.
- Metrics recompute visibility instead of reading results.
