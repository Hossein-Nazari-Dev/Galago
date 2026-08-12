---
title: Method Comparison and Validation Protocol
aliases: [Validation Protocol]
tags: [validation, benchmark, reproducibility]
status: proposed
language: en
---

# Method Comparison and Validation Protocol


![[visibility methods.jpg]]
## Operational comparison

| Property                | 1D                     | 2D               | 2.5D                            | 3D Mesh              | Spherical Mask                               |
| ----------------------- | ---------------------- | ---------------- | ------------------------------- | -------------------- | -------------------------------------------- |
| Directional domain      | One ray                | Horizontal       | Horizontal terrain profiles     | Spherical            | Spherical angular mask                       |
| Representation          | Line                   | Polyline         | Samples and meshes              | Boundary mesh        | NURBS patches                                |
| Principal approximation | Intersection tolerance | Angular sampling | Height field and polar sampling | Spherical sampling   | Silhouette topology and patch classification |
| Primary measures        | Distance               | Area, perimeter  | Sample visibility ratio         | Volume, surface area | Angular patch geometry                       |

## Benchmark scenes

1. **Controlled free domain:** all directions terminate at the range limit.
2. **Single analytical plane or box:** expected intersection distances are known.
3. **Collinear obstacles:** verifies nearest-hit selection and occlusion.
4. **Boolean-trimmed opening:** verifies trim-aware Brep intersection.
5. **Analytical terrain ridge:** verifies the 2.5D elevation envelope.
6. **Disconnected and overlapping obstacles:** tests spherical-mask topology.
7. **Representative urban scene:** evaluates robustness, runtime, and memory.

## Convergence protocol

```text
FOR resolution IN predefinedLevels:
    result, runtime, memory = TimedSolve(scene, resolution)
    metrics = ExtractMetrics(result)
    error = CompareWithHighResolutionReference(metrics)
    STORE resolution, runtime, memory, error, validityFlags
```

Suggested levels are `90–1440` rays for 2D, `36–144` azimuths and `25–200` radial samples for 2.5D, and `(36,19)–(144,73)` for 3D mesh ray casting.

## Reported criteria

Geometric criteria include distance residuals, area/perimeter error, volume/surface-area error, mesh closedness, naked-edge count, mask closure, and seam-artifact count. Spherical classification should report solid-angle-weighted agreement, false-visible rate, and false-shadow rate against dense ray casting. Computational criteria include median runtime, peak memory, intersection-call count, invalid-geometry count, and topology-operation failures.

Every reported result must state Rhino/Grasshopper versions, model units and tolerances, meshing parameters, hardware, scene complexity, range, sampling parameters, and the definition of a miss. Invalid volume, open meshes, and split fallbacks must not be reported as zero.

## References

- Benedikt (1979): [https://doi.org/10.1068/b060047](https://doi.org/10.1068/b060047)
- Krukar et al. (2021): [https://doi.org/10.1177/2399808320974533](https://doi.org/10.1177/2399808320974533)
- *Automation in Construction* [Guide for Authors](https://www.sciencedirect.com/journal/automation-in-construction/publish/guide-for-authors)
- Zhiqiang.et al (2023): A Survey of the Landscape Visibility Analysis Tools and Technical Improvements: 10.3390/ijerph20031788


[[00-Isovist-Plugin-Index]] · [[09-AIC-Paper-Method-Map]]

