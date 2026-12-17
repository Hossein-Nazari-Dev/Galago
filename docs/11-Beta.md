---
title: "11 - Beta Scope"
order: 11
status: draft
updated: 2026-12-16
tags: [visibility, beta, scope]
---

# 11 - Beta Scope

## Release scope

The beta includes all workflows currently implemented in Galago. See the
[project map](../map.md) for current component names, ports, and behavior.

| Workflow | Included in beta |
| --- | --- |
| Scene setup | FOVs, Angular Map, Sample FOV, point and grid observers, opaque and transparent building parts, porous tree crowns, scene validation and clearances |
| Visibility | Line of Sight, sampled Isovist 2D and sampled Isovist 3D, including Quick solvers |
| Visibility Graph | Directed and undirected scene graphs, Quick Visibility Graph, and graph metrics |
| Results and display | Geometry and metric extraction, inspection, color-coded scene preview, heatmaps and legends |
| Runs and files | Solver Options, progress and Focus on Run on supported solvers, scene JSON, result exports and diagnostics |
| Installation | A single Galago.gha for Rhino 8 on Windows |

## Release acceptance

- Verify clean installation and open example definitions in Grasshopper.
- Exercise every workflow above with documented inputs and actual outcomes.
  Start with analytical 2D cases, a controlled 3D room and a graph with known
  adjacency. Include Brep and mesh obstacles and a grid-to-heatmap example.
- Check stable observer IDs, excluded samples, valid zeros and missing values.
- Check export and scene reload, invalid inputs, and diagnostics during runs.
- Document sampling limitations and measured runtime on a representative
  architectural scene. Use [08 - Validation](08-Validation.md) to record checks
  and keep unverified workflows visible.

## Version 1

Agent movement is the first planned addition after the beta. Define movement
and visibility along a route, including how position, viewing direction and
FOV are updated between steps. Reuse the beta visibility solvers to evaluate
what the agent can see at a step. See [06 - Graph, Path, and Coverage](06-Graph-and-Path.md)
for existing path analysis proposals. The route source and behavioral rules
require a separate design decision.
