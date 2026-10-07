import math
import Rhino.Geometry as rg


class PointObserver:

    _counter = 0

    def __init__(
        self,
        position,
        eye_height=0.0,
        fov=None,
        observer_id=None,
        observer_set_id=None
    ):
        self.observer_id = self._make_id(
            observer_id
        )

        self.observer_set_id = observer_set_id

        self.position = rg.Point3d(
            position.X,
            position.Y,
            position.Z
        )

        self.eye_height = float(
            eye_height
        )

        if not self.position.IsValid or not math.isfinite(self.eye_height):
            raise ValueError("position and eye_height must be finite and valid")

        self.eye = rg.Point3d(
            position.X,
            position.Y,
            position.Z + self.eye_height
        )

        self.fov = fov


    @classmethod
    def _make_id(cls, observer_id):

        if observer_id is not None:
            return str(observer_id)

        observer_id = "obs_{:03d}".format(
            cls._counter
        )

        cls._counter += 1

        return observer_id


    def show_fov(self):

        if self.fov is None:
            return None

        return self.fov.geometry(
            self.eye
        )


    def show_rays(self):

        if self.fov is None:
            return []

        return [
            rg.Line(
                self.eye,
                self.eye + direction * self.fov.depth
            )
            for direction in self.fov.directions
        ]


    def __repr__(self):

        p = self.position

        return (
            "PointObserver("
            "id={!r}, "
            "set={!r}, "
            "position=({:.3f}, {:.3f}, {:.3f}), "
            "eye_height={:.3f}, "
            "fov={!r}"
            ")"
        ).format(
            self.observer_id,
            self.observer_set_id,
            p.X,
            p.Y,
            p.Z,
            self.eye_height,
            self.fov
        )


if __name__ == "__main__":
    # Inputs: position, eye_height, fov, observer_id
    observer = PointObserver(
        position=position,
        eye_height=eye_height,
        fov=fov,
        observer_id=observer_id
    )

    # Outputs
    out = observer
    pt = observer.position
    eye = observer.eye
    fov_geometry = observer.show_fov()
    preview_rays = observer.show_rays()
