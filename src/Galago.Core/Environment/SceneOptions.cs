namespace Galago.Core.Environment;

public sealed class SceneOptions
{
    public static SceneOptions Default { get; } = new();

    public SceneOptions(double obstacleClearance = 0, double boundaryClearance = 0)
    {
        if (!double.IsFinite(obstacleClearance) || obstacleClearance < 0)
            throw new ArgumentException("Obstacle Clearance must be finite and nonnegative.");
        if (!double.IsFinite(boundaryClearance) || boundaryClearance < 0)
            throw new ArgumentException("Boundary Clearance must be finite and nonnegative.");
        ObstacleClearance = obstacleClearance;
        BoundaryClearance = boundaryClearance;
    }

    public double ObstacleClearance { get; }
    public double BoundaryClearance { get; }
    public override string ToString() => $"Scene Options (obstacle {ObstacleClearance:G6}, boundary {BoundaryClearance:G6})";
}

public enum ExclusionReason { ObstacleContact, ObstacleClearance, BoundaryClearance }
