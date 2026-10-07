---
title: "08 — Validation"
order: 8
status: draft
updated: 2026-10-07
tags: [visibility, planning]
---

# 08 — Validation

## Purpose and contract

Define acceptance evidence and **C42–C46**. **No algorithm tests for the new
implementation have run.** The cases below are future specifications.

- Code existence, successful compilation, language parity, and geometric accuracy
  are separate claims.
- Prefer analytical baselines; high-resolution output remains an approximation.
- Set unit-specific error thresholds before running tests.
- Test numerical contracts, actual Rhino geometry, and the GH canvas separately.

## Test matrix

| ID | Scene | Expected behavior |
|---|---|---|
| T01 | Free space with finite range | Range-limited misses; no invented obstacles |
| T02 | Collinear obstacles | Nearest distance and correct source ID |
| T03 | Target before/on/behind obstacle | Correct endpoint and blocking policy |
| T04 | Free-space 2D polygon | Analytical area for N rays and radius R |
| T05 | Limited FOV | Correct angular endpoints and artificial caps |
| T05-B | Coarse obstacle boundary | Local refinement inserts visible corners and curved samples |
| T06 | Closed 10×10×3 room | Volume converges to 300 with valid topology |
| T07 | Trimmed opening and mesh equivalent | Method/resolution differences are measured |
| T08 | Flat terrain, ridge, hole | Visible, hidden, and NoData remain distinct |
| T09 | Free sphere and enclosing obstacle | Mesh-mask fractions 1 and 0 |
| T10 | Seam silhouette and failed split | Ambiguity and failure are reported |
| T11 | Half-covered target surface | Area fraction converges to 0.5 |
| T12 | Cube and varying eye height | Embodied formulas from document 05 |
| T13 | Complete/path/disconnected/directed graphs | Known degree, depth, normalization |
| T14 | Complementary observers | Correct union, counts, weighted coverage |
| T15 | Identical scenarios and reordered data | Zero deltas; stable ID mapping |
| T16 | NaN, fractional count, zero vector, bad mesh | Explicit input rejection |
| T17 | Controlled scale/rotation | Correct units and metric invariants |
| T18 | Style changes, null colors, Bake | No repeated solve; correct display and undo |

## Diagnostics

- **C42 Validate Inputs:** reuse solver policies for numbers, counts, directions,
  and supported geometry; report original IDs and rejection reasons.
- **C43 Sampling Report:** counts, weight totals, hit/miss/NoData, duplicate IDs,
  unit directions, and FOV coverage. Every ratio identifies its denominator.
- **C44 Boundary Check:** open edges, degenerate faces, orientation, and
  self-intersection status. Unchecked means Unknown, not Passed.
- **C45 Convergence Study:** vary ray resolution and meshing quality separately.
  Start with 2D counts 90/180/360/720 and 3D grids 36×19/72×37/144×73.
  Report absolute/relative errors, geometry distance, and topology. Stable output
  at two resolutions does not prove correctness.
- **C46 Run Report:** run/method versions, units, observer/scene IDs, settings,
  Rhino/.NET versions, hardware, prepare/solve/metrics timings, and issues.
  Benchmarks record warm-up, repetitions, and timing statistics.

## Acceptance

Each component needs a fixed contract, an analytical case, meaningful edge cases,
Rhino geometry checks where relevant, and a new reproducible GH example. Record
actual outcomes in the corresponding [roadmap task](09-Roadmap.md). Old fixtures
and results are not available as evidence for the new implementation.

## Tool Comparison Protocol

Use this section when comparing the beta solver with native Grasshopper isovist
components or other visibility tools. The goal is not to claim superiority by
inspection, but to measure where boundary reconstruction changes the result.

Minimum comparison setup:

- Same observer, FOV angle, range, and global ray resolution.
- Same obstacle geometry and model units.
- Same tolerance or documented tolerance mismatch.
- Same preview style disabled or separated from analytical geometry.
- Record whether each tool uses raw endpoint joining, clipping, adaptive
  refinement, or another boundary construction method.

Recommended benchmark scenes:

- Free circle: validates ray ordering and free-space polygon area.
- Single rectangular obstacle: tests hit/miss transition and corner snapping.
- Two separated rectangular obstacles: tests inner corners and occlusion gaps.
- Circular obstacle: tests local refinement against curved boundaries.
- Thin wall/opening: tests whether narrow geometry falls between rays.
- Rotated obstacle: tests that world-axis bounding boxes are not used as hits.

Suggested measurements:

- Area and perimeter error against a high-resolution or analytical reference.
- Maximum boundary deviation from reference curves.
- Count of boundary segments crossing obstacle interiors.
- Number of inserted local samples.
- Solve time and refinement time.
- Failure or warning states.

Claims for a paper should distinguish:

- **Implemented:** local refinement exists in the beta solver.
- **Measured:** only after benchmark results are recorded.
- **Validated:** only after thresholds and repeated test scenes are documented.

## References

[R08](10-References.md#r08), [R09](10-References.md#r09),
[R10](10-References.md#r10), [R15](10-References.md#r15),
[R17](10-References.md#r17), [R20](10-References.md#r20).
Test design and thresholds are project responsibilities.

Previous: [07](07-Architecture.md) · Next: [09 — Roadmap](09-Roadmap.md).
