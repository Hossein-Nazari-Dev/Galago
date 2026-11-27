# Galago

Rhino/Grasshopper spatial visibility plugin under beta development.

The repository contains a Python/GhPython prototype and a C# Grasshopper beta
for horizontal 2D isovist and single-ray visibility analysis. Their current
behavior differs; see map.md for implementation limits and the C# interface.

## Start Here

- [map.md](map.md): current implementation map and next work.
- [docs/00-Start.md](docs/00-Start.md): documentation reading guide.
- [docs/11-Beta.md](docs/11-Beta.md): beta scope.
- [beta-version-development/python/TESTING.md](beta-version-development/python/TESTING.md): Python/GH test checklist.

## Current Status

- Python beta exists in `beta-version-development/python/`.
- Standalone logic regression checks exist in `test_regressions.py`.
- Grasshopper acceptance testing is still required.
- C# plugin builds successfully; native Rhino/Grasshopper acceptance is pending.
- C# UI name: Galago. Package filename remains CALAGO.gha for compatibility.
- Debug components: Inspect Observers and Inspect Results.

Research references and images live under `docs/references/` and `docs/images/`.
