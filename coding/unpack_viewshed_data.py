# imports ---------------------------------------------------------------------

from Grasshopper import DataTree
from Grasshopper.Kernel.Data import GH_Path

from scr.rhino_isovist_2_5d import Isovist2_5DData


# hyperparameters -------------------------------------------------------------

data_input = globals().get("viewshed_data")


# solve -----------------------------------------------------------------------

is_valid = isinstance(data_input, Isovist2_5DData)

solved_obstacles = []
solved_obstacle_indices = []
solved_azimuth_indices = DataTree[object]()
solved_radial_indices = DataTree[object]()
solved_points = DataTree[object]()
solved_distances = DataTree[object]()
solved_elevation_angles = DataTree[object]()
solved_visibility = DataTree[object]()

if is_valid:
    samples_by_obstacle = {}
    for sample in data_input.samples:
        samples_by_obstacle.setdefault(sample.obstacle_index, []).append(sample)

    ordered_obstacle_indices = sorted(samples_by_obstacle)
    for branch_index, obstacle_index in enumerate(ordered_obstacle_indices):
        samples = sorted(
            samples_by_obstacle[obstacle_index],
            key=lambda sample: (sample.azimuth_index, sample.radial_index),
        )
        path = GH_Path(branch_index)

        solved_obstacle_indices.append(obstacle_index)
        solved_obstacles.append(samples[0].obstacle)

        for sample in samples:
            solved_azimuth_indices.Add(sample.azimuth_index, path)
            solved_radial_indices.Add(sample.radial_index, path)
            solved_points.Add(sample.point, path)
            solved_distances.Add(sample.distance, path)
            solved_elevation_angles.Add(sample.elevation_angle, path)
            solved_visibility.Add(sample.visible, path)


# output ----------------------------------------------------------------------

valid = is_valid
obstacles = solved_obstacles
obstacle_indices = solved_obstacle_indices
azimuth_indices = solved_azimuth_indices
radial_indices = solved_radial_indices
points = solved_points
distances = solved_distances
elevation_angles = solved_elevation_angles
visibility = solved_visibility
