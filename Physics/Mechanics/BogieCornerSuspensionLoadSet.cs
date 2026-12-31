namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>
/// Composes four independently evaluated vertical suspension elements at the
/// four corners of a two-axle bogie and accounts for their reported support loads.
/// </summary>
/// <remarks>
/// Compression and compression velocity are explicit achieved samples for each
/// corner. This composition does not infer them from geometry, vehicle pose,
/// wheel/rail contact, mass, gravity, or an applied bogie load. The resulting
/// force sum is bookkeeping over the four element outputs, not a dynamic
/// equilibrium or load-conservation solver.
/// </remarks>
public static class BogieCornerSuspensionLoadSet
{
    /// <summary>Stable physical location of one corner element.</summary>
    public enum Corner
    {
        /// <summary>Leading axle, left side.</summary>
        LeadingLeft = 0,
        /// <summary>Leading axle, right side.</summary>
        LeadingRight = 1,
        /// <summary>Trailing axle, left side.</summary>
        TrailingLeft = 2,
        /// <summary>Trailing axle, right side.</summary>
        TrailingRight = 3
    }

    /// <summary>One explicitly configured and sampled corner suspension element.</summary>
    public sealed record CornerSample(
        Corner Position,
        VerticalSuspensionSpringDamper.Definition Definition,
        double CompressionMetres,
        double CompressionVelocityMetresPerSecond);

    /// <summary>Evaluated support force and travel state for one named corner.</summary>
    public sealed record CornerResult(Corner Position, VerticalSuspensionSpringDamper.Result Suspension);

    /// <summary>Four-corner results and deterministic force-accounting totals.</summary>
    public sealed record Result(
        CornerResult LeadingLeft,
        CornerResult LeadingRight,
        CornerResult TrailingLeft,
        CornerResult TrailingRight,
        double LeadingAxleSupportNewtons,
        double TrailingAxleSupportNewtons,
        double LeftSideSupportNewtons,
        double RightSideSupportNewtons,
        double TotalBogieSupportNewtons,
        int UnloadedCornerCount,
        int MinimumTravelCornerCount,
        int MaximumTravelCornerCount);

    /// <summary>
    /// Evaluates exactly one sample for each bogie corner. Duplicate, missing,
    /// or undefined corner identities are rejected before any result is returned.
    /// </summary>
    public static Result Evaluate(IEnumerable<CornerSample> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        var supplied = samples.ToArray();
        if (supplied.Length != 4)
            throw new ArgumentException("Exactly four corner samples are required.", nameof(samples));
        if (supplied.Any(sample => sample is null))
            throw new ArgumentException("Corner samples cannot contain null entries.", nameof(samples));

        var byCorner = new Dictionary<Corner, CornerSample>();
        var elementIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var sample in supplied)
        {
            if (!Enum.IsDefined(sample.Position))
                throw new ArgumentOutOfRangeException(nameof(samples), "Every sample must identify a defined bogie corner.");
            if (!byCorner.TryAdd(sample.Position, sample))
                throw new ArgumentException("Each bogie corner must be supplied exactly once.", nameof(samples));
            ArgumentNullException.ThrowIfNull(sample.Definition);
            if (!elementIds.Add(sample.Definition.ElementId))
                throw new ArgumentException("Each corner suspension element must have a unique identity.", nameof(samples));
        }

        foreach (var corner in Enum.GetValues<Corner>())
        {
            if (!byCorner.ContainsKey(corner))
                throw new ArgumentException("Each bogie corner must be supplied exactly once.", nameof(samples));
        }

        var leadingLeft = EvaluateCorner(byCorner[Corner.LeadingLeft]);
        var leadingRight = EvaluateCorner(byCorner[Corner.LeadingRight]);
        var trailingLeft = EvaluateCorner(byCorner[Corner.TrailingLeft]);
        var trailingRight = EvaluateCorner(byCorner[Corner.TrailingRight]);

        var leading = Sum(leadingLeft.Suspension.SupportForceNewtons, leadingRight.Suspension.SupportForceNewtons);
        var trailing = Sum(trailingLeft.Suspension.SupportForceNewtons, trailingRight.Suspension.SupportForceNewtons);
        var left = Sum(leadingLeft.Suspension.SupportForceNewtons, trailingLeft.Suspension.SupportForceNewtons);
        var right = Sum(leadingRight.Suspension.SupportForceNewtons, trailingRight.Suspension.SupportForceNewtons);
        var total = Sum(leading, trailing);

        var corners = new[] { leadingLeft, leadingRight, trailingLeft, trailingRight };
        return new Result(
            leadingLeft,
            leadingRight,
            trailingLeft,
            trailingRight,
            leading,
            trailing,
            left,
            right,
            total,
            corners.Count(corner => corner.Suspension.SupportUnloaded),
            corners.Count(corner => corner.Suspension.AtMinimumTravel),
            corners.Count(corner => corner.Suspension.AtMaximumTravel));
    }

    private static CornerResult EvaluateCorner(CornerSample sample) =>
        new(sample.Position, VerticalSuspensionSpringDamper.Evaluate(
            sample.Definition,
            sample.CompressionMetres,
            sample.CompressionVelocityMetresPerSecond));

    private static double Sum(double first, double second)
    {
        var result = first + second;
        if (!double.IsFinite(result))
            throw new OverflowException("Bogie suspension force accounting exceeded finite double range.");
        return result;
    }
}