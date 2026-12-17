---
title: "10 — References"
order: 10
status: draft
updated: 2026-09-13
tags: [visibility, planning]
---

# 10 — References

## Purpose and citation rules

The shared bibliography for all planned tools. Original PDFs and research images
remain in `references/` and `../graphics/research/`.

References support concepts, algorithms, or APIs—not necessarily components with
the same names. Mark project-specific formulas, schemas, defaults, and policies
as engineering choices. Prior metadata/source checks extend to **2026-09-13**;
this is not a systematic literature review or a claim that every paper was read
in full. Confirm live API signatures against the target **Rhino 8** SDK.

## Scientific and algorithmic sources

### R01
**Benedikt, M. L. (1979).** “To Take Hold of Space: Isovists and Isovist Fields.”
*Environment and Planning B: Planning and Design*, **6**(1), 47–65.
DOI: [10.1068/b060047](https://doi.org/10.1068/b060047).
**Use:** isovist definition, viewpoint, size/shape, and spatial fields; C13/C14/C20/C29.

### R02
**Turner, A., Doxa, M., O’Sullivan, D., & Penn, A. (2001).** “From Isovists to
Visibility Graphs: A Methodology for the Analysis of Architectural Space.”
*Environment and Planning B: Planning and Design*, **28**(1), 103–121.
DOI: [10.1068/b2684](https://doi.org/10.1068/b2684).
**Use:** VGA sampling, connectivity, and visual depth; C06/C26/C27.

### R03
**O’Sullivan, D., & Turner, A. (2001).** “Visibility Graphs and Landscape Visibility
Analysis.” *International Journal of Geographical Information Science*, **15**(3),
221–237. DOI: [10.1080/13658810151072859](https://doi.org/10.1080/13658810151072859).
**Use:** landscape and multi-location visibility; C16/C30. Not an exact specification of the proposed polar solver.

### R04
**Lu, Y., Gou, Z., Ye, Y., & Sheng, Q. (2019; online 2017).** “Three-Dimensional
Visibility Graph Analysis and Its Application.” *Environment and Planning B:
Urban Analytics and City Science*, **46**(5), 948–962.
DOI: [10.1177/2399808317739893](https://doi.org/10.1177/2399808317739893).
**Use:** generic/targeted VGA and occupiable versus visible-only locations. Confirm metric normalization before implementation.

### R05
**Krukar, J., Manivannan, C., Bhatt, M., & Schultz, C. (2021; online 2020).**
“Embodied 3D Isovists: A Method to Model the Visual Perception of Space.”
*Environment and Planning B: Urban Analytics and City Science*, **48**(8), 2307–2325.
DOI: [10.1177/2399808320974533](https://doi.org/10.1177/2399808320974533).
[Local PDF](<references/Krukar et al. - 2020 - Embodied 3D isovists A method to model the visual perception of space.pdf>).
**Use:** embodied visibility and directional distinctions; C23–C25, not the NURBS cutter/split algorithm.

### R06
**Krukar, J., Schultz, C., & Bhatt, M. (2017).** “Towards Embodied 3D Isovists:
Incorporating Cognitively-Motivated Semantics of ‘Space’ and the Architectural
Environment in 3D Visibility Analysis.” *Proceedings of the 11th Space Syntax
Symposium*, Lisbon, paper **166**, pp. **166.1–166.13**.
[Local PDF](<references/Krukar, Schultz, Bhatt - 2017 - Towards Embodied 3D Isovists.pdf>).
**Use:** §3 and pp. 166.3–166.7 for source surfaces, normal thresholds, pyramids,
and metrics; pp. 166.7–166.8 for ramp movement. No verified DOI is recorded here.
Thresholds describe the paper's prototype, not universal perceptual limits.

### R07
**de Berg, M., Cheong, O., van Kreveld, M., & Overmars, M. (2008).**
*Computational Geometry: Algorithms and Applications*, 3rd ed. Springer,
Berlin/Heidelberg. DOI: [10.1007/978-3-540-77974-2](https://doi.org/10.1007/978-3-540-77974-2).
**Use:** convex hulls, intersections, triangulation, point location, and visibility;
not project-specific metric normalization or GH interfaces.

### R08
**Pharr, M., Jakob, W., & Humphreys, G. (2023).** *Physically Based Rendering:
From Theory to Implementation*, 4th ed. MIT Press. ISBN **978-0-262-04802-6**.
[Online book](https://pbr-book.org/4ed/contents).
**Use:** geometry (§3), spherical geometry (§3.8), rounding error (§6.8), acceleration
(§7), sampling (§8), and [multidimensional sampling (A.5)](https://pbr-book.org/4ed/Sampling_Algorithms/Sampling_Multidimensional_Functions).
Referencing PBRT does not add rendering or a PBRT dependency to the project.

### R09
**GRASS Development Team; Toma, L., Zhuang, Y., Richard, W., & Metz, M.**
*r.viewshed — Computes the Viewshed of a Point on an Elevation Raster Map.*
[Official manual](https://grass.osgeo.org/grass-stable/manuals/r.viewshed.html),
observed version 8.5; accessed 2026-09-13.
**Use:** terrain, NoData, observer/target elevation, and angular sweep. Its raster
sweep is a comparison method, not the proposed Rhino polar solver.

Related paper: **Haverkort, H., Toma, L., & Zhuang, Y. (2009).** “Computing Visibility
on Terrains in External Memory.” *ACM Journal of Experimental Algorithmics*, **13**.
DOI: [10.1145/1412228.1412233](https://doi.org/10.1145/1412228.1412233).
[University copy](https://pure.tue.nl/ws/portalfiles/portal/2158947/Metis201668.pdf).
Read the full method before direct adoption.

## Technical and display sources

### R10
**Robert McNeel & Associates.** *RhinoCommon API Reference*. Accessed 2026-09-13.
[API home](https://developer.rhino3d.com/api/rhinocommon/).
- [Intersection](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.intersect.intersection): MeshRay, CurveBrep, BrepBrep.
- [Mesh](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.mesh), [Brep](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.brep), [Curve](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.curve), [MeshingParameters](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.meshingparameters).
- [AreaMassProperties](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.areamassproperties), [VolumeMassProperties](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.volumemassproperties).
- [Silhouette](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.silhouette), [NurbsSurface](https://developer.rhino3d.com/api/rhinocommon/rhino.geometry.nurbssurface), Brep.Split.
- [DisplayPipeline](https://developer.rhino3d.com/api/rhinocommon/rhino.display.displaypipeline), [RhinoDoc](https://developer.rhino3d.com/api/rhinocommon/rhino.rhinodoc), [ObjectAttributes](https://developer.rhino3d.com/api/rhinocommon/rhino.docobjects.objectattributes).
**Use:** geometry, metrics, preview, and Bake primitives; API availability does not prove scientific accuracy.

### R11
**Robert McNeel & Associates.** *Grasshopper Developer Guides and API*.
[Guides](https://developer.rhino3d.com/guides/grasshopper/),
[GH_Goo<T>](https://developer.rhino3d.com/api/grasshopper/html/T_Grasshopper_Kernel_Types_GH_Goo_1.htm).
Accessed 2026-09-13. **Use:** components, parameters, types, preview, file I/O,
and Bake. Live pages may describe Rhino 9; the target remains Rhino 8.

### R12
**Piacentino, G., & Davidson, S. (2021; updated June 2).** “Grasshopper Data Trees
and Python.” Robert McNeel & Associates, Rhino Developer Guides.
[Guide](https://developer.rhino3d.com/guides/rhinopython/grasshopper-datatrees-and-python/).
**Use:** DataTree, GH_Path, and list/tree conversion for C34/C35. Adapt older examples to Python 3 as needed.

### R13
**NetworkX Developers.** *NetworkX Reference: Graph Classes, Shortest Paths and
Components*. Observed version 3.6.1; accessed 2026-09-13.
[Classes](https://networkx.org/documentation/stable/reference/classes/index.html),
[Shortest paths](https://networkx.org/documentation/stable/reference/algorithms/shortest_paths.html),
[Components](https://networkx.org/documentation/stable/reference/algorithms/component.html).
**Use:** BFS, Dijkstra, adjacency, subgraphs, and weak/strong components; no NetworkX runtime dependency is implied.

### R14
**NetworkX Developers.** *NetworkX Reference: Centrality*. Observed version 3.6.1;
accessed 2026-09-13. [Reference](https://networkx.org/documentation/stable/reference/algorithms/centrality.html).
**Use:** degree, closeness, and harmonic centrality comparisons. Match direction,
normalization, and target sets before comparing results.

### R15
**Coeurjolly, D., Lachaud, J.-O., Loriot, S., Pađen, I., Rouxel-Labbé, M., Saeed, H.,
Tournois, J., Valette, S., & Yaz, I. O.** *Polygon Mesh Processing: User Manual.*
CGAL **6.2.1** documentation. [Manual](https://doc.cgal.org/latest/Polygon_mesh_processing/index.html).
Accessed 2026-09-13. **Use:** predicates, self-intersections, inside-tests, normals,
surface location, and Hausdorff distance. CGAL is not a current project dependency.

### R16
**Crameri, F., Shephard, G. E., & Heron, P. J. (2020).** “The Misuse of Colour in
Science Communication.” *Nature Communications*, **11**, article **5444**.
DOI: [10.1038/s41467-020-19160-7](https://doi.org/10.1038/s41467-020-19160-7).
**Use:** readable, perceptually ordered heatmaps and legends; not visibility formulas.

### R17
**Bray, T. (Ed.). (2017, December).** *The JavaScript Object Notation (JSON) Data
Interchange Format.* IETF, **RFC 8259**, STD 90.
[Official text](https://www.rfc-editor.org/rfc/rfc8259).
DOI: [10.17487/RFC8259](https://doi.org/10.17487/RFC8259).
**Use:** objects/arrays (§§4–5), finite numbers (§6), UTF-8 (§8). Scientific schemas and units remain project-defined.

### R18
**Shafranovich, Y. (2005, October).** *Common Format and MIME Type for
Comma-Separated Values (CSV) Files.* IETF, **RFC 4180**, Informational.
[Official text](https://www.rfc-editor.org/rfc/rfc4180).
DOI: [10.17487/RFC4180](https://doi.org/10.17487/RFC4180).
**Use:** headers, records, and escaping (§2); define units and null conventions separately.

### R19
**Python Software Foundation.** *The Python Standard Library: statistics —
Mathematical Statistics Functions.* [Reference](https://docs.python.org/3/library/statistics.html).
Accessed 2026-09-13. **Use:** mean, population variance/std, and their distinction
from sample statistics. Project null policies may differ from library exceptions.

### R20
**Microsoft.** *System.Diagnostics.Stopwatch Class.* .NET API documentation,
target .NET 8. [Reference](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.stopwatch?view=net-8.0).
Accessed 2026-09-13. **Use:** elapsed time, timer resolution, and repeated timing
examples. Benchmark design is project-specific; Stopwatch does not measure memory.

## Other local material

[EPB-2023-0294.R3 proof](references/EPB-2023-0294.R3_Proof_hi.pdf): title, authors,
DOI, and final publication status remain unverified. Do not use it as a final
citation or an algorithm requirement until identified.

| Topic | Images |
|---|---|
| Methods | [Comparison](<../graphics/research/visibility methods.jpg>), [Capture1](../graphics/research/Capture1.jpg) |
| Terrain | [Viewshed](../graphics/research/viewshed.jpg), [2.5D](../graphics/research/2.5D.jpg) |
| 3D | [Visibility](<../graphics/research/3d visibility.jpg>) |
| Graph | [Visibility graph](../graphics/research/visibility-graph.jpg) |
| Display | [Visibility graph heatmap](../graphics/research/visibility-graph-heatmap.jpg) |

Identify original sources, captions, and reuse permissions before publication.
These images are not numerical test fixtures.

## Acceptance

Before implementing a method, read its relevant source sections and record any
deviation in [09 — Roadmap](09-Roadmap.md). Keep local source links valid.

Previous: [09](09-Roadmap.md) · Back to [00 — Start](00-Start.md).
