using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;
using TheSingularityWorkshop.Physics.Hydrodynamics;

namespace TheSingularityWorkshop.Physics.Tests.Hydrodynamics;

[TestFixture]
public sealed class LimerinosGrainRoughnessTests
{
    private static LimerinosApplicability2D Applicability(double froude = 0.4d)
        => new(froude, true, true, true, true, true, "survey:straight-gravel-reach-01");

    [Test]
    public void Calculate_MatchesPublishedSiLimerinosRelationAndDarcyConversion()
    {
        const double radius = 0.5d;
        const double d84 = 0.05d;
        const double gravity = 9.80665d;
        var expectedN = (0.0926d * 1.219d * Math.Pow(radius, 1d / 6d))
            / (1.16d + (2d * Math.Log10(radius / d84)));
        var expectedDarcy = 8d * gravity * expectedN * expectedN / Math.Pow(radius, 1d / 3d);

        var result = LimerinosGrainRoughnessResult2D.Calculate(
            radius,
            new MaterialPropertyEvidence(d84, "m", "measured:D84-survey-01", MaterialEvidenceKind.Measured),
            Applicability(),
            gravity);

        Assert.That(result.ManningN.Value, Is.EqualTo(expectedN).Within(expectedN * 1e-13));
        Assert.That(result.DarcyFrictionFactor.Value, Is.EqualTo(expectedDarcy).Within(expectedDarcy * 1e-13));
        Assert.That(result.ManningN.Unit, Is.EqualTo("s/m^(1/3)"));
        Assert.That(result.DarcyFrictionFactor.Unit, Is.EqualTo("1"));
        Assert.That(result.ManningN.EvidenceKind, Is.EqualTo(MaterialEvidenceKind.PublishedReference));
        Assert.That(result.ManningN.EvidenceReference, Does.Contain("measured:D84-survey-01"));
        Assert.That(result.DarcyFrictionFactor.Value, Is.GreaterThan(0d));
    }

    [Test]
    public void ResistanceFactory_BuildsOneEvidenceBearingFactorPerExactSnapshotCell()
    {
        var depth = Enumerable.Repeat(0.5d, 4).ToArray();
        var snapshot = new BathymetricShallowWaterSnapshot2D(
            2, 2, 1d, 1d, 0.001d, 0, 0d, depth.Sum(),
            depth, new double[4], depth, new double[4], new double[4]);
        var radii = new[] { 0.4d, 0.5d, 0.6d, 0.7d };
        var diameters = new[] { 0.02d, 0.03d, 0.04d, 0.05d }
            .Select((value, index) => new MaterialPropertyEvidence(
                value, "m", $"measured:D84-cell-{index}", MaterialEvidenceKind.Measured)).ToArray();
        var applicability = Enumerable.Range(0, 4)
            .Select(index => new LimerinosApplicability2D(
                0.4d, true, true, true, true, true, $"survey:reach-cell-{index}")).ToArray();

        var resistance = HydraulicBedResistance2D.FromLimerinosGrainRoughness(
            snapshot, radii, diameters, applicability);

        Assert.That(resistance.WaterSnapshot, Is.SameAs(snapshot));
        Assert.That(resistance.DarcyFrictionFactors, Has.Count.EqualTo(4));
        for (var i = 0; i < 4; i++)
        {
            var expected = LimerinosGrainRoughnessResult2D.Calculate(
                radii[i], diameters[i], applicability[i]).DarcyFrictionFactor;
            Assert.That(resistance.DarcyFrictionFactors[i].Value, Is.EqualTo(expected.Value).Within(expected.Value * 1e-13));
            Assert.That(resistance.DarcyFrictionFactors[i].EvidenceKind, Is.EqualTo(MaterialEvidenceKind.PublishedReference));
            Assert.That(resistance.DarcyFrictionFactors[i].EvidenceReference, Does.Contain($"measured:D84-cell-{i}"));
        }
    }

    [Test]
    public void ResistanceFactory_RejectsIncompletePerCellInputs()
    {
        var depth = Enumerable.Repeat(0.5d, 4).ToArray();
        var snapshot = new BathymetricShallowWaterSnapshot2D(
            2, 2, 1d, 1d, 0.001d, 0, 0d, depth.Sum(),
            depth, new double[4], depth, new double[4], new double[4]);
        var d84 = Enumerable.Repeat(
            new MaterialPropertyEvidence(0.03d, "m", "measured:D84", MaterialEvidenceKind.Measured), 4).ToArray();
        var applicability = Enumerable.Repeat(Applicability(), 4).ToArray();

        Assert.Throws<ArgumentException>(() => HydraulicBedResistance2D.FromLimerinosGrainRoughness(
            snapshot, new[] { 0.5d }, d84, applicability));
        Assert.Throws<ArgumentException>(() => HydraulicBedResistance2D.FromLimerinosGrainRoughness(
            snapshot, Enumerable.Repeat(0.5d, 4).ToArray(), d84.Take(3).ToArray(), applicability));
        Assert.Throws<ArgumentException>(() => HydraulicBedResistance2D.FromLimerinosGrainRoughness(
            snapshot, Enumerable.Repeat(0.5d, 4).ToArray(), d84, applicability.Take(3).ToArray()));
    }

    [Test]
    public void Calculate_RejectsOutsidePublishedGeometryAndParticleSizeRanges()
    {
        var d84 = new MaterialPropertyEvidence(0.05d, "m", "measured:D84", MaterialEvidenceKind.Measured);
        Assert.Throws<ArgumentOutOfRangeException>(() => LimerinosGrainRoughnessResult2D.Calculate(0.3d, d84, Applicability()));
        Assert.Throws<ArgumentOutOfRangeException>(() => LimerinosGrainRoughnessResult2D.Calculate(1.9d, d84, Applicability()));
        Assert.Throws<ArgumentOutOfRangeException>(() => LimerinosGrainRoughnessResult2D.Calculate(0.5d,
            new MaterialPropertyEvidence(0.001d, "m", "measured:D84", MaterialEvidenceKind.Measured), Applicability()));
        Assert.Throws<ArgumentOutOfRangeException>(() => LimerinosGrainRoughnessResult2D.Calculate(0.5d,
            new MaterialPropertyEvidence(0.05d, "mm", "measured:D84", MaterialEvidenceKind.Measured), Applicability()));
    }

    [Test]
    public void Applicability_RejectsUnsupportedReachConditionsAndSupercriticalFlow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Applicability(1d));
        Assert.Throws<ArgumentException>(() => new LimerinosApplicability2D(
            0.4d, true, true, true, false, true, "survey:reach"));
        Assert.Throws<ArgumentException>(() => new LimerinosApplicability2D(
            0.4d, true, true, false, true, true, "survey:reach"));
        Assert.Throws<ArgumentException>(() => new LimerinosApplicability2D(
            0.4d, true, true, true, true, true, " "));
    }

    [Test]
    public void Calculate_RejectsInvalidGravity()
    {
        var d84 = new MaterialPropertyEvidence(0.05d, "m", "measured:D84", MaterialEvidenceKind.Measured);
        Assert.Throws<ArgumentOutOfRangeException>(() => LimerinosGrainRoughnessResult2D.Calculate(
            0.5d, d84, Applicability(), 0d));
    }
}
