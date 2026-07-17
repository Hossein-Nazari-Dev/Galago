---
title: Visibility Graph
aliases: [Visibility Graph Analysis]
tags: [visibility-graph, graph, space-syntax]
status: core-prototype
language: en
implementation: Coding/scr/graph.py
---

# Visibility Graph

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

A naïve graph requires `O(N²)` visibility tests for `N` nodes. Spatial indexing, distance cutoffs, level/room partitioning, reusable analysis meshes, and parallel queries should be evaluated in the C# implementation.

## Validation

Use a complete graph in open space, two disconnected clusters separated by a wall, a narrow doorway, a directed field of view with asymmetric edges, and small hand-computed graphs for metric verification.

## References

- Turner et al. (2001): [https://doi.org/10.1068/b2684](https://doi.org/10.1068/b2684)
- O'Sullivan and Turner (2001): [https://doi.org/10.1080/13658810151072859](https://doi.org/10.1080/13658810151072859)

[[00-Isovist-Plugin-Index]] · [[01-Isovist-1D]]

