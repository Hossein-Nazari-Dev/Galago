"""Run in Rhino 8 Python after loading the rebuilt CALAGO plugin."""
import clr
clr.AddReference("CALAGO")
import System
import Rhino.Geometry as rg
from Calago.Core.Fov import Fov2D
from Calago.Core.Observers import GridObserver
from Calago.Core.Obstacles import Obstacle, BuildingObstacle
from Calago.Core.Environment import CalagoEnvironment
from Calago.Core.Solvers import IsovistSolver
from Calago.Core.Results import IsovistResult, IsovistResultSet
from Calago.Core.Metrics import GridMetricData
from Calago.Core.Display import HeatmapBuilder, HeatmapStyle
from System.Drawing import Color


def check(geometry, eye_height):
    boundary = rg.Rectangle3d(rg.Plane.WorldXY, 4, 4).ToNurbsCurve()
    grid = GridObserver(boundary, 1, eye_height, Fov2D(), "test_grid")
    obstacle = BuildingObstacle(geometry, "box")
    env = CalagoEnvironment(System.Array[System.Object]([grid]),
                           System.Array[Obstacle]([obstacle]))
    result = IsovistSolver(env, 0.001).ResultSet
    # At eye height 1, points inside or on the box [1,3] x [1,3]
    # must be excluded. At eye height 3, the box is below the rays.
    expected = [o.ObserverId for o in grid.Observers
                if eye_height > 2 or not (1 <= o.Eye.X <= 3 and 1 <= o.Eye.Y <= 3)]
    assert list(result.ObserverIds) == expected
    assert all(status == "valid_2d" for status in result.Statuses)
    data = GridMetricData(result, "area")
    assert data.MissingObserverIds.Count == 0
    heatmap = HeatmapBuilder(grid, data).Build()
    assert heatmap.Mesh.Faces.Count == heatmap.CellIndices.Count
    assert heatmap.CellIndices.Count == heatmap.CellValues.Count
    excluded = set(result.ExcludedObserverIds)
    expected_blocked = [cell.CellIndex for cell in grid.Cells
                        if cell.Blocked or any(i in excluded for i in cell.CornerObserverIds)]
    assert list(heatmap.BlockedCellIndices) == expected_blocked
    assert heatmap.MissingCellIndices.Count == 0
    # Reordering results cannot shift values onto different mesh faces.
    reordered = IsovistResultSet(System.Array[IsovistResult](list(result.Results)[::-1]),
                                "valid", None, result.ExcludedObserverIds)
    other = HeatmapBuilder(grid, GridMetricData(reordered, "area")).Build()
    assert list(other.CellIndices) == list(heatmap.CellIndices)
    assert list(other.CellValues) == list(heatmap.CellValues)
    # Display styling must preserve geometry topology, numeric values and omissions.
    palette = System.Array[Color]([Color.Black, Color.White])
    style = HeatmapStyle(0.0, 200.0, palette, False)
    styled = HeatmapBuilder(grid, data, None, None, style).Build()
    assert list(styled.CellValues) == list(heatmap.CellValues)
    assert list(styled.CellIndices) == list(heatmap.CellIndices)
    assert list(styled.BlockedCellIndices) == list(heatmap.BlockedCellIndices)
    assert list(styled.MissingCellIndices) == list(heatmap.MissingCellIndices)
    assert styled.ColorMinimum == 0.0 and styled.ColorMaximum == 200.0
    assert styled.LegendValues.Count == styled.LegendColors.Count == 11
    for i, value in enumerate(styled.CellValues):
        expected_color = style.ColorAt(value, 0.0, 200.0)
        assert styled.Mesh.VertexColors[4 * i].ToArgb() == expected_color.ToArgb()
    for value, color in zip(styled.LegendValues, styled.LegendColors):
        assert color.ToArgb() == style.ColorAt(value, 0.0, 200.0).ToArgb()

    # An unexplained absent observer must still be diagnosed.
    if eye_height > 2:
        incomplete = IsovistResultSet(System.Array[IsovistResult](list(result.Results)[1:]))
        missing = HeatmapBuilder(grid, GridMetricData(incomplete, "area")).Build()
        assert missing.MissingCellIndices.Count > 0


box = rg.BoundingBox(1, 1, 0, 3, 3, 2)
for geometry in (rg.Brep.CreateFromBox(box), rg.Mesh.CreateFromBox(box, 1, 1, 1)):
    check(geometry, 1)
    check(geometry, 3)
print("Passed: Brep/Mesh boundary observers, eye height, and result-to-cell ID mapping.")
