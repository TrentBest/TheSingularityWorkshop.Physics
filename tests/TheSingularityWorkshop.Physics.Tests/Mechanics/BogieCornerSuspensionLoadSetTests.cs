using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class BogieCornerSuspensionLoadSetTests
{
    private static BogieCornerSuspensionLoadSet.CornerSample Sample(
        BogieCornerSuspensionLoadSet.Corner corner,
        double preload = 10d,
        double stiffness = 100d,
        double damping = 5d,
        double compression = 0.01d,
        double velocity = 0d,
        double maximum = 0.02d) =>
        new(corner,
            new VerticalSuspensionSpringDamper.Definition(
                $"suspension-{corner}", preload, stiffness, damping, 0d, maximum),
            compression,
            velocity);

    private static BogieCornerSuspensionLoadSet.CornerSample[] SymmetricSamples() =>
    [
        Sample(BogieCornerSuspensionLoadSet.Corner.TrailingRight),
        Sample(BogieCornerSuspensionLoadSet.Corner.LeadingLeft),
        Sample(BogieCornerSuspensionLoadSet.Corner.TrailingLeft),
        Sample(BogieCornerSuspensionLoadSet.Corner.LeadingRight)
    ];

    [Test]
    public void Evaluate_SymmetricFourCorners_AccountsForAxleSideAndBogieTotals()
    {
        var result = BogieCornerSuspensionLoadSet.Evaluate(SymmetricSamples());

        Assert.That(result.LeadingAxleSupportNewtons, Is.EqualTo(22d));
        Assert.That(result.TrailingAxleSupportNewtons, Is.EqualTo(22d));
        Assert.That(result.LeftSideSupportNewtons, Is.EqualTo(22d));
        Assert.That(result.RightSideSupportNewtons, Is.EqualTo(22d));
        Assert.That(result.TotalBogieSupportNewtons, Is.EqualTo(44d));
        Assert.That(result.UnloadedCornerCount, Is.Zero);
        Assert.That(result.MinimumTravelCornerCount, Is.Zero);
        Assert.That(result.MaximumTravelCornerCount, Is.Zero);
    }

    [Test]
    public void Evaluate_AsymmetricSamples_ReportsCornerAndAxleLoadDifferences()
    {
        var samples = SymmetricSamples();
        samples[0] = Sample(BogieCornerSuspensionLoadSet.Corner.TrailingRight, preload: 0d, stiffness: 0d, damping: 0d);
        var result = BogieCornerSuspensionLoadSet.Evaluate(samples);

        Assert.That(result.TrailingRight.Suspension.SupportForceNewtons, Is.Zero);
        Assert.That(result.TrailingAxleSupportNewtons, Is.EqualTo(11d));
        Assert.That(result.LeftSideSupportNewtons, Is.EqualTo(22d));
        Assert.That(result.RightSideSupportNewtons, Is.EqualTo(11d));
        Assert.That(result.TotalBogieSupportNewtons, Is.EqualTo(33d));
        Assert.That(result.UnloadedCornerCount, Is.EqualTo(1));
    }

    [Test]
    public void Evaluate_TravelLimitsAreCountedPerCorner()
    {
        var samples = SymmetricSamples();
        samples[0] = Sample(BogieCornerSuspensionLoadSet.Corner.TrailingRight, compression: 0.03d);
        samples[1] = Sample(BogieCornerSuspensionLoadSet.Corner.LeadingLeft, compression: -0.01d);
        var result = BogieCornerSuspensionLoadSet.Evaluate(samples);

        Assert.That(result.MaximumTravelCornerCount, Is.EqualTo(1));
        Assert.That(result.MinimumTravelCornerCount, Is.EqualTo(1));
        Assert.That(result.TrailingRight.Suspension.AtMaximumTravel, Is.True);
        Assert.That(result.LeadingLeft.Suspension.AtMinimumTravel, Is.True);
    }

    [Test]
    public void Evaluate_IsIndependentOfInputEnumerationOrder()
    {
        var samples = SymmetricSamples();
        var first = BogieCornerSuspensionLoadSet.Evaluate(samples);
        var second = BogieCornerSuspensionLoadSet.Evaluate(samples.Reverse());

        Assert.That(second, Is.EqualTo(first));
    }

    [Test]
    public void Evaluate_RejectsMissingDuplicateInvalidOrRepeatedElementIdentity()
    {
        var samples = SymmetricSamples();
        Assert.Throws<ArgumentException>(() => BogieCornerSuspensionLoadSet.Evaluate(samples[..3]));

        samples[0] = Sample(BogieCornerSuspensionLoadSet.Corner.LeadingLeft);
        Assert.Throws<ArgumentException>(() => BogieCornerSuspensionLoadSet.Evaluate(samples));

        samples = SymmetricSamples();
        samples[0] = Sample((BogieCornerSuspensionLoadSet.Corner)99);
        Assert.Throws<ArgumentOutOfRangeException>(() => BogieCornerSuspensionLoadSet.Evaluate(samples));

        samples = SymmetricSamples();
        samples[0] = samples[0] with { Definition = samples[1].Definition };
        Assert.Throws<ArgumentException>(() => BogieCornerSuspensionLoadSet.Evaluate(samples));
    }

    [Test]
    public void Evaluate_RejectsNullCollectionAndNullDefinition()
    {
        Assert.Throws<ArgumentNullException>(() => BogieCornerSuspensionLoadSet.Evaluate(null!));
        var samples = SymmetricSamples();
        samples[0] = samples[0] with { Definition = null! };
        Assert.Throws<ArgumentNullException>(() => BogieCornerSuspensionLoadSet.Evaluate(samples));
    }

    [Test]
    public void Evaluate_RejectsOverflowInAxleOrBogieAccounting()
    {
        var samples = SymmetricSamples();
        for (var index = 0; index < samples.Length; index++)
            samples[index] = Sample(samples[index].Position, preload: double.MaxValue, stiffness: 0d, damping: 0d);
        Assert.Throws<OverflowException>(() => BogieCornerSuspensionLoadSet.Evaluate(samples));
    }
}
