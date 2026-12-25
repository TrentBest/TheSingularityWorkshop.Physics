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
