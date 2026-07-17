# imports ---------------------------------------------------------------------

from importlib import reload

import scr.rhino_isovist_3d_spherical_mask as spherical_mask_module

reload(spherical_mask_module)

solve_spherical_mask = spherical_mask_module.solve_spherical_mask


# hyperparameters -------------------------------------------------------------

DEFAULT_RADIUS = 100.0
DEFAULT_CURVE_SAMPLES = 64

position_input = globals().get("position")
height_input = globals().get("height", 0.0)
environment_input = globals().get("environment", globals().get("terrain"))
radius_input = globals().get(
    "radius", globals().get("max_distance", DEFAULT_RADIUS)
)
curve_samples_input = globals().get("curve_samples", DEFAULT_CURVE_SAMPLES)


# solve -----------------------------------------------------------------------

result = None
solve_error = None

try:
    result = solve_spherical_mask(
        position=position_input,
        height=height_input,
        environment=environment_input,
        radius=radius_input,
        curve_samples=curve_samples_input,
    )
except Exception as exception:
    solve_error = exception

if result is not None:
    solved_agent_eye = result.agent_eye
    solved_sphere = result.sphere
    solved_sphere_patches = list(result.sphere_patches)
    solved_visible_patches = list(result.visible_patches)
    solved_shadow_patches = list(result.shadow_patches)
    solved_shadow_obstacle_indices = list(result.shadow_obstacle_indices)
    solved_silhouettes = list(result.silhouette_curves)
    solved_mask_curves = list(result.mask_curves)
    solved_projected_mask_curves = list(result.projected_mask_curves)
    solved_mask_data = result.mask_data
    solved_error = None
else:
    solved_agent_eye = None
    solved_sphere = None
    solved_sphere_patches = []
    solved_visible_patches = []
    solved_shadow_patches = []
    solved_shadow_obstacle_indices = []
    solved_silhouettes = []
    solved_mask_curves = []
    solved_projected_mask_curves = []
    solved_mask_data = None
    solved_error = str(solve_error) if solve_error is not None else "Unknown solve error"


# output ----------------------------------------------------------------------

agent_eye = solved_agent_eye
sphere = solved_sphere
sphere_patches = solved_sphere_patches
visible_patches = solved_visible_patches
shadow_patches = solved_shadow_patches
shadow_obstacle_indices = solved_shadow_obstacle_indices
silhouettes = solved_silhouettes
mask_curves = solved_mask_curves
projected_mask_curves = solved_projected_mask_curves
mask_data = solved_mask_data
error = solved_error
