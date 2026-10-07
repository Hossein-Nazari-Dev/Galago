import importlib

import environment
import fov2d
import isovist_2d_solver
import point_observer

importlib.reload(environment)
importlib.reload(fov2d)
importlib.reload(isovist_2d_solver)
importlib.reload(point_observer)

from environment import Environment
from fov2d import FOV2D
from isovist_2d_solver import Isovist2DSolver
from point_observer import PointObserver


def _as_list(value):
    if value is None:
        return []
    if isinstance(value, (list, tuple)):
        return list(value)
    return [value]


def _is_point(value):
    return all(
        hasattr(value, name)
        for name in ("X", "Y", "Z")
    )


def _attach_fov(observer_source, fov, eye_height):
    if hasattr(observer_source, "observers"):
        if getattr(observer_source, "fov", None) is None:
            observer_source.fov = fov

        for observer in observer_source.observers:
            if getattr(observer, "fov", None) is None:
                observer.fov = fov

        return observer_source

    if hasattr(observer_source, "eye"):
        if getattr(observer_source, "fov", None) is None:
            observer_source.fov = fov
        return observer_source

    if _is_point(observer_source):
        return PointObserver(
            position=observer_source,
            eye_height=eye_height,
            fov=fov
        )

    raise TypeError(
        "observer_source must contain points, PointObserver, or GridObserver"
    )


class Isovist2DCompact:

    def __init__(
        self,
        observer_source,
        obstacles=None,
        angle=360,
        resolution=5,
        depth=10,
        direction=None,
        eye_height=0.0,
        tolerance=0.001,
        environment_id=None
    ):
        self.fov = FOV2D(
            angle=angle,
            resolution=resolution,
            depth=depth,
            direction=direction
        )

        self.observers = [
            _attach_fov(
                source,
                self.fov,
                eye_height
            )
            for source in _as_list(observer_source)
        ]

        self.environment = Environment(
            observers=self.observers,
            obstacles=obstacles,
            environment_id=environment_id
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


    def __repr__(self):
        return (
            "Isovist2DCompact("
            "results={}, "
            "observers={}, "
            "obstacles={}"
            ")"
        ).format(
            self.results.count,
            self.environment.observer_count,
            self.environment.obstacle_count
        )


if __name__ == "__main__":
    # Inputs: observer_source, obstacles, angle, resolution, depth, direction, eye_height, tolerance, environment_id, run
    if run:
        compact = Isovist2DCompact(
            observer_source=observer_source,
            obstacles=obstacles,
            angle=angle,
            resolution=resolution,
            depth=depth,
            direction=direction,
            eye_height=eye_height,
            tolerance=tolerance,
            environment_id=environment_id
        )

        # Outputs
        out = compact
        results = compact.results
        result = compact.results
        environment = compact.environment
        observers = compact.observers
        boundaries = compact.boundaries
        rays = compact.rays
    else:
        out = None
        results = None
        result = None
        environment = None
        observers = []
        boundaries = []
        rays = []
