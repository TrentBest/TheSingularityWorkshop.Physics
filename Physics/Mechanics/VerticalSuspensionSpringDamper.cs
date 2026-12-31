namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>
/// Evaluates a bounded, one-dimensional compression-only vertical suspension element.
/// It reports a support force from an achieved compression and compression velocity;
/// it does not integrate a body, resolve a hard-stop impact, or solve a bogie.
/// </summary>
public static class VerticalSuspensionSpringDamper
{
    /// <summary>Immutable suspension parameters; travel values are positive magnitudes in metres.</summary>
    public sealed record Definition(
        string ElementId,
        double PreloadNewtons,
        double StiffnessNewtonsPerMetre,
        double DampingNewtonSecondsPerMetre,
        double MinimumCompressionMetres,
        double MaximumCompressionMetres)
    {
        /// <summary>
        /// Validates the element identity, non-negative finite force coefficients,
        /// and finite ordered compression travel limits.
        /// </summary>
        /// <exception cref="ArgumentException">The element identity is missing.</exception>
        /// <exception cref="ArgumentOutOfRangeException">A coefficient or travel limit is invalid.</exception>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(ElementId))
                throw new ArgumentException("Element identity is required.", nameof(ElementId));
            NonNegativeFinite(PreloadNewtons, nameof(PreloadNewtons));
            NonNegativeFinite(StiffnessNewtonsPerMetre, nameof(StiffnessNewtonsPerMetre));
            NonNegativeFinite(DampingNewtonSecondsPerMetre, nameof(DampingNewtonSecondsPerMetre));
            NonNegativeFinite(MinimumCompressionMetres, nameof(MinimumCompressionMetres));
            if (!double.IsFinite(MaximumCompressionMetres) || MaximumCompressionMetres <= MinimumCompressionMetres)
                throw new ArgumentOutOfRangeException(nameof(MaximumCompressionMetres), "Maximum compression must be finite and greater than minimum compression.");
        }
    }

    /// <summary>Force evaluation at one achieved suspension sample.</summary>
    public sealed record Result(
        string ElementId,
        double RequestedCompressionMetres,
        double AppliedCompressionMetres,
        double CompressionVelocityMetresPerSecond,
        double SpringForceNewtons,
        double DamperForceNewtons,
        double SupportForceNewtons,
        bool AtMinimumTravel,
        bool AtMaximumTravel,
        bool SupportUnloaded);

    /// <summary>
    /// Evaluates F = max(0, preload + k*x + c*v), with positive velocity meaning
    /// increasing compression. Compression is clamped to declared travel. The
    /// clamp reports a travel-limit state but deliberately does not invent a
    /// hard-stop force or impulse.
    /// </summary>
    public static Result Evaluate(
        Definition definition,
        double compressionMetres,
        double compressionVelocityMetresPerSecond)
    {
        ArgumentNullException.ThrowIfNull(definition);
        definition.Validate();
        if (!double.IsFinite(compressionMetres))
            throw new ArgumentOutOfRangeException(nameof(compressionMetres), "Compression must be finite.");
        if (!double.IsFinite(compressionVelocityMetresPerSecond))
            throw new ArgumentOutOfRangeException(nameof(compressionVelocityMetresPerSecond), "Compression velocity must be finite.");

        var applied = Math.Clamp(compressionMetres, definition.MinimumCompressionMetres, definition.MaximumCompressionMetres);
        var spring = definition.PreloadNewtons + (definition.StiffnessNewtonsPerMetre * applied);
        var damper = definition.DampingNewtonSecondsPerMetre * compressionVelocityMetresPerSecond;
        var raw = spring + damper;
        if (!double.IsFinite(applied) || !double.IsFinite(spring) || !double.IsFinite(damper) || !double.IsFinite(raw))
            throw new OverflowException("Suspension force evaluation produced a value outside finite double range.");

        var support = Math.Max(0d, raw);
        return new Result(
            definition.ElementId,
            compressionMetres,
            applied,
            compressionVelocityMetresPerSecond,
            spring,
            damper,
            support,
            applied <= definition.MinimumCompressionMetres,
            applied >= definition.MaximumCompressionMetres,
            support == 0d);
    }

    private static void NonNegativeFinite(double value, string name)
    {
        if (!double.IsFinite(value) || value < 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be finite and non-negative.");
    }
}