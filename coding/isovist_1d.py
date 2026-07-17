# imports ---------------------------------------------------------------------

from importlib import reload

import scr.rhino_isovist_1d as isovist_1d_module

reload(isovist_1d_module)

solve_isovist_1d = isovist_1d_module.solve_isovist_1d


# hyperparameters -------------------------------------------------------------

DEFAULT_MAX_DISTANCE = 1000.0
ZERO_TOLERANCE = 1e-9

position_input = globals().get(
    "position", globals().get("observer", globals().get("x"))
)
height_input = globals().get("height", 0.0)
direction_input = globals().get("direction")
environment_input = globals().get("environment")
max_distance_input = globals().get("max_distance", DEFAULT_MAX_DISTANCE)


# solve -----------------------------------------------------------------------

result = None
solve_error = None

try:
    result = solve_isovist_1d(
        position=position_input,
        height=height_input,
        direction=direction_input,
        environment=environment_input,
        max_distance=max_distance_input,
        zero_tolerance=ZERO_TOLERANCE,
    )
except Exception as exception:
    solve_error = exception

if result is not None:
    solved_hit = result.hit
    solved_line_of_sight = result.sight_line
    solved_distance = result.distance
    solved_hit_point = result.hit_point
else:
    solved_hit = False
    solved_line_of_sight = None
    solved_distance = None
    solved_hit_point = None


# output ----------------------------------------------------------------------

hit = solved_hit
line_of_sight = solved_line_of_sight
distance = solved_distance
hit_point = solved_hit_point
