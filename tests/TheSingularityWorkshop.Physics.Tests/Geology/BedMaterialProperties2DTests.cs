using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class BedMaterialProperties2DTests
{
    [Test]
    public void Constructor_PreservesUnknownPropertiesInsteadOfInventingValues()
    {
        var material = new BedMaterialProperties2D("material.unknown");
        Assert.That(material.Schema, Is.EqualTo(BedMaterialProperties2D.SchemaId));
        Assert.That(material.MaterialId, Is.EqualTo("material.unknown"));
        Assert.That(material.SolidDensity, Is.Null);
        Assert.That(material.Porosity, Is.Null);
        Assert.That(material.RepresentativeGrainSize, Is.Null);
        Assert.That(material.RepresentativeGrainSizeDefinition, Is.Null);
        Assert.That(material.CriticalErosionShearStress, Is.Null);
        Assert.That(material.ErodibilityCoefficient, Is.Null);
        Assert.That(material.ErodibilityLawId, Is.Null);
        Assert.That(material.SettlingVelocity, Is.Null);
    }

    [Test]
    public void Constructor_PreservesValuesUnitsAndEvidenceKinds()
    {
        var density = new MaterialPropertyEvidence(2650d, "kg/m^3", "lab.sample.17", MaterialEvidenceKind.Measured);
        var porosity = new MaterialPropertyEvidence(0.32d, "1", "paper.doi.example", MaterialEvidenceKind.PublishedReference);
        var grainSize = new MaterialPropertyEvidence(0.0002d, "m", "sieve.analysis.4", MaterialEvidenceKind.Measured);
        var criticalShear = new MaterialPropertyEvidence(0.15d, "Pa", "flume.calibration.2", MaterialEvidenceKind.Calibrated);
        var erodibility = new MaterialPropertyEvidence(0.00001d, "kg/(m^2*s*Pa)", "assumption.case.1", MaterialEvidenceKind.Assumed);
        var settling = new MaterialPropertyEvidence(0.025d, "m/s", "settling.column.3", MaterialEvidenceKind.Measured);

        var material = new BedMaterialProperties2D(
            "material.silt.example", density, porosity, grainSize, criticalShear, erodibility, settling,
            representativeGrainSizeDefinition: "D50 by dry-sieve mass fraction",
            erodibilityLawId: "excess-shear-law.experimental.v1");

        Assert.That(material.SolidDensity, Is.EqualTo(density));
        Assert.That(material.Porosity, Is.EqualTo(porosity));
        Assert.That(material.RepresentativeGrainSize, Is.EqualTo(grainSize));
        Assert.That(material.RepresentativeGrainSizeDefinition, Is.EqualTo("D50 by dry-sieve mass fraction"));
        Assert.That(material.CriticalErosionShearStress, Is.EqualTo(criticalShear));
        Assert.That(material.ErodibilityCoefficient, Is.EqualTo(erodibility));
        Assert.That(material.ErodibilityLawId, Is.EqualTo("excess-shear-law.experimental.v1"));
        Assert.That(material.SettlingVelocity, Is.EqualTo(settling));
        Assert.That(material.ErodibilityCoefficient!.Value.Unit, Is.EqualTo("kg/(m^2*s*Pa)"));
        Assert.That(material.ErodibilityCoefficient!.Value.EvidenceKind, Is.EqualTo(MaterialEvidenceKind.Assumed));
    }

    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void Evidence_RejectsNonFiniteValues(double value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MaterialPropertyEvidence(value, "m", "evidence.1", MaterialEvidenceKind.Measured));
    }

    [Test]
    public void Evidence_RejectsMissingUnitsAndProvenance()
    {
        Assert.Throws<ArgumentException>(() =>
            new MaterialPropertyEvidence(1d, " ", "evidence.1", MaterialEvidenceKind.Measured));
        Assert.Throws<ArgumentException>(() =>
            new MaterialPropertyEvidence(1d, "m", " ", MaterialEvidenceKind.Measured));
    }

    [Test]
    public void Evidence_RejectsUnknownEvidenceKind()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MaterialPropertyEvidence(1d, "m", "evidence.1", (MaterialEvidenceKind)99));
    }

    [Test]
    public void Constructor_RequiresStableMaterialIdentity()
    {
        Assert.Throws<ArgumentException>(() => new BedMaterialProperties2D(" "));
    }

    [TestCase("density", "kg/m^3", 0d)]
    [TestCase("porosity", "1", -0.01d)]
    [TestCase("porosity", "1", 1d)]
    [TestCase("grain", "m", 0d)]
    [TestCase("critical", "Pa", -0.01d)]
    [TestCase("erodibility", "kg/(m^2*s*Pa)", -0.01d)]
    [TestCase("settling", "m/s", -0.01d)]
    public void Constructor_RejectsValuesOutsidePhysicalRanges(string property, string unit, double value)
    {
        var evidence = new MaterialPropertyEvidence(value, unit, "evidence.1", MaterialEvidenceKind.Measured);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            _ = property switch
            {
                "density" => new BedMaterialProperties2D("m", solidDensity: evidence),
                "porosity" => new BedMaterialProperties2D("m", porosity: evidence),
                "grain" => new BedMaterialProperties2D("m", representativeGrainSize: evidence, representativeGrainSizeDefinition: "D50"),
                "critical" => new BedMaterialProperties2D("m", criticalErosionShearStress: evidence),
                "erodibility" => new BedMaterialProperties2D("m", erodibilityCoefficient: evidence, erodibilityLawId: "law.v1"),
                "settling" => new BedMaterialProperties2D("m", settlingVelocity: evidence),
                _ => throw new AssertionException("Unknown test property.")
            };
        });
    }

    [TestCase("density", "g/cm^3")]
    [TestCase("porosity", "%")]
    [TestCase("grain", "mm")]
    [TestCase("critical", "kPa")]
    [TestCase("settling", "cm/s")]
    public void Constructor_RejectsImplicitUnitConversion(string property, string unit)
    {
        var evidence = new MaterialPropertyEvidence(1d, unit, "evidence.1", MaterialEvidenceKind.Measured);
        Assert.Throws<ArgumentException>(() =>
        {
            _ = property switch
            {
                "density" => new BedMaterialProperties2D("m", solidDensity: evidence),
                "porosity" => new BedMaterialProperties2D("m", porosity: evidence),
                "grain" => new BedMaterialProperties2D("m", representativeGrainSize: evidence, representativeGrainSizeDefinition: "D50"),
                "critical" => new BedMaterialProperties2D("m", criticalErosionShearStress: evidence),
                "settling" => new BedMaterialProperties2D("m", settlingVelocity: evidence),
                _ => throw new AssertionException("Unknown test property.")
            };
        });
    }

    [Test]
    public void Constructor_RequiresGrainStatisticDefinition()
    {
        var grain = new MaterialPropertyEvidence(0.001d, "m", "sieve.1", MaterialEvidenceKind.Measured);
        Assert.Throws<ArgumentException>(() => new BedMaterialProperties2D("m", representativeGrainSize: grain));
        Assert.Throws<ArgumentException>(() => new BedMaterialProperties2D("m", representativeGrainSizeDefinition: "D50"));
    }

    [Test]
    public void Constructor_RequiresErodibilityLawIdentity()
    {
        var coefficient = new MaterialPropertyEvidence(0.1d, "kg/(m^2*s*Pa)", "calibration.1", MaterialEvidenceKind.Calibrated);
        Assert.Throws<ArgumentException>(() => new BedMaterialProperties2D("m", erodibilityCoefficient: coefficient));
        Assert.Throws<ArgumentException>(() => new BedMaterialProperties2D("m", erodibilityLawId: "law.v1"));
    }
}
