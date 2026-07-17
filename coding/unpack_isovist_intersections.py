# imports ---------------------------------------------------------------------

from Grasshopper import DataTree
from Grasshopper.Kernel.Data import GH_Path

from scr.rhino_intersection_data import IsovistIntersectionData


# hyperparameters -------------------------------------------------------------

data_input = globals().get("intersection_data")


# solve -----------------------------------------------------------------------

is_valid = isinstance(data_input, IsovistIntersectionData)

solved_obstacles = []
solved_obstacle_indices = []
solved_ray_indices = DataTree[object]()
solved_rays = DataTree[object]()
solved_hit_points = DataTree[object]()
solved_distances = DataTree[object]()

if is_valid:
    records_by_obstacle = {}
    for record in data_input.records:
        records_by_obstacle.setdefault(record.obstacle_index, []).append(record)

    ordered_obstacle_indices = sorted(records_by_obstacle)
    for branch_index, obstacle_index in enumerate(ordered_obstacle_indices):
        records = sorted(
            records_by_obstacle[obstacle_index], key=lambda record: record.ray_index
        )
        path = GH_Path(branch_index)

        solved_obstacle_indices.append(obstacle_index)
        solved_obstacles.append(records[0].obstacle)

        for record in records:
            solved_ray_indices.Add(record.ray_index, path)
            solved_rays.Add(record.ray, path)
            solved_hit_points.Add(record.hit_point, path)
            solved_distances.Add(record.distance, path)


# output ----------------------------------------------------------------------

valid = is_valid
obstacle_indices = solved_obstacle_indices
obstacles = solved_obstacles
ray_indices = solved_ray_indices
rays = solved_rays
hit_points = solved_hit_points
distances = solved_distances
