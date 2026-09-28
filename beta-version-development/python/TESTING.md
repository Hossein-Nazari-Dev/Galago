# Python Beta Testing

Run these tests in Grasshopper. Keep scenes simple and verify one behavior at a
time.

## T01 Empty 2D Isovist

Setup:

- `FOV2D`: angle `360`, depth `10`, resolution `10`.
- `Point Observer`: one point, no obstacles.
- `Environment`: one observer, no obstacles.
- `Isovist 2D Solver`.
- `Read Isovist Result`.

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
- `Read Isovist Result`.

Expected:

- Result count equals observer count.
- One boundary per observer.
- `rays_by_result` has one branch/list per observer.
- `distances_by_result` has one branch/list per observer.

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

- Feed `Grid Metrics.points` and `Grid Metrics.values` to `Heatmap`.

Expected:

- Heatmap geometry count equals number of non-null values.
- Color count equals heatmap geometry count.
- Constant values produce a warning, not a crash.

## Stop Conditions

Fix these before adding features:

- Solver crashes on valid empty environment.
- Result count differs from observer count.
- Reader loses observer grouping.
- Metrics recompute visibility instead of reading results.
