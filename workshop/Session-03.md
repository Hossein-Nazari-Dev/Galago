## Which setting would you change, and why?

**Session 3 · Accuracy and scale**

| Input | Effect |
| --- | --- |
| **View Depth** | Maximum reach of a ray, in model units |
| **Ray Spacing** | Angular spacing of the base samples. A smaller angle generally means more rays. |
| **Intersection Tolerance** | Numeric tolerance for geometry operations such as curve–Brep intersection, in model units |

**Predict** — Which setting lets you sample a narrow gap without extending the view?

---

## When should we add another ray?

![Refinement diagram: the new midpoint ray endpoint falls away from the segment between two existing endpoints](slides-assets/galago-refine-midpoint.svg)

Galago keeps the midpoint sample if the hit changes or its endpoint lies farther from the chord than **Chord Error**.

---

## When should we stop adding rays?

- **Refine Boundary** enables local refinement for the 2D solver. It starts off.
- **Chord Error** sets the allowed midpoint-to-chord distance in model units.
- **Angular Threshold** stops further splitting once an interval reaches that angle or smaller.

After keeping a midpoint, the solver can subdivide both adjacent intervals.

---

## What can refinement still miss?

![Blind-spot diagram: two neighboring rays pass on either side of a narrow obstacle](slides-assets/galago-blind-spot.svg)

Galago skips intervals where both rays miss. A thin object between them may require denser **base sampling**.

---

## How do we check whether refinement helped?

Hold the eye, obstacles, view depth, and base ray spacing fixed.

| Trial | Change | What to inspect |
| --- | --- | --- |
| A | Refinement off | The base ray endpoints and boundary |
| B | Refinement on | Where new endpoints appear near a corner or curve |
| C | One tighter refinement setting | Boundary change and growth in traced rays |

Then test a thin obstacle between two missed rays by reducing **base spacing**.

---

## What if we have many eyes instead of one?

A **Visibility Graph** uses eye positions as nodes. A link records that the view between a pair is clear within the configured limits.

- With an undirected graph, one link connects the pair.
- With a directed graph, each observer’s field of view can make the link one-way.
- The underlying geometric question is whether an obstacle blocks the segment connecting the two positions.

---

## What happens when we double the observers?

With **n** eyes, there are `n × (n − 1) / 2` candidate pairs before distance, view, or obstruction checks.

| Eyes | Candidate pairs |
| --- | ---: |
| 10 | 45 |
| 20 | 190 |
| 100 | 4,950 |

**Predict** — What happens to the potential pair count if we halve the spacing of a grid over the same floor?

---

## Can we predict the graph before pressing Run?

1. Place four eye points and draw the six candidate connections.
2. Add one opaque obstacle. Mark which connections you expect it to block.
3. Run **Quick Visibility Graph**. Connect **Result Geometry** and compare the edges with your prediction.
4. Compare this with the isovist lab. Which result answers a question about a **boundary** and which answers a question about a **pair**?
