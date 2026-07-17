---
title: Method 02 — Two-Dimensional Isovist
aliases: [Isovist 2D]
tags: [isovist, method, angular-sampling, grasshopper]
status: implemented
language: en
implementation: Coding/scr/rhino_isovist_2d.py
---

# Two-Dimensional Isovist

## Objective and interface

This method approximates a horizontal isovist by sampling azimuth directions at eye elevation. Each endpoint is the nearest obstacle intersection or the point at `max_distance`. Consecutive endpoints form a closed polyline.

Inputs are `position`, `height`, `direction`, `environment`, `max_distance`, `ray_count`, and `field_of_view`. Outputs are the isovist polyline, flat rays, actual hit points, opaque intersection data, area, and perimeter. Misses are absent from `hit_points`; correspondence is retained through `ray_index` in [[06-Data-Contracts-and-Unpack]].

## Pseudocode

```text
FUNCTION Solve2D(inputs):
    base = NormalizeXY(direction OR WorldX)
    angles, fullCircle = SampleAngles(fieldOfView, rayCount)

    FOR rayIndex, angle IN angles:
        sample = Solve1D(position, height, RotateZ(base, angle),
                         environment, maxDistance)
        rays.APPEND(sample.line)
        endpoints.APPEND(sample.line.end)
        IF sample.hit: STORE RayIntersectionRecord(rayIndex, sample)

    points = endpoints IF fullCircle ELSE [eye] + endpoints
    boundary = ClosePolyline(points)
    area, perimeter = PlanarMassProperties(boundary)
    RETURN boundary, rays, records, area, perimeter
```

For 360°, `angle[i] = i × 2π / rayCount`; otherwise `angle[i] = i × FOV / (rayCount - 1)`. A limited field closes through the eye.

## Numerical properties and validation

For `R` rays and `O` obstacles, approximately `R × O` queries are executed. Thin objects and narrow openings may fall between rays, and range-limited arcs are represented by chords. Area and perimeter are therefore resolution-dependent. A convergence study should evaluate at least `90, 180, 360, 720, 1440` rays and report runtime and relative geometric error.

## References

- Benedikt (1979): [https://doi.org/10.1068/b060047](https://doi.org/10.1068/b060047)
- Turner et al. (2001): [https://doi.org/10.1068/b2684](https://doi.org/10.1068/b2684)
- [RhinoCommon Intersection API](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.intersect.intersection)

[[01-Isovist-1D]] · [[00-Isovist-Plugin-Index]] · [[03-Isovist-2.5D-Viewshed]]

