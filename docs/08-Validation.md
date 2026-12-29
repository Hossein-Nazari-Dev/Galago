---
title: "08 — Validation"
order: 8
status: draft
updated: 2026-10-07
tags: [visibility, planning]
---

# 08 — Validation

## Purpose and contract

Define acceptance evidence and **C42-C46**. The matrix lists target cases.
See the project map for executable regression scripts and host checks.

- Code existence, successful compilation, language parity, and geometric accuracy
  are separate claims.
- Prefer analytical baselines; high-resolution output remains an approximation.
- Set unit-specific error thresholds before running tests.
- Test numerical contracts, actual Rhino geometry, and the GH canvas separately.

## Test matrix

| ID | Scene | Expected behavior |
|---|---|---|
| T01 | Free space with finite range | Range-limited misses; no invented obstacles |
| T02 | Collinear obstacles | Nearest distance and correct source ID |
| T03 | Target before/on/behind obstacle | Correct endpoint and blocking policy |
| T04 | Free-space 2D polygon | Analytical area for N rays and radius R |
| T05 | Limited FOV | Correct angular endpoints and artificial caps |
| T05-B | Coarse obstacle boundary | Local refinement inserts visible corners and curved samples |
| T06 | Closed 10×10×3 room | Volume converges to 300 with valid topology |
| T07 | Trimmed opening and mesh equivalent | Method/resolution differences are measured |
| T08 | Flat terrain, ridge, hole | Visible, hidden, and NoData remain distinct |
| T09 | Free sphere and enclosing obstacle | Mesh-mask fractions 1 and 0 |
| T10 | Seam silhouette and failed split | Ambiguity and failure are reported |
| T11 | Half-covered target surface | Area fraction converges to 0.5 |
| T12 | Cube and varying eye height | Embodied formulas from document 05 |
| T13 | Complete/path/disconnected/directed graphs | Known degree, depth, normalization |
| T14 | Complementary observers | Correct union, counts, weighted coverage |
| T15 | Identical scenarios and reordered data | Zero deltas; stable ID mapping |
| T16 | NaN, fractional count, zero vector, bad mesh | Explicit input rejection |
| T17 | Controlled scale/rotation | Correct units and metric invariants |
| T18 | Style changes, null colors, Bake | No repeated solve; correct display and undo |

## Diagnostics

### Component help

Run `tests/Test-ComponentWiki.ps1` after building Release. Pass `-WikiHtmlPath`
with a copy of the website's Wiki HTML to check the published section IDs.
In Rhino 8, right-click a placed Visibility Graph, Quick Visibility Graph,
Select Metric and Galago HUB. Each menu should offer **Online Help** once.
Selecting it should open that component's heading in the default browser.
Grasshopper's Help and Select Metric's existing commands should remain available.
Opening or dismissing the menu should leave the definition as it was.

### Hub sample updates

In Rhino 8, click the circular arrow on Galago HUB. The icon should respond to
the press and spin while the check is pending. The Hub should keep focus on
the canvas and show progress and the result below **Sample Files**. Switch
or close the definition during a pending check and repeat with the repository
unavailable. The UI should remain responsive and be ready to check again.
If the catalog has new samples, verify the check writes nothing until clicking
the download action. With all samples present, expect **No new sample files**.
After a check, reopen **Sample Files** and dismiss it by clicking elsewhere
on the canvas, then repeat using Esc. The themed list should reopen each
time, and both the canvas and the refresh button should remain responsive.

### Path and surface observers

Use a straight 10-unit path with Station Spacing 2 and Ribbon Width 0.5.
Expect five cells centered at distances 1, 3, 5, 7 and 9. Repeat on a
closed curve and verify the ribbon shares its first and last cross sections.
Reverse an open path with Follow Path on and verify the view reverses.
Use a surface mesh containing a triangle and quadrilateral. Expect one
observer and one heatmap face per input face. Filter one observer by ID,
check that only its cell is colored, then export and reopen each scene.

For Brep sampling, compare Grid Spacing of 2.0 and 0.5 on an 8 × 6 planar
Brep with a 2 × 2 opening. In Rhino 8 the two settings produced 56 and 575
observers, respectively. Heatmap produced 575 faces for the finer run,
and no observer center fell in the opening.

### Optical obstacles and Preview Scene

Wire opaque and transparent parts into Building Assembly, connect it to
Scene, and attach Preview Scene with Run off. Check the colored
viewport and canvas legend. In a straight-line scene with glass at 2 m and a
wall at 5 m, expect a recorded passage at 2 m and a building hit at 5 m. Reverse
the input order and check the same outcome. Remove the wall and expect an
endpoint at View Depth. Restore the scene from JSON and repeat.

Use an opaque wall and a crown with 60% porosity. Trace a fine fan through
the crown and wall, then repeat with the same IDs. The individual rays should
agree across runs and the two blockage ratios should reflect where base rays
stop. If the crown is closed, entry and exit share a single passage decision.
Use Result Metrics to drive one Heatmap for each ratio.

Connect one Apply Filter to Result Geometry and Result Metrics. Select
Transparent and the facade ID, then include a subset of observer IDs. Compare
the glass contacts in Result Geometry with Contact Ratio in Result Metrics
and Heatmap. With two matching crossings on one of four base rays, expect two
points and a ratio of 0.25. Verify that selected observers with sampled rays
and no match show zero, and unselected cells are absent.

### Solver progress

Open an existing Grasshopper definition with Solver Options and an Isovist
solver. Check that the original wires still connect and Focus on Run starts
off. Run a scene long enough to see the panel update. Compare final observer
and ray counts against the result data. Test one observer with many rays and a
grid with refinement on. Click a component menu during default Interactive
tracing and check that the panel keeps advancing. The base-ray percentage
should follow completed rays, and refinement should report its own probe count.
The preview tile shows a moving pulse for Line of Sight, a rotating ray for
Isovist 2D, and sequential sample points for Isovist 3D. Check that the animation
stops on completion and the tile shows the result preview.
Check the stage during mesh construction and saving. Results should stay
empty while Status is Running. Turn Run off mid-computation and check for
empty outputs and no late publication. Set Interactive to False on the same
scene. Compare the rays and boundary with Interactive and check that Study
publishes in the initiating solution. With Focus on Run on, pan
away and recompute with Run already on. Verify that the canvas centers before
tracing, once for each solver even when it receives multiple scene branches.

### Galago HUB sample list

Open an existing Galago HUB and check that **Project Page** opens the overview
and **Wiki** opens the component guide. In **Sample Files**, check that **Open
Local Folder** opens the sample folder next to the installed plugin and that
its definitions open without internet access. After a public `.gh` or `.ghx` file
appears in `artifacts/Galago/samples/` on `main`, click the circular arrow in
the Hub header. Verify that it animates during the check and reports the result.
Leave the download unconfirmed and verify that the local sample folder stays
untouched. Confirm the download and verify that it adds missing definitions,
preserves existing copies, and excludes unrelated files. Check again and
verify that the menu reports no new sample files. With read-only
installation files, check **Open Downloaded Samples** for the downloaded files.
Select an entry and verify that a save dialog suggests the original file name.
Cancel once, then save a sample and open the resulting definition.
Repeat with GitHub unavailable and verify that the previous list still
appears and the update can be retried.

### Obstacle inputs and clearance

Open an existing Grasshopper definition with Building Obstacle, Tree Obstacle
and Scene Options. Verify the existing wires still connect. Feed each obstacle
component a valid open polysurface, surface, extrusion and mesh. Each should
emit one Obstacle. Replace the input with a curve or invalid mesh to check
for an error and an empty output. Replace unsupported geometry with a surface
or mesh to recover the definition.

Use an open wall at X = 0 and a two-cell grid with eyes at X = 0.25 and
X = 1.25 model units. Verify that Obstacle Clearance of 0.25 keeps both eyes,
0.5 excludes the nearer eye by its existing ID, and lowering it to 0 restores
both. Check with an open Brep and an equivalent open mesh. Use the same near
eye as a standalone point to verify that 0.5 warns and keeps it active.

### Horizontal section benchmark

Compare direct obstacle intersections with sections reused at the exact
observer eye elevation. Record section preparation time, ray tracing time,
total time, and the number of distinct eye elevations. Compare nearest-hit
distance within solver tolerance, hit flags, and obstacle IDs for both routes.
Include open surfaces, meshes, tangent and coplanar faces, a shared-height
observer grid, and observers at multiple elevations. Horizontal single rays
can reuse an existing section. Inclined rays use direct geometry intersection.

- **C42 Validate Inputs:** reuse solver policies for numbers, counts, directions,
  and supported geometry; report original IDs and rejection reasons.
- **C43 Sampling Report:** counts, weight totals, hit/miss/NoData, duplicate IDs,
  unit directions, and FOV coverage. Every ratio identifies its denominator.
- **C44 Boundary Check:** open edges, degenerate faces, orientation, and
  self-intersection status. Unchecked means Unknown, not Passed.
- **C45 Convergence Study:** vary ray resolution and meshing quality separately.
  Start with 2D counts 90/180/360/720 and 3D grids 36×19/72×37/144×73.
  Report absolute/relative errors, geometry distance, and topology. Stable output
  at two resolutions does not prove correctness.
- **C46 Run Report:** run/method versions, units, observer/scene IDs, settings,
  Rhino/.NET versions, hardware, prepare/solve/metrics timings, and issues.
  Benchmarks record warm-up, repetitions, and timing statistics.

## Acceptance

Each component needs a fixed contract, an analytical case, meaningful edge cases,
Rhino geometry checks where relevant, and a new reproducible GH example. Record
actual outcomes in the corresponding [roadmap task](09-Roadmap.md). Old fixtures
and results are not available as evidence for the new implementation.

## Tool Comparison Protocol

Use this section when comparing the beta solver with native Grasshopper isovist
components or other visibility tools. The goal is not to claim superiority by
inspection, but to measure where boundary reconstruction changes the result.

Minimum comparison setup:

- Same observer, FOV angle, range, and global ray resolution.
- Same obstacle geometry and model units.
- Same tolerance or documented tolerance mismatch.
- Same preview style disabled or separated from analytical geometry.
- Record whether each tool uses raw endpoint joining, clipping, adaptive
  refinement, or another boundary construction method.

Recommended benchmark scenes:

- Free circle: validates ray ordering and free-space polygon area.
- Single rectangular obstacle: tests hit/miss transition and corner snapping.
- Two separated rectangular obstacles: tests inner corners and occlusion gaps.
- Circular obstacle: tests local refinement against curved boundaries.
- Thin wall/opening: tests whether narrow geometry falls between rays.
- Rotated obstacle: tests that world-axis bounding boxes are not used as hits.

Suggested measurements:

- Area and perimeter error against a high-resolution or analytical reference.
- Maximum boundary deviation from reference curves.
- Count of boundary segments crossing obstacle interiors.
- Number of inserted local samples.
- Solve time and refinement time.
- Failure or warning states.

Claims for a paper should distinguish:

- **Implemented:** local refinement exists in the beta solver.
- **Measured:** only after benchmark results are recorded.
- **Validated:** only after thresholds and repeated test scenes are documented.

## References

[R08](10-References.md#r08), [R09](10-References.md#r09),
[R10](10-References.md#r10), [R15](10-References.md#r15),
[R17](10-References.md#r17), [R20](10-References.md#r20).
Test design and thresholds are project responsibilities.

Previous: [07](07-Architecture.md) · Next: [09 — Roadmap](09-Roadmap.md).

## Shared grid regression

For Merged Boundaries, use two overlapping horizontal isovists and a third
disjoint one at the same eye elevation. Check that the overlap loses its
internal seam and that the disjoint loop remains. Repeat with a shared edge,
an enclosed void, and the same plan footprint at a second eye elevation.
Start with Merged Boundaries unwired and confirm that the individual boundaries
remain visible. Connect Merged Boundaries after the solve and confirm that the
union appears from the stored result. Disconnect it and use the component's
Preview Merged Boundaries menu option to check unwired preview.

Connect one Grid Observer to two scenes. Place a small closed obstacle at
eye height around one cell center in scene A. Preview should place one eye
above each face center.
Leave scene B empty of obstacles. Solve both and build a separate heatmap
from each result using Result Metrics. Connect Select Metric set to Ray Count
to Metric and connect only Metric Data to Heatmap. Only A should report
the cell with the blocked eye as excluded. Compare each colored cell against
the metric value of its own observer. Recompute B, then A, and verify both maps stay
unchanged. Changing Intersection Tolerance must not change scene exclusions. Connect the grid
twice to one scene and check that duplicate IDs produce an error.

For a full sphere of depth D without obstacles, select volume and compare
against 4πD³/3 as spacing decreases. Confirm that 2D results report missing
volume and that a valid zero hit count remains zero.

With Run disabled, put a Point Observer eye inside a closed box, then
on its face. Both cases must produce a Scene error identifying the point
and obstacle. Raise Eye Offset Z above the box and confirm the error clears.
Repeat with a grid. Inspect Observers must show the surviving IDs and report
the excluded ones before a solve. A fully excluded grid produces a warning
and empty results. Repeat with a closed mesh and test contact on an open face.

## Preview and scene files

In Rhino 8 connect a raw FOV, a sampled FOV, a point, a grid and a scene
in turn to Preview. Check that connected ports survive, unwired irrelevant
ports disappear and boundaries and rays follow the eye indices. Save and
reopen the definition. Verify grid generation alone outputs no mesh or rays.

Create a mixed scene with point and grid sources, asymmetric angular limits,
a closed mesh and a Brep. With Write disconnected or false, check the warning, empty Scene output and
absence of file changes. After a successful write, toggle false again and
verify the output clears and the previous file stays intact. Enable
Write, then connect Read JSON to the saved file. Compare the original and
restored scenes in Preview and Inspect Observers. Confirm identical IDs,
eye positions, exclusions, mesh faces and sampled ray counts. Repeat for
single direction, horizontal and cone views. Recompute the reader after
changing View Depth. Change Scene Name and verify both folders remain.

## Simulation diagnostics

Use a saved scene with a short horizontal view and deliberately high
intersection tolerance. Check that the solver and Inspect Results identify
each invalid eye and give a specific reason. Match Invalid Points to Invalid
Observer IDs and Invalid Rays branches. Excluded points belong only to the
filtered grid samples. Reduce tolerance and verify the previous log entry
remains and the new run is appended. Check write failures with a read-only
log and confirm that a successful solve still returns Results.

## Observer clearance

Use a one-unit square grid spacing, a closed rectangular boundary and a
vertical box with a face 0.25 units from an eye. At Obstacle Clearance 0.25
that sample should survive. At 0.26 it should disappear. Repeat using a mesh.
With Boundary Clearance 0.1 only the outer row and column on each side
should disappear from an otherwise empty rectangular grid. Change Eye Offset Z
and verify the edge filter is unchanged. Check the original grid, validated
scene, heatmap, log and JSON round trip. A standalone eye 0.25 units away must pass at 0.25 and warn at 0.26.
Check both IDs and distances in the warning. Confirm the point remains in
Scene and Results, including after Read JSON. Direct contact still gives an error.
Changing Boundary Clearance alone must never reject a standalone eye.
