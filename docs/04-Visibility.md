---
title: "04 — Visibility Methods"
order: 4
status: draft
updated: 2026-10-07
tags: [visibility, planning]
---

# 04 — Visibility Methods

## Purpose and contract

Proposed methods for **C13–C19**, not descriptions of existing code.

- Use mesh ray casting as the proposed common engine. Direct Brep intersection
  may be a separate mode; meshing is not exact Brep intersection.
- Preserve each ray's endpoint, distance, source ID, and termination reason:
  `obstacle`, `range`, or `domain`. FOV caps are artificial boundary geometry.
- Distinguish free-space misses, undefined values, missing samples, and failures.
- Finalize origin hits, target contacts, ties, and tolerances before coding C13.

## C13 — Line of Sight

**Input → output:** Eye, direction or target, Scene, Settings → segment, hit flag,
endpoint, nullable hit point, distance, blocker ID.

Normalize the direction and select the nearest valid `MeshRay` hit. Proposed
directional interval: `tol < t <= range`. For point-to-point sight, a hit before
`targetDistance−tol` blocks visibility; endpoint contact is allowed. Coincident
points need a separate state. A direct-Brep mode uses a finite `CurveBrep` query
and handles overlaps explicitly.

**Check:** a wall at distance 4 gives a hit for range 10 and a miss of length 3
for range 3. Obstacles beyond the target have no effect.

**Sources:** [R01](10-References.md#r01), [R08](10-References.md#r08), [R10](10-References.md#r10).

## C14 — Isovist 2D

**Input → output:** Observer, Scene, range, ray count, HFOV → boundary, all rays,
sample records, and boundary provenance.

Cast horizontal rays at `2πi/N` for a full circle, or
`−F/2 + F i/(N−1)` for a centered limited FOV. Join endpoints in angular order;
close a limited sector through the Eye. Start with World XY at eye elevation.
This is ray sampling, not an exact vertex-based visibility polygon; narrow
features can fall between rays.

### Boundary Refinement

Enable Refine Boundary in Solver Options for Isovist 2D or Quick Isovist 2D. It defaults to off.

1. **Local angular refinement.** Cast midpoint rays between adjacent base or
   retained rays when at least one hits an obstacle. Retain a midpoint when it
   changes the hit status or obstacle identity, or when its endpoint departs
   from the existing chord by more than Chord Error. Subdivide retained
   intervals until each active interval is at most the Angular Threshold (one degree by default). Full-turn FOV
   includes the closing interval. Miss/miss intervals remain unsampled.
2. **Geometry-guided refinement (planned).** Generate candidate directions
   from obstacle-section vertices and silhouette or tangent events. Verify
   the first visible hit and sample either side of an occlusion event when
   needed. This can reveal obstacles between two missed rays and put samples
   at specific corners. Reusing an eye-height section is a separate tracing
   optimization.

The Results boundary and traced rays include retained samples. Boundary metrics
use the refined geometry. Ray statistics use the resulting nonuniform rays, so
compare those statistics at matching sampling and refinement settings.

For comparison against other tools, record:

- Global FOV resolution.
- Local refinement level and number of inserted samples.
- Whether edge/vertex insertion is enabled.
- Boundary area, perimeter, and a distance-to-reference boundary error.
- Runtime split into prepare, ray solve, refinement, and metrics.

The reference boundary should come from either a much higher-resolution run or a
manually constructed analytical test scene. A visually smoother boundary alone
is not enough evidence.

**Check:** an unobstructed full-circle polygon has area
`N R² sin(2π/N)/2`. Require at least three rays for a full circle and include both
angular endpoints for a limited sector.

**Sources:** [R01](10-References.md#r01), [R07](10-References.md#r07), [R10](10-References.md#r10).

## C15 — Isovist 3D

**Input → output:** Observer, Scene, range, azimuth/elevation counts, H/V FOV →
boundary mesh, rays, provenance, topology status.

Raycast an angular grid, connect neighboring endpoints, close the seam, and cap
incomplete FOVs to the Eye. Full vertical coverage needs at least three rows.
Connections between unrelated obstacles may self-intersect. Closedness alone
does not validate volume; caps and range surfaces are not visible source surfaces.

**Check:** refinement in a closed 10×10×3 room approaches volume 300; free-space
results approach the range sphere. Invalid topology must not yield valid volume.

**Sources:** [R05](10-References.md#r05), [R06](10-References.md#r06),
[R08](10-References.md#r08), [R15](10-References.md#r15).

## C16 — Terrain Viewshed

**Input → output:** Position, height, Terrain, counts, range, FOV → ground/Eye,
visible/hidden/NoData samples, horizons, optional per-obstacle meshes.

Find ground by vertical intersection. Sample each azimuth from near to far:

```text
alpha = atan2(sampleZ - eyeZ, horizontalDistance)
visible = alpha > maximumPreviousAngle + angleTolerance
maximumPreviousAngle = max(maximumPreviousAngle, alpha)
```

This sampled height-field method can miss narrow ridges and cannot represent
stacked floors or underpasses. Missing ground needs an explicit policy.
Keep three outputs distinct: farthest-visible contour, per-obstacle XY convex
hull, and visible-cell mesh boundary. Mesh cells require valid, visible corners
belonging to the same obstacle. Count ratios are not area ratios.

**Check:** flat terrain below the Eye is visible; an analytical ridge creates
the expected shadow; holes remain NoData.

**Sources:** [R03](10-References.md#r03), [R07](10-References.md#r07),
[R09](10-References.md#r09), [R10](10-References.md#r10).
GRASS's raster sweep is a comparison method, not this polar implementation.

## C17 — Mesh Mask

**Input → output:** Eye, Scene, radius, sphere resolution → sphere mesh,
visible/shadow/ambiguous faces, IDs, weights.

Cast toward each sphere-face center; refine faces near occlusion boundaries.
“Open” means unobstructed up to the specified radius. Planar mesh-face area
fractions only approximate solid-angle fractions; report their weights separately.

**Check:** free space gives fraction 1; an enclosing obstacle inside the radius
gives 0; classified faces and areas account for the source mesh.

**Sources:** [R08](10-References.md#r08), [R10](10-References.md#r10).
Face-center classification is an engineering choice.

## C18 — NURBS Mask

**Input → output:** Eye, geometry, radius, silhouette/split settings → sphere Brep,
silhouettes, mask curves, attributed patches, diagnostics.

Experimental pipeline: perspective silhouette → radial ruled cutter →
`BrepBrep` intersection with sphere → split → multi-ray patch classification.
Refine ambiguous patches. A centroid alone is insufficient: a complete sphere's
centroid lies at the Eye. Split failures must remain explicit.

**Check:** free sphere, one obstacle, overlapping shadows, seam crossings, and
failed splits. This pipeline is not a claimed implementation of Krukar's method.

**Sources:** [R08](10-References.md#r08), [R10](10-References.md#r10).

## C19 — Target Visibility

**Input → output:** Observers, Targets, Scene, sampling → visibility matrix,
sample mask, blockers, distances, weighted fractions.

Check FOV/range, then segment visibility. Surface/object targets use C08 weights:
`sum(weight × visible)/sum(weight)`. Define the denominator explicitly: total
surface, in-FOV surface, and apparent solid angle are different measures.
Allow endpoint contact while retaining self-occlusion by other parts of the target.

**Check:** a half-covered rectangle approaches an area fraction of 0.5;
a hidden target gives 0; concave targets retain self-occlusion.

**Sources:** [R04](10-References.md#r04), [R08](10-References.md#r08), [R10](10-References.md#r10).

## Acceptance

Apply each analytical check plus [08 — Validation](08-Validation.md). Compare
Implementations only under equivalent contracts. A plausible preview is insufficient.

Previous: [03](03-Inputs.md) · Next: [05 — Metrics](05-Metrics.md).
