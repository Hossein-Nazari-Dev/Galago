---
title: Visibility Graph
aliases: [Visibility Graph Analysis]
tags: [visibility-graph, graph, space-syntax]
status: core-prototype
language: en
implementation: Coding/scr/graph.py
---

# Visibility Graph

##### **_Two-dimensional visibility graph analysis_**
People move in the environment, and their experience in the environment is continuous. In the isovist theories, the relationships between vantage points are ignored. This limitation motivated the development of Visibility Graph Analysis (VGA), which represents visibility as a relational structure between multiple locations.

Turner and colleagues (2001) proposed an innovative visibility analysis method, i.e., VGA by drawing on graph-based representation from space syntax (Hillier & Hanson, 1984), and social network theory(Watts & Strogatz, 1998). VGA includes a consideration of mutual visibility between locations, and Turner argued that mutual visibility might have the potential for social interpretations. All occupiable space in any 2D plan can be represented as a grid of points of equal distance. Those grid points form the vertices in a graph, whereas the mutual visibilities between the vertices form the graph edges. Therefore, a spatial environment can be represented as a graph of mutually visible points, also referred to as a visibility graph. Turner and colleagues (2001) further developed local and global visual properties through this representation (Turner et al., 2001).

A vertex’s local properties depend on its immediate connecting points, whereas its global properties depend on the relations between all vertices in a graph system. Connectivity, also called “degree centrality” in graph theory, is a local property because it refers to the number of immediate connecting points in a system. On the other hand, the inverse of closeness centrality in graph theory, the mean depth, is a global property because it computes the average graph-based path length that must be traversed to get from a vertex to all other vertices (Lu et al., 2019).
![[visibilty graph 2.jpg]]
Analytical visibility models have been developed in various fields, including architecture, urban design, landscape architecture, and computer science. VGA focuses on mutual visibility between locations and has been widely used in urban planning and architectural fields. However, as VGA deals only with 2D spaces, it cannot be used to address complex 3D environments such as multilevel atrium buildings or urban environments with canopies and overpass bridges (Lu et al., 2019). However, Lu et al. (2019) proposed 3D VGA on a Geographic Information System (GIS) platform and introduced targeted VGA by considering visible locations or specific targets in a setting.
![[visibilty graph heat map.jpg]]
##### **_Three-dimensional visibility graph analysis_**

Since, classical VGA restricts its applicability to complex three-dimensional environments. This limitation has motivated the extension of visibility graphs from 2D to 3D in order to more accurately represent spatial visibility relationships in real-world architectural and urban settings (Varoudis & Psarra, 2014)**.**

The visibility graph of a 3D spatial environment derives from two decisions. In the first step, we select an appropriate set of visibility-generating locations to form the graph’s vertices. In the second step, we separate the spaces people can occupy from those people cannot occupy the visibility relationship between these two types of spaces (Lu et al., 2019) should be distinguished in the graph:

·         Visible: Spaces people can see, but that are not occupiable. Examples: atriums, voids, and large open spaces overhead. These are referred to as visible nodes.

·         Occupiable: Spaces people can both see and occupy.  In this paper, these are referred to as observation points.

In this graph, space is differentiated between the space we can only see and the space we can not only see, but also physically access. Separating occupiable from visible spaces is essential in establishing a targeted visibility graph in which the observation points and visible points differ (Lu et al., 2019). A 3D grid of points represents equal distance, referring to observation points and visible points, which constitute vertices in the graph.

We consider spatial systems as consisting of observation spaces (tessellated into points O1, O2, and O3) and visible spaces (tessellated into points V1, V2, and V3). Three types of visibility relations exist between vertices: two visible points (e.g., V1 does not see V2), between two observation points (e.g., O1 sees O2 and vice versa), and between one observation point and one visible point (e.g., O1sees V1). As people can reach observation spaces but not all visible spaces, we define vantage points in observation space; only the O1 < – >O2 and O1– >V1 visibility relations are considered edges of the graph. Mutual visibility between visible spaces is eliminated in the graph. Additionally, the visibility between one observation point and one visible point (e.g., O1–>V1) is considered a one-way connection in the visibility graph (Varoudis & Psarra, 2014; Lu et al., 2019).
![[3d visibility.jpg]]
##### Measures:
[1] Targeted connectivity refers to the number of immediately connecting targets from a given node or the number of directly visible targets in a spatial system.

[1] Targeted integration = M (Total number of targets in the graph) / (Distance is the shortest path distance between node x and target t in the graph).

[1] Targeted connectivity index =  / M (Total number of targets in the graph (Lu et al., 2019; Omrani Azizabad et al., 2024).

## Computational role

An isovist describes visibility from one location. A visibility graph evaluates a set of locations and represents direct intervisibility as graph edges. This formulation follows Turner et al. ([2001](https://doi.org/10.1068/b2684)). The current prototype implements graph topology and metrics independently of Rhino; geometric edge generation remains to be exposed as a Grasshopper component.

```text
node = observer or sample location
edge(i, j) = the segment from i to j is unobstructed
```

## Pseudocode

```text
FUNCTION BuildVisibilityGraph(nodes, environment, directed, maxDistance):
    graph = VisibilityGraph(directed)
    ADD all nodes to graph

    FOR candidatePair (i, j):
        vector = node[j].point - node[i].point
        targetDistance = Length(vector)
        IF targetDistance > maxDistance: CONTINUE
        IF directed AND vector is outside node[i].FOV: CONTINUE

        result = Solve1D(node[i].point, node[i].height,
                         vector, environment, targetDistance)
        visible = result is a miss OR
                  Distance(result.hitPoint, node[j].point) <= tolerance
        IF visible: graph.AddEdge(i, j)

    RETURN graph
```

## Implemented metrics

- **Connectivity:** node degree.
- **Connectivity index:** visible targets divided by candidate targets.
- **Shortest-path depth:** breadth-first search on the unweighted graph.
- **Targeted integration:** target count divided by total shortest-path depth; returns `None` if a target is unreachable.
- **Harmonic closeness:** normalized sum of reciprocal depths, robust to disconnected graphs.
- **Integration:**

A naïve graph requires `O(N²)` visibility tests for `N` nodes. Spatial indexing, distance cutoffs, level/room partitioning, reusable analysis meshes, and parallel queries should be evaluated in the C# implementation.

## Validation

Use a complete graph in open space, two disconnected clusters separated by a wall, a narrow doorway, a directed field of view with asymmetric edges, and small hand-computed graphs for metric verification.

## References

- Turner et al. (2001): [https://doi.org/10.1068/b2684](https://doi.org/10.1068/b2684)
- O'Sullivan and Turner (2001): [https://doi.org/10.1080/13658810151072859](https://doi.org/10.1080/13658810151072859)

[[00-Isovist-Plugin-Index]] · [[01-Isovist-1D]]

Lu, Y., Gou, Z., Ye, Y., & Sheng, Q. (2019). Three-dimensional visibility graph analysis and its application. _Environment and Planning B: Urban Analytics and City Science_, _46_(5), 948–962. https://doi.org/10.1177/2399808317739893