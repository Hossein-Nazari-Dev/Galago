# imports ---------------------------------------------------------------------

from Grasshopper import DataTree
from Grasshopper.Kernel.Data import GH_Path

from scr.rhino_isovist_3d_spherical_mask import SphericalMaskData


# hyperparameters -------------------------------------------------------------

data_input = globals().get("mask_data")


# solve -----------------------------------------------------------------------

is_valid = isinstance(data_input, SphericalMaskData)

solved_radius = None
solved_obstacles = []
solved_obstacle_indices = []
solved_silhouette_counts = []
solved_mask_counts = []
solved_silhouettes = DataTree[object]()
solved_mask_curves = DataTree[object]()

if is_valid:
    solved_radius = data_input.radius

    for branch_index, record in enumerate(data_input.records):
        path = GH_Path(branch_index)

        solved_obstacles.append(record.obstacle)
        solved_obstacle_indices.append(record.obstacle_index)
        solved_silhouette_counts.append(len(record.silhouette_curves))
        solved_mask_counts.append(len(record.mask_curves))

        for curve in record.silhouette_curves:
            solved_silhouettes.Add(curve, path)

        for curve in record.mask_curves:
            solved_mask_curves.Add(curve, path)


# output ----------------------------------------------------------------------

valid = is_valid
radius = solved_radius
obstacles = solved_obstacles
obstacle_indices = solved_obstacle_indices
silhouette_counts = solved_silhouette_counts
mask_counts = solved_mask_counts
silhouettes = solved_silhouettes
mask_curves = solved_mask_curves
