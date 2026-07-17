# imports ---------------------------------------------------------------------

from importlib import reload

import scr.rhino_isovist_1d as isovist_1d_module
import scr.rhino_isovist_2d as isovist_2d_module

reload(isovist_1d_module)
reload(isovist_2d_module)

solve_isovist_2d = isovist_2d_module.solve_isovist_2d


# hyperparameters -------------------------------------------------------------

DEFAULT_MAX_DISTANCE = 1000.0
DEFAULT_RAY_COUNT = 360
DEFAULT_FIELD_OF_VIEW = 360.0
ZERO_TOLERANCE = 1e-9

position_input = globals().get("position")
height_input = globals().get("height", 0.0)
direction_input = globals().get("direction")
environment_input = globals().get("environment")
max_distance_input = globals().get("max_distance", DEFAULT_MAX_DISTANCE)
ray_count_input = globals().get("ray_count", DEFAULT_RAY_COUNT)
field_of_view_input = globals().get("field_of_view", DEFAULT_FIELD_OF_VIEW)


# solve -----------------------------------------------------------------------

result = None
solve_error = None

try:
    result = solve_isovist_2d(
        position=position_input,
        height=height_input,
        direction=direction_input,
        environment=environment_input,
        max_distance=max_distance_input,
        ray_count=ray_count_input,
        field_of_view=field_of_view_input,
        zero_tolerance=ZERO_TOLERANCE,
    )
except Exception as exception:
    solve_error = exception

if result is not None:
    solved_isovist = result.boundary
    solved_rays = list(result.rays)
    solved_hit_points = list(result.hit_points)
    solved_intersection_data = result.intersection_data
    solved_area = result.area
    solved_perimeter = result.perimeter
else:
    solved_isovist = None
    solved_rays = []
    solved_hit_points = []
    solved_intersection_data = None
    solved_area = None
    solved_perimeter = None


# output ----------------------------------------------------------------------

isovist = solved_isovist
rays = solved_rays
hit_points = solved_hit_points
intersection_data = solved_intersection_data
area = solved_area
perimeter = solved_perimeter
