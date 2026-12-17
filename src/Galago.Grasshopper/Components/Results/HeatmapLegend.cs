using Galago.Core.Display;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

internal static class HeatmapLegend
{
    internal static IReadOnlyList<IGH_GeometricGoo> Build(IReadOnlyList<HeatmapData> maps, HeatmapStyle style)
    {
        var scale = maps[0];
        if (scale.LegendValues.Count == 0) return [];

        var bounds = BoundingBox.Empty;
        foreach (var map in maps)
            if (map.Mesh.Vertices.Count > 0) bounds.Union(map.Mesh.GetBoundingBox(true));

        var size = style.LegendSwatchSize ?? (bounds.IsValid ? bounds.Diagonal.Length / 25 : 1);
        var plane = style.LegendPlane ?? Plane.WorldXY;
        if (style.LegendPlane is null && bounds.IsValid)
            plane.Origin = new Point3d(bounds.Max.X + size, bounds.Min.Y, bounds.Min.Z);

        var width = size * 1.6;
        var mesh = new Mesh();
        var labels = new List<IGH_GeometricGoo>();
        for (var i = 0; i < scale.LegendValues.Count; i++)
        {
            var bottom = i * size;
            var top = bottom + size;
            var first = mesh.Vertices.Add(plane.PointAt(0, bottom));
            mesh.Vertices.Add(plane.PointAt(width, bottom));
            mesh.Vertices.Add(plane.PointAt(width, top));
            mesh.Vertices.Add(plane.PointAt(0, top));
            mesh.Faces.AddFace(first, first + 1, first + 2, first + 3);
            for (var corner = 0; corner < 4; corner++) mesh.VertexColors.Add(scale.LegendColors[i]);

            var value = HeatmapStyle.FormatLabel(scale.LegendValues[i], scale.RoundPrecision);
            labels.Add(new GH_TextDot(new TextDot(value, plane.PointAt(width + size, bottom + size / 2))));
        }

        var title = IsovistMetricsComponent.Label(scale.MetricName);
        labels.Add(new GH_TextDot(new TextDot(title, plane.PointAt(width / 2, (scale.LegendValues.Count + 0.6) * size))));
        mesh.Normals.ComputeNormals();
        return [new GH_Mesh(mesh), .. labels];
    }
}
