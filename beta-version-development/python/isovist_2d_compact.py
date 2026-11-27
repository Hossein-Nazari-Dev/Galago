import importlib

import environment
import fov2d
import isovist_2d_solver
import obstacle
import point_observer

importlib.reload(environment)
importlib.reload(fov2d)
importlib.reload(isovist_2d_solver)
importlib.reload(obstacle)
importlib.reload(point_observer)

from environment import Environment
from fov2d import FOV2D
from isovist_2d_solver import Isovist2DSolver
from obstacle import Obstacle
from point_observer import PointObserver


def _as_list(value):
    if value is None:
        return []
    if isinstance(value, (list, tuple)):
        return list(value)
    return [value]


def _make_obstacles(geometries):
    obstacles = []

    for index, geometry in enumerate(_as_list(geometries)):
        if hasattr(geometry, "geometry"):
            obstacles.append(
                geometry
            )
            continue

        obstacles.append(
            Obstacle(
                geometry,
                "compact_obstacle_{:03d}".format(index)
            )
        )

    return obstacles


class Isovist2DCompact:

    def __init__(
        self,
        observer_points,
        obstacles=None,
        resolution=5,
        depth=10,
        tolerance=0.001
    ):
        self.fov = FOV2D(
            angle=360,
            resolution=resolution,
            depth=depth
        )

        self.observers = [
            PointObserver(
                position=point,
                eye_height=0.0,
                fov=self.fov,
                observer_id="compact_{:03d}".format(index)
            )
            for index, point in enumerate(_as_list(observer_points))
        ]

        self.obstacles = _make_obstacles(
            obstacles
        )

        self.environment = Environment(
            observers=self.observers,
            obstacles=self.obstacles
        )

        self.solver = Isovist2DSolver(
            self.environment,
            tolerance
        )

        self.results = self.solver.result_set


    @property
    def boundaries(self):
        return self.results.boundaries


    @property
    def rays(self):
        return self.results.rays


    @property
    def end_points(self):
        points = []

        for result in self.results:
            points.extend(
                result.end_points
            )

        return points


    def __repr__(self):
        return (
            "Isovist2DCompact("
            "results={}, "
            "observers={}, "
            "obstacles={}"
            ")"
        ).format(
            self.results.count,
            len(self.observers),
            len(self.obstacles)
        )


if __name__ == "__main__":
    # Inputs: observer_points, obstacles, resolution, depth, tolerance, run
    if run:
        compact = Isovist2DCompact(
            observer_points=observer_points,
            obstacles=obstacles,
            resolution=resolution,
            depth=depth,
            tolerance=tolerance
        )

        # Outputs
        out = compact
        results = compact.results
        result = compact.results
        boundaries = compact.boundaries
        rays = compact.rays
        end_points = compact.end_points
    else:
        out = None
        results = None
        result = None
        boundaries = []
        rays = []
        end_points = []
