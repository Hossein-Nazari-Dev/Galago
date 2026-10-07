def _as_list(value):
    if value is None:
        return []
    if hasattr(value, "results"):
        return list(value.results)
    if isinstance(value, (list, tuple)):
        return list(value)
    return [value]


class IsovistGeometryReader:

    def __init__(self, results):
        self.results = _as_list(
            results
        )


    @property
    def observer_ids(self):
        return [
            result.observer_id
            for result in self.results
        ]


    @property
    def boundaries(self):
        return [
            result.boundary
            for result in self.results
            if result.boundary is not None
        ]


    @property
    def rays(self):
        items = []

        for result in self.results:
            items.extend(
                result.ray_lines
            )

        return items


    @property
    def rays_by_result(self):
        return [
            result.ray_lines
            for result in self.results
        ]


    @property
    def end_points(self):
        items = []

        for result in self.results:
            items.extend(
                result.end_points
            )

        return items


    @property
    def end_points_by_result(self):
        return [
            result.end_points
            for result in self.results
        ]


    @property
    def hit_points(self):
        items = []

        for result in self.results:
            items.extend(
                result.hit_points
            )

        return items


    @property
    def hit_points_by_result(self):
        return [
            result.hit_points
            for result in self.results
        ]


    @property
    def distances_by_result(self):
        return [
            result.distances
            for result in self.results
        ]


    @property
    def hit_flags_by_result(self):
        return [
            result.hit_flags
            for result in self.results
        ]


    @property
    def obstacle_ids_by_result(self):
        return [
            result.obstacle_ids
            for result in self.results
        ]


    @property
    def obstacle_types_by_result(self):
        return [
            result.obstacle_types
            for result in self.results
        ]


    def __repr__(self):
        return (
            "IsovistGeometryReader("
            "results={}"
            ")"
        ).format(
            len(self.results)
        )


if __name__ == "__main__":
    # Inputs: results
    reader = IsovistGeometryReader(
        results
    )

    # Outputs
    observer_ids = reader.observer_ids
    boundaries = reader.boundaries
    rays = reader.rays
    rays_by_result = reader.rays_by_result
    end_points = reader.end_points
    end_points_by_result = reader.end_points_by_result
    hit_points = reader.hit_points
    hit_points_by_result = reader.hit_points_by_result
    distances_by_result = reader.distances_by_result
    hit_flags_by_result = reader.hit_flags_by_result
    obstacle_ids_by_result = reader.obstacle_ids_by_result
    obstacle_types_by_result = reader.obstacle_types_by_result
    out = reader
