import math
import Rhino.Geometry as rg


class FOV1D:

    def __init__(self, direction, depth=10.0):
        self.fov_type = "1d"

        if direction is None:
            raise ValueError(
                "direction is required"
            )

        depth = float(depth)
        if not math.isfinite(depth) or depth <= 0:
            raise ValueError(
                "depth must be greater than zero"
            )

        direction = rg.Vector3d(
            direction.X,
            direction.Y,
            direction.Z
        )

        if not direction.Unitize():
            raise ValueError(
                "direction must be a valid vector"
            )

        self.direction = direction
        self.depth = float(depth)


    @property
    def directions(self):
        return [self.direction]


    @property
    def ray_count(self):
        return 1


    def __len__(self):
        return 1


    def geometry(self, origin):
        return rg.Line(origin, origin + self.direction * self.depth)


    def __repr__(self):
        return (
            "FOV1D("
            "direction=({:.3f}, {:.3f}, {:.3f}), "
            "depth={:.3f}"
            ")"
        ).format(
            self.direction.X,
            self.direction.Y,
            self.direction.Z,
            self.depth
        )



if __name__ == "__main__":
    # Inputs: direction, depth
    fov1 = FOV1D(direction, depth)

    # Outputs
    out = fov1
