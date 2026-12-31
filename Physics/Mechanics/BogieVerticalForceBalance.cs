using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>
/// Calculates one-dimensional vertical force balance for a sprung bogie body
/// from the explicitly evaluated support of its four corner suspension elements.
/// </summary>
/// <remarks>
/// The positive vertical axis points along the supplied track frame's upward
/// normal. Suspension support and external vertical force are positive upward;
/// gravity is supplied as a positive downward acceleration magnitude. This
/// calculation returns acceleration only: it does not advance a rigid body,
/// update suspension compression, solve pitch/roll, or couple wheelsets.
/// </remarks>
public static class BogieVerticalForceBalance
{
    /// <summary>Inputs for a single vertical force-balance sample.</summary>
    public sealed record Input(
        double SprungMassKilograms,
        double GravityMetresPerSecondSquared,
        double ExternalVerticalForceNewtons);

    /// <summary>Net vertical force and acceleration, positive upward in track coordinates.</summary>
    public sealed record Result(
        double SuspensionSupportForceNewtons,
        double WeightForceNewtons,
        double ExternalVerticalForceNewtons,
        double NetVerticalForceNewtons,
        double VerticalAccelerationMetresPerSecondSquared)
    {
        /// <summary>
        /// Transforms this track-local vertical acceleration into a world-frame
        /// acceleration vector suitable for an explicit rigid-body integration call.
        /// </summary>
        /// <param name="trackFrame">The orthonormal frame whose normal defines positive vertical.</param>
        /// <returns>World-frame acceleration in metres per second squared.</returns>
        public Vector3d ToWorldAcceleration(TrackLocalFrame trackFrame)
        {
            ArgumentNullException.ThrowIfNull(trackFrame);
            if (!trackFrame.IsValid)
                throw new ArgumentException("A valid track frame is required.", nameof(trackFrame));
            return trackFrame.ToWorldDirection(new Vector3d(0d, VerticalAccelerationMetresPerSecondSquared, 0d));
        }
    }

    /// <summary>
    /// Evaluates the vertical equation of motion using four-corner suspension support.
    /// </summary>
    /// <param name="suspension">Previously evaluated four-corner support-force result.</param>
    /// <param name="input">Explicit sprung mass, gravity magnitude, and external vertical force.</param>
    /// <returns>Force components and resulting upward-positive vertical acceleration.</returns>
    /// <exception cref="ArgumentNullException">A required input is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A mass or gravity input is invalid.</exception>
    /// <exception cref="ArithmeticException">The force or acceleration calculation is non-finite.</exception>
    public static Result Evaluate(
        BogieCornerSuspensionLoadSet.Result suspension,
        Input input)
    {
        ArgumentNullException.ThrowIfNull(suspension);
        ArgumentNullException.ThrowIfNull(input);

        if (!double.IsFinite(input.SprungMassKilograms) || input.SprungMassKilograms <= 0d)
            throw new ArgumentOutOfRangeException(nameof(input), "Sprung mass must be finite and positive.");
        if (!double.IsFinite(input.GravityMetresPerSecondSquared) || input.GravityMetresPerSecondSquared < 0d)
            throw new ArgumentOutOfRangeException(nameof(input), "Gravity magnitude must be finite and non-negative.");
        if (!double.IsFinite(input.ExternalVerticalForceNewtons))
            throw new ArgumentOutOfRangeException(nameof(input), "External vertical force must be finite.");

        var support = suspension.TotalBogieSupportNewtons;
        if (!double.IsFinite(support) || support < 0d)
            throw new ArgumentException("The suspension support total must be finite and non-negative.", nameof(suspension));

        var weight = input.SprungMassKilograms * input.GravityMetresPerSecondSquared;
        var net = support + input.ExternalVerticalForceNewtons - weight;
        var acceleration = net / input.SprungMassKilograms;
        if (!double.IsFinite(weight) || !double.IsFinite(net) || !double.IsFinite(acceleration))
            throw new ArithmeticException("Bogie vertical force balance produced a non-finite result.");

        return new Result(support, weight, input.ExternalVerticalForceNewtons, net, acceleration);
    }
}
