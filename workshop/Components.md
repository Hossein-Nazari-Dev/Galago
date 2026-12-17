---
tags:
  - workshop
  - galago
---

# Galago Components

[Workshop home](README.md)

Select a component name to open its workshop notes. Check **Icon designed** when the new design is ready. An empty cell means no redesign is planned. The Icon column shows the image currently assigned in code. The ribbon tab, plugin assembly and Galago HUB currently use the same PNG.

```base
filters:
  and:
    - 'file.inFolder("workshop/component-records")'
    - 'file.ext == "md"'
formulas:
  icon: 'image(note.galagoIcon)'
  component: 'link(file.path, file.name)'
properties:
  formula.component:
    displayName: Component
  note.galagoDescription:
    displayName: Description
  formula.icon:
    displayName: Icon
  note.galagoIconDesigned:
    displayName: Icon designed
views:
  - type: table
    name: Galago components
    groupBy:
      property: note.galagoCategory
      direction: ASC
    groupOrder:
      - Ribbon tab
      - 0 FOV
      - 1 Observer
      - 2 Obstacle
      - 3 Solve
      - 4 Results
      - Utilities
    sort:
      - property: note.galagoOrder
        direction: ASC
    order:
      - formula.component
      - note.galagoDescription
      - formula.icon
      - note.galagoIconDesigned
```
