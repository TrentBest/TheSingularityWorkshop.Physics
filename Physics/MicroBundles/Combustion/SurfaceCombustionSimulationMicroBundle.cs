using TheSingularityWorkshop.MicroBundleDomain;
using TheSingularityWorkshop.Physics.Combustion;

namespace TheSingularityWorkshop.Physics.MicroBundles.Combustion;

/// <summary>Typed host-neutral provider for one coupled surface heat/reaction interval.</summary>
/// <remarks>Physics owns the calculation; the host owns cell identity, topology, inputs, and interval ordering.</remarks>
public interface ISurfaceCombustionSimulationProvider
{
    /// <summary>Conducts heat over explicit connections, then evaluates the bounded surface reaction.</summary>
    SurfaceCombustionSimulationStepResult Step(
        IReadOnlyList<SurfaceCombustionCellState> cells,
        IReadOnlyDictionary<string, SurfaceCombustionCellParameters> parametersByCellId,
        IReadOnlyList<SurfaceThermalTransportConnection> thermalConnections,
        IReadOnlyList<SurfaceOxygenTransportConnection> oxygenConnections,
        IReadOnlyList<SurfaceOxygenBoundaryCondition> oxygenBoundaries,
        double durationSeconds);
}

/// <summary>MicroBundle adapter for the tested CPU surface-combustion reference step.</summary>
public sealed class SurfaceCombustionSimulationMicroBundle : IMicroBundle, ISurfaceCombustionSimulationProvider
{
    /// <summary>Stable MicroBundle identity.</summary>
    public const ulong BundleId = 5210;
    /// <summary>Stable typed provider identity.</summary>
    public const string ProviderId = "physics.combustion.surface-simulation-step.v1";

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
    public SurfaceCombustionSimulationStepResult Step(
        IReadOnlyList<SurfaceCombustionCellState> cells,
        IReadOnlyDictionary<string, SurfaceCombustionCellParameters> parametersByCellId,
        IReadOnlyList<SurfaceThermalTransportConnection> thermalConnections,
        IReadOnlyList<SurfaceOxygenTransportConnection> oxygenConnections,
        IReadOnlyList<SurfaceOxygenBoundaryCondition> oxygenBoundaries,
        double durationSeconds) =>
        SurfaceCombustionSimulationStepper.Step(
            cells, parametersByCellId, thermalConnections, oxygenConnections, oxygenBoundaries, durationSeconds);
}
