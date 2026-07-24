---
title: Method 03 — 2.5D Isovist Viewshed
aliases: [Isovist 2.5D, Viewshed]
tags: [isovist, method, viewshed, terrain, grasshopper]
status: implemented
language: en
implementation: Coding/scr/rhino_isovist_2_5d.py
---

# 2.5D Isovist ~~Viewshed~~(viewshed is not 2.5 Isovist)*
##### **Viewshed Analysis:**
Viewshed analysis is a method of assessing the visibility of a building or
landscape from different viewpoints and angles. Viewshed analysis involves using geographic information system (GIS) software to create a digital model of the urban environment surrounding the heritage building. [1]
There are three colour symbols mapped on the exterior surface of the building, which symbolize the level of visibility of the building. The red colour represents the part of the building that cannot be seen; the green colour represents the part that can be seen, while the yellow colour represents the part of the building that can be seen from various observation paths from various street corridors.[1]
![[viewshed.jpg]]
##### **2.5D Isovist:**[2]
![[2.5D.jpg]]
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
- [1]Santosa, Herry,Yudono, Adipandang, Sutikno, Fauzul Rizal, Adhitama, Muhammad Satya, Tolle, Herman,Zuliana, Eni: DOI:10.14246/irspsd.11.4_71
- [2]Junjun Yin and James D. Carswell: - DOI: [10.3390/ijgi2010135](https://doi.org/10.3390/ijgi2010135?urlappend=%3Futm_source%3Dresearchgate.net%26utm_medium%3Darticle)

[[02-Isovist-2D]] · [[00-Isovist-Plugin-Index]] · [[04-Isovist-3D-Mesh-Raycast]]

