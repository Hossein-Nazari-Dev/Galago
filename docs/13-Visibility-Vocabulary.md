# Visibility vocabulary

| Component or stage | Contract |
| --- | --- |
| Single Direction FOV, Horizontal FOV, Cone FOV, Spatial FOV | **FOV** describes angular coverage, orientation and view depth. |
| Angular Map | **Angular Limits** specifies four extents around the viewing frame. Left and right each extend to pi, while up and down each extend to pi/2. |
| Sample FOV | **Sampled FOV** contains the original FOV and an ordered set of sampled directions. Ray Spacing defaults to five degrees expressed in radians. The native angle input also accepts Degrees mode. |
| Point Observer and Grid Observer | An **observer** combines Sampled FOV with an eye position. A grid reuses the same directions at every eye. |
| Visibility Scene | An environment containing observers and obstacles. |
| Line of Sight, Isovist 2D and Isovist 3D | A **visibility result** records traced rays. The 2D family additionally emits a sampled boundary curve. The 3D family emits a closed sampled mesh and approximate volume when valid. |
| Solver Options | Optional **Options** shared by all solver components. The intersection tolerance applies everywhere. Boundary refinement applies to the 2D family. |

## Preview and sampling

Use Preview under Utilities. Point Observer and Grid Observer each expose
only their typed object. Preview adds Eye Points for observers, Grid Mesh
for grids and Obstacles for scenes containing obstacles. Scene preview
skips excluded eyes without renumbering later branches. Mesh branches
follow grid order. The preview omits faces touching an excluded eye.
Each grid cell has one observer at its center, with Eye Offset Z applied to
the eye. Heatmap colors cells using their own observer value and omits excluded eyes.
Wired outputs stay connected when the input changes and can be empty.

Preview uses branch `{0}` at world origin for a direct FOV or Sampled FOV.
A raw FOV displays the boundary. Sampled FOV also displays the unobstructed
Sampled Rays. For observer inputs, both outputs use each eye position and the
source observer index as the branch path. Solvers traverse the same directions
and cap rays at their first obstacle hit or View Depth.

Single Direction FOV yields one sample. Horizontal sampling includes both endpoints
of a limited aperture and omits the duplicate endpoint of a full turn. Cone
sampling uses rings around the viewing axis. Azimuth-elevation sampling follows
the angular grid and emits each included pole once. Ray Spacing is a target
angular increment for these schemes. This grid does not provide equal
solid-angle coverage for spatial metrics.

## Solver families

| Family | Normal | Compact |
| --- | --- | --- |
| Line of Sight | Scene, Options, Run | Eye Points, Obstacle Geometry, View Direction, View Depth, Options, Run |
| Isovist 2D | Scene, Options, Run | Eye Points, Obstacle Geometry, Ray Spacing, View Depth, Options, Run. Full horizontal turn. |
| Isovist 3D | Scene, Options, Run | Eye Points, Obstacle Geometry, Ray Spacing, View Depth, Options, Run. Full sphere. |

Each solver returns Results and Folder. Quick solvers have an optional final
Path input to enable export. Folder is empty for unsaved runs. Connect Result Geometry for curves, rays,
and meshes. Mesh branches use the same result indices as the ray branches.
Read Volume from Result Metrics in observer order. Partial angular domains are closed by caps to the eye. The
reported volume is for the sampled mesh. Failed mesh construction retains rays
and exposes an invalid status.

## Acceptance checks

- Connect a raw Horizontal FOV to Preview. Confirm it has a boundary and
  no sampled rays. Connect Sampled FOV and confirm both outputs populate.
- Sample a 90-degree Horizontal FOV with 30-degree spacing. Expect four rays
  including both endpoints. With no obstacles, Traced Rays match Sampled Rays.
- Wire a Sampled FOV to Point Observer and Grid Observer. Confirm rays start at
  each eye and branches retain the observer index.
- Connect Angular Limits from Angular Map to Spatial FOV. Confirm an
  asymmetric map constrains the sampled directions and preview.
- After opening an older definition, move the Horizontal POV spacing wire to
  Sample FOV, reconnect view depth and direction, and wire Sampled FOV to each
  observer.

## Sources

- [Benedikt, To Take Hold of Space: Isovists and Isovist Fields](https://doi.org/10.1068/b060047)
- [Krukar et al., Embodied 3D Isovists](https://kubakrukar.github.io/pdfs/krukar-embodied3disovists.pdf)
- [Physically Based Rendering, Rays](https://pbr-book.org/4ed/Geometry_and_Transformations/Rays)
