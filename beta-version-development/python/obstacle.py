import Rhino
import Rhino.Geometry as rg


class Obstacle:

    _counter = 0
    id_prefix = "obs"

    def __init__(
        self,
        geometry,
        obstacle_id=None
    ):
        if geometry is None:
            raise ValueError(
                "geometry is required"
            )

        self.geometry = self._resolve_geometry(
            geometry
        )

        if self.geometry is None:
            raise ValueError(
                "geometry could not be resolved to Rhino geometry. "
                "Use a Geometry input, or reference a valid Rhino object."
            )

        self.obstacle_id = self._make_id(
            obstacle_id
        )


    def _resolve_geometry(self, geometry, seen=None):

        if geometry is None:
            return None
        if seen is None:
            seen = set()
        if id(geometry) in seen:
            return None
        seen.add(id(geometry))

        if isinstance(geometry, rg.GeometryBase):
            return geometry

        if isinstance(geometry, rg.Box):
            return geometry

        if isinstance(geometry, rg.BoundingBox):
            return geometry

        geometry_attr = getattr(
            geometry,
            "Geometry",
            None
        )

        if geometry_attr is not None:
            if callable(geometry_attr):
                geometry_attr = geometry_attr()
            resolved = self._resolve_geometry(geometry_attr, seen)
            if resolved is not None:
                return resolved

        value_attr = getattr(
            geometry,
            "Value",
            None
        )

        if value_attr is not None:
            if callable(value_attr):
                value_attr = value_attr()
            resolved = self._resolve_geometry(value_attr, seen)
            if resolved is not None:
                return resolved

        reference_id = getattr(geometry, "ReferenceID", None)
        if reference_id is not None:
            resolved = self._resolve_geometry(reference_id, seen)
            if resolved is not None:
                return resolved

        to_brep = getattr(geometry, "ToBrep", None)
        if callable(to_brep):
            resolved = self._resolve_geometry(to_brep(), seen)
            if resolved is not None:
                return resolved

        coerced = self._coerce_with_rhinoscriptsyntax(
            geometry
        )

        if coerced is not None:
            return self._resolve_geometry(coerced, seen)

        doc_geometry = self._find_doc_geometry(
            geometry
        )

        if doc_geometry is not None:
            return doc_geometry

        return None


    def _coerce_with_rhinoscriptsyntax(self, geometry):
        try:
            import rhinoscriptsyntax as rs
            import scriptcontext as sc

            previous_doc = sc.doc

            try:
                # GhPython IDs may belong to its temporary document.
                try:
                    resolved = rs.coercegeometry(geometry)
                except Exception:
                    resolved = None
                if resolved is not None:
                    return resolved
                if Rhino.RhinoDoc.ActiveDoc is not None:
                    sc.doc = Rhino.RhinoDoc.ActiveDoc

                return rs.coercegeometry(
                    geometry
                )

            finally:
                sc.doc = previous_doc

        except Exception:
            return None


    def _find_doc_geometry(self, geometry):
        doc = Rhino.RhinoDoc.ActiveDoc

        if doc is None:
            return None

        try:
            if isinstance(geometry, str):
                from System import Guid
                geometry = Guid(geometry)
            rhino_object = doc.Objects.FindId(
                geometry
            )

            if rhino_object is not None:
                return rhino_object.Geometry

        except Exception:
            pass

        return None


    def _make_id(self, obstacle_id):

        if obstacle_id is not None:
            return str(obstacle_id)

        cls = type(self)

        if "_counter" not in cls.__dict__:
            cls._counter = 0

        obstacle_id = "{}_{:03d}".format(
            cls.id_prefix,
            cls._counter
        )

        cls._counter += 1

        return obstacle_id


    @property
    def geometry_type(self):
        return type(self.geometry).__name__


    @property
    def obstacle_type(self):
        return "obstacle"


    def __repr__(self):

        return (
            "Obstacle("
            "id={!r}, "
            "type={!r}, "
            "geometry={}"
            ")"
        ).format(
            self.obstacle_id,
            self.obstacle_type,
            self.geometry_type
        )


class BuildingObstacle(Obstacle):

    id_prefix = "bld"

    @property
    def obstacle_type(self):
        return "building"


class TreeObstacle(Obstacle):

    id_prefix = "tree"

    @property
    def obstacle_type(self):
        return "tree"


if __name__ == "__main__":
    # Inputs: geometry, obstacle_id
    obstacle = Obstacle(geometry, obstacle_id)

    # Outputs
    out = obstacle
    geo = obstacle.geometry
    geometry_type = obstacle.geometry_type
