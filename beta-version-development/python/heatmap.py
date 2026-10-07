import math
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
        grid,
        values,
        min_value=None,
        max_value=None
    ):
        if grid is None:
            raise ValueError(
                "grid is required"
            )

        if values is None:
            raise ValueError(
                "values are required"
            )

        self.grid = grid
        self.value_by_observer_id = self._make_value_map(
            values
        )
        self.min_value = min_value
        self.max_value = max_value
        self.mesh = None
        self.points = []
        self.values = []
        self.colors = []
        self.cell_values = []
        self.cell_colors = []
        self.cell_indices = []
        self.blocked_cell_indices = []
        self.warnings = []

        self._validate()
        self._build()


    def _make_value_map(self, values):
        if hasattr(values, "value_by_observer_id"):
            return dict(
                values.value_by_observer_id
            )

        if hasattr(values, "rows"):
            return {
                row.observer_id: row.value(values.metric_name)
                for row in values.rows
            }

        if isinstance(values, dict):
            return values

        observer_ids = getattr(
            self.grid,
            "observer_ids",
            []
        )

        return dict(
            zip(
                observer_ids,
                list(values)
            )
        )


    def _validate(self):
        observer_ids = getattr(
            self.grid,
            "observer_ids",
            []
        )

        if not observer_ids:
            raise ValueError(
                "grid has no observers"
            )


    def _valid_values(self):
        return [
            float(value)
            for value in self.value_by_observer_id.values()
            if value is not None and math.isfinite(value)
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

        if not math.isfinite(low) or not math.isfinite(high) or low > high:
            raise ValueError("heatmap domain must be finite with min_value <= max_value")

        if abs(high - low) <= 1e-12:
            self.warnings.append(
                "heatmap values have no range"
            )
            high = low + 1.0

        return low, high


    def _build(self):
        low, high = self._domain()

        if low is None or high is None:
            raise ValueError("heatmap has no valid values")

        color_by_observer_id = {}
        observers = getattr(
            self.grid,
            "observers",
            []
        )

        for observer in observers:
            point = getattr(
                observer,
                "position",
                None
            )
            value = self.value_by_observer_id.get(
                observer.observer_id
            )

            if point is None or value is None:
                continue
            if not math.isfinite(value) or not point.IsValid:
                self.warnings.append("skipped invalid heatmap point or value")
                continue

            self.points.append(
                point
            )
            self.values.append(
                value
            )

            t = (float(value) - low) / (high - low)

            self.colors.append(
                _color_ramp(t)
            )
            color_by_observer_id[observer.observer_id] = self.colors[-1]

        self.mesh = self._build_mesh(
            color_by_observer_id,
            low,
            high
        )


    def _observer_by_id(self):
        return {
            observer.observer_id: observer
            for observer in getattr(self.grid, "observers", [])
        }


    def _build_mesh(self, color_by_observer_id, low, high):
        mesh = rg.Mesh()
        observer_by_id = self._observer_by_id()
        vertex_index_by_observer_id = {}

        mesh_cells = getattr(
            self.grid,
            "mesh_cells",
            None
        )

        if mesh_cells is not None:
            for cell in mesh_cells:
                cell_index = cell.get(
                    "cell_index",
                    len(self.cell_indices) + len(self.blocked_cell_indices)
                )

                if cell.get("blocked", False):
                    self.blocked_cell_indices.append(
                        cell_index
                    )
                    continue

                corner_points = cell.get(
                    "corner_points",
                    []
                )
                corner_observer_ids = cell.get(
                    "corner_observer_ids",
                    []
                )

                if len(corner_points) != 4:
                    continue

                values = []

                for observer_id in corner_observer_ids:
                    if observer_id is None:
                        continue

                    value = self.value_by_observer_id.get(
                        observer_id
                    )

                    if value is None or not math.isfinite(value):
                        continue

                    values.append(
                        float(value)
                    )

                if not values:
                    fallback_value = self._nearest_value(
                        cell.get("center", None) or self._average_point(corner_points)
                    )

                    if fallback_value is None:
                        raise ValueError(
                            "heatmap mesh cell has no observer values"
                        )

                    values.append(
                        fallback_value
                    )

                average_value = sum(values) / float(len(values))
                t = (average_value - low) / (high - low)
                color = _color_ramp(t)

                indices = []
                for point in corner_points:
                    indices.append(
                        mesh.Vertices.Add(point)
                    )

                    try:
                        mesh.VertexColors.Add(
                            color
                        )
                    except Exception:
                        pass

                mesh.Faces.AddFace(
                    indices[0],
                    indices[1],
                    indices[2],
                    indices[3]
                )

                self.cell_values.append(
                    average_value
                )
                self.cell_colors.append(
                    color
                )
                self.cell_indices.append(
                    cell_index
                )

            try:
                mesh.Normals.ComputeNormals()
                mesh.Compact()
            except Exception:
                pass

            return mesh

        for cell in getattr(self.grid, "cells", []):
            cell_index = len(self.cell_indices) + len(self.blocked_cell_indices)
            indices = []
            cell_values = []

            for observer_id in cell:
                if observer_id not in vertex_index_by_observer_id:
                    observer = observer_by_id.get(
                        observer_id
                    )

                    if observer is None:
                        break

                    vertex_index_by_observer_id[observer_id] = mesh.Vertices.Add(
                        observer.position
                    )

                value = self.value_by_observer_id.get(
                    observer_id
                )

                if value is None or not math.isfinite(value):
                    pass
                else:
                    cell_values.append(
                        float(value)
                    )

                try:
                    mesh.VertexColors.Add(
                        color_by_observer_id[observer_id]
                    )
                except Exception:
                    pass

                indices.append(
                    vertex_index_by_observer_id[observer_id]
                )

            if len(indices) == 4:
                if not cell_values:
                    fallback_value = self._nearest_value(
                        self._average_point(
                            [
                                observer_by_id[observer_id].position
                                for observer_id in cell
                                if observer_id in observer_by_id
                            ]
                        )
                    )

                    if fallback_value is None:
                        raise ValueError(
                            "heatmap mesh cell has no observer values"
                        )

                    cell_values.append(
                        fallback_value
                    )

                average_value = sum(cell_values) / float(len(cell_values))
                t = (average_value - low) / (high - low)
                color = _color_ramp(t)

                mesh.Faces.AddFace(
                    indices[0],
                    indices[1],
                    indices[2],
                    indices[3]
                )
                self.cell_values.append(
                    average_value
                )
                self.cell_colors.append(
                    color
                )
                self.cell_indices.append(
                    cell_index
                )

        try:
            mesh.Normals.ComputeNormals()
            mesh.Compact()
        except Exception:
            pass

        return mesh


    def _nearest_value(self, point):
        if point is None:
            return None

        best_value = None
        best_distance = None

        for observer in getattr(self.grid, "observers", []):
            observer_id = getattr(
                observer,
                "observer_id",
                None
            )
            value = self.value_by_observer_id.get(
                observer_id
            )

            if value is None or not math.isfinite(value):
                continue

            observer_point = getattr(
                observer,
                "position",
                None
            )

            if observer_point is None:
                continue

            try:
                distance = observer_point.DistanceTo(
                    point
                )
            except Exception:
                continue

            if best_distance is None or distance < best_distance:
                best_distance = distance
                best_value = float(value)

        return best_value


    def _average_point(self, points):
        valid_points = [
            point
            for point in points
            if point is not None
        ]

        if not valid_points:
            return None

        count = float(
            len(valid_points)
        )

        return rg.Point3d(
            sum(point.X for point in valid_points) / count,
            sum(point.Y for point in valid_points) / count,
            sum(point.Z for point in valid_points) / count
        )


    def __repr__(self):
        return (
            "Heatmap("
            "items={}, "
            "mesh={!r}"
            ")"
        ).format(
            len(self.colors),
            self.mesh is not None
        )


if __name__ == "__main__":
    # Inputs: grid, values, min_value, max_value
    heatmap = Heatmap(
        grid,
        values,
        min_value,
        max_value
    )

    # Outputs
    mesh = heatmap.mesh
    points = heatmap.points
    colors = heatmap.colors
    cell_values = heatmap.cell_values
    cell_colors = heatmap.cell_colors
    cell_indices = heatmap.cell_indices
    blocked_cell_indices = heatmap.blocked_cell_indices
    out = heatmap
