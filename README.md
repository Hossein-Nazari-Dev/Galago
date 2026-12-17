# Galago

Galago is a Rhino 8 Grasshopper plugin for line of sight, horizontal 2D
isovists and sampled 3D visibility. It is in beta.

## Workflow

Use a Quick solver for eye points and raw obstacle geometry. For custom
fields of view, connect Sample FOV to Point Observer or Grid Observer.
Combine observers and obstacles in Visibility Scene, choose the matching
solver and enable Run. Solver Options is optional. Only 2D solvers refine
boundaries.

Connect Results to Result Geometry or Result Metrics. For heatmaps,
connect Grid Observer to Visibility Scene. Wire Select Metric to the Metric
input of Result Metrics, then connect Metric Data to Heatmap. Only Drift Angle
requires a Reference Direction with a nonzero XY projection. Automatic selects mean distance
for line of sight, area for 2D and volume for 3D. Deconstruct Heatmap exposes
cell diagnostics and legend data.

On Run, solvers with a saved scene write to `Results/<solver name>/` inside
the scene folder. Connect the solver Folder to Open Directory. Each new run
replaces `metrics.csv`, `rays.csv` and `results.json` and appends to
`simulation.log`. Use a different Scene Name to keep a separate dataset.
Quick solvers save only when given an absolute project Path.
Each export includes its own scene.json. Connect Folder from a solver to Read JSON
to rebuild the scene for that run, even after moving the dataset. Connect Folder
from Visibility Scene to read the current project instead.

Visibility Scene requires Write to be true to build and save the scene. Set Scene
Name and an optional parent Path, then set Write to true. The default file is
`Documents/Galago/Unknown/scene.json`. Read JSON accepts a file path, a named
scene folder or JSON text and returns a Scene for Preview or a solver. Match
the original Rhino model units. Solver results are not part of this file.

## Build and install

Use Windows, Rhino 8 with Grasshopper, and the .NET 8 SDK. If Rhino is
installed elsewhere, pass `Rhino8SystemDir` and `Rhino8GrasshopperDir` as MSBuild
properties.

```powershell
dotnet build Galago.sln -c Release
```

Copy `artifacts/Galago/Galago.gha` to the Grasshopper Libraries folder and restart
Rhino. Replace any previous Galago beta package in that folder before restarting.

## Repository

| Path | Contents |
| --- | --- |
| `src/Galago.Core/` | Analysis, results and metrics |
| `src/Galago.Grasshopper/` | Grasshopper components and packaging |
| `tests/` | Managed regression checks |
| `docs/` | Design and validation notes |
| `icons/` | Plugin icons |
| `graphics/` | Research figures |
| `artifacts/` | Generated packages, ignored by Git |

See the [project map](map.md) and [documentation index](docs/00-Start.md).
