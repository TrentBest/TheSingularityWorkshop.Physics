using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class MaterialResolvedSedimentSurfaceMassBalance2DTests
{
    private static (MaterialResolvedSedimentInventory2D Inventory, SettledSedimentInventory2D Settled,
        GeologicalTerrainRevision2D Terrain, Dictionary<string, BedMaterialProperties2D> Materials)
        CreateState(string revisionId, double suspendedSand, double settledSand,
            MaterialPropertyEvidence? sandDensity = null)
    {
        const int width = 2;
        const int height = 2;
        var terrain = new GeologicalTerrainRevision2D(revisionId,
            TerrainHeightField2D.CreatePlane(width, height, 1d, 1d, 0d, 0d,
                "rail-layout-local", "layout-datum", "m", "up", 0d, 0d, 0d));
        var gravelDensity = new MaterialPropertyEvidence(2650d, "kg/m^3", "lab:gravel-density", MaterialEvidenceKind.Measured);
        var sandSolidDensity = sandDensity ?? new MaterialPropertyEvidence(2650d, "kg/m^3", "lab:sand-density", MaterialEvidenceKind.Measured);
        var materials = new Dictionary<string, BedMaterialProperties2D>(StringComparer.Ordinal)
        {
            ["gravel"] = new("gravel", solidDensity: gravelDensity),
            ["sand"] = new("sand", solidDensity: sandSolidDensity)
        };
        var bed = new BedSedimentInventory2D(terrain,
            new[] { "gravel", "gravel", "gravel", "gravel" }, materials,
            new[] { 1d, 1d, 1d, 1d }, new double[4], new[] { 1d, 1d, 1d, 1d }, new double[4]);
        var suspendedFractions = suspendedSand > 0d
            ? new[] { new SuspendedSedimentFraction2D(0, "sand", suspendedSand) }
            : Array.Empty<SuspendedSedimentFraction2D>();
        var suspended = new SuspendedSedimentInventory2D(terrain, materials, suspendedFractions);
        var inventory = new MaterialResolvedSedimentInventory2D(bed, suspended);
        var settledFractions = settledSand > 0d
            ? new[] { new SettledSedimentFraction2D(0, "sand", settledSand) }
            : Array.Empty<SettledSedimentFraction2D>();
        var settled = new SettledSedimentInventory2D(terrain, materials, settledFractions);
        return (inventory, settled, terrain, materials);
    }

    [Test]
    public void Evaluate_ClosedSettlingStepBalancesSuspendedPlusSettledMass()
    {
        var initial = CreateState("terrain.initial", 10d, 0d);
        var final = CreateState("terrain.final", 5d, 5d);

        var result = MaterialResolvedSedimentSurfaceMassBalance2D.Evaluate(
            initial.Inventory, initial.Settled, final.Inventory, final.Settled,
            0d, 0d, 1e-12);

        Assert.That(result.IsBalanced, Is.True);
        Assert.That(result.InitialSedimentMassKilograms, Is.EqualTo(10610d));
        Assert.That(result.FinalSedimentMassKilograms, Is.EqualTo(10610d));
        Assert.That(result.ResidualKilograms, Is.EqualTo(0d).Within(1e-12));
    }

    [Test]
    public void Evaluate_ReportsMissingSettledMassWithoutRepair()
    {
        var initial = CreateState("terrain.initial", 10d, 0d);
        var final = CreateState("terrain.final", 5d, 4d);

        var result = MaterialResolvedSedimentSurfaceMassBalance2D.Evaluate(
            initial.Inventory, initial.Settled, final.Inventory, final.Settled,
            0d, 0d, 0.1d);

        Assert.That(result.IsBalanced, Is.False);
        Assert.That(result.ResidualKilograms, Is.EqualTo(-1d).Within(1e-12));
        Assert.That(result.FinalSettledInventory, Is.SameAs(final.Settled));
    }

    [Test]
    public void Evaluate_IncludesBoundaryInputsAndOutputs()
    {
        var initial = CreateState("terrain.initial", 10d, 0d);
        var final = CreateState("terrain.final", 9d, 2d);

        var result = MaterialResolvedSedimentSurfaceMassBalance2D.Evaluate(
            initial.Inventory, initial.Settled, final.Inventory, final.Settled,
            1d, 0d, 1e-12);

        Assert.That(result.IsBalanced, Is.True);
        Assert.That(result.ResidualKilograms, Is.EqualTo(0d).Within(1e-12));
    }

    [Test]
    public void Evaluate_RequiresExactTerrainRevisionForSettledInventories()
    {
        var initial = CreateState("terrain.initial", 10d, 0d);
        var final = CreateState("terrain.final", 5d, 5d);
        var wrongSettled = new SettledSedimentInventory2D(final.Terrain,
            final.Materials, final.Settled.Fractions);

        Assert.Throws<ArgumentException>(() =>
            MaterialResolvedSedimentSurfaceMassBalance2D.Evaluate(
                initial.Inventory, wrongSettled, final.Inventory, final.Settled,
                0d, 0d, 1e-12));
    }

    [Test]
    public void Evaluate_RejectsSettledMaterialWithoutDensityEvidence()
    {
        var initial = CreateState("terrain.initial", 10d, 0d);
        var noDensity = new BedMaterialProperties2D("sand");
        var settled = new SettledSedimentInventory2D(initial.Terrain,
            new Dictionary<string, BedMaterialProperties2D>(StringComparer.Ordinal) { ["sand"] = noDensity },
            new[] { new SettledSedimentFraction2D(0, "sand", 1d) });

        Assert.Throws<InvalidOperationException>(() =>
            MaterialResolvedSedimentSurfaceMassBalance2D.Evaluate(
                initial.Inventory, initial.Settled, initial.Inventory, settled,
                0d, 0d, 1e-12));
    }

    [Test]
    public void Evaluate_RejectsConflictingSettledMaterialDensity()
    {
        var initial = CreateState("terrain.initial", 10d, 0d);
        var final = CreateState("terrain.final", 5d, 5d);
        var conflictingMaterials = new Dictionary<string, BedMaterialProperties2D>(StringComparer.Ordinal)
        {
            ["gravel"] = final.Materials["gravel"],
            ["sand"] = new("sand", solidDensity: new MaterialPropertyEvidence(
                2700d, "kg/m^3", "lab:conflicting-sand-density", MaterialEvidenceKind.Measured))
        };
        var conflictingSettled = new SettledSedimentInventory2D(
            final.Terrain, conflictingMaterials, final.Settled.Fractions);

        Assert.Throws<InvalidOperationException>(() =>
            MaterialResolvedSedimentSurfaceMassBalance2D.Evaluate(
                initial.Inventory, initial.Settled, final.Inventory, conflictingSettled,
                0d, 0d, 1e-12));
    }

    [Test]
    public void Evaluate_RejectsInvalidBoundaryValues()
    {
        var initial = CreateState("terrain.initial", 10d, 0d);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MaterialResolvedSedimentSurfaceMassBalance2D.Evaluate(
                initial.Inventory, initial.Settled, initial.Inventory, initial.Settled,
                -1d, 0d, 1e-12));
    }
}
