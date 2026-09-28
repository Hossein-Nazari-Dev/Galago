import math
import Rhino.Geometry as rg


def _safe_ratio(numerator, denominator, tolerance=1e-12):
    if denominator is None:
        return None
    if abs(denominator) <= tolerance:
        return None
    return numerator / denominator


def _curve_area(curve):
    if curve is None:
        return None

    properties = rg.AreaMassProperties.Compute(curve)

    if properties is None:
        return None

    area = properties.Area
    properties.Dispose()
    return area


def _curve_centroid(curve):
    if curve is None:
        return None

    properties = rg.AreaMassProperties.Compute(curve)

    if properties is None:
        return None

    centroid = properties.Centroid
    properties.Dispose()
    return centroid


def _curve_length(curve):
    if curve is None:
        return None
    return curve.GetLength()


def _mean(values):
    if not values:
        return None
    return sum(values) / float(len(values))


def _population_std(values):
    if not values:
        return None

    mean = _mean(values)
    variance = sum(
        (value - mean) ** 2
        for value in values
    ) / float(len(values))

    return math.sqrt(variance)


def _direction_angle_xy(vector):
    if vector is None:
        return None

    direction = rg.Vector3d(
        vector.X,
        vector.Y,
        0
    )

    if not direction.Unitize():
        return None

    return math.atan2(
        direction.Y,
        direction.X
    )


def _signed_angle_degrees(reference, target):
    if reference is None or target is None:
        return None

    delta = target - reference

    while delta <= -math.pi:
        delta += 2 * math.pi

    while delta > math.pi:
        delta -= 2 * math.pi

    return math.degrees(delta)


class IsovistMetrics:

    def __init__(self, result, reference_direction=None):
        if result is None:
            raise ValueError(
                "result is required"
            )

        self.result = result
        self.reference_direction = reference_direction
        self.warnings = []

        self._calculate()


    def _calculate(self):
        boundary = getattr(
            self.result,
            "boundary",
            None
        )

        distances = list(
            getattr(
                self.result,
                "distances",
                []
            )
        )

        self.area = _curve_area(boundary)
        self.perimeter = _curve_length(boundary)

        self.min_distance = min(distances) if distances else None
        self.mean_distance = _mean(distances)
        self.max_distance = max(distances) if distances else None
        self.radial_spread = _population_std(distances)

        self.circularity = None
        if self.area is not None and self.perimeter is not None:
            self.circularity = _safe_ratio(
                4.0 * math.pi * self.area,
                self.perimeter ** 2
            )

        self.inverse_circularity = None
        if self.area is not None and self.perimeter is not None:
            self.inverse_circularity = _safe_ratio(
                self.perimeter ** 2,
                4.0 * math.pi * self.area
            )

        centroid = _curve_centroid(boundary)
        eye = getattr(
            self.result,
            "eye",
            None
        )

        self.centroid = centroid
        self.drift_magnitude = None
        self.drift_angle = None

        if centroid is not None and eye is not None:
            drift = rg.Vector3d(
                centroid.X - eye.X,
                centroid.Y - eye.Y,
                0
            )

            self.drift_magnitude = drift.Length

            if self.drift_magnitude > 1e-12:
                reference_angle = _direction_angle_xy(
                    self.reference_direction
                )

                if reference_angle is not None:
                    drift_angle = math.atan2(
                        drift.Y,
                        drift.X
                    )

                    self.drift_angle = _signed_angle_degrees(
                        reference_angle,
                        drift_angle
                    )

        self.hit_count = getattr(
            self.result,
            "hit_count",
            None
        )

        self.miss_count = getattr(
            self.result,
            "miss_count",
            None
        )

        self.ray_count = getattr(
            self.result,
            "ray_count",
            len(distances)
        )

        self.hit_ratio = None
        if self.hit_count is not None:
            self.hit_ratio = _safe_ratio(
                float(self.hit_count),
                float(self.ray_count)
            )

        self.convex_deficiency = None
        self.area_moment_elongation = None
        self.warnings.append(
            "convex_deficiency is not implemented in beta metrics"
        )
        self.warnings.append(
            "area_moment_elongation needs true area moments and is not implemented"
        )


    def as_dict(self):
        return {
            "observer_id": getattr(self.result, "observer_id", None),
            "area": self.area,
            "perimeter": self.perimeter,
            "min_distance": self.min_distance,
            "mean_distance": self.mean_distance,
            "max_distance": self.max_distance,
            "radial_spread": self.radial_spread,
            "circularity": self.circularity,
            "inverse_circularity": self.inverse_circularity,
            "drift_magnitude": self.drift_magnitude,
            "drift_angle": self.drift_angle,
            "hit_count": self.hit_count,
            "miss_count": self.miss_count,
            "ray_count": self.ray_count,
            "hit_ratio": self.hit_ratio,
            "convex_deficiency": self.convex_deficiency,
            "area_moment_elongation": self.area_moment_elongation,
        }


    def __repr__(self):
        return (
            "IsovistMetrics("
            "observer_id={!r}, "
            "area={!r}, "
            "perimeter={!r}, "
            "mean_distance={!r}"
            ")"
        ).format(
            getattr(self.result, "observer_id", None),
            self.area,
            self.perimeter,
            self.mean_distance
        )


if __name__ == "__main__":
    # Inputs: result, reference_direction
    metrics = IsovistMetrics(
        result,
        reference_direction
    )

    # Outputs
    out = metrics
    values = metrics.as_dict()
    warnings = metrics.warnings
