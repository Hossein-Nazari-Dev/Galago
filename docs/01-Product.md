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
paths, and graphs in Rhino/Grasshopper. **Galago** is the plugin name.

The priority is traceable, testable results for research and design comparison.

## Scope

- Opaque barriers, fully transmitting glazing, porous crowns, direct sight,
  static geometry per solve, and Rhino model units.
- Isovists describe visible regions; viewsheds classify terrain; masks classify
  directions; graphs represent visibility relationships.
- Visibility does not imply walkability, human attention, or target recognition.
- Lighting, reflections, refraction, and Earth-curvature GIS
  analysis are outside the initial scope.

## Delivery plan

1. **Beta:** Ship the current Galago workflows in a single Grasshopper package. Include line of sight, sampled 2D and 3D isovists, visibility graphs, metrics, heatmaps and scene/result files. See [11 - Beta Scope](11-Beta.md).
2. **Version 1:** Add agent movement and evaluate visibility at successive steps along a route.
3. **Later work:** Explore terrain, targets, coverage, scenario comparison and research methods.

Use **Line of Sight**, **Terrain Viewshed**, **Mesh Mask**, and **NURBS Mask** as
distinct names. Every metric needs an explicit formula and unit.

## Acceptance

Every result identifies its observer, method, range, FOV, units, and resolution.
Scientific claims require analytical checks and measured error, not only a preview.

## References

[R01](10-References.md#r01), [R02](10-References.md#r02),
[R04](10-References.md#r04), [R05](10-References.md#r05), [R06](10-References.md#r06).

Previous: [00](00-Start.md) · Next: [02 — Components](02-Components.md).
