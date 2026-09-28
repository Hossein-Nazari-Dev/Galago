class Environment:

    _counter = 0

    def __init__(
        self,
        observers=None,
        obstacles=None,
        environment_id=None
    ):
        self.environment_id = self._make_id(
            environment_id
        )

        self.observers = self._prepare_observers(
            observers
        )

        self.obstacles = self._prepare_obstacles(
            obstacles
        )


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
            "obstacles={}"
            ")"
        ).format(
            self.environment_id,
            self.observer_count,
            self.obstacle_count
        )


if __name__ == "__main__":
    # Inputs: observers, obstacles, environment_id
    environment = Environment(
        observers=observers,
        obstacles=obstacles,
        environment_id=environment_id
    )

    # Outputs
    out = environment
