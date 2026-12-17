# Galago

Galago is a visibility analysis plugin for Grasshopper in Rhino 8 on Windows.
Use it to study what can be seen from a point, how visibility changes along
a route, or how sightlines connect across an architectural space.

## Download and installation

**Galago is in development and has yet to be published.** The public release
will be available exclusively through Food4Rhino. Download and installation
instructions will appear on the Food4Rhino listing when the plugin is released.

**Requirements** — Rhino 8 for Windows with Grasshopper.

## What you can analyze

| Analysis | What it shows |
| --- | --- |
| Line of Sight | The first blocking obstacle along a viewing direction, or the end of the ray at the specified view depth. |
| Isovist 2D | A sampled horizontal boundary of the visible area from an observer. |
| Isovist 3D | A sampled mesh of the visible volume from an observer. |
| Visibility Graph | Direct visibility connections between observers, with metrics such as connectivity and mean depth. |

Place observers at individual points, across a planar grid, along a curve, or
over a surface. Fields of view define where each observer looks. The scene
can include opaque building parts, transparent glazing, and porous tree crowns.

## Grasshopper workflow

1. **Set up observers.** Define a field of view, connect it to Sample FOV, and
   use it with Point Observer, Grid Observer, Path Observer, or Surface Observer.
2. **Build the scene.** Connect the observers and obstacles to Visibility Scene.
   Set Write to True to build and save the scene. Use Preview Scene to check
   the obstacle classes before solving.
3. **Run an analysis.** Connect the scene to Line of Sight, Isovist 2D,
   Isovist 3D, or Visibility Graph, then enable Run. Quick solvers offer a
   shorter setup for common cases.
4. **Read the results.** Use Result Geometry for rays, boundaries, or graph
   edges, and Result Metrics for quantitative comparison. Connect Metric Data
   to Heatmap to color a grid, a path ribbon, or a surface mesh.

Apply Filter lets you focus on selected observers or obstacle contacts while
working with the same solved results. Saved runs can export metrics and ray or
graph data as CSV alongside a JSON scene snapshot.

## Documentation

- [Documentation index](docs/00-Start.md)
- [Visibility terminology and workflow](docs/13-Visibility-Vocabulary.md)
- [Validation cases](docs/08-Validation.md)
- [Project map](map.md)
