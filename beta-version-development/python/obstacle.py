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


    def _resolve_geometry(self, geometry):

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
            return self._resolve_geometry(
                geometry_attr
            )

        value_attr = getattr(
            geometry,
            "Value",
            None
        )

        if value_attr is not None:
            if callable(value_attr):
                value_attr = value_attr()
            return self._resolve_geometry(
                value_attr
            )

        coerced = self._coerce_with_rhinoscriptsyntax(
            geometry
        )

        if coerced is not None:
            return coerced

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
