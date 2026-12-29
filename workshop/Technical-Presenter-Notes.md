# Galago Workshop · Technical Presenter Notes

Companion to the [technical slideshow](Technical-Slideshow.md). The suggested 90 minutes cover the technical session after the theory handoff. Participants should be able to reference Rhino geometry and wire simple Grasshopper components. The C# tour assumes no prior plugin development.

## Session plan

| Time | Slides | Teaching and demo |
| --- | --- | --- |
| 5 min | 1–2 | Ask participants to predict what happens to visibility when a partition moves. Agree on whose view is being studied and where the eye is. |
| 15 min | 3–4 | Draw one ray and two potential hits on the plan. Then sketch a ring of rays and compare a coarse sample with a finer sample around a narrow gap. |
| 15 min | 5–6 | Explain the two C# projects. Show the registration of one input, how the wrapper converts the scene, and where the geometry computation lives. |
| 20 min | 7–8 | Build the Quick definition live. Show the regular Scene workflow with a prepared example or reproduce it live if time allows. |
| 25 min | 9–11 | Have participants move the partition in three steps, read one metric, record run state, and check one case at finer resolution. |
| 10 min | 12 | Compare interpretations. Ask each participant to propose an observer layout, variable, and metric for a different plan. |

## Prepare the live demo

1. Open a Rhino 8 model in **meters** and load Galago in Grasshopper. Use the Top view to explain the plan and Perspective to show why eye height matters.
2. Use **Construct Point** for the eye at `(0, 0, 1.6)`. In **Quick Isovist 2D**, supply this point at eye height directly. In the regular workflow, feed the base point `(0, 0, 0)` into **Point Observer** and set **Eye Offset Z** to `1.6` there.
3. Make a closed box as the partition. Give it a thickness of `0.2 m` along X, a width of `8 m` centered on Y, and a height of `3 m` from the ground. Create it centered on `X = 0` and use Grasshopper **Move** along X with an integer slider. Compare `2`, `4`, and `6` on that slider. Keep the eye disconnected from the move.
4. Wire **Quick Isovist 2D** as shown on slide 7. Leave **Path** blank for an in-memory demo. Check that **Result Geometry** exposes **Isovist Boundaries** and **Traced Rays** once **Results** are present. Leave **Merged Boundaries** disconnected for this exercise.
5. Wire **Results** to **Result Metrics**, and **Select Metric** to its **Metric** input. Select **Area** once available. Observe the numeric **Values** output and connect **Status** and **Run ID** from the solver to separate panels.

**Regular solver demo** — Set **View Depth** on **Horizontal FOV** to `8 m` and leave **Angle** and **Sample FOV → Ray Spacing** at their defaults of `2π` and `π/36` radians (360° and 5°). Then connect **Point Observer**. Connect the partition through **Building Obstacle**. Enable **Write** on **Scene** only after you have selected a workshop output folder. Keep **Run** on while inspecting results. To demonstrate synchronous runs with the regular solver, wire **Solver Options** and set **Interactive** to `False`.

## Rehearse the code tour

- [Isovist2DCompactComponent.cs](../src/Galago.Grasshopper/Components/Solve/Isovist2DCompactComponent.cs) registers **Ray Spacing** and converts the input angle into a sampled field of view.
- [CompactSolverComponent.cs](../src/Galago.Grasshopper/Components/Solve/CompactSolverComponent.cs) reads the points and Rhino geometry, constructs observer and obstacle objects, and dispatches the scene to be solved.
- [IsovistSolver.cs](../src/Galago.Core/Solvers/IsovistSolver.cs) shows where the Core visibility calculation lives. Point out that component drawing and Grasshopper runtime messages belong to the wrapper.

## Exercise record

| Scenario | X (m) | Ray spacing | Area (m²) | Status | Run ID |
| --- | --- | --- | --- | --- | --- |
| Baseline without partition | — | 5° | | | |
| A | 2 | 5° | | | |
| B | 4 | 5° | | | |
| C | 6 | 5° | | | |
| B, finer sample | 4 | 2° | | | |

For a quick check, look for a radius of approximately `8 m` in the unobstructed baseline. The continuous reference area is `π × 8² ≈ 201.1 m²`. The sampled polygon should be close. With the partition in place, the boundary should stop against its near face, and the sampled visible area should generally increase as the same partition moves farther from the eye. Use the finer run to discuss sensitivity to sampling. Record each `Run ID` with the slider value before changing the next input. Treat an unavailable area as missing rather than zero.

## Follow-up references

- [Line of Sight sample](../artifacts/Galago/samples/line-of-sight.gh) for a prepared first-hit example.
- [Visibility Graph sample](../artifacts/Galago/samples/visibility-graph.gh) for a grid, graph metric, and heatmap.
- [Component inventory](Components.md) and [validation cases](../docs/08-Validation.md) for additional demonstrations.
