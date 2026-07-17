---
title: Method 05 — Three-Dimensional Spherical Visibility Mask
aliases: [Spherical Mask, 3D Shadow Mask]
tags: [isovist, method, 3d, nurbs, silhouette]
status: experimental
language: en
implementation: Coding/scr/rhino_isovist_3d_spherical_mask.py
---

# Three-Dimensional Spherical Visibility Mask

## Objective

Rather than reconstructing visible volume directly, this method maps the angular occupancy of obstacles onto a NURBS sphere centered at the observer. Perspective silhouettes generate radial cutter surfaces; cutter–sphere intersections produce mask curves that split the sphere into candidate visible and occluded patches.

Inputs are `position`, `height`, `environment`, sphere `radius`, and `curve_samples`. Outputs include the eye point, source sphere, all patches, visible and shadow patches, obstacle indices, silhouettes, mask curves, and opaque mask data.

## Geometric pipeline

1. Construct the observer-centered sphere.
2. Reject geometry outside the analysis radius using bounding-box distance.
3. Separate disconnected Brep and Mesh components.
4. Compute perspective tangent, crease, boundary, and projecting silhouettes with RhinoCommon [`Silhouette.Compute`](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.silhouette).
5. Duplicate and radially scale each silhouette about the eye.
6. Construct a ruled radial surface between corresponding curves.
7. Intersect the cutter and sphere with [`Intersection.BrepBrep`](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.intersect.intersection/brepbrep).
8. Split the sphere with the resulting mask curves.
9. Classify every patch by a mesh ray cast through its area centroid.

## Pseudocode

```text
FUNCTION SolveSphericalMask(position, height, environment, radius):
    eye = position + WorldZ × height
    sphere = NurbsSphere(eye, radius)

    FOR obstacleIndex, obstacle IN environment:
        FOR component IN ConnectedComponents(obstacle):
            silhouettes += PerspectiveSilhouettes(component, eye)

        FOR silhouette IN silhouettes:
            minimumDistance = SampledMinimumDistance(silhouette, eye)
            scale = MAX(1.25, 1.5 × radius / minimumDistance)
            outer = ScaleAboutPoint(silhouette, eye, scale)
            cutter = RuledSurface(silhouette, outer)
            masks += BrepBrepIntersection(sphere, cutter)

        STORE obstacle-aligned silhouettes and masks

    patches = SplitSphere(sphere, allMasks)
    FOR patch IN patches:
        direction = Unit(AreaCentroid(patch) - eye)
        hit = NearestMeshRayHit(environment, eye, direction, radius)
        CLASSIFY patch AS shadow IF hit ELSE visible

    RETURN sphere, patches, masks, attributionData
```

## Seam-independent projection

Direct pull or interpolation on a NURBS sphere may introduce artifacts at the parametric seam or poles. The implemented mask is instead a three-dimensional Brep–Brep intersection. Corresponding inner and outer silhouette curves share a knot vector, satisfying the documented requirement of [`NurbsSurface.CreateRuledSurface`](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.nurbssurface/createruledsurface).

## Current limitations

Patch classification uses one centroid ray; large or non-convex patches may contain mixed visibility. Overlapping shadows can retain internal curves, and crease silhouettes may over-segment the sphere. A publication-grade version should adaptively sample and subdivide ambiguous patches. Validation must include seam-crossing silhouettes, disconnected obstacle components, overlapping angular masks, and comparison against dense spherical ray casting.

## References

- Krukar et al. (2021): [https://doi.org/10.1177/2399808320974533](https://doi.org/10.1177/2399808320974533)
- [RhinoCommon Silhouette class](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.silhouette)
- [`Intersection.BrepBrep`](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.intersect.intersection/brepbrep)
- [`NurbsSurface.CreateRuledSurface`](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.nurbssurface/createruledsurface)

[[04-Isovist-3D-Mesh-Raycast]] · [[00-Isovist-Plugin-Index]]

