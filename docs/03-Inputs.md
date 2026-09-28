---
title: "03 — Inputs and Sampling"
order: 3
status: draft
updated: 2026-09-13
tags: [visibility, planning]
---

# 03 — Inputs and Sampling

## Purpose

Define consistent inputs and sample meanings for **C01–C12**.

## Proposed contract

| Topic | Rule |
|---|---|
| Eye | `Eye = Position + Height × WorldZ`; never apply height twice |
| Direction | Unit vector; initial horizontal methods use XY; full tilted views come later |
| Limited FOV | Direction is the center axis; angles span `−FOV/2` to `+FOV/2` |
| Full circle | `theta_i=2πi/N` from the reference direction; no duplicate final ray |
| Units | Model length L, area L², volume L³; input angles in degrees, internal radians |
| Range/counts | Finite positive range; integer counts meeting topology requirements |
| Tolerance | Separate length, angular, and acceptance-error thresholds |
| Empty data | Free space, missing input, and invalid geometry are different states |
| IDs/roles | Stable IDs separate from list indices; observer/target-only roles are explicit |

Defaults remain undecided. A proposed 1.6 m human eye height must be converted to
model units rather than treated as 1.6 arbitrary units.

## Setup: C01–C05

- **Observer:** position, height, direction, H/V FOV → Eye, frame, ObserverID.
  Terrain analysis finds ground before applying height.
- **Environment:** meshable geometry → reusable analysis meshes and SourceIDs.
  Report rejected inputs; define ownership/disposal. Add caching only after the
  uncached solver works, with geometry/settings/version invalidation.
- **Domain:** closed polygon or valid volume → containment and first-exit ray
  clipping. Domain endpoints are artificial, not obstacle hits.
- **Target:** point, surface, or object with ID and optional weighted samples.
  Keep the target in occlusion tests; removing it would lose self-occlusion.
- **Settings:** method, range, meshing quality, sampling pattern/counts,
  tolerances, units, and random seed where applicable. Store these in results.

## Sampling: C06–C12

| Tool | Method and output |
|---|---|
| C06 Planar Grid | Cell-center lattice clipped to a polygon and its holes; `(i,j)` IDs |
| C07 Volume Grid | Lattice inside a valid volume; `(i,j,k)` IDs and cell-volume weights |
| C08 Surface Samples | Triangulation plus area-weighted barycentric sampling/subdivision; normals and face IDs |
| C09 Terrain Samples | Highest vertical hit per XY, otherwise NoData |
| C10 Path Samples | Arc-length division; points, tangents, chainage; explicit corner/closed-path policy |
| C11 Spherical Directions | Unit directions and solid-angle weights; connectivity when reconstruction needs it |
| C12 Filter Samples | Domain, solid, and clearance checks; retained/rejected IDs and reasons |

Uniform UV sampling is not necessarily area-uniform. Weights must identify their
measure: length, area, volume, or solid angle. Boundary cells may need partial
weights. Inside-tests on open meshes can be undefined; empty space is not
automatically a valid observer location.

Uniform sphere sampling, for uniform `u,v ∈ [0,1]`:

```text
z = 1 - 2u
phi = 2πv
d = (sqrt(1-z²) cos(phi), sqrt(1-z²) sin(phi), z)
```

An angular cell has weight `Δazimuth × (sin(e2)−sin(e1))`, where e1/e2 are its
elevation bounds. Unconnected samples cannot directly replace a reconstruction grid.

## Acceptance

- A 10×10 domain with unit cell-center spacing gives 100 points before filtering.
- A 2×2×2 volume with unit spacing gives eight cell centers.
- Surface weights sum to surface area; full-sphere angular weights sum to `4π`.
- Terrain holes produce NoData; filtering preserves IDs; stale caches are invalidated.
- Reject zero directions and fractional counts; apply eye height once.

## References

[R02](10-References.md#r02), [R04](10-References.md#r04),
[R07](10-References.md#r07), [R08](10-References.md#r08),
[R09](10-References.md#r09), [R10](10-References.md#r10), [R15](10-References.md#r15).
Defaults, IDs, and cache policy are project decisions.

Previous: [02](02-Components.md) · Next: [04 — Visibility](04-Visibility.md).
