using TheSingularityWorkshop.Physics.Materials;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>
/// A reduced-order, static Euler-Bernoulli cantilever model for one effective brush bristle.
/// </summary>
/// <remarks>
/// The model represents a homogeneous, slender, linearly elastic, clamped-free beam
/// under a transverse tip load. Length is metres, flexural rigidity EI is N·m²,
/// applied force is newtons, tip deflection is metres, root moment is N·m, and
/// strain energy is joules. It assumes small deflection, no shear deformation,
/// no torsion, no distributed load, no contact along the span, and no time response.
/// It is not a filament-resolved brush, bristle bundle, fluid-coupled contact model,
/// or paint-transfer solver. The caller supplies an effective EI and its evidence.
/// </remarks>
public static class BristleCantilever
{
    /// <summary>Evidence-qualified effective properties and validity boundary for one bristle.</summary>
    public sealed record Definition(
        string BristleId,
        double LengthMeters,
        double FlexuralRigidityNewtonMetersSquared,
        double MaximumDeflectionToLengthRatio,
        PropertyEvidenceStatus EvidenceStatus,
        string SourceId,
        string SourceVersion,
        string ValidConditions)
    {
        /// <summary>Validates positive finite beam properties and explicit provenance/domain.</summary>
        public void Validate()
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(BristleId);
            if (!double.IsFinite(LengthMeters) || LengthMeters <= 0d)
                throw new ArgumentOutOfRangeException(nameof(LengthMeters), "Bristle length must be positive and finite.");
            if (!double.IsFinite(FlexuralRigidityNewtonMetersSquared) || FlexuralRigidityNewtonMetersSquared <= 0d)
                throw new ArgumentOutOfRangeException(nameof(FlexuralRigidityNewtonMetersSquared), "Flexural rigidity EI must be positive and finite.");
            if (!double.IsFinite(MaximumDeflectionToLengthRatio) || MaximumDeflectionToLengthRatio <= 0d)
                throw new ArgumentOutOfRangeException(nameof(MaximumDeflectionToLengthRatio), "The declared linear-model deflection ratio limit must be positive and finite.");
            if (!Enum.IsDefined(EvidenceStatus))
                throw new ArgumentOutOfRangeException(nameof(EvidenceStatus));
            ArgumentException.ThrowIfNullOrWhiteSpace(SourceId);
            ArgumentException.ThrowIfNullOrWhiteSpace(SourceVersion);
            ArgumentException.ThrowIfNullOrWhiteSpace(ValidConditions);
        }
    }

    /// <summary>Static response to one transverse tip load.</summary>
    public sealed record Response(
        string BristleId,
        Vector3d BristleAxisUnit,
        Vector3d TransverseTipForceNewtons,
        Vector3d TipDeflectionMeters,
        Vector3d RootBendingMomentNewtonMeters,
        double StrainEnergyJoules,
        double DeflectionToLengthRatio);

    /// <summary>
    /// Computes the linear-elastic cantilever response to a tip force.
    /// Any force component parallel to the bristle axis is excluded from bending.
    /// </summary>
    public static Response Solve(
        Definition definition,
        Vector3d bristleAxis,
        Vector3d appliedTipForceNewtons)
    {
        ArgumentNullException.ThrowIfNull(definition);
        definition.Validate();

        var axisMagnitude = bristleAxis.Magnitude;
        if (!double.IsFinite(axisMagnitude) || Math.Abs(axisMagnitude - 1d) > 1e-9d)
            throw new ArgumentException("The bristle axis must be a unit vector.", nameof(bristleAxis));

        var transverseForce = appliedTipForceNewtons -
            (bristleAxis * appliedTipForceNewtons.Dot(bristleAxis));

        var lengthSquared = definition.LengthMeters * definition.LengthMeters;
        var lengthCubed = lengthSquared * definition.LengthMeters;
        var compliance = lengthCubed / (3d * definition.FlexuralRigidityNewtonMetersSquared);
        var deflection = transverseForce * compliance;
        var deflectionMagnitude = deflection.Magnitude;
        var ratio = deflectionMagnitude / definition.LengthMeters;

        if (!double.IsFinite(lengthCubed) ||
            !double.IsFinite(compliance) ||
            !double.IsFinite(deflectionMagnitude) ||
            !double.IsFinite(ratio))
            throw new OverflowException("The cantilever response exceeded the finite numeric range.");

        if (ratio > definition.MaximumDeflectionToLengthRatio)
            throw new InvalidOperationException(
                $"The linear cantilever response ratio {ratio:G17} exceeds the declared limit {definition.MaximumDeflectionToLengthRatio:G17}.");

        var rootMoment = bristleAxis.Cross(transverseForce) * definition.LengthMeters;
        var forceMagnitude = transverseForce.Magnitude;
        var strainEnergy = (forceMagnitude * forceMagnitude * lengthCubed) /
            (6d * definition.FlexuralRigidityNewtonMetersSquared);
        if (!double.IsFinite(strainEnergy))
            throw new OverflowException("The cantilever strain energy exceeded the finite numeric range.");

        return new Response(
            definition.BristleId,
            bristleAxis,
            transverseForce,
            deflection,
            rootMoment,
            strainEnergy,
            ratio);
    }
}
