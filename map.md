# Project Map

## Architecture

- `src/Galago.Core/` contains the RhinoCommon-based visibility solver, observer
  and obstacle models, results, metrics and heatmap generation.
- `src/Galago.Grasshopper/` wraps Core for Grasshopper. Generic inputs are
  unwrapped by `GrasshopperValue` before Core validation. Single-type ports use
  typed parameters and goo. Inputs that accept multiple domain types are generic.
- `Galago.sln` builds the wrapper with Core compiled into the same assembly.
  The Core project can also be built on its own.
- `artifacts/Galago/Galago.gha` is the generated Grasshopper plugin.
  The checked-in sample definitions live alongside it in `samples/`.
  The build copies the MIT `LICENSE` and includes the samples in custom package locations.
- `icons/` holds the plugin icons. The assembly, ribbon tab and Galago HUB share `galago.png`.
- `docs/00-Start.md` indexes design notes and the bibliography.
  `docs/Component-Guide.md` indexes the source component notes. Galago HUB links
  to the NexoNest Galago overview and component Wiki.
  **Online Help** on a placed component opens its Wiki section. Keep the published
  section IDs in `Components/ComponentWiki.cs` stable across component renames.
  The public Grasshopper definitions live in `artifacts/Galago/samples/` on GitHub's `main` branch.
  Galago HUB opens the local sample folder, downloads selected definitions to a
  user-selected path, and offers missing definitions for download after a check. A read-only
  installation uses the user's local app data for new downloads.
  The refresh button animates during the check. Progress, results and the explicit download
  action appear on the Hub below **Sample Files**.
  The latest successful list is shared across Hub components for the Rhino session.

## Component source folders

`src/Galago.Grasshopper/Components/` follows the toolbar groups with `Fov/`,
`Observers/`, `Obstacles/`, `Solve/`, `Results/` and `Utilities/`.
The shared `GalagoComponent.cs` stays at the root of `Components/`.

## Grasshopper toolbar

- **0 FOV**: Single Direction FOV, Horizontal FOV, Cone FOV, Spatial FOV,
  Angular Map and Sample FOV.
- **1 Observer**: Point Observer, Grid Observer, Path Observer and Surface Observer.
- **2 Obstacle**: Building Obstacle, Building Assembly and Tree Obstacle.
- **3 Solve**: Scene, Scene Options, Solver Options, and the regular
  and Quick versions of Line of Sight, Isovist 2D, Isovist 3D and Visibility Graph.
- **4 Results**: geometry, metrics and heatmaps.
- **Utilities**: Preview, Preview Scene, Read JSON, Open Directory, observer and result inspection, and Galago Hub.

Custom parameters are hidden from the toolbar and remain available as typed
component ports.

Connect a native Grasshopper Boolean Toggle or a Boolean study control to Run.
Run defaults to False. In Study mode, each Grasshopper solution with Run True
evaluates the current inputs synchronously. A successful evaluation publishes its own Results.
Status (text item) is Off, Solved, Partial, or Failed. Only Solved publishes
Results and can publish Folder. Run ID (text item) identifies each attempt,
including Partial and Failed, and is empty for Off. Successful results carry
the same ID in Inspect Results, the manifest and the simulation log. Record
Status and Run ID alongside a study's scenario inputs.
Line of Sight, Isovist 2D, Isovist 3D and Visibility Graph run in short
host-thread batches by default on the canvas, including with Options
disconnected. Set Interactive to False in Solver Options for Study mode.
Status is Running and Results is empty while work remains. The final status
and output share the original Run ID. Turning off Run or changing inputs
discards pending work. Quick and headless workflows complete in one solution.

Replace the retired Galago Run Toggle in older definitions with a Grasshopper
Boolean Toggle and reconnect its recipients. Existing Results and Folder wires
use their original port indices. Check that True produces Results, False
clears them, and a run with a missing Scene reports Failed with a new Run ID.

Use short port nicknames on the canvas and descriptive full names for the
Full Names display and tooltips. For example, View Direction displays as
`View Dir` and Sampled FOV displays as `Sampled` at both ends of the wire.

FOV definitions start with View Direction and View Depth, followed by
type-specific controls. Observers start with source geometry, Eye Offset Z
and Sampled FOV, then sampling controls and ID. Every observer generator
outputs Observer for the shared Scene. Obstacles take geometry and
type-specific controls before Obstacle ID. Quick solvers put the observation
source and obstacles first. Solver outputs are Results, Folder, Status and Run ID.
Keep labels distinct within each input or output list. Grasshopper restores
saved nicknames when it opens an existing definition.

Path Observer samples the centers of equal-length curve segments. Station
Spacing controls the maximum segment length. Ribbon Width controls the
display width independently. Follow Path aligns directional fields of view
with the tangent, using its XY projection for horizontal FOVs. Surface
Observer meshes a Surface or Brep using Grid Spacing as its target maximum
edge length. Each mesh face has one eye. An existing mesh uses its input
faces. Both provide cells to Result Metrics and Heatmap by observer ID.
Heatmap uses the same eye-level offset and respects filtered and excluded
observers. Path distances are recorded in the results manifest.
Scene JSON v3 preserves both sources and reads existing v1 and v2 scenes.

The [beta scope](docs/11-Beta.md) includes all implemented workflows, including
Isovist 3D and Visibility Graph. The [version 1 plan](docs/01-Product.md) adds
agent movement after beta.

## Visibility workflow

`FOV -> Sample FOV -> Sampled FOV -> Observer -> Scene -> Solver`

The [visibility vocabulary](docs/13-Visibility-Vocabulary.md) defines the
data contracts, terminology and checks for this workflow.

- FOV holds angular coverage, viewing orientation and view depth. Sample FOV
  stores the sampled directions with the FOV. Point Observer and Grid Observer
  take Sampled FOV and use each eye position as the ray origin.
- Angular Map outputs Angular Limits for Spatial FOV. The four limits
  substitute for the symmetric opening angles when connected.
- Preview shows the FOV Boundary at world origin for raw FOV input. Sampled
  FOV adds Sampled Rays. Observer sources preview from each eye with matching
  branch paths. The Rhino viewport adds arrowheads at visible ray tips, sized
  by projected ray length and nearby tips. Crowded tips share the available
  screen space while the Rays output still contains every sampled line.
  Line of Sight and Isovist 2D use those same directions.
- Solver Options starts with only an output. Connecting Isovist, Line of
  Sight or Visibility Graph adds Intersection Tolerance and Focus on Run. Isovist 2D also
  exposes Refine Boundary, Chord Error and Angular Threshold. Chord Error and
  Angular Threshold apply only while refinement is enabled. Shared options
  expose the union across connected solvers and keep previously wired inputs.
  Visibility Graph adds Directed and optional View Depth.
  Regular solvers with a panel also expose Interactive, an optional Boolean item
  that defaults to True. It applies to runs on the active canvas.
- Quick solvers use the standard Grasshopper component and skip panel calculations.
- Isovist 2D summarizes scene sources across branches as Point, Points, Grid,
  Grids or Mixed even with Run off. Symbols indicate type only, independent of results.
  Line of Sight and Isovist 3D show the first valid observer projection and ID.
- Scene solvers report state, solved observer count, traced ray count and elapsed solve
  time on their Grasshopper capsule. Their first output, Results, connects to
  Result Geometry for boundaries, traced rays and points.
  While solving they repaint the capsule with the current stage, completed
  observers, base-ray percentage, elapsed time and an estimated time for base
  rays when enough work has been measured. The capsule shows Loading results
  during result publication through the end of the Grasshopper solution, and
  Saving results during an optional export. Repaints run on the host thread
  between batches of tracing, refinement probes, and boundary assembly. An
  activity animation moves on these repaints. Individual native geometry operations
  and final export and downstream publication run on the host thread.
- Visibility Graph uses the same Scene, Options and Run ports and panel as
  the regular isovist solvers. A schematic graph lights up along its edges
  during pair checks. The Interactive panel repaints between batches; export and
  final downstream publication run in the Grasshopper solution.
  The panel shows candidate pairs
  checked, elapsed time and an estimated time remaining for pair checks.
  Completed results show node and edge counts. Directed
  mode uses each source FOV and depth. Undirected mode uses mutual line of sight. Optional graph
  View Depth limits both modes. Quick Visibility Graph builds a centered
  observer grid from Boundary and emits an undirected graph. Both support
  Results and Folder. Result Geometry exposes graph eyes, edges and target
  IDs. Result Metrics and Heatmap share graph node IDs and grids. Graph
  folders contain edges.csv and node connectivity in metrics.csv.
- Result Geometry exposes Merged Boundaries as a curve list. It computes the
  union when the port is wired or Preview Merged Boundaries is enabled in the
  component menu. Enable that option to restore unwired merged preview in an
  older definition. It unions valid
  2D footprints at each distinct eye elevation using the active model
  tolerance. Separate regions and interior holes retain their own closed loops.
  Result Geometry selects output ports by result family between solutions.
  Line of Sight shows ray outputs, Isovist 2D adds boundaries, Isovist 3D
  adds meshes, and Visibility Graph shows nodes, edges and target IDs.
  Mixed inputs show the union. Wired ports remain and are empty for
  incompatible results.
- Apply Filter builds one optional Filter for Result Geometry and Result
  Metrics. Hit Classes accepts Opaque, Transparent and Plant. Obstacle IDs
  and Observer IDs match exact IDs. Values are alternatives within one list
  and conditions combine across lists. Visibility Graph accepts Observer IDs.
  Graph geometry shows links with both endpoints selected; metrics report
  the selected rows of the solved graph. Graph metrics evaluate only the
  selected nodes, using the full graph for their neighborhoods. Clustering
  counts existing links within each neighborhood using sparse lookups or a
  bounded bitset for dense graphs. Mean Depth and Visual Integration share
  the exact shortest-path hop totals. Computed totals, clustering values and
  reciprocal degrees for Visual Control are kept in the current graph result
  and reused across selections. Saved graphs reload from the manifest and
  edges CSV. The reader streams canonical edges and uses the general CSV parser
  for escaped records. Metric computations are deferred until requested.
- With a contact filter, Automatic chooses Contact Ratio. It counts base rays
  reaching at least one matching contact and divides by all base rays. Distance
  metrics use the nearest matching contact on each selected ray. Area and
  Volume describe the original isovist of each selected observer. Heatmap
  receives the same values and grids restricted to the selected observer IDs.
- Scene rejects duplicate observer and grid IDs. Each solver stores
  blocked cell indices by grid ID in its own Results. A shared grid stays
  unchanged when another solver runs with different obstacles.
- Normal solvers read Scene. Quick solvers construct observers and
  obstacles from eye points and raw geometry. Quick Line of Sight uses a shared
  direction, Quick Isovist 2D samples a full horizontal turn, and Quick Isovist 3D
  samples a full sphere.
- Building Obstacle, Tree Obstacle, quick solvers and saved scenes share the
  Core obstacle contract. Valid Breps, meshes, surfaces and extrusions can be
  open or closed. Obstacle components report invalid or unsupported geometry at
  the input. Quick line-of-sight and isovist solvers warn when they skip an
  unsupported type.
- All six solvers accept optional Solver Options and have an independent Run.
  Refine Boundary, Chord Error and Angular Threshold apply to Isovist 2D only.
- The spatial solver uses sampled endpoints to construct a closed mesh and
  reports an approximate volume. Read the mesh through Result Geometry and
  the volume through Result Metrics.
- Result Metrics reads Results, Metric (text, Automatic) and optional Reference
  Direction (vector), all items. Select Metric is a standalone native Grasshopper
  Value List. Connect it directly to Metric. Its menu follows the available
  result families and shows the shared metrics across multiple branches or
  destinations. It keeps a valid selection and otherwise uses Automatic.
  Drift Angle appears when the connected metrics component has a valid XY reference.
  A Panel can supply a metric key or label instead. Automatic chooses
  Mean Distance for line of sight, Area for 2D, Volume for 3D and Connectivity
  for Visibility Graph. A metric
  unsupported by the solver warns and produces no output. Drift Angle returns
  degrees and requires a nonzero XY reference. Missing or invalid references
  warn and suppress output only for that metric. Metric Data is an item for Heatmap.
  Values and Observer IDs are aligned lists. Missing Value Observer IDs identifies
  unavailable values. Use Inspect Results for statuses.
- Results retain grid IDs, ordered cells, corner geometry, one center Observer ID per
  cell, and excluded IDs. The eye is offset vertically from the cell center. Metric
  Data carries these alongside the numeric lookup. No disk access is needed.
- Heatmap takes Metric Data and optional Style (items). One Heatmap and Mesh
  branch per grid share the visible-cell domain of the same result. Point-only
  inputs provide values but no grid. Deconstruct Heatmap exposes the grid ID,
  cell colors, values, indices, excluded and missing indices, range and legend.
  Grid Preview and Heatmap mesh corners are raised using the same Eye Offset Z
  as the observer. The Legend geometry tree has one branch per result with
  color swatches and text dots. Heatmap Style sets the color domain, palette,
  steps, optional legend plane and optional swatch height.
  Optional Min and Max override the corresponding Color Range limits. Any
  unpinned endpoint uses the data range. Step sets the numeric spacing between
  legend samples and includes the endpoints. Round Precision defaults to four
  decimals and applies to display labels.
- Scene checks eyes at a contact tolerance of 0.001 model units.
  A standalone point inside or on an obstacle is an error. For grid inputs,
  grid samples are excluded for contact and optional clearance violations.
  Inspect Observers summarizes exclusions by reason. The simulation log
  lists each excluded ID under its reason.
  Solver Options does not change validation. Cells touching excluded observers
  are blocked. Unexpected missing observer values produce a separate warning.
- Inspect Observers and Inspect Results expose diagnostics. Galago Hub provides
  project and component documentation links and access to local sample files.

## Optical obstacles

Building Assembly takes optional opaque and transparent geometry lists with at
least one part, plus an optional ID. It emits one typed Obstacle. Tree Obstacle
appends optional Porosity as a percentage (0 by default, or 5–95). Scene
validation uses the actual parts and their physical clearance. Sight rays
cross glazing and use a repeatable, order-independent sample per sight line
and tree ID at a porous crown. Use distinct tree IDs for independent samples.
Isovist 2D skips adaptive refinement at porous contacts. Visibility Graph
applies the same optical rule to each link.

Preview Scene reads one typed Scene. Its clickable legend controls Opaque,
Transparent, Plant, Observer and Ray layers independently. Observers mark
included eye positions. Rays depict sampled directions to View Depth before
tracing and are off by default. Layer choices are saved in the definition.
Result Metrics exposes Building Blockage Ratio and Tree Blockage Ratio as the
share of all base rays stopped by each type. Both feed Heatmap. Ray exports
append ordered passages, and metric exports append the two ratios. Scene JSON
v2 preserves assemblies and porosity. The reader also supports v1.
Result Geometry appends Opaque Hit Points, Transparent Hit Points and Plant Hit
Points as point trees grouped by observer. Transparent contacts are recorded
before the ray ends. Plant points include both passages and stops. The existing
Hit Points and Obstacle Hit? outputs describe ray stops.

## Observer clearance

- Connect Scene Options to the optional sixth input of Scene.
  Both clearances are finite nonnegative numbers in model units (item,
  default zero). A missing connection retains the original contact checks.
- Obstacle Clearance tests 3D eye-to-surface distance. Boundary Clearance
  tests distance to the grid curve translated by Eye Offset Z. Exclude only
  distances strictly below the requested clearance. Contact within 0.001
  model units still counts as blocked. Obstacle Clearance applies to both observer types.
  A standalone eye below clearance but outside contact tolerance stays
  active. Scene and Read JSON warn with both IDs and distances.
  The simulation log records these warnings. A grid eye is excluded. Boundary Clearance is grid-only.
- Each excluded ID has one reason, in order of precedence: obstacle contact,
  obstacle clearance, boundary clearance. The source grid remains intact.
  Scene previews and heatmaps use the filtered IDs. Files store both settings
  and Read JSON reapplies them. Files without sceneOptions use zero clearance.

## Scene files and preview

- Grid Observer and Point Observer each return one typed item. Preview receives
  one generic Source. It adapts the geometry outputs between solutions, keeping
  wired ports empty when the current source has no matching data.
- Scene accepts Observer Sources and optional Obstacles as lists.
  Scene Name (text, Unknown), Path (text, current user Documents/Galago) and
  Write (Boolean, false) are items. A blank name or path uses its default.
  With Write off or unconnected, Scene warns and returns before
  validation, file access or Scene output. Read JSON remains independent.
  Each valid recompute with Write enabled replaces the matching Galago
  scene.json in the named subfolder using a temporary file. Use distinct names
  across branches to retain separate scenes. Writing is independent of Run.
  Folder returns the absolute scene directory only after a successful write.
  Connect Folder to Open Directory. The card displays the resolved path and
  enables Open when one existing folder is available. Empty branches and repeated
  copies of that path are ignored. Click Open to browse it in Windows Explorer.
- The Grasshopper Scenes folder owns file access and versioned Galago.Scene
  JSON. It stores Rhino geometry, original sources, IDs, sampled FOV settings
  in radians and model units. It excludes results and solver options.
- Read JSON accepts scene JSON text or an absolute path to the project folder,
  solver folder, scene.json or results.json. A solver folder carries an independent
  scene.json for the run, including Quick exports. Reading results.json uses that
  adjacent snapshot. A missing snapshot never falls back to a later project scene.
  In the normal Results/<dataset> layout the project remains the output root.
  A detached solver folder can be read independently.
  Recompute to reload. It rebuilds and validates sources in their original
  order. Invalid files or mismatched units produce errors. Use the resulting
  Scene directly with Preview, Inspect Observers or a matching scene solver.

## Simulation diagnostics

- Grasshopper runtime messages carry individual warnings and errors. The
  solver reports every distinct warning. Inspect Observers and Inspect
  Results no longer expose warning text ports.
- Inspect Results returns invalid eyes and excluded grid eyes as point lists
  aligned with the corresponding ID lists. Invalid Rays uses one tree branch
  per invalid ID in list order. No visibility queries are repeated.
- The wrapper remembers the directory and units after saving or opening a
  scene file. On Run, each solver appends simulation.log under its own
  Results/<dataset> folder, keyed by solver instance and iteration,
  and replaces metrics.csv, rays.csv, scene.json and results.json after a successful solve. Quick
  solvers accept an optional final Path (absolute project directory, text item).
  Leave it blank for memory-only runs. Raw pasted JSON has no directory.
  Folder is the second output (text item) and points to the dataset after
  successful publication. Errors saving the dataset leave Results available.
  Use separate project folders for branches or runs that must be retained.
  CSV rows use observer IDs, invariant decimals and empty fields for missing
  values. Drift in the CSV is measured in degrees from world X. The manifest
  stores options, units, observer geometry, grids, exclusions and CSV names.
  A warning records a nonfatal issue. Error records rejected runs. Severe
  error records unexpected exceptions with a stack trace and appears as an
  error in Grasshopper. Failure to append reports a runtime warning.
- Observer diagnostics include the eye, tolerance, ray and vertex counts,
  shortest endpoint, distance range, hit counts and obstacle IDs. Missing
  curves, insufficient vertices, failed area computation, nonfinite area
  and area below the tolerance threshold are reported separately.

## Updating older definitions

- Replace an older Visibility Graph component and reconnect Scene and Run by
  name. Move Directed, View Depth and Intersection Tolerance to Solver Options
  and connect its Options output. Compare the node and edge counts for the same
  Scene and settings.

- Grid Observer was displayed as Observer Grid in earlier builds. Surface
  Observer also accepts existing mesh inputs. If updating a definition made
  before the port order was standardized, reinsert the affected FOV,
  Observer, Tree Obstacle and Quick Visibility Graph components and reconnect
  by port name. Check angle units, eye offset, spacing and porosity before solving.

- Replace both Inspect components and reconnect by port name. Remove any
  old wires to Warnings. Read the component messages on the canvas instead.

- Inspect Observers exposes Eye Points as its only point output. Reconnect
  downstream wires by name after removing Base Points. Scene checks each eye
  after applying Eye Offset Z, regardless of the location of the base point.

- Replace legacy multi-output observer grids in existing definitions and reconnect the single
  output. Use Preview for Grid Mesh and Sampled Rays. Inspect Observers
  supplies coordinates and IDs. Scene now uses Scene Name at the
  previous ID position. Review Path and Write before enabling writes.

- Replace the old multi-output Result Metrics and embedded Select Metric
  instances. Add one Result Metrics per desired metric, connect Select Metric
  to Metric and reconnect Reference Direction to the third input when required.
  Reconnect numeric wires to Values and use Volume for former Isovist Volumes.
  Wire Metric Data and optional Style to Heatmap.
- Move former Tolerance and Refine wires to Solver Options. Connect Options
  to the solver and keep execution wired to Run.

- Route solver Results through Result Geometry to reconnect geometry wires
  from former solver outputs. Its rays and points are grouped by observer.

- Building and Tree Obstacle expose one Obstacle output. Reconnect any former
  Geometry output consumers to the original geometry. Remove any wire to the
  retired Grid Clearance port on Scene.

- Insert Sample FOV between each field-of-view component and Observer. Move any
  Horizontal POV spacing wire to Sample FOV and match its angle unit setting.
  Check Horizontal FOV input wires after removing the former spacing port.
- Use Angular Limits from Angular Map on Spatial FOV. The output
  formerly labeled Mask occupies the same output position.
- Replace removed preview controls with Preview's Source input. Use
  Inspect Observers if an older definition needs the Eye Points output.
- Reconnect Heatmap Style to Heatmap's Style port. For fixed color limits,
  connect a domain to Color Range on Heatmap Style.

## Verification and next work

After a Release build, run `tests/Test-FovSampling.ps1`, `tests/Test-HorizontalBoundaryRefinement.ps1`,
`tests/Test-SpatialBoundaryTopology.ps1`,
`tests/Test-GridMetricData.ps1`, `tests/Test-HeatmapStyle.ps1`, `tests/Test-SceneValidation.ps1` `tests/Test-SolverPanels.ps1`, `tests/Test-ResultWorkflow.ps1`, `tests/Test-SceneJson.ps1` and `tests/Test-Preview.ps1` in PowerShell 7.
Use `docs/08-Validation.md` for Rhino/Grasshopper checks.

Verify package loading, tab icons and native intersections in Rhino. For a
Rhino test, compare grid observers inside, on and above a box with Brep and mesh
obstacles. Check exclusions, blocked cells and heatmap alignment by observer ID.
The 2D solvers can locally refine hit-adjacent intervals to the configured angular threshold.
Coarse miss/miss intervals can still hide narrow features. Geometry-guided
event insertion and reusable obstacle sections remain planned.
