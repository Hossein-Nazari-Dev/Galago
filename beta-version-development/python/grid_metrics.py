import importlib
import isovist_metrics

importlib.reload(isovist_metrics)

from isovist_metrics import IsovistMetrics


class GridMetricRow:

    def __init__(self, result, metrics):
        self.result = result
        self.metrics = metrics
        self.observer_id = getattr(result, "observer_id", None)
        self.position = getattr(result, "position", None)
        self.eye = getattr(result, "eye", None)


    def value(self, metric_name):
        data = self.metrics.as_dict()
        if metric_name not in data or metric_name == "observer_id":
            raise ValueError("unknown metric: {}".format(metric_name))
        return data[metric_name]


    def as_dict(self):
        data = self.metrics.as_dict()
        data["position"] = self.position
        data["eye"] = self.eye
        return data


class GridMetrics:

    def __init__(
        self,
        results,
        metric_name="area",
        reference_direction=None
    ):
        if results is None:
            raise ValueError(
                "results are required"
            )

        if hasattr(results, "results"):
            results = results.results

        if not isinstance(results, (list, tuple)):
            results = [results]

        self.results = list(results)
        self.metric_name = metric_name or "area"
        self.reference_direction = reference_direction
        self.rows = []
        self.warnings = []

        self._calculate()


    def _calculate(self):
        for result in self.results:
            metrics = IsovistMetrics(
                result,
                self.reference_direction
            )

            row = GridMetricRow(
                result,
                metrics
            )

            row.value(self.metric_name)

            self.rows.append(row)
            self.warnings.extend(metrics.warnings)


    @property
    def observer_ids(self):
        return [
            row.observer_id
            for row in self.rows
        ]


    @property
    def value_by_observer_id(self):
        return {
            row.observer_id: row.value(
                self.metric_name
            )
            for row in self.rows
        }


    @property
    def points(self):
        return [
            row.position
            for row in self.rows
        ]


    @property
    def eyes(self):
        return [
            row.eye
            for row in self.rows
        ]


    @property
    def values(self):
        return [
            row.value(self.metric_name)
            for row in self.rows
        ]


    @property
    def building_hit_counts(self):
        return [
            row.value("building_hit_count")
            for row in self.rows
        ]


    @property
    def tree_hit_counts(self):
        return [
            row.value("tree_hit_count")
            for row in self.rows
        ]


    @property
    def hit_counts_by_obstacle_type(self):
        return [
            row.value("hit_counts_by_obstacle_type")
            for row in self.rows
        ]


    @property
    def dictionaries(self):
        return [
            row.as_dict()
            for row in self.rows
        ]


    def __repr__(self):
        return (
            "GridMetrics("
            "metric={!r}, "
            "count={}"
            ")"
        ).format(
            self.metric_name,
            len(self.rows)
        )


if __name__ == "__main__":
    # Inputs: results, metric_name, reference_direction, run
    if run:
        grid_metrics = GridMetrics(
            results,
            metric_name,
            reference_direction
        )

        # Outputs
        out = grid_metrics
        metric_data = grid_metrics
        observer_ids = grid_metrics.observer_ids
        points = grid_metrics.points
        values = grid_metrics.values
        value_by_observer_id = grid_metrics.value_by_observer_id
        building_hit_counts = grid_metrics.building_hit_counts
        tree_hit_counts = grid_metrics.tree_hit_counts
        hit_counts_by_obstacle_type = grid_metrics.hit_counts_by_obstacle_type
        rows = grid_metrics.dictionaries
    else:
        out = None
        metric_data = None
        observer_ids = []
        points = []
        values = []
        value_by_observer_id = {}
        building_hit_counts = []
        tree_hit_counts = []
        hit_counts_by_obstacle_type = []
        rows = []
