"""Embodied 3D isovist measures independent of Rhino and Grasshopper."""

from __future__ import annotations

from collections.abc import Iterable, Sequence
from math import sqrt
from typing import Optional

from .models import EmbodiedMetrics, HeightAggregation, PyramidSample, SurfaceOrientation


def _safe_ratio(numerator: float, denominator: float, tolerance: float) -> Optional[float]:
    if abs(denominator) <= tolerance:
        return None
    return numerator / denominator


def _mean_height(
    samples: Sequence[PyramidSample],
    aggregation: HeightAggregation,
    tolerance: float,
) -> Optional[float]:
    if not samples:
        return None
    if aggregation is HeightAggregation.PER_PYRAMID_MEAN:
        return sum(sample.perpendicular_height for sample in samples) / len(samples)

    total_area = sum(sample.base_area for sample in samples)
    if total_area <= tolerance:
        return None
    return sum(sample.perpendicular_height * sample.base_area for sample in samples) / total_area


def compute_embodied_metrics(
    pyramids: Iterable[PyramidSample],
    *,
    height_aggregation: HeightAggregation = HeightAggregation.PER_PYRAMID_MEAN,
    tolerance: float = 1e-12,
) -> EmbodiedMetrics:
    """Calculate v-h, t-d and vertical jaggedness for one vantage point.

    Undefined ratios are returned as ``None`` rather than infinity. Sloped samples
    classified as OTHER remain reported as ignored and do not enter the measures.
    """

    if tolerance < 0.0:
        raise ValueError("tolerance must be non-negative")

    groups = {orientation: [] for orientation in SurfaceOrientation}
    for pyramid in pyramids:
        groups[pyramid.orientation].append(pyramid)

    top = groups[SurfaceOrientation.TOP]
    bottom = groups[SurfaceOrientation.BOTTOM]
    horizontal = groups[SurfaceOrientation.VERTICAL]
    vertical = top + bottom

    top_volume = sum(p.volume for p in top)
    bottom_volume = sum(p.volume for p in bottom)
    horizontal_volume = sum(p.volume for p in horizontal)
    top_area = sum(p.base_area for p in top)
    bottom_area = sum(p.base_area for p in bottom)
    horizontal_area = sum(p.base_area for p in horizontal)

    vertical_height = _mean_height(vertical, height_aggregation, tolerance)
    horizontal_height = _mean_height(horizontal, height_aggregation, tolerance)
    vh = None
    if vertical_height is not None and horizontal_height is not None:
        vh = _safe_ratio(vertical_height, horizontal_height, tolerance)

    td = _safe_ratio(top_volume, bottom_volume, tolerance)
    vertical_volume = top_volume + bottom_volume
    vertical_area = top_area + bottom_area
    jaggedness = None
    if vertical_volume > tolerance and vertical_area > tolerance:
        jaggedness = vertical_volume ** (1.0 / 3.0) / sqrt(vertical_area)

    return EmbodiedMetrics(
        vertical_to_horizontal_ratio=vh,
        top_to_bottom_ratio=td,
        vertical_jaggedness=jaggedness,
        visible_volume=top_volume + bottom_volume + horizontal_volume,
        top_volume=top_volume,
        bottom_volume=bottom_volume,
        horizontal_volume=horizontal_volume,
        top_base_area=top_area,
        bottom_base_area=bottom_area,
        horizontal_base_area=horizontal_area,
        top_count=len(top),
        bottom_count=len(bottom),
        horizontal_count=len(horizontal),
        ignored_count=len(groups[SurfaceOrientation.OTHER]),
    )
