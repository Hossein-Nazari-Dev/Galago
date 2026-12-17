using Grasshopper.Kernel;
using Grasshopper.Kernel.Parameters;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed partial class PreviewComponent
{
    private const int MinimumTipSpacing = 8;
    private const double MaximumHeadSize = 12;

    public override void DrawViewportWires(IGH_PreviewArgs args)
    {
        base.DrawViewportWires(args);
        if (Hidden || Locked) return;

        var rays = Params.Output.OfType<Param_Line>().FirstOrDefault();
        if (rays is null || rays.Hidden || rays.VolatileDataCount == 0) return;

        var color = Attributes.Selected ? args.WireColour_Selected : args.WireColour;
        var viewport = args.Viewport;
        var heads = new Dictionary<(int X, int Y), (Line Ray, Point2d Tip, double Size)>();

        foreach (var item in rays.VolatileData.AllData(true))
        {
            if (item is not GH_Line { Value: var ray } || !ray.IsValid ||
                !args.Display.IsVisible(ray.To)) continue;

            var tip = viewport.WorldToClient(ray.To);
            if (!tip.IsValid) continue;

            var x = (int)Math.Floor(tip.X / MinimumTipSpacing);
            var y = (int)Math.Floor(tip.Y / MinimumTipSpacing);
            if (heads.ContainsKey((x, y)) || NearestTipDistance(tip, x, y, 1) < MinimumTipSpacing)
                continue;

            var start = viewport.WorldToClient(ray.From);
            if (!start.IsValid) continue;

            var size = Math.Min(MaximumHeadSize, tip.DistanceTo(start) * 0.25);
            if (size >= 4) heads.Add((x, y), (ray, tip, size));
        }

        foreach (var (cell, head) in heads)
        {
            var spacing = NearestTipDistance(head.Tip, cell.X, cell.Y, 2);
            var size = Math.Min(head.Size, spacing * 0.75);
            args.Display.DrawArrowHead(head.Ray.To, head.Ray.UnitTangent, color, size, 0);
        }

        double NearestTipDistance(Point2d tip, int x, int y, int radius)
        {
            var nearest = double.PositiveInfinity;
            for (var dx = -radius; dx <= radius; dx++)
            for (var dy = -radius; dy <= radius; dy++)
            {
                if ((dx != 0 || dy != 0) && heads.TryGetValue((x + dx, y + dy), out var head))
                    nearest = Math.Min(nearest, tip.DistanceTo(head.Tip));
            }
            return nearest;
        }
    }
}
