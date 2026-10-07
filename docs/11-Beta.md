---
title: "11 — Beta Scope"
order: 11
status: draft
updated: 2026-10-07
tags: [visibility, beta, scope]
---

# 11 — Beta Scope

## Purpose

Define the first usable beta version of the Isovist plugin. This document is the
short working scope for development. Broader research features remain in the main
documentation, but they are not beta requirements.

The beta should prove one complete workflow:

```text
Point/Grid Observer + Environment + Settings
→ Line of Sight
→ Isovist 2D
→ Basic Metrics
→ Preview
```

## Beta goal

A Grasshopper user can place one or more observers in a Rhino scene, connect
opaque obstacles, compute horizontal visibility, inspect the result, and preview
the visible boundary and rays.

The beta is successful when the 2D workflow is useful, stable, and testable on
simple architectural plans.

## Guiding idea

Start small, but keep the larger plugin in mind. The beta should not implement
3D, terrain, graph, path, or embodied analysis, but its data contracts should not
block those features later.

The main beta question is:

```text
From this observer location, what part of a simple architectural plan is visible?
```

Everything in the beta should support answering that question clearly.

## Development layout

Beta development lives in one dedicated folder:

```text
beta-version-development/
  python/
  plugin-csharp/
    core/
    wrapper/
```

The `python/` folder contains Rhino.Geometry-based Python/GhPython versions of
the beta methods. These files clarify algorithms, inputs, outputs, edge cases,
and tests before plugin implementation.

The `plugin-csharp/` folder is planned after the Python beta contract stabilizes.
It should follow the Core/Wrapper split:

- `core/` contains geometry calculations, result contracts, metrics, and
  validation logic.
- `wrapper/` contains Grasshopper components, parameters, messages, preview, and
  Rhino document integration.

The Python version should not become the final plugin runtime dependency. It is a
development reference for the beta contract and Grasshopper component behavior.

## Beta development order

Develop the beta in this order:

1. Define the shared beta data contracts.
2. Implement `Point Observer`.
3. Implement `Settings` and `Environment`.
4. Implement `Line of Sight`.
5. Implement `Isovist 2D` for one observer.
6. Add a shared solver that dispatches by FOV type.
7. Add a result reader component.
8. Add basic metrics.
9. Add grid-based metrics.
10. Add heatmap output for grid metrics.
11. Add preview.
12. Add `Grid Observer` as an observer generator.
13. Run and document beta tests.

`Grid Observer` should not contain visibility logic. It only creates many
observer records. The same `Line of Sight` and `Isovist 2D` logic should work for
one observer or many observers.

## Observer model

The beta has two observer tools.

### Point Observer

`Point Observer` creates one observer record.

Inputs:

- Position.
- Eye height.
- Horizontal direction.
- FOV.
- Optional observer ID.

Outputs:

- Observer record.
- Eye point.
- Unit direction.
- FOV.
- Status through the returned object or component message.

This is the first observer tool to implement.

### Grid Observer

`Grid Observer` creates many observer records from a planar region or bounding
area.

Inputs:

- Boundary or base region.
- Grid spacing.
- Eye height.
- Direction mode.
- FOV.
- Optional obstacle filtering.

Outputs:

- Observer records.
- Observer IDs.
- Accepted points.
- Rejected points and rejection reasons.

For beta, `Grid Observer` can start simple. It may use a rectangular grid and a
basic inside-region filter before supporting more advanced domain behavior.

## Included components

| ID | Component | Beta scope |
|---|---|---|
| C01 | Point Observer | One observer record from position, eye height, direction, and FOV |
| C01-B | Grid Observer | Many observer records from a grid; generator only, no visibility solve |
| C02 | Environment | Opaque Brep/Mesh obstacles with stable source IDs |
| C05 | Settings | Range, ray count, length tolerance, units label |
| C13 | Line of Sight | First hit along a direction; free-space endpoint at range |
| C14 | Isovist 2D | Horizontal ray fan and boundary polyline |
| C14-B | Isovist Solver | Dispatch FOV1D/FOV2D observers and return result objects |
| C14-C | Explicit Solvers | Separate 1D and 2D solver components with type-aware errors |
| C20 | Planar Metrics | Area, perimeter, min/max/mean distance |
| C20-B | Grid Metrics | Per-observer metric values for grid/heatmap workflows |
| C33 | Inspect Result | Method, observer, settings, and validity state |
| C34 | Read Result | Numeric metrics and per-observer metric rows |
| C34-B | Read Geometry | Boundary, rays, endpoints, hit points, hit flags, source IDs |
| C34-C | Read Custom Result | Select one observer result by ID or nearest point |
| C37 | Preview | Rays, boundary, hit points, simple colors |
| C38 | Heatmap | Grid mesh plus metric values to colored heatmap output |
| C42 | Validate Inputs | Reject invalid observer, direction, range, count, and geometry |

## Explicitly excluded

These are not beta work:

- 3D isovists, spherical masks, NURBS masks, and visible-surface extraction.
- Terrain viewshed, graph metrics, path visibility, coverage, and scenario comparison.
- Advanced embodied metrics.
- Baking, export, legends, and path profiles.
- Performance caching, parallel solving, and large-scene optimization.
- Claims of scientific validation beyond the beta test cases.
- Grid-based visibility analysis beyond generating multiple observers.

## Default beta decisions

| Topic | Beta decision |
|---|---|
| Analysis type | Horizontal 2D only |
| Eye | `Eye = Position + Height × WorldZ` |
| Default eye height | `0` unless user supplies a value |
| Direction | XY direction; zero XY vectors are invalid |
| Full FOV | `360°`; no duplicate final ray |
| Limited FOV | Direction is the center axis; span is `-FOV/2` to `+FOV/2` |
| Range | Required finite positive number |
| Ray count | Integer; minimum 3 for full circle, minimum 2 for limited FOV |
| Obstacles | Opaque Breps and Meshes only |
| Empty environment | Valid free-space result, with all rays ending at range |
| Start-on-obstacle | Component message; ignore hits closer than length tolerance |
| Point inside obstacle | Standalone point observer raises a component error |
| Grid point inside obstacle | Grid-generated observer is skipped before solving |
| Grid clearance | Optional environment setting skips grid observers near obstacles |
| Ties | Choose the nearest hit; if tied within tolerance, keep the first source ID |
| Units | Use Rhino model units; report length, area, and tolerance in those units |
| Point observer | First-class beta observer |
| Grid observer | Observer generator; added after one-observer isovist works |

## Beta outputs

### Observer

- Observer ID.
- Position.
- Eye point.
- Eye height.
- Unit direction.
- FOV.
- Status through the returned object or component message.

### Line of Sight

- Sight line.
- Hit point or null.
- Distance.
- Hit flag.
- Obstacle source ID or null.
- Status through the returned object or component message.

### Isovist 2D

- Boundary polyline.
- Ray lines.
- Ray endpoints.
- Hit flags.
- Distances.
- Obstacle source IDs.
- Area.
- Perimeter.
- Minimum, maximum, and mean ray distance.
- Status through the returned object or component message.

### Grid Observer

- Observer records.
- Accepted point count.
- Rejected point count.
- Rejection reasons.

### Metrics

Global result metrics:

- Area.
- Perimeter.
- Minimum ray distance.
- Mean ray distance.
- Maximum ray distance.
- Radial spread.
- Circularity.
- Inverse circularity.
- Drift magnitude.
- Drift angle when a reference direction exists.
- Hit count, miss count, ray count, and hit ratio.

Grid metrics:

- Observer IDs.
- Observer points.
- One selected metric value per observer.
- Full metric dictionary per observer.

Heatmap:

- Grid mesh.
- One color per valid heatmap value.
- Warnings for empty or constant data.

## Beta tests

| Test | Scene | Required result |
|---|---|---|
| B01 | Empty scene | All rays miss and end at range |
| B02 | One wall in front | Ray hits nearest wall at expected distance |
| B03 | Two collinear walls | Nearest wall wins and source ID is preserved |
| B04 | Full-circle free space | Area approximates `πR²`; perimeter approximates `2πR` |
| B05 | Limited FOV free space | Boundary forms the expected sector |
| B06 | Invalid inputs | Zero direction, non-positive range, and fractional count are rejected |
| B07 | Mixed valid/invalid obstacles | Valid obstacles solve; rejected inputs are reported |
| B08 | Multiple point observers | Each observer keeps separate ID, rays, metrics, and warnings |
| B09 | Simple grid observer | Expected grid points are generated and invalid points are reported |
| B10 | Grid metric heatmap | Point/value counts match and null values are skipped |

Exact numerical thresholds should be set before implementation starts.

## Beta acceptance

The beta is accepted only when:

- The complete 2D workflow runs inside Grasshopper.
- Python prototype and C# implementation use the same input/output contract, or
  the Python step is explicitly marked as review-only.
- All beta tests have documented actual results.
- Preview styling does not recompute visibility.
- Result data can be inspected and unpacked without losing observer, ray, and
  obstacle correspondence.
- `Grid Observer` outputs can be passed to the same isovist workflow as
  `Point Observer`.
- Global metrics, grid metrics, and heatmap consume stored results instead of
  repeating visibility calculations.
- Known limitations are visible in component messages or documentation.

## After beta

After beta acceptance, continue with:

1. Planar domain clipping and sample grids.
2. 3D isovist and spatial metrics.
3. Terrain viewshed and visibility graph.
4. Export, heatmap, bake, path, coverage, and embodied analysis.

Previous: [10 — References](10-References.md).
