# Galago Component Wiki

Select a component to see what it does and which components it connects to.
In Grasshopper, right-click a placed Galago component and choose **Online Help**
to open its section in the published Wiki.

[Published Wiki](https://nexonest.com/galago-wiki.html) | [Project page](../README.md) | [Sample files](../artifacts/Galago/samples/README.md)

## Fields of view

| Component | Purpose |
| --- | --- |
| [Single Direction FOV](../workshop/component-records/Single%20Direction%20FOV.md) | Defines one viewing ray with a direction and maximum depth. |
| [Horizontal FOV](../workshop/component-records/Horizontal%20FOV.md) | Defines a viewing sector in the horizontal plane. |
| [Cone FOV](../workshop/component-records/Cone%20FOV.md) | Defines a rotationally symmetric viewing cone around a direction. |
| [Spatial FOV](../workshop/component-records/Spatial%20FOV.md) | Defines 3D vision with separate horizontal and vertical angles or custom angular limits. |
| [Angular Map](../workshop/component-records/Angular%20Map.md) | Sets asymmetric angular limits for Spatial FOV on a flattened sphere. |
| [Sample FOV](../workshop/component-records/Sample%20FOV.md) | Samples viewing directions at a specified angular spacing. |

## Observers

| Component | Purpose |
| --- | --- |
| [Point Observer](../workshop/component-records/Point%20Observer.md) | Creates one observer from a point, eye offset and sampled FOV. |
| [Grid Observer](../workshop/component-records/Grid%20Observer.md) | Places observers on a grid inside a closed planar boundary. |
| [Path Observer](../workshop/component-records/Path%20Observer.md) | Places observers along a curve and provides a ribbon for heatmaps. |
| [Surface Observer](../workshop/component-records/Surface%20Observer.md) | Places one observer on each face of an input mesh or a mesh generated from a surface or Brep. |

## Obstacles

| Component | Purpose |
| --- | --- |
| [Building Obstacle](../workshop/component-records/Building%20Obstacle.md) | Treats building geometry as opaque to sight rays. |
| [Building Assembly](../workshop/component-records/Building%20Assembly.md) | Groups opaque building parts and transparent glazing under one obstacle ID. |
| [Tree Obstacle](../workshop/component-records/Tree%20Obstacle.md) | Defines tree geometry with optional crown porosity that allows some rays through. |

## Scene and solvers

| Component | Purpose |
| --- | --- |
| [Scene](../workshop/component-records/Scene.md) | Validates observers and obstacles and saves the scene as JSON when Write is enabled. |
| [Scene Options](../workshop/component-records/Scene%20Options.md) | Sets observer clearance from obstacles and grid boundaries. |
| [Solver Options](../workshop/component-records/Solver%20Options.md) | Sets intersection tolerance and optional 2D boundary refinement. |
| [Line of Sight](../workshop/component-records/Line%20of%20Sight.md) | Traces one viewing direction per observer in a scene to the first blocking hit or view depth. |
| [Quick Line of Sight](../workshop/component-records/Quick%20Line%20of%20Sight.md) | Traces sight rays directly from eye points and obstacles using a shared direction. |
| [Isovist 2D](../workshop/component-records/Isovist%202D.md) | Builds sampled horizontal visibility boundaries from a scene. |
| [Quick Isovist 2D](../workshop/component-records/Quick%20Isovist%202D.md) | Builds full-turn horizontal visibility boundaries directly from eye points and obstacles. |
| [Isovist 3D](../workshop/component-records/Isovist%203D.md) | Builds a sampled visibility mesh from each observer's spatial or cone FOV. |
| [Quick Isovist 3D](../workshop/component-records/Quick%20Isovist%203D.md) | Builds full-sphere visibility meshes directly from eye points and obstacles. |
| [Visibility Graph](../workshop/component-records/Visibility%20Graph.md) | Connects observers in a scene by direct visibility, with an optional directed mode. |
| [Quick Visibility Graph](../workshop/component-records/Quick%20Visibility%20Graph.md) | Builds an undirected visibility graph directly from a grid boundary and obstacles. |

## Results

| Component | Purpose |
| --- | --- |
| [Apply Filter](../workshop/component-records/Apply%20Filter.md) | Filters Result Geometry and Result Metrics by hit class, obstacle ID or observer ID. |
| [Result Geometry](../workshop/component-records/Result%20Geometry.md) | Extracts rays, hit points, isovist boundaries or meshes, and graph geometry from results. |
| [Result Metrics](../workshop/component-records/Result%20Metrics.md) | Reads one visibility metric per observer and prepares Metric Data for Heatmap. |
| [Select Metric](../workshop/component-records/Select%20Metric.md) | Shows a dropdown of metrics supported by the connected Results. |
| [Heatmap](../workshop/component-records/Heatmap.md) | Colors observer cells from Metric Data using a shared scale. |
| [Heatmap Style](../workshop/component-records/Heatmap%20Style.md) | Sets the palette, value range and legend settings for Heatmap. |
| [Deconstruct Heatmap](../workshop/component-records/Deconstruct%20Heatmap.md) | Extracts stored cell values, colors, exclusions and legend data from a heatmap. |

## Utilities

| Component | Purpose |
| --- | --- |
| [Preview](../workshop/component-records/Preview.md) | Shows viewing geometry for an FOV, sampled FOV, observer source or scene. |
| [Preview Scene](../workshop/component-records/Preview%20Scene.md) | Colors opaque, transparent and plant geometry by its visibility behavior. |
| [Inspect Observers](../workshop/component-records/Inspect%20Observers.md) | Reports observer IDs, eye points, sampling and scene exclusions. |
| [Inspect Results](../workshop/component-records/Inspect%20Results.md) | Reports stored solve status, invalid observers and exclusions. |
| [Read JSON](../workshop/component-records/Read%20JSON.md) | Rebuilds and validates a scene from saved JSON or pasted scene JSON text. |
| [Open Directory](../workshop/component-records/Open%20Directory.md) | Opens the connected folder in Windows Explorer when clicked. |
| [Galago HUB](../workshop/component-records/Galago%20HUB.md) | Opens the project page, component Wiki and sample files from the Grasshopper canvas. |
