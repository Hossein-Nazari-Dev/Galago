namespace Galago.Core.Solvers;

public sealed class SolverOptions
{
    public static SolverOptions Default { get; } = new();

    public SolverOptions(double intersectionTolerance = 0.001, bool refineBoundary = false,
        double chordError = 0.001, double angularThreshold = Math.PI / 180)
    {
        if (!double.IsFinite(intersectionTolerance) || intersectionTolerance <= 0)
            throw new ArgumentException("Intersection Tolerance must be finite and greater than zero.");
        if (!double.IsFinite(chordError) || chordError <= 0)
            throw new ArgumentException("Chord Error must be finite and greater than zero.");
        if (!double.IsFinite(angularThreshold) || angularThreshold <= 0 || angularThreshold > Math.PI)
            throw new ArgumentException("Angular Threshold must be greater than zero and at most half a turn.");

        IntersectionTolerance = intersectionTolerance;
        RefineBoundary = refineBoundary;
        ChordError = chordError;
        AngularThreshold = angularThreshold;
    }

    public double IntersectionTolerance { get; }
    public bool RefineBoundary { get; }
    public double ChordError { get; }
    public double AngularThreshold { get; }
    public override string ToString() => $"Solver Options (refinement {(RefineBoundary ? "on" : "off")})";
}
