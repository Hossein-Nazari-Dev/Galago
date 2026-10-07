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


class ObserverDataReader:

    def __init__(self, observer_source):
        self.observers = _as_observers(
            observer_source
        )


    @property
    def observer_ids(self):
        return [
            getattr(observer, "observer_id", None)
            for observer in self.observers
        ]


    @property
    def observer_set_ids(self):
        return [
            getattr(observer, "observer_set_id", None)
            for observer in self.observers
        ]


    @property
    def points(self):
        return [
            getattr(observer, "position", None)
            for observer in self.observers
        ]


    @property
    def eyes(self):
        return [
            getattr(observer, "eye", None)
            for observer in self.observers
        ]


    @property
    def fovs(self):
        return [
            getattr(observer, "fov", None)
            for observer in self.observers
        ]


    @property
    def rows(self):
        return [
            getattr(observer, "grid_row", None)
            for observer in self.observers
        ]


    @property
    def columns(self):
        return [
            getattr(observer, "grid_column", None)
            for observer in self.observers
        ]


    @property
    def indices(self):
        return [
            getattr(observer, "grid_index", None)
            for observer in self.observers
        ]


    @property
    def records(self):
        return [
            {
                "observer_id": getattr(observer, "observer_id", None),
                "observer_set_id": getattr(observer, "observer_set_id", None),
                "point": getattr(observer, "position", None),
                "eye": getattr(observer, "eye", None),
                "fov": getattr(observer, "fov", None),
                "row": getattr(observer, "grid_row", None),
                "column": getattr(observer, "grid_column", None),
                "index": getattr(observer, "grid_index", None),
            }
            for observer in self.observers
        ]


    def __repr__(self):
        return (
            "ObserverDataReader("
            "observers={}"
            ")"
        ).format(
            len(self.observers)
        )


if __name__ == "__main__":
    # Inputs: observer_source
    reader = ObserverDataReader(
        observer_source
    )

    # Outputs
    out = reader
    observers = reader.observers
    observer_ids = reader.observer_ids
    observer_set_ids = reader.observer_set_ids
    points = reader.points
    eyes = reader.eyes
    fovs = reader.fovs
    rows = reader.rows
    columns = reader.columns
    indices = reader.indices
    records = reader.records
