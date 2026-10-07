def _as_observers(value):
    if value is None:
        return []

    if hasattr(value, "observers"):
        return list(value.observers)

    if isinstance(value, (list, tuple)):
        observers = []
        for item in value:
            observers.extend(
                _as_observers(item)
            )
        return observers

    if hasattr(value, "observer_id") or hasattr(value, "position"):
        return [value]

    return []


def _has_value(value):
    return value is not None and value != ""


class ObserverSelector:

    def __init__(
        self,
        observer_source,
        index=None,
        observer_id=None,
        point=None
    ):
        self.observers = _as_observers(
            observer_source
        )
        self.index = index
        self.query_observer_id = observer_id
        self.query_point = point
        self.observer = self._select()


    def _select(self):
        if _has_value(self.query_observer_id):
            selected_id = str(
                self.query_observer_id
            )

            for observer in self.observers:
                if getattr(observer, "observer_id", None) == selected_id:
                    return observer

            return None

        if self.index is not None:
            try:
                index = int(
                    self.index
                )
            except Exception:
                return None

            if 0 <= index < len(self.observers):
                return self.observers[index]

            return None

        if self.query_point is not None:
            return self._nearest_to_point(
                self.query_point
            )

        return None


    def _nearest_to_point(self, point):
        best_observer = None
        best_distance = None

        for observer in self.observers:
            observer_point = getattr(
                observer,
                "position",
                None
            )

            if observer_point is None:
                continue

            try:
                distance = observer_point.DistanceTo(
                    point
                )
            except Exception:
                continue

            if best_distance is None or distance < best_distance:
                best_distance = distance
                best_observer = observer

        return best_observer


    @property
    def observer_id(self):
        return getattr(
            self.observer,
            "observer_id",
            None
        )


    @property
    def point(self):
        return getattr(
            self.observer,
            "position",
            None
        )


    @property
    def eye(self):
        return getattr(
            self.observer,
            "eye",
            None
        )


    @property
    def fov(self):
        return getattr(
            self.observer,
            "fov",
            None
        )


    @property
    def grid_index(self):
        return getattr(
            self.observer,
            "grid_index",
            None
        )


    @property
    def grid_row(self):
        return getattr(
            self.observer,
            "grid_row",
            None
        )


    @property
    def grid_column(self):
        return getattr(
            self.observer,
            "grid_column",
            None
        )


    def __repr__(self):
        return (
            "ObserverSelector("
            "selected={!r}"
            ")"
        ).format(
            self.observer_id
        )


if __name__ == "__main__":
    # Inputs: observer_source, index, observer_id, point
    selector = ObserverSelector(
        observer_source,
        index,
        observer_id,
        point
    )

    # Outputs
    out = selector
    observer = selector.observer
    selected_id = selector.observer_id
    selected_point = selector.point
    eye = selector.eye
    fov = selector.fov
    grid_index = selector.grid_index
    grid_row = selector.grid_row
    grid_column = selector.grid_column
