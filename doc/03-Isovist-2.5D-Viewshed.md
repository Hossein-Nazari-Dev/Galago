---
title: Method 03 — 2.5D Isovist Viewshed
aliases: [Isovist 2.5D, Viewshed]
tags: [isovist, method, viewshed, terrain, grasshopper]
status: implemented
language: en
implementation: Coding/scr/rhino_isovist_2_5d.py
---

# 2.5D Isovist Viewshed

## Computational scope

The method computes visibility over a height field, retaining only the highest elevation at each `(x, y)`. It is suitable for terrains and single-valued upper surfaces but cannot represent stacked floors, underpasses, caves, or visibility beneath overhangs. Those cases require [[04-Isovist-3D-Mesh-Raycast]].

Inputs are `position`, `height`, `direction`, `terrain`, `max_distance`, `azimuth_count`, `radial_count`, and `field_of_view`. Outputs include `agent_eye`, per-obstacle viewshed meshes and horizons, corresponding obstacles, horizon rays, visible/hidden samples, a sample-count ratio, and `viewshed_data`.

## Pseudocode

```text
FUNCTION SolveViewshed(position, height, terrain, sampling):
    geometries, topZ, bottomZ = PrepareTerrain(terrain)
    ground = HighestVerticalHit(position.XY, geometries, topZ, bottomZ)
    IF ground is NONE: ground = position
    eye = ground + WorldZ × height

    FOR azimuth IN SampleAzimuths():
        maximumAngle = -INFINITY
        FOR radius IN RadialSamples():
            point, obstacle = HighestVerticalHit(PolarXY(ground, azimuth, radius))
            IF point is NONE: CONTINUE
            angle = atan2(point.Z - eye.Z, radius)
            visible = angle > maximumAngle + angleTolerance
            IF visible: maximumAngle = angle
            STORE ViewshedSample(point, angle, visible, obstacleIndex)

    viewsheds = ConnectVisibleCellsWithSameObstacle()
    horizons = BuildPerObstacleXYConvexHulls()
    RETURN viewsheds, horizons, samples
```

## Reconstruction and limitations

A quad is created only when all four polar-cell samples are valid, visible, and assigned to one obstacle; output meshes remain separate. The current horizon is an XY convex hull, not an exact non-convex boundary. The visibility ratio counts samples and is not area-weighted.

For `A` azimuths, `R` radial samples, and `O` objects, approximately `A × R × O` queries are performed. Validation should include a flat plane, an analytical ridge, a trimmed surface, and vertically overlapping layers that expose the 2.5D assumption.

## References

- Haverkort et al., terrain visibility algorithms: [https://arxiv.org/abs/1810.01946](https://arxiv.org/abs/1810.01946)
- [`Intersection.MeshRay`](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.intersect.intersection/meshray)
- [RhinoCommon Intersection API](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.intersect.intersection)

[[02-Isovist-2D]] · [[00-Isovist-Plugin-Index]] · [[04-Isovist-3D-Mesh-Raycast]]

