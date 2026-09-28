---
title: "09 — Roadmap"
order: 9
status: draft
updated: 2026-09-13
tags: [visibility, planning]
---

# 09 — Roadmap

## Purpose and rules

The only development tracker. **Current state: documentation design; coding has
not started.** Complete one small component/mode through implementation and tests
before expanding it. Check a task only after code, acceptance tests, and docs are complete.

Use standalone Python first for method review, then C# Core/Wrapper. Pure GH/UI
tools may mark Python as N/A with a reason.

## Decisions

| Decision | Status |
|---|---|
| Remove previous code/tests/builds/examples without an archive | Approved reset |
| Flat numbered documentation; Python standalone; C# Core/Wrapper | Design baseline |
| Beta scope document | Added in [11 — Beta Scope](11-Beta.md) |
| Final brand | Open; working name: Spatial Visibility Toolkit |
| Mesh engine with separate direct-Brep mode | Proposed; confirm before C13 |
| Center-axis convention for limited FOV | Proposed; confirm before C01/C14 |
| Tolerances, defaults, empty/invalid policies | Open; Stage 0 |
| Embodied patch subdivision and mean convention | Open; before C23/C24 |

## Stage 0 — Contracts

- [ ] Confirm the beta scope in [11](11-Beta.md) and first-release scope in [01](01-Product.md).
- [ ] Agree on units, Eye/Position, direction/FOV, and tolerances in [03](03-Inputs.md).
- [ ] Define origin/target hits, ties, and empty Scene behavior.
- [ ] Select the initial Result fields from [07](07-Architecture.md).
- [ ] Specify T01/T02/T03/T16 thresholds before implementation.
- [ ] Create `beta-version-development/python/` and `beta-version-development/plugin-csharp/`.

## Stage 1 — Complete 2D workflow

- [ ] C01 Point Observer → C05 Settings → C02 Environment → C42 Validate Inputs.
- [ ] C13 Line of Sight: direction first, then segment.
- [ ] C33 Inspect and C34 Unpack: ray/hit contract first.
- [ ] C14 Isovist 2D → C20 basic area/perimeter/radial statistics.
- [ ] C20-B Grid Metrics and C38 Heatmap for grid-based outputs.
- [ ] C37 visibility Preview → C46 Run Report and documented GH example.
- [ ] C01-B Grid Observer as a generator for multiple point observers.

## Stage 2 — Domain and 3D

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
Actual Python / C# / Rhino / GH outcomes:
Status: design / developing / needs correction / accepted
```

**Next:** resolve Stage 0, then develop **C01 Observer**. Previous implementation
names do not constrain the new API.

This roadmap is an engineering plan; method sources are in [10](10-References.md).

Previous: [08](08-Validation.md) · Next: [10 — References](10-References.md).
