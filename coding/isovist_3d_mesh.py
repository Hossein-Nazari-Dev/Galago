# imports ---------------------------------------------------------------------

from importlib import reload

import scr.rhino_isovist_3d_mesh as isovist_3d_module

reload(isovist_3d_module)

solve_isovist_3d = isovist_3d_module.solve_isovist_3d


# hyperparameters -------------------------------------------------------------

DEFAULT_MAX_DISTANCE = 100.0
DEFAULT_AZIMUTH_COUNT = 72
DEFAULT_ELEVATION_COUNT = 37
DEFAULT_HORIZONTAL_FOV = 360.0
DEFAULT_VERTICAL_FOV = 180.0
ZERO_TOLERANCE = 1e-9

position_input = globals().get("position")
height_input = globals().get("height", 0.0)
direction_input = globals().get("direction")
environment_input = globals().get("environment", globals().get("terrain"))
max_distance_input = globals().get("max_distance", DEFAULT_MAX_DISTANCE)
azimuth_count_input = globals().get("azimuth_count", DEFAULT_AZIMUTH_COUNT)
elevation_count_input = globals().get("elevation_count", DEFAULT_ELEVATION_COUNT)
horizontal_fov_input = globals().get("horizontal_fov", DEFAULT_HORIZONTAL_FOV)
vertical_fov_input = globals().get("vertical_fov", DEFAULT_VERTICAL_FOV)


# solve -----------------------------------------------------------------------

result = None
solve_error = None

try:
    result = solve_isovist_3d(
        position=position_input,
        height=height_input,
        direction=direction_input,
        environment=environment_input,
        max_distance=max_distance_input,
        azimuth_count=azimuth_count_input,
        elevation_count=elevation_count_input,
        horizontal_fov=horizontal_fov_input,
        vertical_fov=vertical_fov_input,
        zero_tolerance=ZERO_TOLERANCE,
    )
except Exception as exception:
    solve_error = exception

if result is not None:
    solved_agent_eye = result.agent_eye
    solved_isovist = result.isovist
    solved_rays = list(result.rays)
    solved_hit_points = list(result.hit_points)
    solved_boundary_points = list(result.boundary_points)
    solved_intersection_data = result.intersection_data
    solved_volume = result.volume
    solved_surface_area = result.surface_area
    solved_ray_count = result.ray_count
    solved_hit_count = result.hit_count
    solved_is_closed = result.is_closed
    solved_error = None
else:
    solved_agent_eye = None
    solved_isovist = None
    solved_rays = []
    solved_hit_points = []
    solved_boundary_points = []
    solved_intersection_data = None
    solved_volume = None
    solved_surface_area = None
    solved_ray_count = 0
    solved_hit_count = 0
    solved_is_closed = False
    solved_error = str(solve_error) if solve_error is not None else "Unknown solve error"


# output ----------------------------------------------------------------------

agent_eye = solved_agent_eye
isovist = solved_isovist
rays = solved_rays
hit_points = solved_hit_points
boundary_points = solved_boundary_points
intersection_data = solved_intersection_data
volume = solved_volume
surface_area = solved_surface_area
ray_count = solved_ray_count
hit_count = solved_hit_count
is_closed = solved_is_closed
error = solved_error
