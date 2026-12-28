# Galago contributor instructions

Galago is a C# plugin for Grasshopper in Rhino 8 on Windows. The current beta
targets .NET 8 and provides line-of-sight and sampled horizontal 2D isovists.

## Working approach

- Inspect the implementation, tests, and `map.md` before proposing a change.
  Challenge weak assumptions and distinguish observed behavior, assumptions,
  and recommendations. Ask precise questions when missing facts affect the design.
- Prefer the simplest design that meets the requirements. Explain material
  trade-offs in correctness, maintainability, runtime cost, and compatibility.
  Keep code, comments, examples, documentation, and replies clear and concise.
- For a component change, record the current behavior, requested change,
  affected components, and observable acceptance cases. For a breaking change,
  include a migration and a way to verify existing Grasshopper definitions.
- When a change explicitly replaces or removes a feature, delete the retired
  implementation, unused assets and generated duplicates. Remove its registrations
  and update references. Keep compatibility code only when expressly requested.
- Update `map.md` whenever architectural boundaries, build paths, or supported
  workflows change. Use `docs/` for lasting design and verification details.

## Architecture and packaging

- Keep geometry, sampling, solvers, result models, metrics, and heatmap
  computation in `src/Galago.Core/`. Core may use RhinoCommon. Pass geometry,
  units, tolerance, and other settings explicitly at the appropriate boundary.
  Keep Grasshopper, UI, active-document state, and external I/O out of Core.
- Keep parameter registration, `IGH_Goo` conversion, runtime messages, preview,
  and host actions in `src/Galago.Grasshopper/`. Reuse Core for both compact
  and advanced workflows. Keep new implementation in C#.
- Maintain the single installable `artifacts/Galago/Galago.gha`. Core builds
  independently and its source is compiled into the plugin. Keep Rhino and
  Grasshopper assemblies host-provided. Embed icons from
  `icons/` and keep generated output and local editor state out of Git.

## Grasshopper component contracts

- Specify each port's order, type, `Item`/`List`/`Tree` access, optionality,
  default, units, and empty or invalid behavior. Preserve assembly and component
  GUIDs, existing port order, access, default behavior, and tree paths unless
  the feature explicitly calls for a compatible migration.
- Put the primary data output first in new components. Match port names across
  direct connections and name multi-type inputs by their role. Name compatible
  destinations in tooltips. Keep geometric previews distinct from domain objects.
- Every observer generator exposes an output named Observer. Use one
  Scene for all scene-based solvers. A regular solver uses Scene, Options and
  Run, with the shared canvas panel. Its Quick counterpart takes geometry
  directly and uses the standard Grasshopper capsule.
- Treat user-chosen port names and nicknames in the source as intentional.
  Preserve them unless the user asks for that specific change. Use View Depth for
  viewing distance and View Direction for the viewing axis. Keep angle units
  out of port names.
- Use typed ports when they clarify a stable Galago data contract. Keep custom
  Grasshopper parameters and goo in the wrapper. Verify old wires and supported
  generic conversions when migrating existing ports.
- Unwrap generic inputs with `GrasshopperValue.Unwrap` at the wrapper boundary.
  When changing that helper, cover nulls, nested wrappers, and cycles. Report
  actionable Grasshopper errors or warnings for invalid or partial results.
- Reserve a `Run` input for solvers and other expensive processing. Keep
  established defaults and verify disabled, invalid, and repeated solves.
  Preview and display changes should reuse available results.
- Preserve observer IDs through results, metrics, and heatmaps. Join by ID.
  Keep excluded observers, unexpectedly missing results, and valid zero values
  distinct. Readers and display components consume stored results without
  rerunning visibility. Keep grouped geometry branches aligned with their IDs.

- Report diagnostics in native Grasshopper runtime messages. Do not expose
  Warning or Warnings output ports. Keep simulation reporting in the wrapper.

## Reliability and host safety

- Treat geometry and values wired from a definition as external inputs. Validate
  geometry, finite numeric values, supported types, and positive spacing,
  resolution, or tolerance where required. For work that scales with grid or
  ray counts, check derived counts before conversion or allocation. Justify any
  limits using measured host performance and report rejected workloads clearly.
- Preserve input geometry and document state during solves. Keep UI and
  document access on the host thread. Verify Rhino API thread safety and
  cancellation behavior before introducing background computation.
- Keep solves local. Trigger browser actions only from explicit Hub clicks
  using configured HTTPS links. Require explicit user intent for file writes,
  document edits, or outbound data transfer.
- Keep runtime messages and legends interpretable without relying on color
  alone. Describe 2D outputs as sampled approximations and keep unavailable
  measurements distinct from zero.

## Verification

- Build with `dotnet build Galago.sln -c Release`. After the build, run
  `tests/Test-GridMetricData.ps1` and `tests/Test-HeatmapStyle.ps1` in
  PowerShell 7 when relevant. Add coverage for specific regressions.
- For geometry changes, use relevant cases from `docs/08-Validation.md`.
  Include an analytical or controlled scene and check native Rhino behavior
  for the geometry types affected.
- For port, preview, icon, or packaging changes, load the built package in
  Rhino 8 and verify the affected workflow in Grasshopper. Reopen an existing
  definition when compatibility is at stake. Report build, regression, and
  host verification separately, including any checks still pending.
