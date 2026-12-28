---
title: "06 — Graph, Path, and Coverage"
order: 6
status: draft
updated: 2026-09-13
tags: [visibility, planning]
---

# 06 — Graph, Path, and Coverage

## Purpose and contract

**C26–C32** analyze multiple locations. Preserve node/edge IDs, positions, roles,
and directions independently of preview lines. Visibility routes are not necessarily
walkable routes. Define self, coincident-node, and unreachable policies explicitly.
Coverage comparisons require a shared sample domain, IDs, and weights.

## C26 — Build Graph

The Grasshopper **Visibility Graph** solver takes Scene, Options and Run
and shows node and edge counts on its canvas panel. Set Directed, View Depth and
Intersection Tolerance through Solver Options. It checks the finite segment between the two eye points
against scene geometry. Distinct eye elevations are supported. Horizontal FOV
uses the plan angle. The optional graph View Depth caps the 3D segment length.
Coincident eyes keep their separate IDs and produce no edge between them.
**Quick Visibility Graph** accepts a boundary and obstacles directly, creates
a grid and uses the undirected mode. It uses the standard Grasshopper capsule.

| Mode | Construction |
|---|---|
| Undirected | Test segment LOS for every pair `i<j` |
| Directed-FOV | Test ordered pairs using the source observer's FOV |
| Observer–Target | O↔O and O→T; no T→T; target-only nodes are terminal |
| Bipartite | O→T only; separate from the mixed graph above |

Start with correct brute-force construction; optimize candidate pairs and scene
reuse after measuring performance. Do not silently merge distinct IDs at the same point.

**Sources:** [R02](10-References.md#r02), [R04](10-References.md#r04), [R08](10-References.md#r08).

## C27 — Graph Metrics

Result Metrics supports Connectivity, Visual Integration, Mean Depth,
Clustering Coefficient and Visual Control. Connectivity counts outgoing
links. Depth is the mean number of hops to all other nodes, with a missing
value when any are unreachable. Visual Integration is the reciprocal of
that mean. Clustering measures links among outgoing neighbors and is zero
with fewer than two neighbors. Visual Control sums reciprocal degree of
neighbors, using incoming degree for directed graphs.

The saved graph stores its topology. Result Metrics computes the chosen measure
on demand and evaluates only selected source nodes when observer IDs are filtered.
Mean Depth and Visual Integration reuse the same shortest-path totals within
the current result. The first request still has to find paths for those nodes.

| Metric | Proposed definition | Edge cases |
|---|---|---|
| Connectivity | Distinct neighbors or directly visible targets | Directed in/out counts are separate |
| Connectivity index | Degree / candidate count, excluding self | Empty denominator → null |
| Shortest-path depth | BFS hop distance from source | Self=0; unreachable has explicit status |
| Mean depth | `sum(target depths)/M` | Strict mode → null if any target is unreachable |
| Targeted integration | `M/sum(depth)` | Not automatically RA, RRA, or NAIN |
| Harmonic closeness | `sum(1/reachableDepth)/M` | Unreachable contributes zero; empty set → null |

Record candidate sets and denominators. Reachable-only means need a separate name.
The proposed harmonic measure uses outgoing distances; library defaults may differ.
Confirm targeted-integration normalization against R04 before implementation.

**Sources:** [R02](10-References.md#r02), [R04](10-References.md#r04),
[R13](10-References.md#r13), [R14](10-References.md#r14).

## C28 — Graph Query

- **Neighbors:** extract adjacency with stable ID ordering and direction.
- **Subgraph:** retain selected nodes and edges between them; preserve IDs.
- **Components:** BFS/DFS for undirected graphs; separate weak/strong directed modes.
- **Shortest route:** BFS with predecessors for hops; Dijkstra for nonnegative
  weights. Return node/edge sequences and cost.

**Source:** [R13](10-References.md#r13).

## C29 — Path Visibility

Use C10 arc-length stations to create observers, solve with shared Scene settings,
and report station results, metric profiles, and target appearance. Sort by chainage.
Temporal rates require actual time/speed data.

**Sources:** [R01](10-References.md#r01), [R06](10-References.md#r06).

## C30 — Cumulative Visibility

For known visibility values `B[i,j]` on shared samples:

```text
count[j] = sum_i B[i,j]
union[j] = count[j] > 0
intersection[j] = count[j] == number_of_valid_observers
```

Keep unknown values distinct from false. This is sampled set aggregation, not an
exact Boolean union of isovist volumes.

**Sources:** [R03](10-References.md#r03), [R04](10-References.md#r04), [R08](10-References.md#r08).

## C31 — Coverage

`coverage=sum(w_j × [count_j>0])/sum(w_j)`. Blind spots have count=0;
redundancy uses count≥k. State the weight measure: area, volume, length, or solid angle.
Unknown samples must not silently become known coverage values.

**Sources:** [R04](10-References.md#r04), [R08](10-References.md#r08).

## C32 — Compare Scenarios

Match results by sample/observer ID. Report `delta=B−A`; relative differences need
an explicit zero-baseline policy. Compare compatible formulas, units, sampling,
and settings, recording what changed between scenarios.

**Sources:** [R01](10-References.md#r01), [R08](10-References.md#r08), [R20](10-References.md#r20).
Aggregation and comparison policies are project decisions.

## Acceptance

- Free-space K3: three edges, degree=2, index=1.
- Three-node path: degrees 1/2/1; depths from the first node 0/1/2.
- Target depths 1/2: mean=1.5; targeted integration=2/3.
- One target at depth 1 and one unreachable: normalized harmonic score=0.5.
- A→B: one weak component, two strong components.
- Removing a middle node creates no new edge.
- Adding observers cannot reduce known union coverage under fixed conditions.
- Identical scenarios give zero differences; profile gaps remain gaps.

Previous: [05](05-Metrics.md) · Next: [07 — Architecture](07-Architecture.md).
