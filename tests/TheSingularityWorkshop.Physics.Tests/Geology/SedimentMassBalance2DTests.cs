using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class SedimentMassBalance2DTests
{
    private static GeologicalTerrainRevision2D CreateTerrain(string revisionId, double elevation = 10d) =>
        new(revisionId, TerrainHeightField2D.CreatePlane(
            2, 2, 2d, 3d, 100d, 200d,
            "rail-layout-local", "layout-datum", "m", "up",
            elevation, 0d, 0d));

    private static BedMaterialProperties2D Gravel(double density = 2650d) =>
        new("material.gravel",
            solidDensity: new MaterialPropertyEvidence(density, "kg/m^3", "measurement:gravel-density-01", MaterialEvidenceKind.Measured));

    private static BedSedimentInventory2D Inventory(
        string revisionId,
        double[] solid,
        double[] suspended,
        double density = 2650d,
        double elevation = 10d,
        double[]? pore = null) =>
        new(
            CreateTerrain(revisionId, elevation),
            new[] { "material.gravel", "material.gravel", "material.gravel", "material.gravel" },
            new Dictionary<string, BedMaterialProperties2D> { ["material.gravel"] = Gravel(density) },
            solid,
            pore ?? new[] { 0.1d, 0.1d, 0.1d, 0.1d },
            solid,
            suspended);

    [Test]
    public void Evaluate_ClosedSystemReportsConservedBedAndSuspendedMass()
    {
        var initial = Inventory("terrain.1", new[] { 1d, 2d, 3d, 4d }, new[] { 1d, 2d, 3d, 4d });
        // One cubic metre of bed solid is transferred to suspension at the same density.
        var final = Inventory("terrain.2", new[] { 0.75d, 2d, 3d, 4d }, new[] { 663.5d, 2d, 3d, 4d });

        var result = SedimentMassBalance2D.Evaluate(initial, final, 0d, 0d, 1e-9d);

        Assert.That(result.Schema, Is.EqualTo(SedimentMassBalance2D.SchemaId));
        Assert.That(result.InitialInventory, Is.SameAs(initial));
        Assert.That(result.FinalInventory, Is.SameAs(final));
        Assert.That(result.InitialSedimentMassKilograms, Is.EqualTo(26510d).Within(1e-9d));
        Assert.That(result.FinalSedimentMassKilograms, Is.EqualTo(26510d).Within(1e-9d));
        Assert.That(result.ResidualKilograms, Is.EqualTo(0d).Within(1e-9d));
        Assert.That(result.IsBalanced, Is.True);
    }

    [Test]
    public void Evaluate_AccountsForIntegratedBoundaryImportAndExport()
    {
        var initial = Inventory("terrain.1", new[] { 1d, 1d, 1d, 1d }, new[] { 0d, 0d, 0d, 0d });
        var final = Inventory("terrain.2", new[] { 1d, 1d, 1d, 1d }, new[] { 2d, 0d, 0d, 0d });

        var result = SedimentMassBalance2D.Evaluate(initial, final, 3d, 1d, 1e-12d);

        Assert.That(result.ResidualKilograms, Is.EqualTo(0d).Within(1e-12d));
        Assert.That(result.BoundaryInputKilograms, Is.EqualTo(3d));
        Assert.That(result.BoundaryOutputKilograms, Is.EqualTo(1d));
        Assert.That(result.IsBalanced, Is.True);
    }

    [Test]
    public void Evaluate_ReportsUnexplainedMassGainRatherThanCorrectingIt()
    {
        var initial = Inventory("terrain.1", new[] { 1d, 1d, 1d, 1d }, new[] { 0d, 0d, 0d, 0d });
        var final = Inventory("terrain.2", new[] { 1d, 1d, 1d, 1d }, new[] { 0.5d, 0d, 0d, 0d });

        var result = SedimentMassBalance2D.Evaluate(initial, final, 0d, 0d, 0.01d);

        Assert.That(result.ResidualKilograms, Is.EqualTo(0.5d));
        Assert.That(result.IsBalanced, Is.False);
    }

    [Test]
    public void Evaluate_RequiresEvidenceBackedDensityForEveryUsedCellMaterial()
    {
        var initial = Inventory("terrain.1", new[] { 1d, 1d, 1d, 1d }, new[] { 0d, 0d, 0d, 0d }, density: 2650d);
        var noDensity = new BedMaterialProperties2D("material.gravel");
        var final = new BedSedimentInventory2D(
            CreateTerrain("terrain.2"),
            new[] { "material.gravel", "material.gravel", "material.gravel", "material.gravel" },
            new Dictionary<string, BedMaterialProperties2D> { ["material.gravel"] = noDensity },
            new[] { 1d, 1d, 1d, 1d }, new[] { 0d, 0d, 0d, 0d },
            new[] { 1d, 1d, 1d, 1d }, new[] { 0d, 0d, 0d, 0d });

        Assert.Throws<InvalidOperationException>(() => SedimentMassBalance2D.Evaluate(initial, final, 0d, 0d, 0d));
    }

    [Test]
    public void Evaluate_IgnoresPoreVolumeBecauseItIsNotSedimentMass()
    {
        var initial = Inventory("terrain.1", new[] { 1d, 1d, 1d, 1d }, new[] { 0d, 0d, 0d, 0d }, pore: new[] { 0d, 0d, 0d, 0d });
        var final = Inventory("terrain.2", new[] { 1d, 1d, 1d, 1d }, new[] { 0d, 0d, 0d, 0d }, pore: new[] { 100d, 200d, 300d, 400d });

        var result = SedimentMassBalance2D.Evaluate(initial, final, 0d, 0d, 0d);

        Assert.That(result.IsBalanced, Is.True);
        Assert.That(result.ResidualKilograms, Is.EqualTo(0d));
    }

    [Test]
    public void Evaluate_RejectsIncompatibleSpatialGrid()
    {
        var initial = Inventory("terrain.1", new[] { 1d, 1d, 1d, 1d }, new[] { 0d, 0d, 0d, 0d });
        var differentGrid = new BedSedimentInventory2D(
            new GeologicalTerrainRevision2D("terrain.2", TerrainHeightField2D.CreatePlane(
                2, 2, 4d, 3d, 100d, 200d, "rail-layout-local", "layout-datum", "m", "up", 10d, 0d, 0d)),
            new[] { "material.gravel", "material.gravel", "material.gravel", "material.gravel" },
            new Dictionary<string, BedMaterialProperties2D> { ["material.gravel"] = Gravel() },
            new[] { 1d, 1d, 1d, 1d }, new[] { 0d, 0d, 0d, 0d },
            new[] { 1d, 1d, 1d, 1d }, new[] { 0d, 0d, 0d, 0d });

        Assert.Throws<ArgumentException>(() => SedimentMassBalance2D.Evaluate(initial, differentGrid, 0d, 0d, 0d));
    }

    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(-1d)]
    public void Evaluate_RejectsInvalidBoundaryMassOrTolerance(double invalid)
    {
        var inventory = Inventory("terrain.1", new[] { 1d, 1d, 1d, 1d }, new[] { 0d, 0d, 0d, 0d });
        Assert.Throws<ArgumentOutOfRangeException>(() => SedimentMassBalance2D.Evaluate(inventory, inventory, invalid, 0d, 0d));
    }

    [Test]
    public void Evaluate_RejectsMassOverflow()
    {
        var inventory = Inventory("terrain.1", new[] { 1e308d, 1d, 1d, 1d }, new[] { 0d, 0d, 0d, 0d }, density: 2650d);
        Assert.Throws<ArithmeticException>(() => SedimentMassBalance2D.Evaluate(inventory, inventory, 0d, 0d, 0d));
    }
}
