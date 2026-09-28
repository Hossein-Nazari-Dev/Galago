import Rhino.Geometry as rg
from System.Drawing import Color


def _clamp(value, low, high):
    return max(
        low,
        min(
            high,
            value
        )
    )


def _lerp(a, b, t):
    return a + (b - a) * t


def _color_ramp(t):
    t = _clamp(
        t,
        0.0,
        1.0
    )

    if t < 0.5:
        local = t / 0.5
        r = int(_lerp(40, 255, local))
        g = int(_lerp(90, 230, local))
        b = int(_lerp(200, 80, local))
    else:
        local = (t - 0.5) / 0.5
        r = int(_lerp(255, 210, local))
        g = int(_lerp(230, 60, local))
        b = int(_lerp(80, 50, local))

    return Color.FromArgb(
        220,
        r,
        g,
        b
    )


class Heatmap:

    def __init__(
        self,
        points,
        values,
        radius=0.5,
        min_value=None,
        max_value=None
    ):
        if points is None:
            raise ValueError(
                "points are required"
            )

        if values is None:
            raise ValueError(
                "values are required"
            )

        self.points = list(points)
        self.values = list(values)
        self.radius = float(radius)
        self.min_value = min_value
        self.max_value = max_value
        self.geometry = []
        self.colors = []
        self.warnings = []

        self._validate()
        self._build()


    def _validate(self):
        if len(self.points) != len(self.values):
            raise ValueError(
                "points and values must have the same length"
            )

        if self.radius <= 0:
            raise ValueError(
                "radius must be greater than zero"
            )


    def _valid_values(self):
        return [
            value
            for value in self.values
            if value is not None
        ]


    def _domain(self):
        values = self._valid_values()

        if not values:
            return None, None

        low = self.min_value
        high = self.max_value

        if low is None:
            low = min(values)

        if high is None:
            high = max(values)

        low = float(low)
        high = float(high)

        if abs(high - low) <= 1e-12:
            self.warnings.append(
                "heatmap values have no range"
            )
            high = low + 1.0

        return low, high


    def _build(self):
        low, high = self._domain()

        if low is None or high is None:
            self.warnings.append(
                "heatmap has no valid values"
            )
            return

        for point, value in zip(
            self.points,
            self.values
        ):
            if point is None or value is None:
                continue

            circle = rg.Circle(
                point,
                self.radius
            )

            self.geometry.append(
                circle.ToNurbsCurve()
            )

            t = (float(value) - low) / (high - low)

            self.colors.append(
                _color_ramp(t)
            )


    def __repr__(self):
        return (
            "Heatmap("
            "items={}, "
            "radius={:.3f}"
            ")"
        ).format(
            len(self.geometry),
            self.radius
        )


if __name__ == "__main__":
    # Inputs: points, values, radius, min_value, max_value, run
    if run:
        heatmap = Heatmap(
            points,
            values,
            radius,
            min_value,
            max_value
        )

        # Outputs
        geometry = heatmap.geometry
        colors = heatmap.colors
        warnings = heatmap.warnings
        out = heatmap
    else:
        geometry = []
        colors = []
        warnings = []
        out = None
