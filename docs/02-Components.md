---
title: "02 — Components"
order: 2
status: draft
updated: 2026-09-13
tags: [visibility, planning]
---

# 02 — Components

## Purpose

The planning catalog for 46 component families. For the shipped and implemented
components, see the [project map](../map.md) and [beta scope](11-Beta.md).
Track development status in [09](09-Roadmap.md).
Reference IDs link conceptually to the bibliography in [10](10-References.md).

## 1. Setup

| ID | Component | Responsibility | References |
|---|---|---|---|
| C01 | Observer | Point and grid observer records: position, eye height, direction, FOV, local frame | R05, R08, R11 |
| C02 | Environment | Obstacles, source IDs, reusable analysis meshes | R08, R10, R15 |
| C03 | Analysis Domain | 2D/3D containment, range, ray clipping | R07, R10 |
| C04 | Target | Point, surface, or object with IDs and sample weights | R04, R08 |
| C05 | Settings | Method, resolution, tolerances, units | R08, R10 |

Specification: [03 — Inputs](03-Inputs.md).

## 2. Sampling

| ID | Component | Responsibility | References |
|---|---|---|---|
| C06 | Planar Grid | Cell-center lattice inside a planar domain | R02, R07 |
| C07 | Volume Grid | 3D lattice, cell weights, observer/target roles | R04, R15 |
| C08 | Surface Samples | Area-weighted samples, normals, face IDs | R08, R15 |
| C09 | Terrain Samples | Highest vertical hit or NoData | R09, R10 |
| C10 | Path Samples | Arc-length stations, tangents, chainage | R06, R10 |
| C11 | Spherical Directions | Unit vectors, solid-angle weights, optional topology | R08 |
| C12 | Filter Samples | Domain/obstacle filtering with ID mapping | R04, R07, R15 |

Specification: [03 — Inputs](03-Inputs.md).

## 3. Visibility

| ID | Component | Responsibility | References |
|---|---|---|---|
| C13 | Line of Sight | Nearest hit along a direction or point-to-point segment | R01, R08, R10 |
| C14 | Isovist 2D | Horizontal ray sampling and polygon/sector reconstruction | R01, R07, R10 |
| C15 | Isovist 3D | Spherical grid raycast and attributed boundary mesh | R05, R08, R15 |
| C16 | Terrain Viewshed | Elevation envelope, samples, horizons, per-obstacle meshes | R03, R09, R10 |
| C17 | Mesh Mask | Sphere-face classification and refinement | R08, R10 |
| C18 | NURBS Mask | Experimental silhouette, radial cutter, split, classification | R08, R10 |
| C19 | Target Visibility | Point/surface/object sampling with self-occlusion | R04, R08 |

Specification: [04 — Visibility](04-Visibility.md).

## 4. Metrics

| ID | Component | Responsibility | References |
|---|---|---|---|
| C20 | Planar Metrics | Area, perimeter, radial statistics, shape, drift | R01, R07, R10, R19 |
| C21 | Spatial Metrics | Volume, surface area, angular statistics and profiles | R05, R08, R10 |
| C22 | Boundary Metrics | Real, occluding, and artificial boundary measures | R01, R07 |
| C23 | Visible Surfaces | Attributed visible patches on source geometry | R05, R06, R15 |
| C24 | Embodied Metrics | Surface orientation, pyramid volumes, v–h, t–d, jaggedness | R05, R06 |
| C25 | Height Comparison | Compare the same analysis at different eye heights | R05, R06 |

Specification: [05 — Metrics](05-Metrics.md).

## 5. Graph

| ID | Component | Responsibility | References |
|---|---|---|---|
| C26 | Build Graph | Undirected, directed-FOV, and observer–target graphs | R02, R04 |
| C27 | Graph Metrics | Degree/index, depth, integration, harmonic closeness | R02, R04, R13, R14 |
| C28 | Graph Query | Neighbors, subgraphs, components, shortest routes | R13 |

Specification: [06 — Graph and Path](06-Graph-and-Path.md).

## 6. Path and Coverage

| ID | Component | Responsibility | References |
|---|---|---|---|
| C29 | Path Visibility | Station results, metric changes, target appearance | R01, R06 |
| C30 | Cumulative Visibility | Union, intersection, and counts on shared samples | R03, R04 |
| C31 | Coverage | Weighted coverage, blind spots, redundancy | R04, R08 |
| C32 | Compare Scenarios | ID-matched differences between designs or observers | R01, R08 |

Specification: [06 — Graph and Path](06-Graph-and-Path.md).

## 7. Data

| ID | Component | Responsibility | References |
|---|---|---|---|
| C33 | Inspect Result | Method/version, observer, units, settings, validity | R11, R17 |
| C34 | Unpack | Typed hit, terrain, mask, and graph payloads to trees | R11, R12 |
| C35 | Group Results | Group by observer/obstacle with branch-key mapping | R12 |
| C36 | Export | CSV tables and JSON data/metadata | R17, R18 |

Specification: [07 — Architecture](07-Architecture.md).

## 8. Display

| ID | Component | Responsibility | References |
|---|---|---|---|
| C37 | Preview | Visibility/graph geometry, IDs, direction arrows | R10, R11 |
| C38 | Heatmap | Point/mesh scalar colors with separate null handling | R10, R16 |
| C39 | Legend | Shared palette, range, units, color transform | R16 |
| C40 | Path Profile | Metric versus chainage, station selection | R06, R10 |
| C41 | Bake | Triggered Rhino geometry/metadata creation with undo | R10, R11 |

Specification: [07 — Architecture](07-Architecture.md).

## 9. Diagnostics

| ID | Component | Responsibility | References |
|---|---|---|---|
| C42 | Validate Inputs | Shared finite/range/count/geometry checks | R08, R10, R15 |
| C43 | Sampling Report | Counts, weights, hit/miss/NoData, directional coverage | R08, R09 |
| C44 | Boundary Check | Open edges, degeneracy, orientation, self-intersection | R10, R15 |
| C45 | Convergence Study | Separate ray-resolution and meshing-quality studies | R08, R15, R20 |
| C46 | Run Report | Timings, versions, settings, failures | R17, R20 |

Specification: [08 — Validation](08-Validation.md).

## Acceptance

Each mode needs defined types, units, formulas, null behavior, and tests. Metrics
and display consume stored results rather than repeat visibility calculations.

Previous: [01](01-Product.md) · Next: [03 — Inputs](03-Inputs.md).
