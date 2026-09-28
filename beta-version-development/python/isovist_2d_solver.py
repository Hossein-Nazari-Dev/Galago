import importlib
import isovist_solver

importlib.reload(isovist_solver)

from isovist_solver import IsovistSolver


class _ResultSet:

    def __init__(
        self,
        results=None,
        status="valid",
        warnings=None
    ):
        self.results = list(results or [])
        self.status = status
        self.warnings = list(warnings or [])


    def __len__(self):
        return len(self.results)


    def __iter__(self):
        return iter(
            self.results
        )


    def __repr__(self):
        return (
            "IsovistResultSet("
            "count={}, "
            "status={!r}"
            ")"
        ).format(
            len(self.results),
            self.status
        )


def _fov_type(fov):
    value = getattr(
        fov,
        "fov_type",
        None
    )

    if value:
        return value

    if type(fov).__name__.lower() == "fov2d":
        return "2d"

    if hasattr(fov, "is_omnidirectional") or hasattr(fov, "is_directional"):
        return "2d"

    return None


def _as_list(value):
    if value is None:
        return []
    if isinstance(value, (list, tuple)):
        return list(value)
    return [value]


def _validate_environment(environment):
    observers = _as_list(
        getattr(
            environment,
            "observers",
            []
        )
    )

    if not observers:
        raise ValueError(
            "environment has no observers"
        )

    for observer in observers:
        fov = getattr(
            observer,
            "fov",
            None
        )

        if _fov_type(fov) != "2d":
            raise TypeError(
                "This environment is not valid for Isovist 2D Solver. "
                "Use Isovist 1D Solver for FOV1D observers, or use "
                "Isovist Solver for mixed environments."
            )


class Isovist2DSolver(IsovistSolver):

    def __init__(
        self,
        environment,
        tolerance=0.001
    ):
        _validate_environment(
            environment
        )

        IsovistSolver.__init__(
            self,
            environment,
            tolerance
        )


def _get_result_set(solver):
    result_set = getattr(
        solver,
        "result_set",
        None
    )

    if result_set is not None:
        return result_set

    return _ResultSet(
        results=getattr(solver, "results", []),
        status="valid",
        warnings=getattr(solver, "warnings", [])
    )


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
        warnings = solver.warnings
        out = solver
    else:
        result = None
        results = None
        raw_results = []
        boundaries = []
        rays = []
        hit_count = 0
        miss_count = 0
        warnings = []
        out = None
