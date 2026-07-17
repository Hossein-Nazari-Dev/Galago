"""Shared opaque ray-intersection payloads for Grasshopper components."""

from __future__ import annotations

from dataclasses import dataclass

import Rhino.Geometry as rg


@dataclass(frozen=True)
class RayIntersectionRecord:
    ray_index: int
    obstacle_index: int
    obstacle: rg.GeometryBase
    ray: rg.Line
    hit_point: rg.Point3d
    distance: float


@dataclass(frozen=True)
class IsovistIntersectionData:
    ray_count: int
    records: tuple

    @property
    def hit_count(self):
        return len(self.records)

    @property
    def obstacle_count(self):
        return len({record.obstacle_index for record in self.records})

    def __str__(self):
        return "IsovistIntersectionData(rays={0}, hits={1}, obstacles={2})".format(
            self.ray_count, self.hit_count, self.obstacle_count
        )
