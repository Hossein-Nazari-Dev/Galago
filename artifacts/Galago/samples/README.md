# Galago samples

| Definition | Workflow |
|---|---|
| [Line of Sight](line-of-sight.gh?raw=true) | Trace a viewing ray from a point and inspect the first obstruction. |
| [Visibility Graph](visibility-graph.gh?raw=true) | Connect a grid of observers by visibility and display a graph metric as a heatmap. |

Open the definitions in Grasshopper with Galago loaded in Rhino 8 for Windows.
Choose an output path if you want to use a specific location, enable **Write**
to create the scene, then enable **Run** with the native Grasshopper Boolean
Toggle. Keep **Run** set to True to inspect the result. Regular solvers with
a panel show interactive progress by default. For a study, set **Interactive** to False
in **Solver Options**, record **Status** and **Run ID**, and collect metrics
when **Status** is **Solved**.
Scene uses the default `Documents/Galago` parent folder when **Path** is blank.
