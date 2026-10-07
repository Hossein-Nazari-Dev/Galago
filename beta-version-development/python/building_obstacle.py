import importlib
import obstacle

importlib.reload(obstacle)

from obstacle import BuildingObstacle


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
