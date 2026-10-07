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

    polygon = _curve_points_xy(curve)
    if polygon:
        return abs(_polygon_signed_area(polygon))

    properties = rg.AreaMassProperties.Compute(curve)

    if properties is None:
        return None

    area = properties.Area
    properties.Dispose()
    return area


def _curve_centroid(curve):
    if curve is None:
        return None

    polygon = _curve_points_xy(curve)
    if polygon:
        centroid = _polygon_centroid(polygon)
        if centroid is not None:
            return rg.Point3d(
                centroid[0],
                centroid[1],
                polygon[0].Z
            )

    properties = rg.AreaMassProperties.Compute(curve)

    if properties is None:
        return None

    centroid = properties.Centroid
    properties.Dispose()
    return centroid


def _curve_length(curve):
    if curve is None:
        return None
    polygon = _curve_points_xy(curve)
    if polygon:
        length = 0.0
        for i, point in enumerate(polygon):
            other = polygon[
                (i + 1) % len(polygon)
            ]
            length += point.DistanceTo(other)
        return length
    return curve.GetLength()


def _curve_points_xy(curve):
    if curve is None:
        return []

    if isinstance(curve, (list, tuple)):
        points = list(curve)
    else:
        try:
            points = list(curve)
        except TypeError:
            points = []

    if not points and hasattr(curve, "TryGetPolyline"):
        try:
            success, polyline = curve.TryGetPolyline()
            if success:
                points = list(polyline)
        except Exception:
            points = []

    if not points:
        return []

    cleaned = []
    for point in points:
        if not all(hasattr(point, name) for name in ("X", "Y", "Z")):
            return []
        if cleaned and point.DistanceTo(cleaned[-1]) <= 1e-9:
            continue
        cleaned.append(point)

    if len(cleaned) > 1 and cleaned[0].DistanceTo(cleaned[-1]) <= 1e-9:
        cleaned.pop()

    if len(cleaned) < 3:
        return []

    return cleaned


def _polygon_signed_area(points):
    area = 0.0
    for i, point in enumerate(points):
        other = points[
            (i + 1) % len(points)
        ]
        area += point.X * other.Y - other.X * point.Y
    return area * 0.5


def _polygon_centroid(points):
    area = _polygon_signed_area(points)
    if abs(area) <= 1e-12:
        return None

    cx = 0.0
    cy = 0.0

    for i, point in enumerate(points):
        other = points[
            (i + 1) % len(points)
        ]
        cross = point.X * other.Y - other.X * point.Y
        cx += (point.X + other.X) * cross
        cy += (point.Y + other.Y) * cross

    scale = 1.0 / (6.0 * area)
    return (
        cx * scale,
        cy * scale
    )


def _convex_hull(points):
    unique = sorted(
        {
            (
                point.X,
                point.Y
            ): point
            for point in points
        }.values(),
        key=lambda point: (
            point.X,
            point.Y
        )
    )

    if len(unique) <= 1:
        return unique

    def cross(origin, a, b):
        return (
            (a.X - origin.X) * (b.Y - origin.Y)
            - (a.Y - origin.Y) * (b.X - origin.X)
        )

    lower = []
    for point in unique:
        while len(lower) >= 2 and cross(lower[-2], lower[-1], point) <= 0:
            lower.pop()
        lower.append(point)

    upper = []
    for point in reversed(unique):
        while len(upper) >= 2 and cross(upper[-2], upper[-1], point) <= 0:
            upper.pop()
        upper.append(point)

    return lower[:-1] + upper[:-1]


def _polygon_elongation(points):
    area = _polygon_signed_area(points)
    if abs(area) <= 1e-12:
        return None

    sign = 1.0 if area > 0 else -1.0
    area = abs(area)
    centroid = _polygon_centroid(points)
    if centroid is None:
        return None

    cx, cy = centroid
    ixx = 0.0
    iyy = 0.0
    ixy = 0.0

    for i, point in enumerate(points):
        other = points[
            (i + 1) % len(points)
        ]
        x0 = point.X - cx
        y0 = point.Y - cy
        x1 = other.X - cx
        y1 = other.Y - cy
        cross = sign * (x0 * y1 - x1 * y0)
        ixx += (y0 * y0 + y0 * y1 + y1 * y1) * cross
        iyy += (x0 * x0 + x0 * x1 + x1 * x1) * cross
        ixy += (
            2 * x0 * y0
            + x0 * y1
            + x1 * y0
            + 2 * x1 * y1
        ) * cross

    ixx /= 12.0
    iyy /= 12.0
    ixy /= 24.0

    trace = ixx + iyy
    determinant = ixx * iyy - ixy * ixy
    discriminant = max(
        0.0,
        trace * trace - 4.0 * determinant
    )
    root = math.sqrt(discriminant)
    major = (trace + root) * 0.5
    minor = (trace - root) * 0.5

    if minor <= 1e-12:
        return None

    return math.sqrt(
        major / minor
    )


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

        if hasattr(result, "results"):
            results = list(result.results)
            if len(results) != 1:
                raise ValueError("Isovist Metrics needs one result; use Grid Metrics for multiple results")
            result = results[0]
        if not hasattr(result, "rays") or not hasattr(result, "status"):
            raise TypeError("result must be an IsovistResult")

        self.result = result
        self.reference_direction = reference_direction or rg.Vector3d(
            1,
            0,
            0
        )
        self.warnings = []
        self.warnings.extend(getattr(result, "warnings", []))
        if result.status not in ("valid", "valid_1d", "valid_2d"):
            self.warnings.append("result status: {}".format(result.status))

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

        self.hit_counts_by_obstacle_type = dict(
            getattr(
                self.result,
                "hit_counts_by_obstacle_type",
                {}
            )
        )

        self.building_hit_count = self.hit_counts_by_obstacle_type.get(
            "building",
            0
        )

        self.tree_hit_count = self.hit_counts_by_obstacle_type.get(
            "tree",
            0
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

        polygon = _curve_points_xy(boundary)
        if polygon and self.area is not None:
            hull = _convex_hull(
                polygon
            )
            hull_area = abs(
                _polygon_signed_area(hull)
            )
            if hull_area > 1e-12:
                self.convex_deficiency = _safe_ratio(
                    hull_area - self.area,
                    hull_area
                )

            self.area_moment_elongation = _polygon_elongation(
                polygon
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
            "building_hit_count": self.building_hit_count,
            "tree_hit_count": self.tree_hit_count,
            "hit_counts_by_obstacle_type": self.hit_counts_by_obstacle_type,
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
