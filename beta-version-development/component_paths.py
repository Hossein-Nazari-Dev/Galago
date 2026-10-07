import os


COMPONENT_FILES = [
    "fov1d.py",
    "fov2d.py",
    "point_observer.py",
    "grid_observer.py",
    "obstacle.py",
    "building_obstacle.py",
    "tree_obstacle.py",
    "environment.py",
    "isovist_result.py",
    "isovist_solver.py",
    "isovist_1d_solver.py",
    "isovist_2d_solver.py",
    "isovist_2d_compact.py",
    "read_observer_data.py",
    "get_observer.py",
    "read_isovist_result.py",
    "read_isovist_geometry.py",
    "read_custom_result.py",
    "read_grid_metric_data.py",
    "read_heatmap_data.py",
    "isovist_metrics.py",
    "grid_metrics.py",
    "heatmap.py",
    "test_regressions.py",
]


def _grasshopper_folder():
    try:
        document = ghenv.Component.OnPingDocument()
        file_path = getattr(document, "FilePath", None)
        if file_path:
            return os.path.join(
                os.path.dirname(file_path),
                "python"
            )
    except Exception:
        pass

    return os.path.join(
        os.path.dirname(__file__),
        "python"
    )


def _path(folder, file_name):
    return os.path.join(
        folder,
        file_name
    )


if __name__ == "__main__":
    # Inputs
    folder = _grasshopper_folder()
    files = [
        file_name
        for file_name in COMPONENT_FILES
        if os.path.exists(_path(folder, file_name))
    ]

    paths = {
        os.path.splitext(file_name)[0]: _path(folder, file_name)
        for file_name in files
    }

    missing = [
        file_name
        for file_name in COMPONENT_FILES
        if not os.path.exists(_path(folder, file_name))
    ]

    # Outputs
    out = files
    folder_path = folder
    all_paths = paths
    missing_files = missing

    fov1d = paths.get("fov1d")
    fov2d = paths.get("fov2d")
    point_observer = paths.get("point_observer")
    grid_observer = paths.get("grid_observer")
    obstacle = paths.get("obstacle")
    building_obstacle = paths.get("building_obstacle")
    tree_obstacle = paths.get("tree_obstacle")
    environment = paths.get("environment")
    isovist_result = paths.get("isovist_result")
    isovist_solver = paths.get("isovist_solver")
    isovist_1d_solver = paths.get("isovist_1d_solver")
    isovist_2d_solver = paths.get("isovist_2d_solver")
    isovist_2d_compact = paths.get("isovist_2d_compact")
    read_observer_data = paths.get("read_observer_data")
    get_observer = paths.get("get_observer")
    read_isovist_result = paths.get("read_isovist_result")
    read_isovist_geometry = paths.get("read_isovist_geometry")
    read_custom_result = paths.get("read_custom_result")
    read_grid_metric_data = paths.get("read_grid_metric_data")
    read_heatmap_data = paths.get("read_heatmap_data")
    isovist_metrics = paths.get("isovist_metrics")
    grid_metrics = paths.get("grid_metrics")
    heatmap = paths.get("heatmap")
    test_regressions = paths.get("test_regressions")
