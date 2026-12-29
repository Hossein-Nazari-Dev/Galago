---
galagoCategory: "3 Solve"
galagoOrder: 18
galagoDescription: "Traces one viewing direction per observer in a scene to the first blocking hit or view depth."
galagoIcon: "icons/line_of_sight.png"
galagoIconDesigned: true
---

# Line of Sight

- Traces one ray per single-direction observer in a [Scene](Scene.md).
- Ends each ray at the first blocking hit or at **View Depth** if the direction remains clear.
- Connect **Results** to [Result Geometry](Result%20Geometry.md) for traced rays and hit points, or to [Result Metrics](Result%20Metrics.md) for distances.

[Component inventory](../Components.md)
