import importlib
import obstacle

importlib.reload(obstacle)

from obstacle import TreeObstacle


if __name__ == "__main__":
    # Inputs: geometry, obstacle_id
    tree = TreeObstacle(
        geometry=geometry,
        obstacle_id=obstacle_id
    )

    # Outputs
    out = tree
    geo = tree.geometry
    geometry_type = tree.geometry_type
