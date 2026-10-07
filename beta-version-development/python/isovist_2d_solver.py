import importlib
import isovist_solver

importlib.reload(isovist_solver)

from isovist_solver import IsovistSolver, validate_environment_fov


class Isovist2DSolver(IsovistSolver):

    def __init__(
        self,
        environment,
        tolerance=0.001
    ):
        validate_environment_fov(
            environment,
            "2d",
            "Isovist 2D Solver"
        )

        IsovistSolver.__init__(
            self,
            environment,
            tolerance
        )


def _get_result_set(solver):
    return getattr(solver, "result_set", None)


if __name__ == "__main__":
    # Inputs: environment, tolerance, run
    if run:
        solver = Isovist2DSolver(
            environment,
            tolerance
        )

        # Outputs
        result = _get_result_set(
            solver
        )
        results = result
        raw_results = solver.results
        boundaries = solver.boundaries
        rays = solver.rays
        hit_count = solver.hit_count
        miss_count = solver.miss_count
        out = solver
    else:
        result = None
        results = None
        raw_results = []
        boundaries = []
        rays = []
        hit_count = 0
        miss_count = 0
        out = None
