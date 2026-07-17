---
title: Isovist Plugin — Technical Documentation
aliases: [Isovist Plugin]
tags: [isovist, grasshopper, rhino, automation-in-construction]
status: working-document
language: en
---

# Isovist Plugin: Technical Documentation

This Obsidian vault documents the computational design and Python prototype of a multi-method isovist toolkit for Rhino and Grasshopper. It prioritizes reproducible algorithms, geometric operations, data contracts, pseudocode, numerical limitations, and validation. Theory is included only where required to define a computational problem.

The general definition follows Benedikt's formulation of an isovist as the set of points visible from a specified vantageddd point with respect to an environment ([Benedikt, 1979](https://doi.org/10.1068/b060047)).

## Implemented methods

| Method | Representation | Intersection strategy | Status |
|---|---|---|---|
| [[01-Isovist-1D]] | Single line of sight | Curve–Brep or mesh ray | Implemented |
| [[02-Isovist-2D]] | Horizontal polyline | Repeated 1D queries | Implemented |
| [[03-Isovist-2.5D-Viewshed]] | Terrain viewshed meshes | Vertical sampling and elevation envelope | Implemented |
| [[04-Isovist-3D-Mesh-Raycast]] | Star-shaped boundary mesh | Spherical mesh ray casting | Implemented |
| [[05-Isovist-3D-Spherical-Mask]] | Sphere patches | Silhouettes and radial cutters | Experimental |

Supporting documents: [[06-Data-Contracts-and-Unpack]], [[07-Visibility-Graph]], [[08-Method-Comparison-and-Validation]], and [[09-AIC-Paper-Method-Map]].

## Common observer convention

```text
agentEye = position + WorldZ × height
```

Direction is projected onto world XY and normalized. In a limited horizontal field, it defines the first ray and samples rotate counterclockwise about positive World Z. In a complete 360° field, direction changes only the sampling phase.

## Software architecture

Grasshopper entry scripts contain only `imports`, `hyperparameters`, `solve`, and `output`. Reusable algorithms reside in `Coding/scr`, isolating UI binding from the computational core and supporting subsequent migration to C#.

## References

- Benedikt (1979): [https://doi.org/10.1068/b060047](https://doi.org/10.1068/b060047)
- Turner et al. (2001): [https://doi.org/10.1068/b2684](https://doi.org/10.1068/b2684)
- Krukar et al. (2021): [https://doi.org/10.1177/2399808320974533](https://doi.org/10.1177/2399808320974533)
- [RhinoCommon API](https://developer.rhino3d.com/api/rhinocommon/)

Local sources: [[Krukar, Schultz, Bhatt - 2017 - Towards Embodied 3D Isovists.pdf]], [[Krukar et al. - 2020 - Embodied 3D isovists A method to model the visual perception of space.pdf]], and [[EPB-2023-0294.R3_Proof_hi.pdf]].

