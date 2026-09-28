---
title: "01 — Product"
order: 1
status: draft
updated: 2026-09-13
tags: [visibility, planning]
---

# 01 — Product

## Purpose

Analyze geometric visibility in built environments through observers, targets,
paths, and graphs in Rhino/Grasshopper. **Spatial Visibility Toolkit** is a working
name; the final brand is undecided.

The priority is traceable, testable results for research and design comparison.

## Scope

- Opaque obstacles, direct sight, static geometry per solve, and Rhino model units.
- Isovists describe visible regions; viewsheds classify terrain; masks classify
  directions; graphs represent visibility relationships.
- Visibility does not imply walkability, human attention, or target recognition.
- Lighting, reflections, transparency, movement routing, and Earth-curvature GIS
  analysis are outside the initial scope.

## Delivery plan

1. **First release:** Observer + Environment + Settings → Line of Sight / Isovist 2D
   → Result + basic Metrics + Preview.
2. **Extension:** 3D isovists, terrain, mesh masks, and visibility graphs.
3. **Advanced:** target visibility, paths, coverage, and scenario comparison.
4. **Research:** visible-surface extraction, embodied metrics, and experimental NURBS masks.

Use **Line of Sight**, **Terrain Viewshed**, **Mesh Mask**, and **NURBS Mask** as
distinct names. Every metric needs an explicit formula and unit.

## Acceptance

Every result identifies its observer, method, range, FOV, units, and resolution.
Scientific claims require analytical checks and measured error, not only a preview.

## References

[R01](10-References.md#r01), [R02](10-References.md#r02),
[R04](10-References.md#r04), [R05](10-References.md#r05), [R06](10-References.md#r06).

Previous: [00](00-Start.md) · Next: [02 — Components](02-Components.md).
