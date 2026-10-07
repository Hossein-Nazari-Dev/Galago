import math
import Rhino.Geometry as rg


class FOV2D:

    def __init__(
        self,
        angle=360,
        resolution=5,
        depth=10,
        direction=None
    ):
        self.fov_type = "2d"
        self.angle = float(angle)
        self.resolution = float(resolution)
        self.depth = float(depth)

        # Validate angle
        if not math.isfinite(self.angle) or self.angle <= 0 or self.angle > 360:
            raise ValueError(
                "angle must be between 0 and 360 degrees"
            )

        # Validate resolution
        if not math.isfinite(self.resolution) or self.resolution <= 0:
            raise ValueError(
                "resolution must be greater than 0"
            )

        # Validate depth
        if not math.isfinite(self.depth) or self.depth <= 0:
            raise ValueError(
                "depth must be greater than 0"
            )

        # Omnidirectional
        if self.angle == 360:
            self.direction = None

        # Directional
        else:
            if direction is None:
                raise ValueError(
                    "direction is required for directional FOV"
                )

            direction = rg.Vector3d(
                direction.X,
                direction.Y,
                0
            )

            if not direction.Unitize():
                raise ValueError(
                    "direction must have a valid XY component"
                )

            self.direction = direction


    @property
    def is_omnidirectional(self):
        return self.angle == 360


    @property
    def is_directional(self):
        return self.angle < 360


    @property
    def segment_count(self):
        # Keep every angular step below 180 degrees so the polygon is usable.
        minimum = int(math.floor(self.angle / 180.0)) + 1
        return max(minimum, int(math.ceil(self.angle / self.resolution)))


    @property
    def actual_resolution(self):
        return (
            self.angle / self.segment_count
        )


    @property
    def ray_count(self):

        if self.is_omnidirectional:
            return self.segment_count

        return self.segment_count + 1


    @property
    def directions(self):

        if self.is_omnidirectional:
            return self._omnidirectional_directions()

        return self._directional_directions()


    def _omnidirectional_directions(self):

        directions = []

        step = math.radians(
            self.actual_resolution
        )

        for i in range(self.segment_count):

            angle = i * step

            direction = rg.Vector3d(
                math.cos(angle),
                math.sin(angle),
                0
            )

            directions.append(direction)

        return directions


    def _directional_directions(self):

        directions = []

        center_angle = math.atan2(
            self.direction.Y,
            self.direction.X
        )

        half_angle = math.radians(
            self.angle / 2.0
        )

        step = math.radians(
            self.actual_resolution
        )

        start_angle = (
            center_angle - half_angle
        )

        for i in range(
            self.segment_count + 1
        ):

            angle = (
                start_angle + i * step
            )

            direction = rg.Vector3d(
                math.cos(angle),
                math.sin(angle),
                0
            )

            directions.append(direction)

        return directions


    def geometry(self, origin):

        # 360° FOV
        if self.is_omnidirectional:

            return rg.Circle(
                origin,
                self.depth
            )

        # Directional FOV
        directions = self.directions

        start = (
            origin
            + directions[0] * self.depth
        )

        end = (
            origin
            + directions[-1] * self.depth
        )

        mid = (
            origin
            + self.direction * self.depth
        )

        line_start = rg.Line(
            origin,
            start
        )

        line_end = rg.Line(
            origin,
            end
        )

        arc = rg.Arc(
            start,
            mid,
            end
        )

        return [
            line_start,
            arc,
            line_end
        ]


    def __len__(self):
        return self.ray_count


    def __repr__(self):

        if self.is_omnidirectional:

            return (
                "FOV2D("
                "angle=360°, "
                "resolution={:.2f}°, "
                "depth={:.3f}, "
                "rays={}"
                ")"
            ).format(
                self.actual_resolution,
                self.depth,
                self.ray_count
            )

        return (
            "FOV2D("
            "angle={:.1f}°, "
            "resolution={:.2f}°, "
            "depth={:.3f}, "
            "direction=({:.3f}, {:.3f}), "
            "rays={}"
            ")"
        ).format(
            self.angle,
            self.actual_resolution,
            self.depth,
            self.direction.X,
            self.direction.Y,
            self.ray_count
        )



if __name__ == "__main__":
    # Inputs: angle, resolution, depth, direction
    fov2 = FOV2D(
        angle,
        resolution,
        depth,
        direction
    )

    # Outputs
    out = fov2
