using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class SettledSedimentLayerGeometry2DTests
{
    private static (GeologicalTerrainRevision2D Terrain, Dictionary<string, BedMaterialProperties2D> Materials)
        CreateDefinitions(bool includeDensity = true, bool includePorosity = true)
    {
        var terrain = new GeologicalTerrainRevision2D("terrain.layer-geometry",
            TerrainHeightField2D.CreatePlane(2, 2, 2d, 3d, 0d, 0d,
                "rail-layout-local", "layout-datum", "m", "up", 0d, 0d, 0d));
        var sand = new BedMaterialProperties2D(
            "sand",
            solidDensity: includeDensity
                ? new MaterialPropertyEvidence(2650d, "kg/m^3", "lab:sand-density", MaterialEvidenceKind.Measured)
                : null,
            porosity: includePorosity
                ? new MaterialPropertyEvidence(0.25d, "1", "lab:sand-porosity", MaterialEvidenceKind.Measured)
                : null);
        var gravel = new BedMaterialProperties2D(
            "gravel",
            solidDensity: new MaterialPropertyEvidence(1000d, "kg/m^3", "lab:gravel-density", MaterialEvidenceKind.Assumed),
            porosity: new MaterialPropertyEvidence(0.5d, "1", "lab:gravel-porosity", MaterialEvidenceKind.Assumed));
        return (terrain, new Dictionary<string, BedMaterialProperties2D>(StringComparer.Ordinal)
        {
            ["sand"] = sand,
            ["gravel"] = gravel
        });
    }

    [Test]
    public void Project_ConvertsMassToSolidPoreBulkVolumeAndThickness()
    {
        var (terrain, materials) = CreateDefinitions();
        var inventory = new SettledSedimentInventory2D(terrain, materials, new[]
        {
            new SettledSedimentFraction2D(0, "sand", 1590d)
        });

        var result = SettledSedimentLayerGeometry2D.Project(inventory);

        Assert.That(result.SourceInventory, Is.SameAs(inventory));
        Assert.That(result.Fractions, Has.Count.EqualTo(1));
        Assert.That(result.Fractions[0].SolidVolumeCubicMetres, Is.EqualTo(0.6d).Within(1e-12));
        Assert.That(result.Fractions[0].PoreVolumeCubicMetres, Is.EqualTo(0.2d).Within(1e-12));
        Assert.That(result.Fractions[0].BulkVolumeCubicMetres, Is.EqualTo(0.8d).Within(1e-12));
        Assert.That(result.SolidVolumeCubicMetresByCell[0], Is.EqualTo(0.6d).Within(1e-12));
        Assert.That(result.PoreVolumeCubicMetresByCell[0], Is.EqualTo(0.2d).Within(1e-12));
        Assert.That(result.BulkVolumeCubicMetresByCell[0], Is.EqualTo(0.8d).Within(1e-12));
        Assert.That(result.ThicknessMetresByCell[0], Is.EqualTo(0.8d / 6d).Within(1e-12));
        Assert.That(result.ThicknessMetresByCell.Skip(1), Is.All.EqualTo(0d));
    }

    [Test]
    public void Project_AddsDistinctMaterialContributionsWithoutLosingTheirIdentity()
    {
        var (terrain, materials) = CreateDefinitions();
        var inventory = new SettledSedimentInventory2D(terrain, materials, new[]
        {
            new SettledSedimentFraction2D(0, "sand", 1590d),
            new SettledSedimentFraction2D(0, "gravel", 1000d)
        });

        var result = SettledSedimentLayerGeometry2D.Project(inventory);

        Assert.That(result.Fractions.Select(f => f.MaterialId), Is.EqualTo(new[] { "gravel", "sand" }));
        Assert.That(result.SolidVolumeCubicMetresByCell[0], Is.EqualTo(1.6d).Within(1e-12));
        Assert.That(result.PoreVolumeCubicMetresByCell[0], Is.EqualTo(1.2d).Within(1e-12));
        Assert.That(result.BulkVolumeCubicMetresByCell[0], Is.EqualTo(2.8d).Within(1e-12));
        Assert.That(result.ThicknessMetresByCell[0], Is.EqualTo(2.8d / 6d).Within(1e-12));
    }

    [Test]
    public void Project_RequiresDensityEvidenceForEveryDepositedMaterial()
    {
        var (terrain, materials) = CreateDefinitions(includeDensity: false);
        var inventory = new SettledSedimentInventory2D(terrain, materials,
            new[] { new SettledSedimentFraction2D(0, "sand", 1d) });

        Assert.Throws<InvalidOperationException>(() => SettledSedimentLayerGeometry2D.Project(inventory));
    }

    [Test]
    public void Project_RequiresPorosityEvidenceForEveryDepositedMaterial()
    {
        var (terrain, materials) = CreateDefinitions(includePorosity: false);
        var inventory = new SettledSedimentInventory2D(terrain, materials,
            new[] { new SettledSedimentFraction2D(0, "sand", 1d) });

        Assert.Throws<InvalidOperationException>(() => SettledSedimentLayerGeometry2D.Project(inventory));
    }

    [Test]
    public void Project_ZeroPorosityHasNoPoreVolume()
    {
        var (terrain, _) = CreateDefinitions();
        var material = new BedMaterialProperties2D("solid",
            solidDensity: new MaterialPropertyEvidence(2000d, "kg/m^3", "lab:solid-density", MaterialEvidenceKind.Measured),
            porosity: new MaterialPropertyEvidence(0d, "1", "lab:zero-porosity", MaterialEvidenceKind.Measured));
        var inventory = new SettledSedimentInventory2D(terrain,
            new Dictionary<string, BedMaterialProperties2D> { ["solid"] = material },
            new[] { new SettledSedimentFraction2D(3, "solid", 1000d) });

        var result = SettledSedimentLayerGeometry2D.Project(inventory);

        Assert.That(result.SolidVolumeCubicMetresByCell[3], Is.EqualTo(0.5d));
        Assert.That(result.PoreVolumeCubicMetresByCell[3], Is.EqualTo(0d));
        Assert.That(result.BulkVolumeCubicMetresByCell[3], Is.EqualTo(0.5d));
        Assert.That(result.ThicknessMetresByCell[3], Is.EqualTo(0.5d / 6d));
    }

    [Test]
    public void Project_EmptySettledInventoryProducesZeroThickness()
    {
        var (terrain, materials) = CreateDefinitions();
        var inventory = new SettledSedimentInventory2D(terrain, materials,
            Array.Empty<SettledSedimentFraction2D>());

        var result = SettledSedimentLayerGeometry2D.Project(inventory);

        Assert.That(result.ThicknessMetresByCell, Is.All.EqualTo(0d));
        Assert.That(result.Fractions, Is.Empty);
    }
}
