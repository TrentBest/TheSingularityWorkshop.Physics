using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Hydrodynamics;

/// <summary>Describes whether a cell's bed shear calculation is supported by wet depth.</summary>
public enum BedShearCellStatus2D
{
    /// <summary>Positive depth is at or below the declared near-dry cutoff.</summary>
    NearDry = 0,
    /// <summary>Cell depth is zero.</summary>
    Dry = 1,
    /// <summary>Cell exceeds the declared minimum depth and shear was calculated.</summary>
    Calculated = 2
}

/// <summary>Immutable cell-centred bed-shear stress observation derived from a water snapshot.</summary>
/// <remarks>
/// Uses the Darcy-Weisbach relation tau = f_D rho |u|² / 8 and directs the bed-friction
/// vector opposite the depth-averaged velocity. This is a depth-averaged resistance closure,
/// not a resolved boundary-layer calculation. It does not establish whether a material erodes.
/// </remarks>
public sealed class BedShearStress2D
{
    /// <summary>Stable schema identifier for this bed-shear observation.</summary>
    public const string SchemaId = "physics.hydrodynamics.bed-shear-stress-2d.v1";
    private readonly double[] _x;
    private readonly double[] _y;
    private readonly double[] _magnitude;
    private readonly BedShearCellStatus2D[] _status;

    private BedShearStress2D(
        BathymetricShallowWaterSnapshot2D snapshot,
        MaterialPropertyEvidence waterDensity,
        double minimumDepth,
        double[] x, double[] y, double[] magnitude, BedShearCellStatus2D[] status)
    {
        WaterSnapshot = snapshot;
        WaterDensity = waterDensity;
        MinimumSupportedDepthMeters = minimumDepth;
        _x = x; _y = y; _magnitude = magnitude; _status = status;
        ShearStressXPascal = Array.AsReadOnly(_x);
        ShearStressYPascal = Array.AsReadOnly(_y);
        ShearStressMagnitudePascal = Array.AsReadOnly(_magnitude);
        CellStatus = Array.AsReadOnly(_status);
    }

    /// <summary>Gets the stable schema identifier.</summary>
    public string Schema => SchemaId;
    /// <summary>Gets the exact immutable water snapshot used for this observation.</summary>
    public BathymetricShallowWaterSnapshot2D WaterSnapshot { get; }
    /// <summary>Gets the evidence-bearing water density used in the closure.</summary>
    public MaterialPropertyEvidence WaterDensity { get; }
    /// <summary>Gets the caller-declared minimum supported wet depth, in metres.</summary>
    public double MinimumSupportedDepthMeters { get; }
    /// <summary>Signed X component of bed shear stress (Pa); negative opposes positive X flow.</summary>
    public IReadOnlyList<double> ShearStressXPascal { get; }
    /// <summary>Signed Y component of bed shear stress (Pa); negative opposes positive Y flow.</summary>
    public IReadOnlyList<double> ShearStressYPascal { get; }
    /// <summary>Non-negative bed-shear magnitude (Pa); zero when not calculated.</summary>
    public IReadOnlyList<double> ShearStressMagnitudePascal { get; }
    /// <summary>Gets the per-cell wet/dry calculation status.</summary>
    public IReadOnlyList<BedShearCellStatus2D> CellStatus { get; }

    /// <summary>Calculates per-cell Darcy-Weisbach bed shear from one exact snapshot and resistance field.</summary>
    public static BedShearStress2D Calculate(
        BathymetricShallowWaterSnapshot2D snapshot,
        HydraulicBedResistance2D resistance,
        MaterialPropertyEvidence waterDensity,
        double minimumSupportedDepthMeters)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(resistance);
        if (!ReferenceEquals(snapshot, resistance.WaterSnapshot))
            throw new ArgumentException("Resistance must be bound to the exact water snapshot being evaluated.", nameof(resistance));
        if (!string.Equals(waterDensity.Unit, "kg/m^3", StringComparison.Ordinal) || waterDensity.Value <= 0d)
            throw new ArgumentException("Water density must be positive and expressed in kg/m^3.", nameof(waterDensity));
        if (!double.IsFinite(minimumSupportedDepthMeters) || minimumSupportedDepthMeters <= 0d)
            throw new ArgumentOutOfRangeException(nameof(minimumSupportedDepthMeters));

        var count = checked(snapshot.Width * snapshot.Height);
        var x = new double[count];
        var y = new double[count];
        var magnitude = new double[count];
        var status = new BedShearCellStatus2D[count];
        for (var i = 0; i < count; i++)
        {
            var depth = snapshot.DepthMeters[i];
            if (depth < 0d)
                throw new ArgumentException("Snapshot depth cannot be negative.", nameof(snapshot));
            if (depth == 0d)
            {
                status[i] = BedShearCellStatus2D.Dry;
                continue;
            }
            if (depth <= minimumSupportedDepthMeters)
            {
                status[i] = BedShearCellStatus2D.NearDry;
                continue;
            }

            var u = snapshot.VelocityXMetersPerSecond[i];
            var v = snapshot.VelocityYMetersPerSecond[i];
            var speed = Math.Sqrt((u * u) + (v * v));
            var scale = waterDensity.Value * resistance.DarcyFrictionFactors[i].Value / 8d;
            var tau = scale * speed * speed;
            x[i] = -scale * speed * u;
            y[i] = -scale * speed * v;
            magnitude[i] = tau;
            if (!double.IsFinite(x[i]) || !double.IsFinite(y[i]) || !double.IsFinite(tau))
                throw new ArithmeticException($"Bed shear calculation overflowed at cell {i}.");
            status[i] = BedShearCellStatus2D.Calculated;
        }
        return new BedShearStress2D(snapshot, waterDensity, minimumSupportedDepthMeters, x, y, magnitude, status);
    }
}
