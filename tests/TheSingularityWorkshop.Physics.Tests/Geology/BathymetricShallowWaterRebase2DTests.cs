using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;
using TheSingularityWorkshop.Physics.Hydrodynamics;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class BathymetricShallowWaterRebase2DTests
{
    private static GeologicalTerrainRevision2D CreateTerrain(string revisionId = "terrain.r0") =>
        new(revisionId, new TerrainHeightField2D(
            4, 4, 1d, 1d, 0d, 0d, "basin-local", "test-datum", "m", "up",
            new double[16]));

    private static BathymetricShallowWaterSnapshot2D CreateSnapshot(
        GeologicalTerrainRevision2D terrain,
        IReadOnlyList<double>? depth = null,
        double gravity = 9.7d)
    {
        var bed = new double[4];
        for (var y = 0; y < 2; y++)
        for (var x = 0; x < 2; x++)
            bed[y * 2 + x] = terrain.Terrain.SampleCell(1 + x, 1 + y);
        var basin = new BathymetricShallowWaterBasin2D(
            2, 2, 1d, 1d, 0.001d,
            depth ?? new[] { 1d, 1d, 1d, 1d }, bed, gravity);
        return basin.CaptureSnapshot();
    }

    private static TerrainHydrodynamicsGridAlignment2D CreateAlignment(
        GeologicalTerrainRevision2D terrain,
        BathymetricShallowWaterSnapshot2D snapshot) =>
        new(terrain, snapshot, 1, 1, "basin-local", "test-datum", "up");

    private static GeologicalTerrainCandidate2D CreateTarget(
        GeologicalTerrainRevision2D source,
        string resultId,
        IReadOnlyList<double> cellDeltas)
    {
        Assert.That(cellDeltas.Count, Is.EqualTo(4));
        var elevations = source.Terrain.SnapshotElevations();
        for (var y = 0; y < 2; y++)
        for (var x = 0; x < 2; x++)
            elevations[(1 + y) * 4 + 1 + x] += cellDeltas[y * 2 + x];
        var target = new TerrainHeightField2D(
            source.Terrain.Width, source.Terrain.Height,
            source.Terrain.CellWidth, source.Terrain.CellHeight,
            source.Terrain.OriginX, source.Terrain.OriginY,
            source.Terrain.CoordinateFrameId, source.Terrain.VerticalDatum,
            source.Terrain.LinearUnit, source.Terrain.PositiveVerticalDirection,
            elevations);
        var geologicalEvent = new GeologicalEventRecord(
            $"event-{resultId}", "geology.test-terrain-change",
            new GeologicalTimeInterval(1_000_000d, 999_999d, 0d, 1d, 1),
            source.RevisionId, resultId, "test.terrain-model", "1.0",
            "test.cell-bed-edit", "1.0", "{}", "Test target bed revision");
        return GeologicalTerrainCandidate2D.Create(
            source, resultId, geologicalEvent, _ => target);
    }

    [Test]
    public void CreateCandidate_UnchangedBedPreservesExactStateAndRestoresNewBasin()
    {
        var terrain = CreateTerrain();
        var sourceBasin = new BathymetricShallowWaterBasin2D(
            2, 2, 1d, 1d, 0.001d,
            new[] { 1d, 0.8d, 0.6d, 0.4d }, new double[4], 9.7d);
        sourceBasin.Advance();
        var snapshot = sourceBasin.CaptureSnapshot();
        var alignment = CreateAlignment(terrain, snapshot);
        var target = CreateTarget(terrain, "terrain.r1", new double[4]);

        var candidate = BathymetricShallowWaterRebase2D.CreateCandidate(alignment, target);
        var restored = candidate.CreateBasin().CaptureSnapshot();

        Assert.That(candidate.Schema, Is.EqualTo(BathymetricShallowWaterRebaseCandidate2D.SchemaId));
        Assert.That(candidate.RemapPath, Is.EqualTo("unchanged-bed-exact-state"));
        Assert.That(candidate.DepthMeters, Is.EqualTo(snapshot.DepthMeters));
        Assert.That(restored.DepthMeters, Is.EqualTo(snapshot.DepthMeters));
        Assert.That(restored.FreeSurfaceElevationMeters, Is.EqualTo(snapshot.FreeSurfaceElevationMeters));
        Assert.That(restored.GravityMetersPerSecondSquared, Is.EqualTo(9.7d));
        Assert.That(restored.StepCount, Is.EqualTo(snapshot.StepCount));
        Assert.That(restored.SimulationTimeSeconds, Is.EqualTo(snapshot.SimulationTimeSeconds));
        Assert.That(restored.VelocityXMetersPerSecond, Is.EqualTo(snapshot.VelocityXMetersPerSecond).Within(1e-12));
        Assert.That(restored.VelocityYMetersPerSecond, Is.EqualTo(snapshot.VelocityYMetersPerSecond).Within(1e-12));
        Assert.That(candidate.VolumeResidualCubicMeters, Is.EqualTo(0d));
        Assert.That(terrain.Terrain.SampleCell(1, 1), Is.EqualTo(0d));
        Assert.That(sourceBasin.CaptureSnapshot().DepthMeters, Is.EqualTo(snapshot.DepthMeters));
    }

    [Test]
    public void CreateCandidate_UniformBedTranslationPreservesDepthAndWaterVolume()
    {
        var terrain = CreateTerrain();
        var snapshot = CreateSnapshot(terrain, new[] { 1d, 0.8d, 0.6d, 0.4d });
        var target = CreateTarget(terrain, "terrain.r1", new[] { 2d, 2d, 2d, 2d });

        var candidate = BathymetricShallowWaterRebase2D.CreateCandidate(
            CreateAlignment(terrain, snapshot), target);

        Assert.That(candidate.RemapPath, Is.EqualTo("uniform-bed-translation"));
        Assert.That(candidate.DepthMeters, Is.EqualTo(snapshot.DepthMeters));
        Assert.That(candidate.BedElevationMeters, Is.EqualTo(new[] { 2d, 2d, 2d, 2d }));
        Assert.That(candidate.TargetWaterVolumeCubicMeters, Is.EqualTo(snapshot.WaterVolumeCubicMeters).Within(1e-12));
        Assert.That(candidate.VolumeResidualCubicMeters, Is.EqualTo(0d));
        Assert.That(candidate.TargetHydrostaticLevelMeters, Is.Null);
    }

    [Test]
    public void CreateCandidate_SpatiallyVaryingBedSolvesCommonLevelAndConservesVolume()
    {
        var terrain = CreateTerrain();
        var snapshot = CreateSnapshot(terrain);
        var target = CreateTarget(terrain, "terrain.r1", new[] { 0d, 0.2d, 0.4d, 0.6d });

        var candidate = BathymetricShallowWaterRebase2D.CreateCandidate(
            CreateAlignment(terrain, snapshot), target);

        Assert.That(candidate.RemapPath, Is.EqualTo("spatial-bed-change-hydrostatic-equilibrium"));
        Assert.That(candidate.TargetHydrostaticLevelMeters, Is.EqualTo(1.3d).Within(1e-9));
        Assert.That(candidate.DepthMeters, Is.EqualTo(new[] { 1.3d, 1.1d, 0.9d, 0.7d }).Within(1e-9));
        Assert.That(candidate.TargetWaterVolumeCubicMeters, Is.EqualTo(4d).Within(1e-9));
        Assert.That(candidate.VolumeResidualCubicMeters, Is.EqualTo(0d).Within(1e-9));
    }

    [Test]
    public void CreateCandidate_PartiallyWetAndFullyDryTargetsRemainNonNegativeAndConservative()
    {
        var terrain = CreateTerrain();
        var partiallyWetSnapshot = CreateSnapshot(terrain, new[] { 1d, 0d, 0d, 0d });
        var partialTarget = CreateTarget(terrain, "terrain.partial", new[] { 0d, 0.5d, 1d, 2d });
        var partial = BathymetricShallowWaterRebase2D.CreateCandidate(
            CreateAlignment(terrain, partiallyWetSnapshot), partialTarget);

        Assert.That(partial.DepthMeters, Is.EqualTo(new[] { 0.75d, 0.25d, 0d, 0d }).Within(1e-9));
        Assert.That(partial.TargetWaterVolumeCubicMeters, Is.EqualTo(1d).Within(1e-9));

        var drySnapshot = CreateSnapshot(terrain, new double[4]);
        var dryTarget = CreateTarget(terrain, "terrain.dry", new[] { 0d, 1d, 2d, 3d });
        var dry = BathymetricShallowWaterRebase2D.CreateCandidate(
            CreateAlignment(terrain, drySnapshot), dryTarget);

        Assert.That(dry.RemapPath, Is.EqualTo("zero-volume-dry-state"));
        Assert.That(dry.DepthMeters, Is.EqualTo(new double[4]));
        Assert.That(dry.TargetWaterVolumeCubicMeters, Is.EqualTo(0d));
    }

    [Test]
    public void CreateCandidate_PreservesCellMomentumAndRejectsMomentumStrandedByDryTarget()
    {
        var terrain = CreateTerrain();
        var sourceBasin = new BathymetricShallowWaterBasin2D(
            2, 2, 1d, 1d, 0.001d,
            new[] { 1d, 0.5d, 0.25d, 0.1d }, new double[4], 9.7d);
        sourceBasin.Advance();
        var snapshot = sourceBasin.CaptureSnapshot();
        var alignment = CreateAlignment(terrain, snapshot);
        var translated = CreateTarget(terrain, "terrain.r1", new[] { 0.25d, 0.25d, 0.25d, 0.25d });
        var preserved = BathymetricShallowWaterRebase2D.CreateCandidate(alignment, translated);

        for (var i = 0; i < 4; i++)
        {
            Assert.That(preserved.MomentumXMetersSquaredPerSecond[i],
                Is.EqualTo(snapshot.DepthMeters[i] * snapshot.VelocityXMetersPerSecond[i]).Within(1e-14));
            Assert.That(preserved.MomentumYMetersSquaredPerSecond[i],
                Is.EqualTo(snapshot.DepthMeters[i] * snapshot.VelocityYMetersPerSecond[i]).Within(1e-14));
        }

        var movingCell = Enumerable.Range(0, 4).First(i =>
            Math.Abs(snapshot.DepthMeters[i] * snapshot.VelocityXMetersPerSecond[i]) > 1e-12d ||
            Math.Abs(snapshot.DepthMeters[i] * snapshot.VelocityYMetersPerSecond[i]) > 1e-12d);
        var deltas = new double[4];
        deltas[movingCell] = 100d;
        var dryMomentumTarget = CreateTarget(terrain, "terrain.r2", deltas);

        Assert.Throws<InvalidOperationException>(() =>
            BathymetricShallowWaterRebase2D.CreateCandidate(alignment, dryMomentumTarget));
        Assert.That(sourceBasin.CaptureSnapshot().DepthMeters, Is.EqualTo(snapshot.DepthMeters));
    }


    [Test]
    public void CreateCandidate_RejectsCflViolationWhenMomentumIsConcentratedIntoShallowWetCell()
    {
        var terrain = CreateTerrain();
        var basin = new BathymetricShallowWaterBasin2D(
            2, 2, 1d, 1d, 0.001d,
            new[] { 1d, 0.5d, 0.25d, 0.1d }, new double[4], 9.7d);
        basin.Advance();
        var snapshot = basin.CaptureSnapshot();
        var movingCell = Enumerable.Range(0, 4).First(i =>
            Math.Abs(snapshot.DepthMeters[i] * snapshot.VelocityXMetersPerSecond[i]) > 1e-12d ||
            Math.Abs(snapshot.DepthMeters[i] * snapshot.VelocityYMetersPerSecond[i]) > 1e-12d);
        var depthSum = snapshot.DepthMeters.Sum();
        const double targetShallowDepth = 1e-8d;
        var raisedBed = (depthSum - (4d * targetShallowDepth)) / 3d;
        var deltas = new double[4];
        deltas[movingCell] = raisedBed;
        var target = CreateTarget(terrain, "terrain.cfl", deltas);

        Assert.Throws<InvalidOperationException>(() =>
            BathymetricShallowWaterRebase2D.CreateCandidate(
                CreateAlignment(terrain, snapshot), target));
    }


    [Test]
    public void CreateCandidate_RepeatedInputsProduceIdenticalHydrostaticAndMomentumResults()
    {
        var terrain = CreateTerrain();
        var snapshot = CreateSnapshot(terrain, new[] { 1d, 0.8d, 0.6d, 0.4d });
        var alignment = CreateAlignment(terrain, snapshot);
        var target = CreateTarget(terrain, "terrain.deterministic", new[] { 0d, 0.2d, 0.4d, 0.6d });

        var first = BathymetricShallowWaterRebase2D.CreateCandidate(alignment, target);
        var second = BathymetricShallowWaterRebase2D.CreateCandidate(alignment, target);

        Assert.That(second.RemapPath, Is.EqualTo(first.RemapPath));
        Assert.That(second.TargetHydrostaticLevelMeters, Is.EqualTo(first.TargetHydrostaticLevelMeters));
        Assert.That(second.DepthMeters, Is.EqualTo(first.DepthMeters));
        Assert.That(second.BedElevationMeters, Is.EqualTo(first.BedElevationMeters));
        Assert.That(second.MomentumXMetersSquaredPerSecond, Is.EqualTo(first.MomentumXMetersSquaredPerSecond));
        Assert.That(second.MomentumYMetersSquaredPerSecond, Is.EqualTo(first.MomentumYMetersSquaredPerSecond));
        Assert.That(second.VolumeResidualCubicMeters, Is.EqualTo(first.VolumeResidualCubicMeters));
    }

    [Test]
    public void CreateCandidate_RejectsTargetCandidateFromDifferentSourceRevision()
    {
        var source = CreateTerrain("terrain.source");
        var other = CreateTerrain("terrain.other");
        var snapshot = CreateSnapshot(source);
        var target = CreateTarget(other, "terrain.other.next", new[] { 1d, 1d, 1d, 1d });

        Assert.Throws<ArgumentException>(() =>
            BathymetricShallowWaterRebase2D.CreateCandidate(CreateAlignment(source, snapshot), target));
    }

    [Test]
    public void CreateCandidate_RejectsInvalidTolerances()
    {
        var terrain = CreateTerrain();
        var snapshot = CreateSnapshot(terrain);
        var target = CreateTarget(terrain, "terrain.r1", new double[4]);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BathymetricShallowWaterRebase2D.CreateCandidate(
                CreateAlignment(terrain, snapshot), target, volumeToleranceCubicMeters: -1d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BathymetricShallowWaterRebase2D.CreateCandidate(
                CreateAlignment(terrain, snapshot), target, momentumToleranceSquareMetersPerSecond: double.NaN));
    }

    [Test]
    public void CreateCandidate_CommittedTerrainAndRestoredBasinAlignToTheSameExactRevision()
    {
        var source = CreateTerrain();
        var sourceSnapshot = CreateSnapshot(source, new[] { 1d, 0.8d, 0.6d, 0.4d });
        var sourceAlignment = CreateAlignment(source, sourceSnapshot);
        var store = new GeologicalTerrainRevisionStore2D(source);
        var target = CreateTarget(source, "terrain.committed", new[] { 2d, 2d, 2d, 2d });

        var waterCandidate = BathymetricShallowWaterRebase2D.CreateCandidate(
            sourceAlignment, target);
        Assert.That(store.Current, Is.SameAs(source),
            "Building the water candidate must not commit terrain.");

        Assert.That(store.TryCommit(target, source.RevisionId, out var committed), Is.True);
        Assert.That(store.Current, Is.SameAs(committed));
        Assert.That(committed.RevisionId, Is.EqualTo(waterCandidate.TargetTerrainRevisionId));
        Assert.That(committed.ParentRevisionId, Is.EqualTo(source.RevisionId));

        var rebasedBasin = waterCandidate.CreateBasin();
        var rebasedSnapshot = rebasedBasin.CaptureSnapshot();
        var targetAlignment = CreateAlignment(committed, rebasedSnapshot);

        Assert.That(targetAlignment.TerrainRevision, Is.SameAs(committed));
        Assert.That(targetAlignment.WaterSnapshot, Is.SameAs(rebasedSnapshot));
        Assert.That(rebasedSnapshot.BedElevationMeters,
            Is.EqualTo(waterCandidate.BedElevationMeters));
        Assert.That(rebasedSnapshot.DepthMeters,
            Is.EqualTo(sourceSnapshot.DepthMeters));
        Assert.That(rebasedSnapshot.WaterVolumeCubicMeters,
            Is.EqualTo(sourceSnapshot.WaterVolumeCubicMeters).Within(1e-12));
        Assert.That(rebasedSnapshot.GravityMetersPerSecondSquared,
            Is.EqualTo(sourceSnapshot.GravityMetersPerSecondSquared));
        Assert.That(rebasedSnapshot.StepCount, Is.EqualTo(sourceSnapshot.StepCount));
    }

}
