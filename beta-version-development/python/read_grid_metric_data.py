class GridMetricDataReader:

    def __init__(self, metric_data):
        if metric_data is None:
            raise ValueError(
                "metric_data is required"
            )

        self.metric_data = metric_data


    @property
    def metric_name(self):
        return getattr(
            self.metric_data,
            "metric_name",
            None
        )


    @property
    def observer_ids(self):
        return list(
            getattr(
                self.metric_data,
                "observer_ids",
                []
            )
        )


    @property
    def points(self):
        return list(
            getattr(
                self.metric_data,
                "points",
                []
            )
        )


    @property
    def eyes(self):
        return list(
            getattr(
                self.metric_data,
                "eyes",
                []
            )
        )


    @property
    def values(self):
        return list(
            getattr(
                self.metric_data,
                "values",
                []
            )
        )


    @property
    def value_by_observer_id(self):
        return dict(
            getattr(
                self.metric_data,
                "value_by_observer_id",
                {}
            )
        )


    @property
    def building_hit_counts(self):
        return list(
            getattr(
                self.metric_data,
                "building_hit_counts",
                []
            )
        )


    @property
    def tree_hit_counts(self):
        return list(
            getattr(
                self.metric_data,
                "tree_hit_counts",
                []
            )
        )


    @property
    def hit_counts_by_obstacle_type(self):
        return list(
            getattr(
                self.metric_data,
                "hit_counts_by_obstacle_type",
                []
            )
        )


    @property
    def rows(self):
        return list(
            getattr(
                self.metric_data,
                "dictionaries",
                []
            )
        )


if __name__ == "__main__":
    # Inputs: metric_data
    reader = GridMetricDataReader(
        metric_data
    )

    # Outputs
    out = reader
    metric_name = reader.metric_name
    observer_ids = reader.observer_ids
    points = reader.points
    eyes = reader.eyes
    values = reader.values
    value_by_observer_id = reader.value_by_observer_id
    building_hit_counts = reader.building_hit_counts
    tree_hit_counts = reader.tree_hit_counts
    hit_counts_by_obstacle_type = reader.hit_counts_by_obstacle_type
    rows = reader.rows
