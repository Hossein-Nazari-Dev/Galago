---
galagoCategory: "3 Solve"
galagoOrder: 15
galagoDescription: "Validates observers and obstacles and saves the scene as JSON when Write is enabled."
galagoIcon: "icons/environment.png"
---

# Visibility Scene

- Combines observer sources and optional obstacles into a scene for the solvers.
- Checks eye positions against obstacles. Blocked grid samples are excluded and invalid standalone points stop scene creation.
- Enable **Write** to publish **Scene** and save `scene.json`. Connect **Folder** to [[Open Directory]] or [[Read JSON]].

[Component inventory](../Components.md)
