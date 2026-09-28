import importlib
import obstacle

importlib.reload(obstacle)

from obstacle import Obstacle


class BuildingObstacle(Obstacle):

    id_prefix = "bld"


    @property
    def obstacle_type(self):
        return "building"


    def __repr__(self):

        return (
            "BuildingObstacle("
            "id={!r}, "
            "type={!r}, "
            "geometry={}"
            ")"
        ).format(
            self.obstacle_id,
            self.obstacle_type,
            type(self.geometry).__name__
        )


if __name__ == "__main__":
    # Inputs: geometry, obstacle_id
    building = BuildingObstacle(
        geometry=geometry,
        obstacle_id=obstacle_id
    )

    # Outputs
    out = building
    geo = building.geometry
    geometry_type = building.geometry_type
