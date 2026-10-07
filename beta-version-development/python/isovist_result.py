class RayResult:

    def __init__(
        self,
        ray,
        end_point,
        distance,
        hit=False,
        hit_point=None,
        obstacle_id=None,
        obstacle_type=None
    ):
        self.ray = ray
        self.end_point = end_point
        self.distance = float(distance)
        self.hit = bool(hit)
        self.hit_point = hit_point
        self.obstacle_id = obstacle_id
        self.obstacle_type = obstacle_type


class IsovistResult:

    def __init__(
        self,
        observer=None,
        fov=None,
        observer_id=None,
        observer_set_id=None,
        position=None,
        eye=None,
        fov_type=None,
        fov_depth=None,
        boundary=None,
        rays=None,
        status="valid",
        warnings=None
    ):
        self.observer_id = observer_id
        self.observer_set_id = observer_set_id
        self.position = position
        self.eye = eye
        self.fov_type = fov_type
        self.fov_depth = fov_depth

        if observer is not None:
            if self.observer_id is None:
                self.observer_id = getattr(
                    observer,
                    "observer_id",
                    None
                )

            if self.observer_set_id is None:
                self.observer_set_id = getattr(
                    observer,
                    "observer_set_id",
                    None
                )

            if self.position is None:
                self.position = getattr(
                    observer,
                    "position",
                    None
                )

            if self.eye is None:
                self.eye = getattr(
                    observer,
                    "eye",
                    None
                )

        if fov is not None:
            if self.fov_type is None:
                self.fov_type = getattr(
                    fov,
                    "fov_type",
                    None
                )

            if self.fov_depth is None:
                self.fov_depth = getattr(
                    fov,
                    "depth",
                    None
                )

        self.boundary = boundary
        self.rays = list(rays or [])
        self.status = status
        self.warnings = list(warnings or [])


    @property
    def ray_lines(self):
        return [
            ray.ray
            for ray in self.rays
        ]


    @property
    def end_points(self):
        return [
            ray.end_point
            for ray in self.rays
        ]


    @property
    def hit_points(self):
        return [
            ray.hit_point
            for ray in self.rays
            if ray.hit_point is not None
        ]


    @property
    def hit_flags(self):
        return [
            ray.hit
            for ray in self.rays
        ]


    @property
    def distances(self):
        return [
            ray.distance
            for ray in self.rays
        ]


    @property
    def obstacle_ids(self):
        return [
            ray.obstacle_id
            for ray in self.rays
        ]


    @property
    def obstacle_types(self):
        return [
            ray.obstacle_type
            for ray in self.rays
        ]


    @property
    def hit_counts_by_obstacle_type(self):
        counts = {}

        for ray in self.rays:
            if not ray.hit:
                continue

            obstacle_type = ray.obstacle_type or "unknown"
            counts[obstacle_type] = counts.get(
                obstacle_type,
                0
            ) + 1

        return counts


    @property
    def ray_count(self):
        return len(self.rays)


    @property
    def hit_count(self):
        return sum(
            1
            for ray in self.rays
            if ray.hit
        )


    @property
    def miss_count(self):
        return self.ray_count - self.hit_count


    def __repr__(self):
        return (
            "IsovistResult("
            "observer_id={!r}, "
            "rays={}, "
            "status={!r}"
            ")"
        ).format(
            self.observer_id,
            self.ray_count,
            self.status
        )


class IsovistResultSet:

    def __init__(
        self,
        results=None,
        status="valid",
        warnings=None
    ):
        self.results = list(results or [])
        self.status = status
        self.warnings = list(warnings or [])


    @property
    def count(self):
        return len(self.results)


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
    def observer_ids(self):
        return [
            result.observer_id
            for result in self.results
        ]


    @property
    def statuses(self):
        return [
            result.status
            for result in self.results
        ]


    def __len__(self):
        return self.count


    def __iter__(self):
        return iter(
            self.results
        )


    def __repr__(self):
        return (
            "IsovistResultSet("
            "count={}, "
            "status={!r}"
            ")"
        ).format(
            self.count,
            self.status
        )


if __name__ == "__main__":
    # Inputs: observer, fov, boundary, rays, status, warnings
    result = IsovistResult(
        observer=observer,
        fov=fov,
        boundary=boundary,
        rays=rays,
        status=status,
        warnings=warnings
    )

    # Outputs
    out = result
