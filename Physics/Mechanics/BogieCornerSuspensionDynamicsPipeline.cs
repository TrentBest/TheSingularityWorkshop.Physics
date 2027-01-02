using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>Composes four-corner suspension evaluation, vertical force balance, and one sprung-body state step.</summary>
/// <remarks>
/// This is a single-pass explicit handoff, not an implicit or iterated coupled solver.
/// Compression is sampled from the supplied achieved snapshots; the resulting
/// support is then used for one force-balance evaluation and one body-state step.
/// Unsprung bodies are not advanced and the suspension is not re-sampled after the step.
/// </remarks>
public static class BogieCornerSuspensionDynamicsPipeline
{
    /// <summary>Auditable evidence for one explicit vertical bogie dynamics step.</summary>
    public sealed record Result(
        BogieCornerSuspensionPipeline.Result Suspension,
        BogieVerticalForceBalance.Result ForceBalance,
        BogieVerticalStateStepper.StepResult StateStep);

    /// <summary>
    /// Evaluates achieved four-corner suspension state and advances its shared
    /// sprung body once using the resulting vertical acceleration.
    /// </summary>
    /// <param name="attachments">Four explicit corner definitions and synchronized achieved body snapshots.</param>
    /// <param name="trackFrame">Track frame whose upward normal defines suspension and vertical acceleration.</param>
    /// <param name="forceInput">Explicit sprung mass, gravity magnitude, and external vertical force.</param>
    /// <param name="deltaTimeSeconds">Positive fixed timestep for the sprung-body state step.</param>
    /// <returns>Suspension, force-balance, and next-state evidence for the same input sample.</returns>
    /// <exception cref="ArgumentException">The corner topology, snapshots, or track frame are inconsistent.</exception>
    /// <exception cref="ArgumentNullException">A required reference input is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A force input or timestep is invalid.</exception>
    /// <exception cref="ArithmeticException">A derived calculation is non-finite.</exception>
    public static Result Evaluate(
        IEnumerable<BogieCornerSuspensionKinematicSampler.CornerAttachment> attachments,
        TrackLocalFrame trackFrame,
        BogieVerticalForceBalance.Input forceInput,
        double deltaTimeSeconds)
    {
        ArgumentNullException.ThrowIfNull(attachments);
        var supplied = attachments.ToArray();
        var suspension = BogieCornerSuspensionPipeline.Evaluate(supplied, trackFrame);
        var sprungBody = supplied[0].SprungBody;
        var forceBalance = BogieVerticalForceBalance.Evaluate(
            suspension.SuspensionLoads, forceInput);
        var stateStep = BogieVerticalStateStepper.Advance(
            sprungBody, forceBalance, suspension.TrackFrame, deltaTimeSeconds);
        return new Result(suspension, forceBalance, stateStep);
    }
}
