import Rhino.Geometry as rg

import importlib
import point_observer

importlib.reload(point_observer)

from point_observer import PointObserver


class GridObserver:

    _counter = 0

    def __init__(
        self,
        boundary,
        spacing,
        eye_height=0.0,
        fov=None,
        grid_id=None
    ):
        self.grid_id = self._make_grid_id(
            grid_id
        )

        self.boundary = boundary
        self.spacing = float(spacing)
        self.eye_height = float(eye_height)
        self.fov = fov

        self.observers = []

        self._validate()
        self._generate()


    @classmethod
    def _make_grid_id(cls, grid_id):

        if grid_id is not None:
            return str(grid_id)

        grid_id = "grid_{:03d}".format(
            cls._counter
        )

        cls._counter += 1

        return grid_id


    def _make_observer_id(self, index):

        return "{}_{:03d}".format(
            self.grid_id,
            index
        )


    def _validate(self):

        if self.boundary is None:
            raise ValueError(
                "boundary is required"
            )

        if not self.boundary.IsClosed:
            raise ValueError(
                "boundary must be closed"
            )

        if self.spacing <= 0:
            raise ValueError(
                "spacing must be greater than zero"
            )


    def _generate(self):

        bbox = self.boundary.GetBoundingBox(
            True
        )

        x = bbox.Min.X
        index = 0

        while x <= bbox.Max.X:

            y = bbox.Min.Y

            while y <= bbox.Max.Y:

                point = rg.Point3d(
                    x,
                    y,
                    bbox.Min.Z
                )

                containment = self.boundary.Contains(
                    point,
                    rg.Plane.WorldXY,
                    0.001
                )

                if containment != rg.PointContainment.Outside:

                    observer = PointObserver(
                        position=point,
                        eye_height=self.eye_height,
                        fov=self.fov,
                        observer_id=self._make_observer_id(index),
                        observer_set_id=self.grid_id
                    )

                    self.observers.append(
                        observer
                    )

                    index += 1

                y += self.spacing

            x += self.spacing


    @property
    def points(self):

        return [
            observer.position
            for observer in self.observers
        ]


    @property
    def eyes(self):

        return [
            observer.eye
            for observer in self.observers
        ]


    def show_fov(self):

        geometry = []

        for observer in self.observers:

            geo = observer.show_fov()

            if geo is None:
                continue

            if isinstance(geo, list):
                geometry.extend(geo)

            else:
                geometry.append(geo)

        return geometry


    def show_rays(self):

        rays = []

        for observer in self.observers:
            rays.extend(
                observer.show_rays()
            )

        return rays


    def __len__(self):
        return len(self.observers)


    def __repr__(self):

        return (
            "GridObserver("
            "id={!r}, "
            "spacing={:.3f}, "
            "eye_height={:.3f}, "
            "count={}, "
            "fov={!r}"
            ")"
        ).format(
            self.grid_id,
            self.spacing,
            self.eye_height,
            len(self.observers),
            self.fov
        )


if __name__ == "__main__":
    # Inputs: boundary, spacing, eye_height, fov, grid_id
    grid = GridObserver(
        boundary=boundary,
        spacing=spacing,
        eye_height=eye_height,
        fov=fov,
        grid_id=grid_id
    )

    # Outputs
    out = grid
    observer_count = len(grid)
    points = grid.points
    eyes = grid.eyes

    fov_geometry = grid.show_fov()
    preview_rays = grid.show_rays()
