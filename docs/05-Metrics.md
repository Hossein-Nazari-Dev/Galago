---
title: "05 — Metrics and Embodied Analysis"
order: 5
status: draft
updated: 2026-09-13
tags: [visibility, planning]
---

# 05 — Metrics and Embodied Analysis

## Purpose and contract

**C20–C25** extract measurements from stored results. Each metric records its
formula, nullable value, units, normalization, domain, and validity. Undefined
values are not zero. Shape metrics require valid boundaries; embodied metrics
require actual visible source surfaces.

## C20 — Planar Metrics

| Metric | Proposed definition | Units / limits |
|---|---|---|
| Area | Region area, including holes | L² |
| Perimeter | Boundary length, with artificial caps identified | L |
| Radial min/mean/max | All rays or explicitly named hits-only mode | L; empty → null |
| Radial spread | Population std: `sqrt(sum((d−mean)²)/N)` | L |
| Circularity | `4πA/P²` | Dimensionless; P=0 invalid |
| Inverse circularity | `P²/(4πA)` | Dimensionless; A=0 invalid |
| Convex deficiency | `(A_hull−A)/A_hull` | Denominator A would define another variant |
| Area-moment elongation | `sqrt(lambdaMax/lambdaMin)` from central area moments | Degenerate region → null |
| Drift magnitude | Planar Eye-to-area-centroid distance | L |
| Drift angle | Signed angle relative to reference direction | Degrees; near-zero drift → null |

Record histogram bins if provided. Unweighted vertex PCA is not area-moment
analysis. Do not expose an ambiguous “Compactness” output without choosing a formula.

**Sources:** [R01](10-References.md#r01), [R07](10-References.md#r07),
[R10](10-References.md#r10), [R19](10-References.md#r19).
The selected names and normalizations are project conventions.

## C21 — Spatial Metrics

- Volume L³ requires the agreed topology checks; closedness alone is insufficient.
- Reconstructed boundary area L² differs from visible source-surface area.
- Directional radial averages use solid-angle weights.
- `Omega_open=sum(w_i × open_i)` in steradians; open fraction divides by `sum(w_i)`.
- Sector and azimuth/elevation profiles retain their angular domains and weights.

**Sources:** [R05](10-References.md#r05), [R08](10-References.md#r08),
[R10](10-References.md#r10), [R15](10-References.md#r15).

## C22 — Boundary Metrics

Classify real source boundaries, occluding connections, range/domain boundaries,
and FOV caps. Keep ambiguous parts separate. Different endpoint obstacle IDs do
not alone prove an occluding edge; geometry checks or refinement are needed.
Report category lengths/areas and fractions, with totals matching the boundary.

**Sources:** [R01](10-References.md#r01), [R07](10-References.md#r07), [R10](10-References.md#r10).

## C23 — Visible Surfaces

Subdivide source surfaces, test patch samples with LOS, and refine mixed-visibility
patches. Return attributed patches, areas, consistently oriented normals, face IDs,
and uncertainty. Reconstructed isovist faces and artificial caps are not substitutes.

**Sources:** [R05](10-References.md#r05), [R06](10-References.md#r06),
[R08](10-References.md#r08), [R15](10-References.md#r15).
Adaptive extraction is a proposed engineering method.

## C24 — Embodied Metrics

Each visible source patch defines a pyramid with the Eye as apex. Height is the
perpendicular distance to its base plane, not ray length to its centroid.

Prototype orientation thresholds from R06, using unit World-frame normals:
**TOP:** `nz<−0.8`; **BOTTOM:** `nz>0.8`; **VERTICAL:** `abs(nz)<0.1`;
otherwise **OTHER**. TOP usually denotes a downward-facing ceiling, not BIM semantics.

```text
V_i = A_i × h_i / 3
v–h = mean(floor/ceiling pyramid heights) / mean(wall pyramid heights)
t–d = sum(top volumes) / sum(bottom volumes)
J_vertical = sum(top and bottom volumes)^(1/3)
             / sqrt(sum(top and bottom base areas))
```

Report OTHER separately; zero denominators produce null. Ratios are dimensionless.
Simple means depend on patch subdivision, so patch conventions must be fixed.
Area-weighted means are separate engineering variants, not automatic paper equivalents.

**Sources:** [R06](10-References.md#r06), pp. 166.4–166.7; [R05](10-References.md#r05).

## C25 — Height Comparison

Hold Position, Scene, and settings fixed; solve at each height and compare the same
metrics by HeightID. Reuse prepared geometry. This compares geometry, not individual perception.

**Sources:** [R05](10-References.md#r05), [R06](10-References.md#r06).

## Acceptance

| Case | Expected result |
|---|---|
| Square, side 2 | Area=4, perimeter=8, circularity=π/4, elongation=1 |
| Rectangle 4×2 | Area-moment elongation=2, rotation-invariant |
| Distances 2, 4, 6 | Mean=4, population std=`sqrt(8/3)` |
| Unobstructed sphere | Angular weights sum to 4π; open fraction=1 |
| Unit cube, central Eye | Volume=1; v–h=1; t–d=1 |
| Room height 2.5 m, Eye 1.7 m, equal floor/ceiling areas | t–d=`0.8/1.7` |
| Half-covered surface | Visible area converges to half the total |
| Invalid volume boundary | Invalid/null volume, not a valid zero |

Uniform scaling preserves dimensionless ratios. Direction-dependent metrics must
state their reference frame.

Previous: [04](04-Visibility.md) · Next: [06 — Graph and Path](06-Graph-and-Path.md).
