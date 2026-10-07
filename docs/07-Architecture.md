---
title: "07 — Architecture, Data, and Display"
order: 7
status: draft
updated: 2026-10-07
tags: [visibility, planning]
---

# 07 — Architecture, Data, and Display

## Purpose

Define implementation boundaries and **C33–C41**. The current implementation
work is the Python/GhPython beta in `beta-version-development/python/`.

## Architecture contract

**Python beta:** GhPython-friendly files with simple inputs and outputs. Shared
logic may live in local sibling modules when it prevents duplicated solver,
result, obstacle, or metric behavior. Components that import local modules should
reload those modules with `importlib.reload(...)` to avoid stale GhPython cache.
Do not use C# plugin dependencies in the Python beta.

**C#:** Core accepts Rhino geometry and numbers, owns calculations/result types,
and does not access Grasshopper or the active document. Wrapper owns parameters,
document settings, conversion, messages, preview, and Bake. Define Rhino object
ownership/disposal and avoid mutating input geometry.

```text
beta-version-development/python/   Python/GhPython beta
beta-version-development/*.gh*     Grasshopper beta definitions
docs/                             Numbered design reference
map.md                            Current implementation map
```

The future C# plugin should use:

```text
plugin-csharp/core/      Calculations and result contracts
plugin-csharp/wrapper/   Grasshopper integration
```

Do not create parallel legacy/core variants.

## Technical plugin architecture

The plugin should be built as two assemblies or two clearly separated projects:

```text
Isovist.Core
Isovist.Grasshopper
```

`Isovist.Core` is the reusable calculation layer. It owns domain records,
validation, visibility solving, isovist assembly, and metrics. It may use
RhinoCommon geometry types, but it must not reference Grasshopper, read the
active Rhino document, create document objects, draw previews, or show UI
messages.

`Isovist.Grasshopper` is the wrapper layer. It owns component classes,
parameters, default values, data-tree conversion, runtime messages, preview, and
optional bake/export commands. It should translate Grasshopper inputs into Core
requests, call Core once, and translate Core results back into Grasshopper
outputs.

```text
Grasshopper inputs
      ↓
Wrapper validation and conversion
      ↓
Core request object
      ↓
Core solver
      ↓
Core result object
      ↓
Wrapper outputs, messages, preview
```

The wrapper may reject clearly invalid UI inputs early, but Core must still
validate every public request. Core validation is the authoritative contract
because tests and future non-Grasshopper callers will use it directly.

### Core responsibilities

Core contains:

- Observer, environment, settings, ray, hit, and result contracts.
- Tolerance, range, direction, ray count, and geometry validation.
- First-hit line-of-sight solving.
- 2D isovist boundary assembly.
- Basic planar metrics.
- Stable warning and error codes.

Core does not contain:

- Grasshopper component classes.
- `GH_Structure`, `GH_Path`, or parameter registration.
- Rhino document reads or writes.
- Preview drawing, bake logic, or UI strings tied to a component.

### Wrapper responsibilities

Wrapper contains:

- Grasshopper components and parameters.
- Conversion between `GH_*` data and Core request/result records.
- Component-level runtime messages.
- Preview drawing from already computed result geometry.
- Optional bake/export behavior with Rhino undo support.

Wrapper must not duplicate visibility logic. If a component needs a different
view of the result, it should unpack or format the Core result instead of
solving again.

### Beta component flow

For the beta, the technical dependency direction should be:

```text
Point Observer / Grid Observer
      ↓
Observer records
      ↓
Environment + Settings
      ↓
Line of Sight
      ↓
Isovist 2D
      ↓
Planar Metrics
      ↓
Inspect / Unpack / Preview
```

`Grid Observer` is only an observer generator. It must output the same observer
record type as `Point Observer`, so downstream solvers do not need separate
single-observer and grid-observer implementations.

### Contracts and versioning

Every Core result should include:

- Method name and schema version.
- Units and tolerance used for the solve.
- Observer ID and optional source IDs.
- Settings used by the solver.
- Validity state, warnings, and failure reasons.

Prefer small method-specific result types with shared metadata over one large
result object that tries to represent every planned method. A 2D isovist result
does not need terrain, graph, or spherical-mask fields.

Schema changes after first release should be versioned. Component GUIDs should
remain stable after public release.

### Error handling

Core should return structured invalid results for expected user mistakes, such
as zero direction, non-positive range, invalid ray count, empty optional geometry,
or unsupported input geometry. It should reserve exceptions for programming
errors and unexpected runtime failures.

Wrapper should map Core warnings and errors to short Grasshopper messages. The
message should explain what the user can fix, not expose internal implementation
details.

### Testing boundary

Core tests should cover numerical and contract behavior without opening
Grasshopper. Wrapper tests or manual acceptance scenes should cover parameter
access, data-tree shape, preview, and component messages.

The minimum beta test path is:

```text
Core unit tests
      +
Grasshopper acceptance definition
      +
documented actual results
```

## Result contract

| Section | Required information |
|---|---|
| Metadata | Schema/method versions, units, observer/scene IDs, settings |
| Observer | Position, Eye, direction, FOV |
| Samples | IDs, grid indices, directions/points, weights and measure type |
| Rays | Origin, endpoint, distance, hit status, termination reason |
| Provenance | Obstacle/face IDs and source lookup |
| Geometry | Boundaries, meshes, visible patches |
| Quality | Valid/invalid/unknown, warnings, reasons for null values |

Use common metadata with method-specific results, not one object full of irrelevant
fields. This is a conceptual contract, not the final serialization schema.

## Data: C33–C36

| Tool | Behavior | Acceptance |
|---|---|---|
| C33 Inspect | Read metadata/quality without solving | Distinguish no samples, undefined metrics, and failure |
| C34 Unpack | Typed hit/terrain/mask/graph payloads → tables/trees | Reject wrong types; preserve IDs and ordering |
| C35 Group | Group by observer/obstacle with branch-key maps | Never equate branch index with external ID |
| C36 Export | CSV tables; JSON metadata and arrays | Round-trip Unicode, quotes, commas, newlines, nulls |

Batch paths may use `{observerIndex;obstacleIndex}` with explicit keys. Extract
graphs by IDs rather than endpoint proximity. CSV needs units/null conventions;
JSON uses null plus status instead of NaN/Infinity. Geometry export needs a
versioned coordinate representation or reference, not raw runtime objects.

## Display: C37–C41

| Tool | Behavior | Acceptance |
|---|---|---|
| C37 Preview | Visibility/graph geometry, arrows, optional labels | Style changes do not repeat visibility calculations |
| C38 Heatmap | Scalar colors on points or mesh faces/vertices | Null differs from zero; facewise colors avoid unintended interpolation |
| C39 Legend | Shared range, palette, units, transform | Match heatmap; handle min=max |
| C40 Path Profile | Metric versus chainage, with null gaps | Use actual distance, not sample index |
| C41 Bake | Triggered Rhino objects with attributes and undo | No duplicate objects on ordinary recomputation |

Use fixed color ranges for comparisons, diverging palettes for signed differences,
and ordered palettes for scalar magnitudes. Display decimation must not modify
analytical results.

## Acceptance

- Python beta logic tests pass, and Grasshopper acceptance scenes are documented.
- Future C# Core compiles without Grasshopper references.
- Document parameter names, types, access, defaults, units, and null policies.
- Preserve observer/obstacle/sample correspondence through Unpack and filtering.
- Keep component GUIDs stable after first release; version schema changes.

## References

[R10](10-References.md#r10), [R11](10-References.md#r11),
[R12](10-References.md#r12), [R16](10-References.md#r16),
[R17](10-References.md#r17), [R18](10-References.md#r18).
Architecture and schemas are project decisions.

Previous: [06](06-Graph-and-Path.md) · Next: [08 — Validation](08-Validation.md).
