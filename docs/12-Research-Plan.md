---
title: "12 — Research Plan"
order: 12
status: proposed
updated: 2026-10-07
tags: [research, isovist, validation]
---

# 12 — Research Plan

## Proposed paper

Working title: **Local boundary refinement for reliable and efficient 2D isovist analysis in architectural design**.

Target: Automation in Construction, subject to a verified literature gap and a convincing building-design application. Journal fit and acceptance are not established.

## Problem and scope

Uniform angular ray sampling can miss narrow obstacles and join endpoints across corners or curved surfaces. These boundary errors affect area, perimeter and shape metrics. Raising the global ray count increases intersection work at every observer, including intervals that need little refinement.

Research question: **Can local boundary refinement reduce geometric and metric error at a comparable computational cost, while preserving the reference ranking of architectural layouts?**

Study horizontal 2D visibility at a fixed eye height, finite range and specified FOV. Obstacles are opaque. Building/tree labels describe the first blocker; they do not model vegetation transmission or human perception. Exclude 3D, evacuation, behavioural predictions, AI and optimisation from the initial study.

## Current evidence

Code inspection on 2026-10-07 found:

- Python implements vertex insertion and seven intermediate samples in eligible angular intervals. Eligibility depends on adjacent base-ray hits; two misses can leave an intervening obstacle undetected.
- Refinement changes the boundary but its extra samples are not retained in `result.rays`. Existing ray counts and radial statistics describe base rays only.
- Building and tree classes have the same opaque intersection behaviour, with different labels.
- Python computes area, perimeter, radial statistics, circularity, inverse circularity and drift. Convex deficiency and area-moment elongation are not implemented.
- C# Core exists, but its solver joins base endpoints without Python refinement. The Grasshopper project has no component source files in the inspected inventory.
- All 49 standalone regression tests passed. They use Rhino test doubles; native Rhino/GH geometry and scientific accuracy remain unverified.

These facts establish implementation, not novelty or superiority.

## Required capabilities

| Capability | Required change | Acceptance evidence |
|---|---|---|
| Versioned study solver | Freeze Python as the initial study implementation; retain existing defaults and result fields | Recorded code revision and schema version reproduce a run |
| Refinement settings | Modes: none, vertices, local samples, combined; expose fixed levels, optional error-driven mode, maximum depth and query budget | Same settings produce deterministic geometry; exhausted budgets are reported |
| Separate tolerances | Distinct length, angle and refinement-error tolerances with units | Model-unit changes preserve equivalent results after scaling |
| Complete sampling record | Preserve base rays; add refinement samples with angle, distance, first blocker ID/type, termination and sample origin | Counts reconcile with actual solver work |
| Run report | Record all intersection queries, preparation/solve/refinement/metric times, settings, versions, units and warnings | Query counters include vertex visibility checks and all obstacle tests |
| Correct candidate geometry | Use eye-plane section corners for supported solids; define handling of open geometry, coplanar overlaps and section failures | Rotated, sloped and curved scenes pass native Rhino tests |
| Miss/miss detection | Use conservative angular obstacle bounds to flag suspect intervals, followed by actual geometry queries | Thin-obstacle detection is measured across offsets and widths; bounds never substitute for hits |
| Error-driven refinement | Split using midpoint deviation, radial change and blocker transitions; stop at stated tolerances or budgets | Convergence curves and failure cases; no claim of guaranteed global error from midpoint tests |
| Boundary checks | Check closure, planarity, self-intersection and obstacle penetration; retain invalid states | Invalid boundaries do not produce apparently valid shape metrics |
| Defined metric sampling | Keep base-ray statistics explicit; optional refined statistics use angular quadrature, including limited-FOV endpoints | Analytical radial functions validate weights and seam handling |
| Obstacle attribution | Report angular fraction of first blockers by type and open fraction | Fractions account for the full FOV; not described as visible surface area |
| Batch/export interface | Run predefined cases without manual rewiring; export sample records, metrics and run reports | A second run reproduces exported case IDs and values |

Keep batch sequencing and statistical analysis outside the plugin. Grasshopper applies one case, solves and exports; an external runner controls the experiment. Extend the existing result/readers instead of duplicating solvers or creating a component for each setting. Update map.md when these proposed contracts are implemented.

Defer C# parity, spatial indexing and parallel execution until the reference method is stable. Defer new metrics and vegetation transmission unless the study demonstrates a specific need.

## Hypotheses and comparison

- H1: Combined refinement reduces region and metric errors compared with base endpoint joining at the same base resolution.
- H2: At comparable total computational cost, refinement offers a better accuracy/cost trade-off than uniform sampling in some scene classes. Report classes where this is false.
- H3: At a predeclared practical budget, refinement preserves layout rankings more reliably than the coarse baseline.

Compare four modes: no refinement, vertices only, local samples only, combined. Include uniform dense sampling as a cost baseline. Treat an error-driven variant as a separate method so improvements are not attributed to the existing fixed-level implementation.

Compare equal base resolution, equal total ray-query budgets and measured runtime/error curves. A ray query can test many obstacles: also report underlying geometry-query counts. Include preparation and section construction in end-to-end cost; separately report amortised repeated-observer cost. Use an independent method on polygonal scenes as both a correctness reference and a competing method where appropriate.

## Experiment 1 — Geometric correctness

Use deterministic scenes: free circle/sector, rectangular room, one rotated rectangle, two occluding rectangles, curved obstacle, thin wall, narrow opening and sloped solid at eye height. Vary base ray count, angular offset, observer position, range and obstacle density. Angular offsets are essential: a feature aligned with a ray is an easy case.

For polygonal scenes, use an independently implemented visibility method on the eye-plane geometry with the same FOV/range convention. For circular and simple curved scenes, use analytical intersections and known tangent directions where possible. Dense runs of this solver are convergence checks, not independent ground truth. State reference uncertainty and verify reference convergence when no analytical solution exists.

Measure relative area/perimeter error, region symmetric-difference area normalised by reference area, maximum symmetric boundary distance, obstacle penetration, missed features and invalid-result rate. Use absolute errors when the reference denominator is near zero. Do not remove failed cases from performance summaries.

## Experiment 2 — Metric propagation and cost

Calculate area, perimeter, circularity, drift magnitude and defined radial statistics from each method. Use absolute drift-angle error only where the reference drift is sufficiently nonzero. Keep range-limited perimeter distinct from physical obstacle boundary: changing range changes the metric definition.

Measure preparation, visibility/refinement and metrics with preview disabled. Use one recorded machine and Rhino version, warm-up runs and at least ten measured repetitions per timing case. Report median and spread. Timing repetitions are not independent geometric scenes; analyse paired differences by scene/observer and state any confidence-interval resampling unit.

Proposed initial sweep: base counts 32, 64, 128, 256 and 512; fixed refinement levels 0–4. Pilot the workload before freezing the final matrix. Predeclare error thresholds and budgets after the pilot and before the held-out evaluation; do not select them from final results.

## Experiment 3 — Architectural decision case

Problem: **Evaluate how partition layouts change visual openness and its spatial distribution in a public-building lobby.** This is a geometric design comparison, not a prediction of satisfaction, navigation or safety.

Assumption: a suitable building model and documented design constraints will be available. Use two distinct lobby geometries, each with four feasible partition alternatives. Keep the outer envelope, observer positions, eye height, range, FOV and sampling weights fixed within each comparison. Use a common accessible observer domain across alternatives for paired comparisons; report any separately studied alternative-specific domain explicitly.

Primary decision measure: area-weighted mean visible area over the common domain. Secondary measures: lower-tail visible area, variation and circularity distributions. Report trade-offs rather than inventing a composite score. Approximate spatial weights consistently at irregular domain edges; heatmap face aggregation is display logic, not the analysis dataset.

Compare layout rankings against the independent/reference solution. Report pairwise order agreement and score errors; treat differences within reference uncertainty as ties. Add semantic blocker fractions only when the case includes meaningful categories. Without greenery, do not add trees solely to showcase a class.

## How to use the plugin

1. Load a documented scene and create opaque obstacles with stable IDs/types.
2. Define one common Point/Grid Observer set, eye height, FOV and range.
3. Pass observers and obstacles into Environment.
4. Apply the case's solver/refinement settings and run the explicit 2D solver.
5. Save the result, sampling diagnostics and run report. Metrics consume stored results without new visibility queries.
6. Use Grid Metrics and Heatmap for inspection; export observer-level values for analysis.
7. Repeat the same case across methods through the external runner, then compare against the reference outside Grasshopper.

Steps requiring new settings, diagnostics and export are proposed capabilities, not currently available components.

## Delivery order and publication gate

1. Review prior work on adaptive visibility, visibility polygons and isovist metric sensitivity. Record closest methods and a defensible gap in [10 — References](10-References.md).
2. Add switches, complete diagnostics and exports; establish independent references and native Rhino tests.
3. Benchmark the current method. Proceed with miss/miss detection and error-driven refinement only where observed failures justify them.
4. Freeze methods/thresholds, evaluate held-out scenes, then complete the architectural comparison.
5. Package code revision, models, GH examples, settings, raw data and analysis steps with licensing and known limitations.

Proceed toward the target journal only if the work demonstrates a defensible contribution beyond packaging known metrics, credible accuracy/cost evidence and a useful building-design result. If gains appear only against a weak coarse baseline, revise the method or contribution before writing superiority claims.

Related: [04 — Visibility](04-Visibility.md), [05 — Metrics](05-Metrics.md), [08 — Validation](08-Validation.md), [09 — Roadmap](09-Roadmap.md).
