# imports ---------------------------------------------------------------------

from importlib import reload

import scr.rhino_isovist_2_5d as isovist_2_5d_module

reload(isovist_2_5d_module)

solve_isovist_2_5d = isovist_2_5d_module.solve_isovist_2_5d


# hyperparameters -------------------------------------------------------------

DEFAULT_MAX_DISTANCE = 100.0
DEFAULT_AZIMUTH_COUNT = 72
DEFAULT_RADIAL_COUNT = 50
DEFAULT_FIELD_OF_VIEW = 360.0
ANGLE_TOLERANCE = 1e-9
ZERO_TOLERANCE = 1e-9

position_input = globals().get("position")
height_input = globals().get("height", 0.0)
direction_input = globals().get("direction")
terrain_input = globals().get("terrain")
max_distance_input = globals().get("max_distance", DEFAULT_MAX_DISTANCE)
azimuth_count_input = globals().get("azimuth_count", DEFAULT_AZIMUTH_COUNT)
radial_count_input = globals().get("radial_count", DEFAULT_RADIAL_COUNT)
field_of_view_input = globals().get("field_of_view", DEFAULT_FIELD_OF_VIEW)


# solve -----------------------------------------------------------------------

result = None
solve_error = None

try:
    result = solve_isovist_2_5d(
        position=position_input,
        height=height_input,
        direction=direction_input,
        terrain=terrain_input,
        max_distance=max_distance_input,
        azimuth_count=azimuth_count_input,
        radial_count=radial_count_input,
        field_of_view=field_of_view_input,
        angle_tolerance=ANGLE_TOLERANCE,
        zero_tolerance=ZERO_TOLERANCE,
    )
except Exception as exception:
    solve_error = exception

if result is not None:
    solved_agent_eye = result.agent_eye
    solved_viewshed = list(result.viewsheds)
    solved_viewshed_obstacles = list(result.viewshed_obstacles)
    solved_horizon = list(result.horizons)
    solved_horizon_obstacles = list(result.horizon_obstacles)
    solved_rays = list(result.rays)
    solved_visible_points = list(result.visible_points)
    solved_hidden_points = list(result.hidden_points)
    solved_visibility_ratio = result.visibility_ratio
    solved_viewshed_data = result.data
else:
    solved_agent_eye = None
    solved_viewshed = []
    solved_viewshed_obstacles = []
    solved_horizon = []
    solved_horizon_obstacles = []
    solved_rays = []
    solved_visible_points = []
    solved_hidden_points = []
    solved_visibility_ratio = None
    solved_viewshed_data = None


# output ----------------------------------------------------------------------

agent_eye = solved_agent_eye
viewshed = solved_viewshed
viewshed_obstacles = solved_viewshed_obstacles
horizon = solved_horizon
horizon_obstacles = solved_horizon_obstacles
rays = solved_rays
visible_points = solved_visible_points
hidden_points = solved_hidden_points
visibility_ratio = solved_visibility_ratio
viewshed_data = solved_viewshed_data
