---
title: Method 04 — Three-Dimensional Mesh-Raycast Isovist
aliases: [Isovist 3D Mesh, 3D Raycast Isovist]
tags: [isovist, method, 3d, mesh, ray-casting]
status: implemented
language: en
implementation: Coding/scr/rhino_isovist_3d_mesh.py
---

# Three-Dimensional Mesh-Raycast Isovist

## Objective

The method approximates a star-shaped visibility volume about `agent_eye`. Spherical rays terminate at their nearest obstacle intersection or at `max_distance`; endpoints are connected into a boundary mesh. This is a first-visible-boundary reconstruction, not a Boolean subtraction from a sphere.

Inputs comprise observer parameters, environment, range, azimuth/elevation counts, and horizontal/vertical fields of view. Outputs include the eye point, boundary mesh, rays, hit and boundary points, attribution data, volume, surface area, and diagnostics. Volume is reported only when the mesh is closed, consistent with McNeel's [mesh-volume example](https://developer.rhino3d.com/en/samples/rhinocommon/mesh-volume/).

## Pseudocode

```text
FUNCTION Solve3DMesh(inputs):
    eye = position + WorldZ × height
    scene = MeshEnvironmentOnce(environment)

    FOR elevation IN SampleElevations():
        FOR azimuth IN SampleAzimuths():
            d = SphericalDirection(baseDirection, azimuth, elevation)
            nearest = MinimumMeshRayHit(scene, Ray(eye, d), maxDistance)
            endpoint = eye + d × (nearest.t IF nearest ELSE maxDistance)
            STORE endpoint, ray, and optional intersection record

    mesh = ConnectAdjacentDirectionRows(endpoints)
    CapLimitedFieldsToEye(mesh)
    CleanDegenerateFacesAndNormals(mesh)
    area = AreaMassProperties(mesh)
    volume = VolumeMassProperties(mesh) IF mesh.IsClosed ELSE NONE
    RETURN mesh and diagnostics
```

## Numerical properties

Brep obstacles are meshed once before ray casting. For `A` azimuths, `E` elevations, and `O` obstacles, approximately `A × E × O` mesh-ray tests are executed. Area and volume depend on resolution. The latitude–longitude grid oversamples the poles; thus `hit_count / ray_count` is not a solid-angle ratio. Small features may be missed, adjacent endpoints may belong to unrelated surfaces, and output accuracy depends on analysis-mesh quality.

Validation should report convergence at `(36,19)`, `(72,37)`, and `(144,73)`, together with runtime, closedness, naked-edge count, area, and volume.

## References

- Krukar et al. (2021): [https://doi.org/10.1177/2399808320974533](https://doi.org/10.1177/2399808320974533)
- [`Intersection.MeshRay`](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.intersect.intersection/meshray)
- [`VolumeMassProperties.Compute`](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.volumemassproperties/compute?overload=6)

[[03-Isovist-2.5D-Viewshed]] · [[00-Isovist-Plugin-Index]] · [[05-Isovist-3D-Spherical-Mask]]

