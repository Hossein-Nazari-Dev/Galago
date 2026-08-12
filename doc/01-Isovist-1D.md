---
title: Method 01 — One-Dimensional Isovist
aliases:
  - Isovist 1D
tags:
  - isovist
  - method
  - ray-casting
  - grasshopper
  - line-of-sight
status: implemented
language: en
implementation: Coding/scr/rhino_isovist_1d.py
---

# ~~One-Dimensional Isovist~~(Line of sight)

## Objective

The method computes the visible segment along one prescribed direction. It terminates at the nearest valid obstacle intersection or at `max_distance`. It is the elementary query used by [[02-Isovist-2D]].
  
Definition of the axes of the eye. The line of sight is the line joining the fixation point and the center of the entrance pupil.[1]

## Interface

Inputs are `position`, `height`, `direction`, `environment`, and `max_distance`. Outputs are `hit`, `line_of_sight`, `distance`, and `hit_point`. The internal result additionally preserves obstacle index and geometry for downstream attribution.

## Pseudocode

```text
FUNCTION Solve1D(position, height, direction, environment, maxDistance):
    eye, d = NormalizeObserver(position, height, direction)
    nearest = NONE

    FOR obstacleIndex, geometry IN Flatten(environment):
        geometry = CoerceToBrepOrMesh(geometry)
        IF geometry is invalid: CONTINUE

        IF geometry is Brep:
            candidates = CurveBrep(Segment(eye, eye + d × maxDistance), geometry)
        ELSE:
            candidates = MeshRay(geometry, Ray(eye, d))

        candidates = KeepForwardCandidatesWithinRange(candidates)
        nearest = MinimumByDistance(nearest, candidates)

    IF nearest exists:
        RETURN HitResult(eye, nearest.point, nearest.obstacleIndex)
    RETURN MissResult(eye, eye + d × maxDistance)
```

## Implementation notes

The Brep branch uses trim-aware [`Intersection.CurveBrep`](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.intersect.intersection); Mesh obstacles use [`Intersection.MeshRay`](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.intersect.intersection/meshray). A finite Brep query excludes intersections beyond the analysis range. A zero-distance tolerance rejects surface-coincident self-hits.

For `O` obstacles, the method performs `O(O)` top-level queries. Validation must cover analytical distances, collinear obstacles, reversed rays, trimmed openings, equivalent Brep/Mesh models, and observers located on or inside geometry.

## References

- Benedikt (1979): [https://doi.org/10.1068/b060047](https://doi.org/10.1068/b060047)
- [RhinoCommon Intersection API](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.intersect.intersection)
[1]DOI:[10.3928/1081597X-20130719-08](https://doi.org/10.3928/1081597X-20130719-08?urlappend=%3Futm_source%3Dresearchgate.net%26utm_medium%3Darticle)
[2]- DOI: - [10.4113/jom.2011.1183](https://doi.org/10.4113/jom.2011.1183)
[3]- DOI: - [10.1007/978-3-642-29247-7_1](https://doi.org/10.1007/978-3-642-29247-7_1)
[[00-Isovist-Plugin-Index]] · [[02-Isovist-2D]]

