import math


def _point_inside_geometry(point, geometry, tolerance=0.001):
    if point is None or geometry is None:
        return False

    is_point_inside = getattr(
        geometry,
        "IsPointInside",
        None
    )

    if not callable(is_point_inside):
        return False

    try:
        return bool(
            is_point_inside(
                point,
                tolerance,
                True
            )
        )
    except TypeError:
        try:
            return bool(
                is_point_inside(
                    point
                )
            )
        except Exception:
            return False
    except Exception:
        return False


class Environment:

    _counter = 0

    def __init__(
        self,
        observers=None,
        obstacles=None,
        environment_id=None,
        grid_observer_clearance=0.0
    ):
        self.environment_id = self._make_id(
            environment_id
        )

        self.grid_observer_clearance = float(
            grid_observer_clearance or 0.0
        )

        if (
            not math.isfinite(self.grid_observer_clearance)
            or self.grid_observer_clearance < 0
        ):
            raise ValueError(
                "grid_observer_clearance must be zero or greater"
            )

        self.observer_sources = []

        self.observers = self._prepare_observers(
            observers
        )

        self.obstacles = self._prepare_obstacles(
            obstacles
        )

        self._tag_grid_cells()


    @classmethod
    def _make_id(cls, environment_id):

        if environment_id is not None:
            return str(environment_id)

        environment_id = "env_{:03d}".format(
            cls._counter
        )

        cls._counter += 1

        return environment_id


    def _prepare_observers(self, observers):

        if observers is None:
            return []

        if not isinstance(observers, (list, tuple)):
            observers = [observers]

        result = []

        for observer in observers:
            self.observer_sources.append(
                observer
            )

            if hasattr(observer, "observers"):

                result.extend(
                    list(observer.observers)
                )

            elif hasattr(observer, "eye") and hasattr(observer, "fov"):

                result.append(
                    observer
                )

            else:

                raise TypeError(
                    "Environment observers must be "
                    "PointObserver or GridObserver"
                )

        return result


    def _prepare_obstacles(self, obstacles):

        if obstacles is None:
            return []

        if not isinstance(obstacles, (list, tuple)):
            obstacles = [obstacles]

        result = []

        for obstacle in obstacles:

            if not hasattr(obstacle, "geometry"):

                raise TypeError(
                    "Environment obstacles must be "
                    "Obstacle objects"
                )

            result.append(
                obstacle
            )

        return result


    def _tag_grid_cells(self):
        for observer_source in self.observer_sources:
            mesh_cells = getattr(
                observer_source,
                "mesh_cells",
                None
            )

            if mesh_cells is None:
                continue

            for index, cell in enumerate(mesh_cells):
                cell["cell_index"] = index
                cell["blocked"] = False
                cell["blocked_obstacle_id"] = None
                cell["blocked_obstacle_type"] = None

                center = cell.get(
                    "center",
                    None
                )

                for obstacle in self.obstacles:
                    if _point_inside_geometry(
                        center,
                        getattr(obstacle, "geometry", None)
                    ):
                        cell["blocked"] = True
                        cell["blocked_obstacle_id"] = getattr(
                            obstacle,
                            "obstacle_id",
                            None
                        )
                        cell["blocked_obstacle_type"] = getattr(
                            obstacle,
                            "obstacle_type",
                            None
                        )
                        break


    @property
    def observer_count(self):
        return len(self.observers)


    @property
    def obstacle_count(self):
        return len(self.obstacles)


    @property
    def is_empty(self):
        return (
            self.observer_count == 0
            and self.obstacle_count == 0
        )


    def __len__(self):
        return (
            self.observer_count
            + self.obstacle_count
        )


    def __repr__(self):

        return (
            "Environment("
            "id={!r}, "
            "observers={}, "
            "obstacles={}, "
            "grid_observer_clearance={:.3f}"
            ")"
        ).format(
            self.environment_id,
            self.observer_count,
            self.obstacle_count,
            self.grid_observer_clearance
        )


if __name__ == "__main__":
    # Inputs: observers, obstacles, environment_id, grid_observer_clearance
    environment = Environment(
        observers=observers,
        obstacles=obstacles,
        environment_id=environment_id,
        grid_observer_clearance=grid_observer_clearance
    )

    # Outputs
    out = environment
