import importlib
import isovist_metrics

importlib.reload(isovist_metrics)

from isovist_metrics import IsovistMetrics


def _as_list(value):
    if value is None:
        return []
    if hasattr(value, "results"):
        return list(value.results)
    if isinstance(value, (list, tuple)):
        return list(value)
    return [value]


class IsovistResultReader:

    def __init__(self, results, reference_direction=None):
        self.results = _as_list(
            results
        )
        self.reference_direction = reference_direction
        self.metrics = [
            IsovistMetrics(
                result,
                reference_direction
            )
            for result in self.results
        ]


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


    @property
    def areas(self):
        return [
            metrics.area
            for metrics in self.metrics
        ]


    @property
    def perimeters(self):
        return [
            metrics.perimeter
            for metrics in self.metrics
        ]


    @property
    def min_distances(self):
        return [
            metrics.min_distance
            for metrics in self.metrics
        ]


    @property
    def mean_distances(self):
        return [
            metrics.mean_distance
            for metrics in self.metrics
        ]


    @property
    def max_distances(self):
        return [
            metrics.max_distance
            for metrics in self.metrics
        ]


    @property
    def radial_spreads(self):
        return [
            metrics.radial_spread
            for metrics in self.metrics
        ]


    @property
    def circularities(self):
        return [
            metrics.circularity
            for metrics in self.metrics
        ]


    @property
    def inverse_circularities(self):
        return [
            metrics.inverse_circularity
            for metrics in self.metrics
        ]


    @property
    def drift_magnitudes(self):
        return [
            metrics.drift_magnitude
            for metrics in self.metrics
        ]


    @property
    def drift_angles(self):
        return [
            metrics.drift_angle
            for metrics in self.metrics
        ]


    @property
    def hit_counts(self):
        return [
            metrics.hit_count
            for metrics in self.metrics
        ]


    @property
    def building_hit_counts(self):
        return [
            metrics.building_hit_count
            for metrics in self.metrics
        ]


    @property
    def tree_hit_counts(self):
        return [
            metrics.tree_hit_count
            for metrics in self.metrics
        ]


    @property
    def hit_counts_by_obstacle_type(self):
        return [
            metrics.hit_counts_by_obstacle_type
            for metrics in self.metrics
        ]


    @property
    def miss_counts(self):
        return [
            metrics.miss_count
            for metrics in self.metrics
        ]


    @property
    def ray_counts(self):
        return [
            metrics.ray_count
            for metrics in self.metrics
        ]


    @property
    def hit_ratios(self):
        return [
            metrics.hit_ratio
            for metrics in self.metrics
        ]


    @property
    def convex_deficiencies(self):
        return [
            metrics.convex_deficiency
            for metrics in self.metrics
        ]


    @property
    def area_moment_elongations(self):
        return [
            metrics.area_moment_elongation
            for metrics in self.metrics
        ]


    @property
    def dictionaries(self):
        return [
            metrics.as_dict()
            for metrics in self.metrics
        ]


    def __repr__(self):
        return (
            "IsovistResultReader("
            "results={}"
            ")"
        ).format(
            len(self.results)
        )


if __name__ == "__main__":
    # Inputs: results, reference_direction
    # reference_direction defaults to World X when empty.
    reader = IsovistResultReader(
        results,
        reference_direction
    )

    # Outputs
    observer_ids = reader.observer_ids
    statuses = reader.statuses
    areas = reader.areas
    perimeters = reader.perimeters
    min_distances = reader.min_distances
    mean_distances = reader.mean_distances
    max_distances = reader.max_distances
    radial_spreads = reader.radial_spreads
    circularities = reader.circularities
    inverse_circularities = reader.inverse_circularities
    drift_magnitudes = reader.drift_magnitudes
    drift_angles = reader.drift_angles
    hit_counts = reader.hit_counts
    building_hit_counts = reader.building_hit_counts
    tree_hit_counts = reader.tree_hit_counts
    hit_counts_by_obstacle_type = reader.hit_counts_by_obstacle_type
    miss_counts = reader.miss_counts
    ray_counts = reader.ray_counts
    hit_ratios = reader.hit_ratios
    convex_deficiencies = reader.convex_deficiencies
    area_moment_elongations = reader.area_moment_elongations
    rows = reader.dictionaries
    out = reader
