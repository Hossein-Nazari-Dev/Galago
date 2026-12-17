---
tags:
  - workshop
  - galago
---

# Galago Components

[Workshop home](README.md)

The groups and names follow the [Grasshopper component source](../src/Galago.Grasshopper/Components/). Each image is the icon currently assigned in code. **Needs dedicated icon** marks a component using a borrowed or fallback image. The Galago HUB keeps the plugin logo.

## 0 FOV

| Component | Description | Icon |
|---|---|---|
| Single Direction FOV | Defines one viewing ray with a direction and maximum depth. | ![Single Direction FOV](../icons/fov_1d.png) |
| Horizontal FOV | Defines a viewing sector in the horizontal plane. | ![Horizontal FOV](../icons/fov_2d.png) |
| Cone FOV | Defines a rotationally symmetric viewing cone around a direction. | ![Cone FOV](../icons/3d_fov.png) |
| Spatial FOV | Defines 3D vision with separate horizontal and vertical angles or custom angular limits. | ![Current Spatial FOV icon](../icons/fov_2d.png) **Needs dedicated icon** |
| Angular Map | Sets asymmetric angular limits for Spatial FOV on a flattened sphere. | ![Current Angular Map icon](../icons/param_observergrid.png) **Needs dedicated icon** |
| Sample FOV | Samples viewing directions at a specified angular spacing. | ![Current Sample FOV icon](../icons/param_fov.png) **Needs dedicated icon** |

## 1 Observer

| Component | Description | Icon |
|---|---|---|
| Point Observer | Creates one observer from a point, eye offset and sampled FOV. | ![Point Observer](../icons/point_observer.png) |
| Grid Observer | Places observers on a grid inside a closed planar boundary. | ![Grid Observer](../icons/grid_observer.png) |
| Path Observer | Places observers along a curve and provides a ribbon for heatmaps. | ![Current Path Observer icon](../icons/grid_observer.png) **Needs dedicated icon** |
| Surface Observer | Places one observer on each face of an input mesh or a mesh generated from a surface or Brep. | ![Current Surface Observer icon](../icons/grid_observer.png) **Needs dedicated icon** |

## 2 Obstacle

| Component | Description | Icon |
|---|---|---|
| Building Obstacle | Treats building geometry as opaque to sight rays. | ![Building Obstacle](../icons/building_obstacle.png) |
| Building Assembly | Groups opaque building parts and transparent glazing under one obstacle ID. | ![Current Building Assembly icon](../icons/building_obstacle.png) **Needs dedicated icon** |
| Tree Obstacle | Defines tree geometry with optional crown porosity that allows some rays through. | ![Tree Obstacle](../icons/tree_obstacle.png) |

## 3 Solve

| Component | Description | Icon |
|---|---|---|
| Visibility Scene | Validates observers and obstacles and saves the scene as JSON when Write is enabled. | ![Visibility Scene](../icons/environment.png) |
| Scene Options | Sets observer clearance from obstacles and grid boundaries. | ![Current Scene Options icon](../icons/param_scene.png) **Needs dedicated icon** |
| Solver Options | Sets intersection tolerance and optional 2D boundary refinement. | ![Current Solver Options icon](../icons/param_scene.png) **Needs dedicated icon** |
| Line of Sight | Traces one viewing direction per observer in a scene to the first blocking hit or view depth. | ![Current Line of Sight icon](../icons/fov_1d.png) **Needs dedicated icon** |
| Quick Line of Sight | Traces sight rays directly from eye points and obstacles using a shared direction. | ![Current Quick Line of Sight icon](../icons/fov_1d.png) **Needs dedicated icon** |
| Isovist 2D | Builds sampled horizontal visibility boundaries from a scene. | ![Isovist 2D](../icons/isovist_2d_solver.png) |
| Quick Isovist 2D | Builds full-turn horizontal visibility boundaries directly from eye points and obstacles. | ![Quick Isovist 2D](../icons/isovist_2d_compact.png) |
| Isovist 3D | Builds a sampled visibility mesh from each observer's spatial or cone FOV. | ![Current Isovist 3D icon](../icons/3d_fov.png) **Needs dedicated icon** |
| Quick Isovist 3D | Builds full-sphere visibility meshes directly from eye points and obstacles. | ![Current Quick Isovist 3D icon](../icons/3d_fov.png) **Needs dedicated icon** |
| Visibility Graph | Connects observers in a scene by direct visibility, with an optional directed mode. | ![Current Visibility Graph icon](../icons/isovist_2d_solver.png) **Needs dedicated icon** |
| Quick Visibility Graph | Builds an undirected visibility graph directly from a grid boundary and obstacles. | ![Current Quick Visibility Graph icon](../icons/isovist_2d_compact.png) **Needs dedicated icon** |

## 4 Results

| Component | Description | Icon |
|---|---|---|
| Apply Filter | Filters Result Geometry and Result Metrics by hit class, obstacle ID or observer ID. | ![Current Apply Filter icon](../icons/param_results.png) **Needs dedicated icon** |
| Result Geometry | Extracts rays, hit points, isovist boundaries or meshes, and graph geometry from results. | ![Result Geometry](../icons/read_isovist_geometry.png) |
| Result Metrics | Reads one visibility metric per observer and prepares Metric Data for Heatmap. | ![Result Metrics](../icons/read_isovist_result.png) |
| Select Metric | Provides a dropdown of supported metric names for Result Metrics. | ![Select Metric](../icons/grid_metrics.png) |
| Heatmap | Colors observer cells from Metric Data using a shared scale. | ![Heatmap](../icons/heatmap.png) |
| Heatmap Style | Sets the palette, value range and legend settings for Heatmap. | ![Current Heatmap Style icon](../icons/heatmap.png) **Needs dedicated icon** |
| Deconstruct Heatmap | Extracts stored cell values, colors, exclusions and legend data from a heatmap. | ![Current Deconstruct Heatmap icon](../icons/param_heatmap.png) **Needs dedicated icon** |

## Utilities

| Component | Description | Icon |
|---|---|---|
| Preview | Shows viewing geometry for an FOV, sampled FOV, observer source or scene. | ![Current Preview icon](../icons/fov_2d.png) **Needs dedicated icon** |
| Preview Scene | Colors opaque, transparent and plant geometry by its visibility behavior. | ![Current Preview Scene icon](../icons/environment.png) **Needs dedicated icon** |
| Inspect Observers | Reports observer IDs, eye points, sampling and scene exclusions. | ![Current Inspect Observers icon](../icons/point_observer.png) **Needs dedicated icon** |
| Inspect Results | Reports stored solve status, invalid observers and exclusions. | ![Current Inspect Results icon](../icons/read_isovist_result.png) **Needs dedicated icon** |
| Read JSON | Rebuilds and validates a scene from saved JSON or pasted scene JSON text. | ![Current Read JSON icon](../icons/param_scene.png) **Needs dedicated icon** |
| Open Directory | Opens the connected folder in Windows Explorer when clicked. | ![Current Open Directory icon](../icons/galago.png) **Needs dedicated icon** |
| Galago HUB | Opens the Galago project page from the Grasshopper canvas. | ![Galago HUB](../icons/galago.png) |
