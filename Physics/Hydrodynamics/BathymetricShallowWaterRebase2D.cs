using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Hydrodynamics;

/// <summary>
/// Immutable, validated candidate for transferring a fixed-bed shallow-water state to a new
/// geological terrain candidate using a quasi-static hydrostatic remap.
/// </summary>
/// <remarks>
/// The candidate preserves total water volume and per-cell depth-integrated momentum where
/// representable. It is not a time-resolved moving-bed solver and never mutates either source.
/// </remarks>
public sealed class BathymetricShallowWaterRebaseCandidate2D
{
    private readonly double[] _bed;
    private readonly double[] _depth;
    private readonly double[] _momentumX;
    private readonly double[] _momentumY;
    private readonly double[] _velocityX;
    private readonly double[] _velocityY;

    internal BathymetricShallowWaterRebaseCandidate2D(
        TerrainHydrodynamicsGridAlignment2D sourceAlignment,
        GeologicalTerrainCandidate2D targetTerrainCandidate,
        double[] bed,
        double[] depth,
        double[] momentumX,
        double[] momentumY,
        double[] velocityX,
        double[] velocityY,
        double? targetHydrostaticLevelMetres,
        double sourceWaterVolumeCubicMetres,
        double targetWaterVolumeCubicMetres,
        double volumeResidualCubicMetres,
        double volumeToleranceCubicMetres,
        double momentumToleranceSquareMetersPerSecond,
        double discardedNegligibleMomentumMagnitudeSquareMetresPerSecond,
        string remapPath)
    {
        SourceAlignment = sourceAlignment;
        TargetTerrainCandidate = targetTerrainCandidate;
        _bed = (double[])bed.Clone();
        _depth = (double[])depth.Clone();
        _momentumX = (double[])momentumX.Clone();
        _momentumY = (double[])momentumY.Clone();
        _velocityX = (double[])velocityX.Clone();
        _velocityY = (double[])velocityY.Clone();
        BedElevationMeters = Array.AsReadOnly(_bed);
        DepthMeters = Array.AsReadOnly(_depth);
        MomentumXMetersSquaredPerSecond = Array.AsReadOnly(_momentumX);
        MomentumYMetersSquaredPerSecond = Array.AsReadOnly(_momentumY);
        VelocityXMetersPerSecond = Array.AsReadOnly(_velocityX);
        VelocityYMetersPerSecond = Array.AsReadOnly(_velocityY);
        TargetHydrostaticLevelMeters = targetHydrostaticLevelMetres;
        SourceWaterVolumeCubicMeters = sourceWaterVolumeCubicMetres;
        TargetWaterVolumeCubicMeters = targetWaterVolumeCubicMetres;
        VolumeResidualCubicMeters = volumeResidualCubicMetres;
        VolumeToleranceCubicMeters = volumeToleranceCubicMetres;
        MomentumToleranceSquareMetersPerSecond = momentumToleranceSquareMetersPerSecond;
        DiscardedNegligibleMomentumMagnitudeSquareMetersPerSecond = discardedNegligibleMomentumMagnitudeSquareMetresPerSecond;
        RemapPath = remapPath;
    }

    /// <summary>Stable identity of the candidate schema.</summary>
    public const string SchemaId = "physics.hydrodynamics.bathymetric-shallow-water-rebase-candidate-2d.v1";
    /// <summary>Gets the stable candidate schema identity.</summary>
    public string Schema => SchemaId;
    /// <summary>Exact source terrain/snapshot alignment used by the rebase.</summary>
    public TerrainHydrodynamicsGridAlignment2D SourceAlignment { get; }
    /// <summary>Uncommitted target terrain candidate to which the water state is aligned.</summary>
    public GeologicalTerrainCandidate2D TargetTerrainCandidate { get; }
    /// <summary>Exact immutable source water snapshot retained by the source alignment.</summary>
    public BathymetricShallowWaterSnapshot2D SourceWaterSnapshot => SourceAlignment.WaterSnapshot;
    /// <summary>Source snapshot schema identity.</summary>
    public string SourceSnapshotSchema => SourceAlignment.WaterSnapshot.Schema;
    /// <summary>Explicit terrain-cell X offset for the basin mapping.</summary>
    public int TerrainOffsetX => SourceAlignment.TerrainOffsetX;
    /// <summary>Explicit terrain-cell Y offset for the basin mapping.</summary>
    public int TerrainOffsetY => SourceAlignment.TerrainOffsetY;
    /// <summary>Geological event that produced the target terrain candidate.</summary>
    public GeologicalEventRecord TargetGeologicalEvent => TargetTerrainCandidate.GeologicalEvent;
    /// <summary>Source terrain revision identity.</summary>
    public string SourceTerrainRevisionId => SourceAlignment.TerrainRevision.RevisionId;
    /// <summary>Target terrain revision identity requested by the geological candidate.</summary>
    public string TargetTerrainRevisionId => TargetTerrainCandidate.ResultRevisionId;
    /// <summary>Hydrostatic remap policy identity.</summary>
    public string PolicyIdentity => BathymetricShallowWaterRebase2D.PolicyIdentity;
    /// <summary>Hydrostatic remap policy version.</summary>
    public string PolicyVersion => BathymetricShallowWaterRebase2D.PolicyVersion;
    /// <summary>Describes whether the bed was unchanged, translated uniformly, or hydrostatically re-equilibrated.</summary>
    public string RemapPath { get; }
    /// <summary>Common target free-surface elevation in metres for a spatial hydrostatic solve; null for exact-state, uniform-translation, and zero-volume fast paths.</summary>
    public double? TargetHydrostaticLevelMeters { get; }
    /// <summary>Source water volume in cubic metres.</summary>
    public double SourceWaterVolumeCubicMeters { get; }
    /// <summary>Target water volume in cubic metres.</summary>
    public double TargetWaterVolumeCubicMeters { get; }
    /// <summary>Signed target-minus-source water-volume residual in cubic metres.</summary>
    public double VolumeResidualCubicMeters { get; }
    /// <summary>Caller-declared maximum absolute water-volume residual in cubic metres.</summary>
    public double VolumeToleranceCubicMeters { get; }
    /// <summary>Caller-declared per-component negligible momentum threshold in square metres per second.</summary>
    public double MomentumToleranceSquareMetersPerSecond { get; }
    /// <summary>Sum of magnitudes of momentum components discarded only within the declared negligible-momentum tolerance.</summary>
    public double DiscardedNegligibleMomentumMagnitudeSquareMetersPerSecond { get; }
    /// <summary>Target row-major bed elevations in metres.</summary>
    public IReadOnlyList<double> BedElevationMeters { get; }
    /// <summary>Target row-major depths in metres.</summary>
    public IReadOnlyList<double> DepthMeters { get; }
    /// <summary>Target row-major X depth-integrated discharge per unit width in square metres per second.</summary>
    public IReadOnlyList<double> MomentumXMetersSquaredPerSecond { get; }
    /// <summary>Target row-major Y depth-integrated discharge per unit width in square metres per second.</summary>
    public IReadOnlyList<double> MomentumYMetersSquaredPerSecond { get; }
    /// <summary>Target row-major depth-averaged X velocities in metres per second.</summary>
    public IReadOnlyList<double> VelocityXMetersPerSecond { get; }
    /// <summary>Target row-major depth-averaged Y velocities in metres per second.</summary>
    public IReadOnlyList<double> VelocityYMetersPerSecond { get; }

    /// <summary>
    /// Creates a new fixed-bed solver initialized from this validated candidate.
    /// The source solver and source snapshot remain unchanged.
    /// </summary>
    public BathymetricShallowWaterBasin2D CreateBasin()
    {
        var source = SourceAlignment.WaterSnapshot;
        return BathymetricShallowWaterBasin2D.Restore(
            source.Width, source.Height, source.CellWidthMeters, source.CellHeightMeters,
            source.TimeStepSeconds, _depth, _bed, _momentumX, _momentumY,
            source.GravityMetersPerSecondSquared, source.StepCount);
    }
}

/// <summary>
/// Builds candidate-first shallow-water state transfers across geological terrain revisions.
/// </summary>
/// <remarks>
/// V1 uses instantaneous quasi-static hydrostatic re-equilibration to preserve total water volume.
/// It is not a dynamically coupled moving-bed simulation. The fixed-bed solver remains unchanged.
/// </remarks>
public static class BathymetricShallowWaterRebase2D
{
    /// <summary>Stable physical policy identity.</summary>
    public const string PolicyIdentity = "physics.hydrodynamics.quasi-static-hydrostatic-bed-rebase-2d";
    /// <summary>Version of the physical remap policy.</summary>
    public const string PolicyVersion = "1.0.0";

    /// <summary>
    /// Builds an uncommitted water-state candidate for a target terrain candidate derived from the
    /// exact terrain revision bound to the source alignment.
    /// </summary>
    /// <param name="sourceAlignment">Exact source terrain revision, water snapshot, and basin mapping.</param>
    /// <param name="targetTerrainCandidate">Uncommitted geological terrain candidate from that exact source revision.</param>
    /// <param name="volumeToleranceCubicMeters">Maximum accepted absolute water-volume residual.</param>
    /// <param name="momentumToleranceSquareMetersPerSecond">Maximum component magnitude treated as negligible when a target cell becomes dry.</param>
    public static BathymetricShallowWaterRebaseCandidate2D CreateCandidate(
        TerrainHydrodynamicsGridAlignment2D sourceAlignment,
        GeologicalTerrainCandidate2D targetTerrainCandidate,
        double volumeToleranceCubicMeters = 1e-9d,
        double momentumToleranceSquareMetersPerSecond = 1e-12d)
    {
        ArgumentNullException.ThrowIfNull(sourceAlignment);
        ArgumentNullException.ThrowIfNull(targetTerrainCandidate);
        if (!double.IsFinite(volumeToleranceCubicMeters) || volumeToleranceCubicMeters < 0d)
            throw new ArgumentOutOfRangeException(nameof(volumeToleranceCubicMeters));
        if (!double.IsFinite(momentumToleranceSquareMetersPerSecond) || momentumToleranceSquareMetersPerSecond < 0d)
            throw new ArgumentOutOfRangeException(nameof(momentumToleranceSquareMetersPerSecond));
        if (!ReferenceEquals(targetTerrainCandidate.SourceRevision, sourceAlignment.TerrainRevision))
            throw new ArgumentException("The target terrain candidate must derive from the exact terrain revision bound to the source water snapshot.", nameof(targetTerrainCandidate));

        var source = sourceAlignment.WaterSnapshot;
        var targetTerrain = targetTerrainCandidate.Terrain;
        var count = checked(source.Width * source.Height);
        var area = source.CellWidthMeters * source.CellHeightMeters;
        if (!double.IsFinite(area) || area <= 0d)
            throw new ArithmeticException("Basin cell plan area must be finite and positive.");

        var bed = new double[count];
        var sourceDepth = new double[count];
        var momentumX = new double[count];
        var momentumY = new double[count];
        var sourceDepthSum = 0d;
        var sourceDepthCompensation = 0d;
        var bedDelta = 0d;
        var uniformBedTranslation = true;
        var bedUnchanged = true;

        for (var i = 0; i < count; i++)
        {
            var x = i % source.Width;
            var y = i / source.Width;
            if (!sourceAlignment.TryMapBasinCellToTerrainCell(x, y, out var terrainX, out var terrainY))
                throw new InvalidOperationException("The source alignment did not map a valid basin cell.");
            var targetBed = targetTerrain.SampleCell(terrainX, terrainY);
            var oldBed = source.BedElevationMeters[i];
            var sourceCellDepth = source.DepthMeters[i];
            if (!double.IsFinite(targetBed) || !double.IsFinite(sourceCellDepth) || sourceCellDepth < 0d)
                throw new ArithmeticException("Source depth and target bed values must be finite and depth must be non-negative.");
            bed[i] = targetBed;
            sourceDepth[i] = sourceCellDepth;
            var delta = targetBed - oldBed;
            if (!double.IsFinite(delta))
                throw new ArithmeticException($"Target bed displacement is not finite in cell {i}.");
            if (i == 0) bedDelta = delta;
            else if (delta != bedDelta) uniformBedTranslation = false;
            if (delta != 0d) bedUnchanged = false;

            var adjusted = sourceCellDepth - sourceDepthCompensation;
            var nextSum = sourceDepthSum + adjusted;
            sourceDepthCompensation = (nextSum - sourceDepthSum) - adjusted;
            sourceDepthSum = nextSum;

            momentumX[i] = sourceCellDepth * source.VelocityXMetersPerSecond[i];
            momentumY[i] = sourceCellDepth * source.VelocityYMetersPerSecond[i];
            if (!double.IsFinite(momentumX[i]) || !double.IsFinite(momentumY[i]))
                throw new ArithmeticException("Reconstructed source momentum is not finite.");
        }

        var sourceVolume = sourceDepthSum * area;
        if (!double.IsFinite(sourceVolume) || !double.IsFinite(source.WaterVolumeCubicMeters) || source.WaterVolumeCubicMeters < 0d)
            throw new ArithmeticException("Source water volume is not finite and non-negative.");
        var sourceVolumeAllowance = volumeToleranceCubicMeters +
            (32d * 2.2204460492503131e-16d * Math.Max(1d, Math.Abs(source.WaterVolumeCubicMeters)));
        if (Math.Abs(sourceVolume - source.WaterVolumeCubicMeters) > sourceVolumeAllowance)
            throw new ArgumentException("Snapshot water-volume accounting does not match its cell depths.", nameof(sourceAlignment));

        var depth = new double[count];
        double? targetEta = null;
        string remapPath;
        if (bedUnchanged || uniformBedTranslation)
        {
            Array.Copy(sourceDepth, depth, count);
            remapPath = bedUnchanged ? "unchanged-bed-exact-state" : "uniform-bed-translation";
        }
        else if (sourceVolume == 0d)
        {
            remapPath = "zero-volume-dry-state";
        }
        else
        {
            var hydrostaticLevel = SolveHydrostaticLevel(bed, sourceVolume / area, volumeToleranceCubicMeters, area);
            targetEta = hydrostaticLevel;
            for (var i = 0; i < count; i++)
                depth[i] = Math.Max(0d, hydrostaticLevel - bed[i]);
            remapPath = "spatial-bed-change-hydrostatic-equilibrium";
        }

        var targetVolume = Sum(depth) * area;
        var volumeResidual = targetVolume - sourceVolume;
        var floatingAllowance = 64d * 2.2204460492503131e-16d *
            Math.Max(1d, Math.Max(Math.Abs(sourceVolume), Math.Abs(targetVolume)));
        if (!double.IsFinite(targetVolume) || targetVolume < 0d || Math.Abs(volumeResidual) > volumeToleranceCubicMeters + floatingAllowance)
            throw new ArithmeticException("Hydrostatic remap failed the declared water-volume residual tolerance.");

        var velocityX = new double[count];
        var velocityY = new double[count];
        var discardedMomentum = 0d;
        for (var i = 0; i < count; i++)
        {
            if (depth[i] == 0d)
            {
                var magnitudeX = Math.Abs(momentumX[i]);
                var magnitudeY = Math.Abs(momentumY[i]);
                if (magnitudeX > momentumToleranceSquareMetersPerSecond ||
                    magnitudeY > momentumToleranceSquareMetersPerSecond)
                    throw new InvalidOperationException($"Hydrostatic remap would strand non-zero momentum in dry target cell {i}.");
                discardedMomentum += magnitudeX + magnitudeY;
                if (!double.IsFinite(discardedMomentum))
                    throw new ArithmeticException("Negligible discarded momentum accounting overflowed.");
                momentumX[i] = 0d;
                momentumY[i] = 0d;
            }
            else
            {
                if (!double.IsFinite(bed[i] + depth[i]))
                    throw new ArithmeticException($"Target free-surface elevation is not finite in cell {i}.");
                velocityX[i] = momentumX[i] / depth[i];
                velocityY[i] = momentumY[i] / depth[i];
                if (!double.IsFinite(velocityX[i]) || !double.IsFinite(velocityY[i]))
                    throw new ArithmeticException($"Target velocity is not finite in cell {i}.");
            }
        }

        var candidate = new BathymetricShallowWaterRebaseCandidate2D(
            sourceAlignment, targetTerrainCandidate, bed, depth, momentumX, momentumY,
            velocityX, velocityY, targetEta, sourceVolume, targetVolume, volumeResidual,
            volumeToleranceCubicMeters, momentumToleranceSquareMetersPerSecond,
            discardedMomentum, remapPath);

        // Run the exact target solver's state and CFL validation before returning a candidate.
        _ = candidate.CreateBasin();
        return candidate;
    }

    private static double SolveHydrostaticLevel(
        IReadOnlyList<double> bed,
        double targetDepthSum,
        double volumeToleranceCubicMeters,
        double cellArea)
    {
        var minimum = double.PositiveInfinity;
        var maximum = double.NegativeInfinity;
        for (var i = 0; i < bed.Count; i++)
        {
            minimum = Math.Min(minimum, bed[i]);
            maximum = Math.Max(maximum, bed[i]);
        }
        var low = minimum;
        var high = maximum + targetDepthSum;
        if (!double.IsFinite(low) || !double.IsFinite(high) || high < low)
            throw new ArithmeticException("Could not bracket a finite hydrostatic water level.");

        var targetVolume = targetDepthSum * cellArea;
        for (var iteration = 0; iteration < 256; iteration++)
        {
            var middle = low + ((high - low) * 0.5d);
            if (middle == low || middle == high)
                break;
            var depthSum = 0d;
            var compensation = 0d;
            for (var i = 0; i < bed.Count; i++)
            {
                var value = Math.Max(0d, middle - bed[i]) - compensation;
                var next = depthSum + value;
                compensation = (next - depthSum) - value;
                depthSum = next;
            }
            var volume = depthSum * cellArea;
            if (!double.IsFinite(volume))
                throw new ArithmeticException("Hydrostatic water-level iteration produced a non-finite volume.");
            if (volume < targetVolume) low = middle;
            else high = middle;

            var residual = volume - targetVolume;
            var allowance = volumeToleranceCubicMeters +
                (32d * 2.2204460492503131e-16d * Math.Max(1d, Math.Abs(targetVolume)));
            if (Math.Abs(residual) <= allowance)
                return middle;
        }

        var eta = low + ((high - low) * 0.5d);
        var finalVolume = SumDepthAtLevel(bed, eta) * cellArea;
        var finalAllowance = volumeToleranceCubicMeters +
            (64d * 2.2204460492503131e-16d * Math.Max(1d, Math.Abs(targetVolume)));
        if (!double.IsFinite(eta) || !double.IsFinite(finalVolume) ||
            Math.Abs(finalVolume - targetVolume) > finalAllowance)
            throw new ArithmeticException("Hydrostatic water-level solve did not converge within the declared volume tolerance.");
        return eta;
    }

    private static double SumDepthAtLevel(IReadOnlyList<double> bed, double level) =>
        Sum(bed.Select(value => Math.Max(0d, level - value)).ToArray());

    private static double Sum(IReadOnlyList<double> values)
    {
        var sum = 0d;
        var compensation = 0d;
        for (var i = 0; i < values.Count; i++)
        {
            var adjusted = values[i] - compensation;
            var next = sum + adjusted;
            compensation = (next - sum) - adjusted;
            sum = next;
        }
        return sum;
    }
}
