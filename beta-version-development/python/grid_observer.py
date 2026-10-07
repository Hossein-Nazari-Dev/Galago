import math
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
        self._observer_by_cell = {}
        self._grid_points = {}
        self._cell_records = []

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

        if not math.isfinite(self.spacing) or self.spacing <= 0:
            raise ValueError(
                "spacing must be greater than zero"
            )

        if not math.isfinite(self.eye_height):
            raise ValueError("eye_height must be finite")

        success, self.plane = self.boundary.TryGetPlane(0.001)
        if not self.boundary.IsValid or not success:
            raise ValueError("boundary must be a valid planar curve")


    def _generate(self):

        bbox = self.boundary.GetBoundingBox(
            self.plane
        )

        index = 0
        x_length = bbox.Max.X - bbox.Min.X
        y_length = bbox.Max.Y - bbox.Min.Y
        x_cell_count = max(
            1,
            int(math.floor(x_length / self.spacing))
        )
        y_cell_count = max(
            1,
            int(math.floor(y_length / self.spacing))
        )
        self.actual_spacing_x = x_length / float(x_cell_count)
        self.actual_spacing_y = y_length / float(y_cell_count)
        x_count = x_cell_count + 1
        y_count = y_cell_count + 1

        for column in range(x_count):
            x = bbox.Min.X + column * self.actual_spacing_x
            for row in range(y_count):
                y = bbox.Min.Y + row * self.actual_spacing_y
                point = self.plane.PointAt(x, y)
                self._grid_points[(column, row)] = point

                if self._contains_point(point):
                    observer = PointObserver(
                        position=point,
                        eye_height=self.eye_height,
                        fov=self.fov,
                        observer_id=self._make_observer_id(index),
                        observer_set_id=self.grid_id
                    )
                    observer.grid_index = index
                    observer.grid_row = row
                    observer.grid_column = column

                    self.observers.append(
                        observer
                    )

                    self._observer_by_cell[(column, row)] = observer

                    index += 1

        for column in range(x_cell_count):
            for row in range(y_cell_count):
                center = self.plane.PointAt(
                    bbox.Min.X + (column + 0.5) * self.actual_spacing_x,
                    bbox.Min.Y + (row + 0.5) * self.actual_spacing_y
                )

                if not self._contains_point(center):
                    continue

                keys = [
                    (column, row),
                    (column + 1, row),
                    (column + 1, row + 1),
                    (column, row + 1),
                ]

                self._cell_records.append(
                    {
                        "column": column,
                        "row": row,
                        "center": center,
                        "corner_points": [
                            self._grid_points[key]
                            for key in keys
                        ],
                        "corner_observer_ids": [
                            getattr(self._observer_by_cell.get(key), "observer_id", None)
                            for key in keys
                        ],
                    }
                )


    def _contains_point(self, point):
        containment = self.boundary.Contains(
            point,
            self.plane,
            0.001
        )

        return containment in (
            rg.PointContainment.Inside,
            rg.PointContainment.Coincident
        )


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


    @property
    def observer_ids(self):
        return [
            observer.observer_id
            for observer in self.observers
        ]


    @property
    def rows(self):
        return [
            observer.grid_row
            for observer in self.observers
        ]


    @property
    def columns(self):
        return [
            observer.grid_column
            for observer in self.observers
        ]


    @property
    def indices(self):
        return [
            observer.grid_index
            for observer in self.observers
        ]


    @property
    def cells(self):
        return [
            cell["corner_observer_ids"]
            for cell in self._cell_records
        ]


    @property
    def mesh_cells(self):
        return list(self._cell_records)


    @property
    def mesh(self):
        mesh = rg.Mesh()
        vertex_index_by_point = {}

        for cell in self._cell_records:
            indices = []

            for point in cell["corner_points"]:
                key = (
                    round(point.X, 9),
                    round(point.Y, 9),
                    round(point.Z, 9)
                )

                if key not in vertex_index_by_point:
                    vertex_index_by_point[key] = mesh.Vertices.Add(
                        point
                    )

                indices.append(
                    vertex_index_by_point[key]
                )

            mesh.Faces.AddFace(
                indices[0],
                indices[1],
                indices[2],
                indices[3]
            )

        try:
            mesh.Normals.ComputeNormals()
            mesh.Compact()
        except Exception:
            pass

        return mesh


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
            "actual_spacing=({:.3f}, {:.3f}), "
            "eye_height={:.3f}, "
            "count={}, "
            "fov={!r}"
            ")"
        ).format(
            self.grid_id,
            self.spacing,
            getattr(self, "actual_spacing_x", self.spacing),
            getattr(self, "actual_spacing_y", self.spacing),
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
    observers = grid.observers
    observer_count = len(grid)
    observer_ids = grid.observer_ids
    points = grid.points
    eyes = grid.eyes
    actual_spacing_x = grid.actual_spacing_x
    actual_spacing_y = grid.actual_spacing_y
    rows = grid.rows
    columns = grid.columns
    indices = grid.indices
    cells = grid.cells
    mesh_cells = grid.mesh_cells
    grid_mesh = grid.mesh

    fov_geometry = grid.show_fov()
    preview_rays = grid.show_rays()
