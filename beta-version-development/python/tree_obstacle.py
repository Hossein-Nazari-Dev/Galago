import importlib
import obstacle

importlib.reload(obstacle)

from obstacle import Obstacle


class TreeObstacle(Obstacle):

    id_prefix = "tree"


    @property
    def obstacle_type(self):
        return "tree"


    def __repr__(self):

        return (
            "TreeObstacle("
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
    tree = TreeObstacle(
        geometry=geometry,
        obstacle_id=obstacle_id
    )

    # Outputs
    out = tree
    geo = tree.geometry
    geometry_type = tree.geometry_type
