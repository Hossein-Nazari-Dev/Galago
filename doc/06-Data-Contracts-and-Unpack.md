---
title: Shared Data Contracts and Unpack Components
aliases: [Data Contracts, Unpack Components]
tags: [architecture, grasshopper, datatree]
status: implemented
language: en
---

# Shared Data Contracts and Unpack Components

## Architectural purpose

Preview geometry should remain flat and immediately usable, while provenance between rays, samples, masks, and obstacles must remain recoverable. The plugin therefore returns both flat geometry and an opaque structured object. A dedicated unpack component converts that object into obstacle-aligned Grasshopper DataTrees.

The branch invariant is:

```text
obstacles[i] corresponds to DataTree branch {i}
```

This design follows Grasshopper's branch-based data model as described in McNeel's official [DataTrees and Python guide](https://developer.rhino3d.com/en/guides/rhinopython/grasshopper-datatrees-and-python/) and [advanced data structures guide](https://developer.rhino3d.com/guides/grasshopper/gh-algorithms-and-data-structures/advanced-data-structures/).

## Intersection data

```text
RayIntersectionRecord:
    ray_index, obstacle_index, obstacle, ray, hit_point, distance

IsovistIntersectionData:
    ray_count, records[]
```

The unpacker groups ray indices, rays, hit points, and distances by obstacle.

## Viewshed data

```text
ViewshedSample:
    azimuth_index, radial_index, point, distance,
    elevation_angle, visible, obstacle_index, obstacle

Isovist2_5DData:
    azimuth_count, radial_count, samples[]
```

This object preserves the polar grid and visibility labels without expanding the primary component interface.

## Spherical mask data

```text
SphericalMaskRecord:
    obstacle_index, obstacle, silhouette_curves[], mask_curves[]

SphericalMaskData:
    radius, records[]
```

## Generic unpack pseudocode

```text
FUNCTION Unpack(data):
    ASSERT data has expected runtime type
    FOR branchIndex, record IN Enumerate(data.records):
        path = GH_Path(branchIndex)
        obstacles.APPEND(record.obstacle)
        FOR field IN treeFields:
            FOR item IN record[field]:
                outputTree[field].ADD(item, path)
    RETURN flat metadata and output trees
```

## C# migration requirements

Data objects should be immutable, preserve original obstacle indices, maintain deterministic branch order, and report type mismatch without destructive exceptions. Field semantics must remain stable across the Python-to-C# transition.

## References

- [Grasshopper DataTrees and Python](https://developer.rhino3d.com/en/guides/rhinopython/grasshopper-datatrees-and-python/)
- [Grasshopper advanced data structures](https://developer.rhino3d.com/guides/grasshopper/gh-algorithms-and-data-structures/advanced-data-structures/)

[[00-Isovist-Plugin-Index]]

