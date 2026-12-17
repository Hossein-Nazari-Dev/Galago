---
title: "09 — Roadmap"
order: 9
status: draft
updated: 2026-10-07
tags: [visibility, planning]
---

# 09 — Roadmap

## Purpose and rules

The only long-range development tracker. Current day-to-day implementation state
lives in [../map.md](../map.md). Complete one small component/mode through
implementation and tests before expanding it. Check a task only after code,
acceptance tests, and docs are complete.

Develop methods in C# Core and integrate them through the Grasshopper wrapper.

## Decisions

| Decision | Status |
|---|---|
| Maintain C# Core and Grasshopper wrapper | Active |
| Flat numbered documentation plus `map.md` for current implementation | Active |
| Beta scope | Include every currently implemented workflow. See [11 - Beta Scope](11-Beta.md). |
| Version 1 | Add agent movement after beta and evaluate visibility along the route. |
| Final brand | Galago |
| Mesh engine with separate direct-Brep mode | Proposed; confirm before C13 |
| Center-axis convention for limited FOV | Proposed; confirm before C01/C14 |
| Tolerances, defaults, empty/invalid policies | Open; Stage 0 |
| Embodied patch subdivision and mean convention | Open; before C23/C24 |

## Stage 0 — Contracts

- [x] Record beta and version 1 scope in [11](11-Beta.md) and [01](01-Product.md).
- [ ] Agree on units, Eye/Position, direction/FOV, and tolerances in [03](03-Inputs.md).
- [ ] Define origin/target hits, ties, and empty Scene behavior.
- [ ] Select the initial Result fields from [07](07-Architecture.md).
- [ ] Specify T01/T02/T03/T16 thresholds before implementation.
- [x] Create the C# Core and Grasshopper wrapper projects.

## Stage 1 — Complete 2D workflow

- [x] C01 Point Observer and C01-B Grid Observer prototype.
- [x] FOV1D/FOV2D prototype.
- [x] C02 Environment and obstacle wrappers prototype.
- [x] C14-B generic solver and explicit 1D/2D solver prototypes.
- [x] C34 Read Result prototype.
- [x] C20 basic metrics, C20-B Grid Metrics, and C38 Heatmap prototypes.
- [ ] Grasshopper acceptance tests T01-T03.
- [ ] Fix Rhino/GH geometry-resolution issues before adding features.
- [ ] C37 visibility Preview → C46 Run Report and documented GH example.

## Stage 2 — Domain and 3D

### Research track — 2D evidence before scope expansion

See [12 — Research Plan](12-Research-Plan.md) for requirements and experiments.

- [ ] Establish the literature gap and independent reference scenes.
- [ ] Add refinement modes/settings, full sample diagnostics and run reports.
- [ ] Add reproducible case execution and data export.
- [ ] Validate native Rhino geometry, boundary integrity and metric definitions.
- [ ] Benchmark fixed refinement before selecting further algorithm changes.
- [ ] Complete held-out accuracy/cost evaluation and lobby-layout comparison.
- [ ] Publish a reproducible research package and documented limitations.

- [ ] C03 Domain, C06 Planar Grid, C12 Filter.
- [ ] C11 Spherical Directions with weights/topology.
- [ ] C15 Isovist 3D, C21 basic Spatial Metrics.
- [ ] C43 Sampling Report, C44 Boundary Check.
- [ ] C17 Mesh Mask and angular modes in C21.
- [ ] C45 Convergence Study; method-level convergence tests begin earlier.

## Stage 3 — Terrain and basic graph

- [ ] C09 Terrain Samples → C16 Viewshed: samples, then horizons/meshes.
- [ ] C26 undirected graph → C27 connectivity/index.
- [ ] Extend C34 for terrain/mask/graph payloads.
- [ ] C35 Group, C36 Export, C38 Heatmap, C39 Legend; extend C37 for graphs.

## Stage 4 — Targets and advanced analysis

- [ ] C04 Target, C07 Volume Grid, C08 Surface Samples.
- [ ] C19 Target Visibility: point, then surface/object.
- [ ] C26 directed-FOV and observer–target modes.
- [ ] C27 depth/mean depth/integration/harmonic; C28 Graph Query.
- [ ] Complete C20 shape metrics and C22 Boundary Metrics.

## Stage 5 — Paths and coverage

- [ ] Version 1: define the agent movement contract, including route source,
  steps, viewing direction and per-step visibility results.
- [ ] C10 Path Samples → C29 Path Visibility.
- [ ] C30 Cumulative Visibility → C31 Coverage.
- [ ] C32 Compare Scenarios, C40 Path Profile, C41 Bake.

## Stage 6 — Embodied and experimental methods

- [ ] C23 attributed Visible Surfaces → C24 Embodied Metrics → C25 Height Comparison.
- [ ] C18 NURBS Mask with failure diagnostics and refinement.
- [ ] Extend C34 for NURBS; add independent comparison scenes.

## Task acceptance template

```text
Component / mode:
Goal:
Inputs: name, type, access, default, units
Outputs: name, type, access, units, null policy
Method and sources:
Dependencies and decisions:
Tests and thresholds:
Actual C# / Rhino / Grasshopper outcomes:
Status: design / developing / needs correction / accepted
```

**Next:** validate the C# beta in Grasshopper, especially
obstacle geometry resolution and hit-point generation.

This roadmap is an engineering plan; method sources are in [10](10-References.md).

Previous: [08](08-Validation.md) · Next: [10 — References](10-References.md).
