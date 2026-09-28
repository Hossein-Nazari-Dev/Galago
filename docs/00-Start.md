---
title: "00 — Start"
order: 0
status: draft
updated: 2026-09-13
tags: [visibility, planning]
---

# 00 — Start

## Purpose

This is the entry point for a fresh, documentation-first project. **No executable
implementation exists in this repository.** Previous test results do not validate
the new design.

## Reading order

| Document | Question |
|---|---|
| [01 — Product](01-Product.md) | What are we building? |
| [02 — Components](02-Components.md) | Which tools are planned? |
| [03 — Inputs](03-Inputs.md) | How is an analysis defined? |
| [04 — Visibility](04-Visibility.md) | How is visibility computed? |
| [05 — Metrics](05-Metrics.md) | Which measurements are extracted? |
| [06 — Graph and Path](06-Graph-and-Path.md) | How are multiple locations analyzed? |
| [07 — Architecture](07-Architecture.md) | How are code and data organized? |
| [08 — Validation](08-Validation.md) | How will correctness be checked? |
| [09 — Roadmap](09-Roadmap.md) | What is the next task? |
| [10 — References](10-References.md) | What supports the methods? |
| [11 — Beta Scope](11-Beta.md) | What is the first usable beta? |

For planning, read **11 → 01 → 02 → 09**. For implementation, read the beta
scope first, then the component's method document, then **07 → 08**.

## Documentation rules

- Keep one catalog in **02**, one progress tracker in **09**, and one bibliography in **10**.
- Use stable component IDs **C01–C46** and reference IDs **R01–R20**.
- A component family may contain several modes or outputs; these are not separate installed tools.
- Distinguish proposed methods, implementation, and validated results.
- Python methods will be standalone files; C# will use Core/Wrapper separation.

Next: [01 — Product](01-Product.md).
