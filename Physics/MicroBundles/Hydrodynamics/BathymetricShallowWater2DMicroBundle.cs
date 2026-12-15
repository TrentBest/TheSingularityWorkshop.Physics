using TheSingularityWorkshop.MicroBundleDomain;
using TheSingularityWorkshop.Physics.Hydrodynamics;

namespace TheSingularityWorkshop.Physics.MicroBundles.Hydrodynamics;

/// <summary>Typed host-neutral provider for the fixed-bed, depth-averaged 2D shallow-water model.</summary>
/// <remarks>The returned basin owns mutable solver state; the host owns its lifecycle and fixed-step cadence.</remarks>
public interface IBathymetricShallowWater2DProvider
{
    /// <summary>Creates a validated basin from row-major depth and fixed bed-elevation fields.</summary>
    BathymetricShallowWaterBasin2D CreateBasin(
        int width, int height, double cellWidthMeters, double cellHeightMeters,
        double timeStepSeconds, IReadOnlyList<double> initialDepthMeters,
        IReadOnlyList<double> bedElevationMeters, double gravityMetersPerSecondSquared = 9.80665d);

    /// <summary>Applies a cell-aligned precipitation source over an explicit duration without advancing basin time.</summary>
    void ApplyRainfall(BathymetricShallowWaterBasin2D basin, RainfallRateField2D rainfall, double durationSeconds);

    /// <summary>Advances one configured physical timestep.</summary>
    void Advance(BathymetricShallowWaterBasin2D basin);
}

/// <summary>MicroBundle adapter for the existing tested bathymetric shallow-water solver.</summary>
public sealed class BathymetricShallowWater2DMicroBundle : IMicroBundle, IBathymetricShallowWater2DProvider
{
    /// <summary>Stable MicroBundle identity.</summary>
    public const ulong BundleId = 5209;
    /// <summary>Stable typed provider identity.</summary>
    public const string ProviderId = "physics.hydrodynamics.bathymetric-shallow-water-2d.v1";

    /// <inheritdoc />
    public MicroBundleDescriptor Descriptor { get; } =
        new(BundleId, "0.1.0-alpha.1", providers: [new MicroBundleProvider(ProviderId)]);
    /// <inheritdoc />
    public ulong Id => Descriptor.Id;
    /// <inheritdoc />
    public IReadOnlyList<MicroBundleDependencyRequest> Dependencies => [];
    /// <inheritdoc />
    public void Load(IMicroBundleLoadContext context) => ArgumentNullException.ThrowIfNull(context);

    /// <inheritdoc />
    public bool Arbitrate(IMicroBundleArbitrationContext context, int roundIndex)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentOutOfRangeException.ThrowIfNegative(roundIndex);
        return false;
    }

    /// <inheritdoc />
    public BathymetricShallowWaterBasin2D CreateBasin(
        int width, int height, double cellWidthMeters, double cellHeightMeters,
        double timeStepSeconds, IReadOnlyList<double> initialDepthMeters,
        IReadOnlyList<double> bedElevationMeters, double gravityMetersPerSecondSquared = 9.80665d) =>
        new(width, height, cellWidthMeters, cellHeightMeters, timeStepSeconds,
            initialDepthMeters, bedElevationMeters, gravityMetersPerSecondSquared);

    /// <inheritdoc />
    public void ApplyRainfall(BathymetricShallowWaterBasin2D basin, RainfallRateField2D rainfall, double durationSeconds)
    {
        ArgumentNullException.ThrowIfNull(basin);
        basin.ApplyRainfall(rainfall, durationSeconds);
    }

    /// <inheritdoc />
    public void Advance(BathymetricShallowWaterBasin2D basin)
    {
        ArgumentNullException.ThrowIfNull(basin);
        basin.Advance();
    }
}
