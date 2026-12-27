using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class MaterialResolvedSedimentMassBalance2DTests
{
    private static GeologicalTerrainRevision2D Terrain(string id, double cellWidth = 2d) =>
        new(id, TerrainHeightField2D.CreatePlane(
            2, 2, cellWidth, 3d, 100d, 200d,
            "rail-layout-local", "layout-datum", "m", "up", 10d, 0d, 0d));

    private static BedMaterialProperties2D Material(string id, double? density = 2650d, string unit = "kg/m^3") =>
        new(id, solidDensity: density is null ? null :
            new MaterialPropertyEvidence(density.Value, unit, "measurement:" + id, MaterialEvidenceKind.Measured));

    private static MaterialResolvedSedimentInventory2D Inventory(
        string revision,
        double[] bedSolid,
        IReadOnlyList<SuspendedSedimentFraction2D> fractions,
        IReadOnlyDictionary<string, BedMaterialProperties2D> bedMaterials,
        IReadOnlyDictionary<string, BedMaterialProperties2D> suspendedMaterials,
        double cellWidth = 2d)
    {
        var terrain = Terrain(revision, cellWidth);
        var bed = new BedSedimentInventory2D(terrain,
            new[] { "gravel", "gravel", "gravel", "gravel" }, bedMaterials,
            bedSolid, new[] { 0.1d, 0.1d, 0.1d, 0.1d },
            bedSolid, new[] { 0d, 0d, 0d, 0d });
        var suspended = new SuspendedSedimentInventory2D(terrain, suspendedMaterials, fractions);
        return new MaterialResolvedSedimentInventory2D(bed, suspended);
    }

    private static Dictionary<string, BedMaterialProperties2D> BedMaterials(double gravelDensity = 2650d) =>
        new(StringComparer.Ordinal) { ["gravel"] = Material("gravel", gravelDensity) };

    private static Dictionary<string, BedMaterialProperties2D> SuspendedMaterials(
        double sandDensity = 2650d, double siltDensity = 2650d) =>
        new(StringComparer.Ordinal)
        {
            ["sand"] = Material("sand", sandDensity),
            ["silt"] = Material("silt", siltDensity)
        };

    [Test]
    public void Evaluate_ClosedSystemConservesBedAndMultipleSuspendedMaterials()
    {
        var initial = Inventory("terrain.1", new[] { 1d, 1d, 1d, 1d },
            new[] { new SuspendedSedimentFraction2D(0, "sand", 2d), new SuspendedSedimentFraction2D(1, "silt", 3d) },
            BedMaterials(), SuspendedMaterials());
        var final = Inventory("terrain.2", new[] { 0.5d, 1d, 1d, 1d },
            new[] { new SuspendedSedimentFraction2D(0, "sand", 1327d), new SuspendedSedimentFraction2D(1, "silt", 3d) },
            BedMaterials(), SuspendedMaterials());

        var result = MaterialResolvedSedimentMassBalance2D.Evaluate(initial, final, 0d, 0d, 1e-9d);

        Assert.That(result.Schema, Is.EqualTo(MaterialResolvedSedimentMassBalance2D.SchemaId));
        Assert.That(result.InitialInventory, Is.SameAs(initial));
        Assert.That(result.FinalInventory, Is.SameAs(final));
        Assert.That(result.InitialSedimentMassKilograms, Is.EqualTo(10605d).Within(1e-9d));
        Assert.That(result.FinalSedimentMassKilograms, Is.EqualTo(10605d).Within(1e-9d));
        Assert.That(result.ResidualKilograms, Is.EqualTo(0d).Within(1e-9d));
        Assert.That(result.IsBalanced, Is.True);
    }

    [Test]
    public void Evaluate_AccountsForBoundaryInputAndOutput()
    {
        var initial = Inventory("terrain.1", new[] { 1d, 1d, 1d, 1d },
            Array.Empty<SuspendedSedimentFraction2D>(), BedMaterials(), SuspendedMaterials());
        var final = Inventory("terrain.2", new[] { 1d, 1d, 1d, 1d },
            new[] { new SuspendedSedimentFraction2D(0, "sand", 2d) },
            BedMaterials(), SuspendedMaterials());

        var result = MaterialResolvedSedimentMassBalance2D.Evaluate(initial, final, 3d, 1d, 0d);

        Assert.That(result.ResidualKilograms, Is.Zero);
        Assert.That(result.BoundaryInputKilograms, Is.EqualTo(3d));
        Assert.That(result.BoundaryOutputKilograms, Is.EqualTo(1d));
        Assert.That(result.IsBalanced, Is.True);
    }

    [Test]
    public void Evaluate_ReportsBedMassChangeWithoutRepair()
    {
        var initial = Inventory("terrain.1", new[] { 1d, 1d, 1d, 1d },
            Array.Empty<SuspendedSedimentFraction2D>(), BedMaterials(), SuspendedMaterials());
        var final = Inventory("terrain.2", new[] { 1.1d, 1d, 1d, 1d },
            Array.Empty<SuspendedSedimentFraction2D>(), BedMaterials(), SuspendedMaterials());

        var result = MaterialResolvedSedimentMassBalance2D.Evaluate(initial, final, 0d, 0d, 1d);

        Assert.That(result.ResidualKilograms, Is.EqualTo(265d).Within(1e-10d));
        Assert.That(result.IsBalanced, Is.False);
    }

    [Test]
    public void Evaluate_RequiresDensityForEveryUsedBedAndSuspendedMaterial()
    {
        var missingBedDensity = Inventory("terrain.1", new[] { 1d, 1d, 1d, 1d },
            Array.Empty<SuspendedSedimentFraction2D>(),
            new Dictionary<string, BedMaterialProperties2D> { ["gravel"] = Material("gravel", null) },
            SuspendedMaterials());
        Assert.Throws<InvalidOperationException>(() =>
            MaterialResolvedSedimentMassBalance2D.Evaluate(missingBedDensity, missingBedDensity, 0d, 0d, 0d));

        var missingSuspendedDensity = Inventory("terrain.2", new[] { 1d, 1d, 1d, 1d },
            new[] { new SuspendedSedimentFraction2D(0, "sand", 1d) },
            BedMaterials(),
            new Dictionary<string, BedMaterialProperties2D> { ["sand"] = Material("sand", null) });
        Assert.Throws<InvalidOperationException>(() =>
            MaterialResolvedSedimentMassBalance2D.Evaluate(missingSuspendedDensity, missingSuspendedDensity, 0d, 0d, 0d));
    }

    [Test]
    public void MaterialDefinition_RejectsDensityWithWrongUnitBeforeAudit()
    {
        Assert.Throws<ArgumentException>(() => Material("gravel", 2650d, "g/cm^3"));
    }

    [Test]
    public void Evaluate_RejectsConflictingDensityForSameMaterialAcrossBedAndSuspension()
    {
        var terrain = Terrain("terrain.1");
        var bed = new BedSedimentInventory2D(terrain,
            new[] { "gravel", "gravel", "gravel", "gravel" },
            new Dictionary<string, BedMaterialProperties2D> { ["gravel"] = Material("gravel", 2650d) },
            new[] { 1d, 1d, 1d, 1d }, new[] { 0d, 0d, 0d, 0d },
            new[] { 1d, 1d, 1d, 1d }, new[] { 0d, 0d, 0d, 0d });
        var suspended = new SuspendedSedimentInventory2D(terrain,
            new Dictionary<string, BedMaterialProperties2D> { ["gravel"] = Material("gravel", 2700d) },
            new[] { new SuspendedSedimentFraction2D(0, "gravel", 1d) });
        var conflicting = new MaterialResolvedSedimentInventory2D(bed, suspended);

        Assert.Throws<InvalidOperationException>(() =>
            MaterialResolvedSedimentMassBalance2D.Evaluate(conflicting, conflicting, 0d, 0d, 0d));
    }

    [Test]
    public void Evaluate_RejectsIncompatibleSpatialGrid()
    {
        var initial = Inventory("terrain.1", new[] { 1d, 1d, 1d, 1d },
            Array.Empty<SuspendedSedimentFraction2D>(), BedMaterials(), SuspendedMaterials());
        var different = Inventory("terrain.2", new[] { 1d, 1d, 1d, 1d },
            Array.Empty<SuspendedSedimentFraction2D>(), BedMaterials(), SuspendedMaterials(), cellWidth: 4d);
        Assert.Throws<ArgumentException>(() =>
            MaterialResolvedSedimentMassBalance2D.Evaluate(initial, different, 0d, 0d, 0d));
    }

    [Test]
    public void Evaluate_UsesExplicitToleranceAndRejectsInvalidBoundaryOrTolerance()
    {
        var initial = Inventory("terrain.1", new[] { 1d, 1d, 1d, 1d },
            Array.Empty<SuspendedSedimentFraction2D>(), BedMaterials(), SuspendedMaterials());
        var final = Inventory("terrain.2", new[] { 1.0000001d, 1d, 1d, 1d },
            Array.Empty<SuspendedSedimentFraction2D>(), BedMaterials(), SuspendedMaterials());

        Assert.That(MaterialResolvedSedimentMassBalance2D.Evaluate(initial, final, 0d, 0d, 0.001d).IsBalanced, Is.True);
        Assert.That(MaterialResolvedSedimentMassBalance2D.Evaluate(initial, final, 0d, 0d, 0d).IsBalanced, Is.False);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MaterialResolvedSedimentMassBalance2D.Evaluate(initial, final, double.NaN, 0d, 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MaterialResolvedSedimentMassBalance2D.Evaluate(initial, final, 0d, 0d, -1d));
    }

    [Test]
    public void Evaluate_RejectsMassOverflow()
    {
        var invalid = Inventory("terrain.1", new[] { 1e308d, 1d, 1d, 1d },
            Array.Empty<SuspendedSedimentFraction2D>(), BedMaterials(), SuspendedMaterials());
        Assert.Throws<ArithmeticException>(() =>
            MaterialResolvedSedimentMassBalance2D.Evaluate(invalid, invalid, 0d, 0d, 0d));
    }
}
