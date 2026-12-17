namespace Galago.Core.Fov;

internal sealed class SpatialSampleLayout(int columns, bool wrap, bool startPole, bool endPole, int rows)
{
    internal int Columns { get; } = columns;
    internal bool Wrap { get; } = wrap;
    internal bool StartPole { get; } = startPole;
    internal bool EndPole { get; } = endPole;
    internal int Rows { get; } = rows;

    internal bool IsPole(int row) => (row == 0 && StartPole) || (row == Rows - 1 && EndPole);
    internal int Index(int row, int column) =>
        row == 0 && StartPole ? 0 :
        (StartPole ? 1 + (row - 1) * Columns : row * Columns) + (IsPole(row) ? 0 : column);

    internal bool NeedsCap => !Wrap || !StartPole || !EndPole;
    internal bool SeparateCapVertices => Wrap && !StartPole && !EndPole;

    internal IEnumerable<(int A, int B, int C)> Faces(int eyeIndex)
    {
        var segments = Wrap ? Columns : Columns - 1;
        for (var row = 0; row < Rows - 1; row++)
        {
            for (var column = 0; column < segments; column++)
            {
                var next = (column + 1) % Columns;
                var a = Index(row, column);
                var b = Index(row + 1, column);
                var c = Index(row + 1, next);
                var d = Index(row, next);
                if (b != c)
                    yield return (a, b, c);
                if (a != d)
                    yield return (a, c, d);

                if (row == 0 && !StartPole)
                    yield return (a, d, eyeIndex);
                if (row == Rows - 2 && !EndPole)
                    yield return (c, b, SeparateCapVertices ? eyeIndex + 1 : eyeIndex);
            }

            if (!Wrap)
            {
                yield return (Index(row + 1, 0), Index(row, 0), eyeIndex);
                yield return (Index(row, Columns - 1), Index(row + 1, Columns - 1), eyeIndex);
            }
        }
    }
}
