# Spatial Visibility Toolkit - Project Brief

## One-line summary

Spatial Visibility Toolkit is a documentation-first Rhino/Grasshopper plugin concept for analyzing geometric visibility in architectural and urban design workflows.

## Short resume version

- Designed the architecture for a Rhino/Grasshopper spatial visibility toolkit focused on observer-based line-of-sight and 2D isovist analysis.
- Defined a focused beta scope, separating observer generation, environment setup, visibility solving, metrics, result inspection, and preview.
- Created extensible data contracts for future 3D isovists, terrain viewsheds, visibility graphs, path analysis, and embodied visibility metrics.
- Planned a Core/Wrapper plugin architecture that keeps geometry calculations independent from Grasshopper UI, preview, and document integration.
- Developed early Python/Grasshopper prototype files to clarify observer, field-of-view, environment, and obstacle concepts before C# plugin implementation.

## Portfolio description

This project explores how spatial visibility analysis can become a structured design tool inside Rhino and Grasshopper. The goal is to help designers and researchers evaluate what is visible from one or many observer locations in built environments, starting with a practical 2D isovist workflow and expanding later toward 3D, terrain, graph, path, and embodied visibility analysis.

The current repository is intentionally documentation-first. It defines the product scope, component catalog, beta workflow, validation strategy, and technical architecture before committing to a full plugin implementation. This reduces scope creep and makes each future component testable, traceable, and easier to maintain.

## Problem

Visibility studies in architectural design often mix geometry setup, sampling, ray casting, metrics, preview, and interpretation into one opaque workflow. That makes results difficult to test, compare, and reuse.

This project addresses that by separating the visibility pipeline into clear responsibilities:

- Observer: where analysis starts.
- Field of View: which directions are available.
- Environment: which objects can block visibility.
- Solver: how line-of-sight and isovist results are computed.
- Metrics: how geometric results are measured.
- Data tools: how results are inspected, unpacked, exported, and displayed.

## Beta scope

The first beta is deliberately narrow:

```text
Point/Grid Observer + Environment + Settings
-> Line of Sight
-> Isovist 2D
-> Basic Metrics
-> Preview
```

The beta answers one core question:

```text
From this observer location, what part of a simple architectural plan is visible?
```

Included beta capabilities:

- Point observer records with position, eye height, direction, FOV, and ID.
- Grid observer generation for multiple observer records.
- Opaque Brep/Mesh environment inputs with source IDs.
- First-hit line-of-sight behavior.
- Horizontal 2D isovist ray fan and boundary polyline.
- Basic planar metrics such as area, perimeter, and ray-distance statistics.
- Inspect, unpack, validation, and preview components.

Explicitly excluded from the beta:

- 3D isovists.
- Terrain viewsheds.
- Visibility graphs.
- Path visibility.
- Coverage analysis.
- Embodied visibility metrics.
- Heatmaps, export, baking, caching, and large-scene optimization.

## Architecture

The planned plugin architecture separates calculation logic from Grasshopper integration.

```text
Isovist.Core
  Geometry contracts
  Validation
  Line-of-sight solving
  2D isovist assembly
  Metrics
  Structured warnings and errors

Isovist.Grasshopper
  Component inputs and outputs
  Data-tree conversion
  Runtime messages
  Preview
  Optional bake/export behavior
```

The Core layer should not depend on Grasshopper or Rhino document state. The Wrapper layer should translate Grasshopper inputs into Core requests, call the solver once, and display or unpack the result without duplicating visibility logic.

## Design decisions

- Start with a small, usable beta instead of implementing the full 46-component roadmap at once.
- Treat Grid Observer as an observer generator, not a separate visibility solver.
- Keep Python prototypes independent from the future C# plugin runtime.
- Use method-specific result types instead of one oversized result object.
- Require every result to preserve observer IDs, source IDs, units, settings, validity, warnings, and failure reasons.
- Validate numerical and geometric behavior separately from Grasshopper preview behavior.

## Planned component families

The long-term toolkit is organized into component groups:

- Setup: Observer, Environment, Analysis Domain, Target, Settings.
- Sampling: planar, volume, surface, terrain, path, and directional sampling.
- Visibility: line of sight, 2D isovist, 3D isovist, viewshed, mesh mask, NURBS mask, and target visibility.
- Metrics: planar, spatial, boundary, surface, embodied, and height-comparison metrics.
- Graph: visibility graph construction, graph metrics, and graph queries.
- Path and coverage: path visibility, cumulative visibility, coverage, and scenario comparison.
- Data: inspect, unpack, group, and export.
- Display: preview, heatmap, legend, path profile, and bake.
- Diagnostics: validation, sampling reports, boundary checks, convergence studies, and run reports.

## Current status

Status: design and early prototype.

The repository currently contains:

- A documentation system that defines product scope, component architecture, validation, roadmap, and beta boundaries.
- A focused beta specification for the first usable Grasshopper workflow.
- Early Python/Grasshopper development files for observer, FOV, environment, and obstacle modeling.

The repository does not yet represent a completed, tested, or released Rhino/Grasshopper plugin.

## Technical stack

- Rhino / Grasshopper.
- RhinoCommon concepts and geometry types.
- Python prototype files for method exploration.
- Planned C# implementation with Core and Grasshopper Wrapper separation.
- Markdown documentation for architecture, scope, roadmap, validation, and references.

## My role

I defined the product direction, scoped the beta release, structured the component roadmap, and designed the technical architecture for a maintainable Rhino/Grasshopper visibility-analysis plugin. I also worked through the observer and sampling model so that point observers, grid-generated observers, FOV definitions, and future spatial or directional sampling methods remain separate and extensible.

## Project value

This project demonstrates:

- Spatial analysis thinking for architecture and urban design.
- Plugin architecture planning for Rhino/Grasshopper.
- Scope control for a technically ambitious computational-design tool.
- Data-contract design for testable geometry workflows.
- Translation of research methods into practical design software components.

## Suggested portfolio caption

A documentation-first Rhino/Grasshopper plugin project for observer-based visibility analysis, starting with a focused 2D isovist beta and a Core/Wrapper architecture designed for future 3D, terrain, graph, path, and embodied visibility workflows.
