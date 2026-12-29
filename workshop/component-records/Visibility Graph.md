---
galagoCategory: "3 Solve"
galagoOrder: 24
galagoDescription: "Connects observers in a scene by direct visibility, with an optional directed mode."
galagoIcon: "icons/visibility_graph.png"
galagoIconDesigned: true
---

# Visibility Graph

- Checks pairs in short batches by default so the canvas stays responsive. Set **Interactive** to False in [Solver Options](Solver%20Options.md) for Study mode.

- Builds a graph whose nodes are scene observers and whose edges represent direct visibility.
- Undirected mode uses mutual line of sight. Directed mode checks outgoing links against each source observer’s field of view and depth.
- Use [Result Geometry](Result%20Geometry.md) for nodes and links and [Result Metrics](Result%20Metrics.md) for node connectivity.

[Component inventory](../Components.md)
