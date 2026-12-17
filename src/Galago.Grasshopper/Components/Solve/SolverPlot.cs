using System.Drawing;
using Galago.Core.Fov;
using Galago.Core.Results;
using Galago.Core.Observers;
using Galago.Grasshopper.Hub;

namespace Galago.Grasshopper.Components;

// Project once per solution. Canvas repaints only read small, panel-local paths.
internal sealed class SolverPlot
{
    private const float Radius = 31;
    private readonly List<PointF[]> grid = [];
    private readonly float? sight;
    private readonly bool hit;
    internal string Caption { get; }

    private readonly int points;
    private readonly int grids;

    public SolverPlot(IReadOnlyList<object> sources, SolverPlot? previous)
    {
        var count = sources.Count(source => source is ICellObserverSource);
        grids = (previous?.grids ?? 0) + count;
        points = (previous?.points ?? 0) + sources.Count - count;
        Caption = (points, grids) switch
        {
            (0, 0) => "Empty",
            (1, 0) => "Point",
            (_, 0) => "Points",
            (0, 1) => "Grid",
            (0, _) => "Grids",
            _ => "Mixed"
        };
    }

    public SolverPlot(IsovistResult result)
    {
        Caption = result.ObserverId;
        var depth = result.FovDepth!.Value;
        if (result.FovKind == FovKind.OneDimensional)
        {
            var ray = result.Rays[0];
            hit = ray.Hit;
            sight = Radius * (float)(2 * Math.Clamp(ray.Distance / depth, 0, 1) - 1);
            return;
        }

        PointF Project(int index)
        {
            var delta = result.Rays[index].EndPoint - result.Eye;
            var x = delta.X / depth;
            var y = delta.Y / depth;
            var z = delta.Z / depth;
            return new PointF((float)(Radius * (x - y) / Math.Sqrt(2)),
                    (float)(Radius * (x + y - 2 * z) / Math.Sqrt(6)));
        }

        if (result.SpatialLayout is { } layout)
        {
            var rows = Indices(layout.Rows, 13).ToArray();
            var columns = Indices(layout.Columns, 25).ToArray();
            foreach (var row in rows)
            {
                if (layout.IsPole(row)) continue;
                var ring = columns.Select(c => Project(layout.Index(row, c))).ToList();
                if (layout.Wrap) ring.Add(ring[0]);
                else { ring.Insert(0, PointF.Empty); ring.Add(PointF.Empty); }
                grid.Add(ring.ToArray());
            }
            foreach (var column in columns)
            {
                var line = rows.Select(r => Project(layout.Index(r, column))).ToList();
                if (!layout.StartPole) line.Insert(0, PointF.Empty);
                if (!layout.EndPole) line.Add(PointF.Empty);
                grid.Add(line.ToArray());
            }
        }
    }

    private static IEnumerable<int> Indices(int count, int limit)
    {
        var n = Math.Min(count, limit);
        for (var i = 0; i < n; i++)
            yield return (int)((long)i * (count - 1) / Math.Max(1, n - 1));
    }

    internal void Draw(Graphics g)
    {
        using var edge = new Pen(HubTheme.Surface, 1.1f);
        using var gold = new Pen(HubTheme.AccentWeak, 1.4f);
        using var light = new SolidBrush(HubTheme.Surface);
        using var marker = new SolidBrush(HubTheme.AccentWeak);
        using var wire = new Pen(Color.FromArgb(110, HubTheme.Border), .65f);
        if (sight is float end)
        {
            g.DrawLine(wire, -Radius, 0, Radius, 0);
            g.DrawLine(edge, -Radius, 0, end, 0);
            g.FillEllipse(light, -Radius - 2, -2, 4, 4);
            if (hit)
            {
                g.DrawLine(gold, end, -12, end, 12);
                g.FillEllipse(marker, end - 2, -2, 4, 4);
            }
            else g.DrawEllipse(edge, end - 2, -2, 4, 4);
            using var font = HubTheme.Font(9);
            g.DrawString(hit ? "HIT" : "CLEAR", font, marker, hit ? -10 : -15, 14);
            return;
        }

        if (points > 0 || grids > 0)
        {
            void Dot(float x, float y) => g.FillEllipse(marker, x - 2.5f, y - 2.5f, 5, 5);
            void Point(float x, float y, float radius)
            {
                g.DrawEllipse(edge, x - radius, y - radius, radius * 2, radius * 2);
                Dot(x, y);
            }
            void Grid(int x, int y, int size, int step)
            {
                int span = (size - 1) * step;
                for (int i = 0; i <= span; i += step)
                {
                    g.DrawLine(wire, x, y + i, x + span, y + i);
                    g.DrawLine(wire, x + i, y, x + i, y + span);
                    for (int j = 0; j <= span; j += step) Dot(x + i, y + j);
                }
            }

            if (grids > 0 && points > 0)
            {
                Grid(-24, -12, 3, 12);
                Point(17, 0, 8);
            }
            else if (grids > 1)
            {
                Grid(-25, -24, 3, 10);
                Grid(5, 4, 3, 10);
            }
            else if (grids == 1) Grid(-21, -21, 4, 14);
            else if (points > 1)
            {
                Point(-16, 8, 9);
                Point(0, -14, 9);
                Point(16, 11, 9);
            }
            else Point(0, 0, 20);
            return;
        }
        foreach (var line in grid)
            if (line.Length > 1) g.DrawLines(wire, line);
        g.FillEllipse(marker, -2, -2, 4, 4);
    }
}
