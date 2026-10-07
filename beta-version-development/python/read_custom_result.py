def _as_list(value):
    if value is None:
        return []
    if hasattr(value, "results"):
        return list(value.results)
    if isinstance(value, (list, tuple)):
        return list(value)
    return [value]


def _distance(a, b):
    if a is None or b is None:
        return None
    return a.DistanceTo(
        b
    )


class CustomResultReader:

    def __init__(
        self,
        results,
        observer_id=None,
        point=None
    ):
        self.results = _as_list(
            results
        )
        self.observer_id = str(observer_id) if observer_id else None
        self.point = point
        self.result = self._select()


    def _select_by_id(self):
        if self.observer_id is None:
            return None

        for result in self.results:
            if str(getattr(result, "observer_id", None)) == self.observer_id:
                return result

        return None


    def _select_by_point(self):
        if self.point is None:
            return None

        best_result = None
        best_distance = None

        for result in self.results:
            distance = _distance(
                self.point,
                getattr(result, "position", None)
            )

            if distance is None:
                continue

            if best_distance is None or distance < best_distance:
                best_distance = distance
                best_result = result

        return best_result


    def _select(self):
        result = self._select_by_id()

        if result is not None:
            return result

        return self._select_by_point()


    @property
    def found(self):
        return self.result is not None


    @property
    def selected_observer_id(self):
        if self.result is None:
            return None
        return self.result.observer_id


    @property
    def boundary(self):
        if self.result is None:
            return None
        return self.result.boundary


    @property
    def rays(self):
        if self.result is None:
            return []
        return self.result.ray_lines


    @property
    def hit_points(self):
        if self.result is None:
            return []
        return self.result.hit_points


    @property
    def distances(self):
        if self.result is None:
            return []
        return self.result.distances


    @property
    def hit_flags(self):
        if self.result is None:
            return []
        return self.result.hit_flags


    @property
    def obstacle_ids(self):
        if self.result is None:
            return []
        return self.result.obstacle_ids


if __name__ == "__main__":
    # Inputs: results, observer_id, point
    reader = CustomResultReader(
        results,
        observer_id,
        point
    )

    # Outputs
    found = reader.found
    selected_observer_id = reader.selected_observer_id
    result = reader.result
    boundary = reader.boundary
    rays = reader.rays
    hit_points = reader.hit_points
    distances = reader.distances
    hit_flags = reader.hit_flags
    obstacle_ids = reader.obstacle_ids
    out = reader
