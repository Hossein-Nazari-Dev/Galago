---
title: Automation in Construction — Manuscript Method Map
aliases: [AIC Paper Map]
tags: [paper, automation-in-construction, methodology]
status: working-outline
language: en
---

# *Automation in Construction*: Manuscript Method Map

## Proposed contribution

The manuscript should present a reproducible multi-representation visibility-analysis framework for Rhino and Grasshopper, rather than merely restating 1D–3D isovist definitions. The defensible contribution lies in the unified observer convention, alternative computational representations, provenance-preserving data architecture, cross-method validation, and migration from a Python prototype to a compiled C# plugin.

This positioning is consistent with the journal's emphasis on information technologies, computer-aided design and engineering, simulation, and decision-support systems in the built environment, as stated in the official [*Automation in Construction* Guide for Authors](https://www.sciencedirect.com/journal/automation-in-construction/publish/guide-for-authors).

## Proposed methodology structure

1. **System architecture:** entry scripts, computational core, opaque data, and unpack components — [[06-Data-Contracts-and-Unpack]].
2. **Observer convention:** position, eye height, direction, and field of view — [[00-Isovist-Plugin-Index]].
3. **Ray–environment primitive:** nearest hit, trim-aware Breps, MeshRay, and tolerance — [[01-Isovist-1D]].
4. **Planar reconstruction:** angular sampling, sector closure, and metrics — [[02-Isovist-2D]].
5. **2.5D viewshed:** polar sampling, topmost elevation, and visibility envelope — [[03-Isovist-2.5D-Viewshed]].
6. **Volumetric mesh isovist:** spherical directions, premeshed scene, and boundary topology — [[04-Isovist-3D-Mesh-Raycast]].
7. **Spherical shadow mask:** perspective silhouettes, radial cutters, and patch classification — [[05-Isovist-3D-Spherical-Mask]].
8. **Visibility graph:** node/edge construction and graph metrics — [[07-Visibility-Graph]].

## Experimental structure

The experiments should include analytical primitives, trimmed geometry, a terrain ridge, a multi-obstacle urban scene, resolution convergence, cross-method angular agreement, runtime, memory, and failure analysis. Full protocol: [[08-Method-Comparison-and-Validation]].

Required figures include the component/data-flow architecture, observer convention, cross-method outputs on one scene, radial-cutter construction, error–runtime convergence plots, and visibility-graph metrics. Required tables include dataset complexity, hyperparameters, accuracy, computational cost, failure rate, and tolerance sensitivity.

## Work required before submission

- Adaptive classification of spherical patches.
- Automated benchmark execution and result export.
- Grasshopper visibility-graph component.
- C# migration and performance comparison.
- Explicit diagnostic reporting instead of silent geometric fallbacks.
- Integration and validation of embodied 3D metrics.

## References

- *Automation in Construction* [Guide for Authors](https://www.sciencedirect.com/journal/automation-in-construction/publish/guide-for-authors)
- Benedikt (1979): [https://doi.org/10.1068/b060047](https://doi.org/10.1068/b060047)
- Turner et al. (2001): [https://doi.org/10.1068/b2684](https://doi.org/10.1068/b2684)
- Krukar et al. (2021): [https://doi.org/10.1177/2399808320974533](https://doi.org/10.1177/2399808320974533)

[[00-Isovist-Plugin-Index]]

