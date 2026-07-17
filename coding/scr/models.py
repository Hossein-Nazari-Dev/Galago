"""Domain models shared by the Python prototype and future C# components."""

from __future__ import annotations

from dataclasses import dataclass
from enum import Enum
from math import isfinite
from typing import Optional


class SurfaceOrientation(str, Enum):
    """Embodied orientation categories used by Krukar et al.

    TOP is normally a ceiling/underside with a downward normal.
    BOTTOM is normally a floor/topside with an upward normal.
    VERTICAL is normally a wall.
    OTHER preserves sloped surfaces that do not meet a strict threshold.
    """

    TOP = "top"
    BOTTOM = "bottom"
    VERTICAL = "vertical"
    OTHER = "other"


class HeightAggregation(str, Enum):
    """How individual pyramid heights contribute to the v-h ratio."""

    PER_PYRAMID_MEAN = "per_pyramid_mean"
    AREA_WEIGHTED_MEAN = "area_weighted_mean"


def classify_surface_orientation(
    normal_z: float,
    *,
    top_threshold: float = -0.8,
    bottom_threshold: float = 0.8,
    vertical_threshold: float = 0.1,
) -> SurfaceOrientation:
    """Classify a unit normal using the thresholds in the 2017 prototype.

    The normal must already be expressed in the model's world coordinate frame.
    """

    if not isfinite(normal_z):
        raise ValueError("normal_z must be finite")
    if not (-1.0 <= normal_z <= 1.0):
        raise ValueError("normal_z must be the z component of a unit vector")
    if not (-1.0 <= top_threshold < 0.0):
        raise ValueError("top_threshold must be in [-1, 0)")
    if not (0.0 < bottom_threshold <= 1.0):
        raise ValueError("bottom_threshold must be in (0, 1]")
    if not (0.0 <= vertical_threshold < 1.0):
        raise ValueError("vertical_threshold must be in [0, 1)")

    if normal_z < top_threshold:
        return SurfaceOrientation.TOP
    if normal_z > bottom_threshold:
        return SurfaceOrientation.BOTTOM
    if abs(normal_z) < vertical_threshold:
        return SurfaceOrientation.VERTICAL
    return SurfaceOrientation.OTHER


@dataclass(frozen=True)
class PyramidSample:
    """One visible triangular base together with the observer as pyramid apex."""

    base_area: float
    perpendicular_height: float
    orientation: SurfaceOrientation

    def __post_init__(self) -> None:
        if not isfinite(self.base_area) or self.base_area < 0.0:
            raise ValueError("base_area must be finite and non-negative")
        if not isfinite(self.perpendicular_height) or self.perpendicular_height < 0.0:
            raise ValueError("perpendicular_height must be finite and non-negative")

    @property
    def volume(self) -> float:
        return self.base_area * self.perpendicular_height / 3.0


@dataclass(frozen=True)
class EmbodiedMetrics:
    """Numerical output for one embodied 3D isovist vantage point."""

    vertical_to_horizontal_ratio: Optional[float]
    top_to_bottom_ratio: Optional[float]
    vertical_jaggedness: Optional[float]
    visible_volume: float
    top_volume: float
    bottom_volume: float
    horizontal_volume: float
    top_base_area: float
    bottom_base_area: float
    horizontal_base_area: float
    top_count: int
    bottom_count: int
    horizontal_count: int
    ignored_count: int

