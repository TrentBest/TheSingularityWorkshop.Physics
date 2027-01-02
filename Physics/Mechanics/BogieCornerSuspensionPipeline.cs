namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>Composes achieved four-corner suspension kinematics with spring/damper load evaluation.</summary>
/// <remarks>This stateless adapter does not advance bodies, iterate a coupled solve, infer geometry, or perform wheel/rail contact.</remarks>
public static class BogieCornerSuspensionPipeline
{
    /// <summary>Paired kinematic and force-evaluation evidence for one bogie sample.</summary>
    public sealed record Result(
        long StepIndex,
        double ElapsedTimeSeconds,
        TheSingularityWorkshop.Physics.Spatial.TrackLocalFrame TrackFrame,
        BogieCornerSuspensionKinematicSampler.Result Kinematics,
        BogieCornerSuspensionLoadSet.Result SuspensionLoads);

    /// <summary>Samples four achieved corner pairs and evaluates their configured spring/damper elements.</summary>
    /// <exception cref="ArgumentException">The corner topology or achieved snapshots are inconsistent.</exception>
    /// <exception cref="ArgumentNullException">A required reference input is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A supplied definition or rest separation is invalid.</exception>
    /// <exception cref="ArithmeticException">Derived kinematic values exceed finite numeric range.</exception>
    /// <exception cref="OverflowException">Four-corner force accounting exceeds finite numeric range.</exception>
    public static Result Evaluate(
        IEnumerable<BogieCornerSuspensionKinematicSampler.CornerAttachment> attachments,
        TheSingularityWorkshop.Physics.Spatial.TrackLocalFrame trackFrame)
    {
        var kinematics = BogieCornerSuspensionKinematicSampler.Sample(attachments, trackFrame);
        var loads = BogieCornerSuspensionLoadSet.Evaluate(kinematics.CornerSamples);
        return new Result(kinematics.StepIndex, kinematics.ElapsedTimeSeconds,
            kinematics.TrackFrame, kinematics, loads);
    }
}
