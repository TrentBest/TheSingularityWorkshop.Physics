using TheSingularityWorkshop.Physics.Materials;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>
/// Derives reduced-order section properties for a nominally circular filament.
/// </summary>
/// <remarks>
/// The circular-section assumption is explicit and is not suitable for hollow,
/// oval, grooved, tapered, or otherwise non-circular filament geometry. Diameter
/// tolerance is propagated through area moment and flexural rigidity; modulus
/// uncertainty is not inferred. The supplied tensile modulus is treated as a
/// linear-elastic approximation, not a measured cantilever modulus.
/// </remarks>
public static class CircularBristleSection
{
    /// <summary>Identity of the analytical section-property calculation.</summary>
    public const string CalculationId = "circular-bristle-section.euler-bernoulli.v1";

    /// <summary>Input geometry and evidence for one circular-section approximation.</summary>
    public sealed record Definition(
        string MaterialId,
        double NominalDiameterMeters,
        double DiameterToleranceFraction,
        MaterialPropertyDefinition TensileModulus,
        string GeometrySourceId,
        string GeometrySourceVersion,
        string GeometryValidConditions)
    {
        /// <summary>Validates dimensions, matching material identity, and both evidence records.</summary>
        public void Validate()
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(MaterialId);
            if (!double.IsFinite(NominalDiameterMeters) || NominalDiameterMeters <= 0d)
                throw new ArgumentOutOfRangeException(nameof(NominalDiameterMeters),
                    "Nominal diameter must be positive and finite.");
            if (!double.IsFinite(DiameterToleranceFraction) ||
                DiameterToleranceFraction < 0d || DiameterToleranceFraction >= 1d)
                throw new ArgumentOutOfRangeException(nameof(DiameterToleranceFraction),
                    "Diameter tolerance must be finite and in the range [0, 1).");

            ArgumentNullException.ThrowIfNull(TensileModulus);
            TensileModulus.EnsureValid();
            if (!string.Equals(TensileModulus.MaterialId, MaterialId, StringComparison.Ordinal))
                throw new ArgumentException("Geometry and tensile-modulus evidence must identify the same material.",
                    nameof(TensileModulus));
            if (!string.Equals(TensileModulus.PropertyId, "tensile-modulus", StringComparison.Ordinal))
                throw new ArgumentException("The supplied material property must be tensile-modulus.",
                    nameof(TensileModulus));
            if (!string.Equals(TensileModulus.Unit, "Pa", StringComparison.Ordinal) ||
                TensileModulus.Value <= 0d)
                throw new ArgumentException("Tensile modulus must be a positive value expressed in Pa.",
                    nameof(TensileModulus));

            ArgumentException.ThrowIfNullOrWhiteSpace(GeometrySourceId);
            ArgumentException.ThrowIfNullOrWhiteSpace(GeometrySourceVersion);
            ArgumentException.ThrowIfNullOrWhiteSpace(GeometryValidConditions);
        }
    }

    /// <summary>
    /// Nominal section properties and the arithmetic tolerance envelope induced by
    /// the declared diameter tolerance. The envelope is not a guaranteed bound for
    /// every individual filament when the source specifies an average-diameter tolerance.
    /// </summary>
    public sealed record Result(
        string MaterialId,
        double NominalDiameterMeters,
        double MinimumDiameterMeters,
        double MaximumDiameterMeters,
        double CrossSectionAreaSquareMeters,
        double SecondMomentOfAreaMetersToFourth,
        double MinimumSecondMomentOfAreaMetersToFourth,
        double MaximumSecondMomentOfAreaMetersToFourth,
        double TensileModulusPascals,
        double FlexuralRigidityNewtonMetersSquared,
        double MinimumFlexuralRigidityNewtonMetersSquared,
        double MaximumFlexuralRigidityNewtonMetersSquared,
        PropertyEvidenceStatus ModulusEvidenceStatus,
        PropertyEvidenceStatus DerivedFlexuralRigidityEvidenceStatus,
        string ModulusSourceId,
        string ModulusSourceVersion,
        string GeometrySourceId,
        string GeometrySourceVersion,
        string ValidConditions,
        string CalculationId);

    /// <summary>
    /// Evaluates I = πd⁴/64 and EI for a circular section, propagating the declared
    /// diameter tolerance while holding the supplied tensile modulus fixed.
    /// </summary>
    public static Result Evaluate(Definition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        definition.Validate();

        var minimumDiameter = definition.NominalDiameterMeters *
            (1d - definition.DiameterToleranceFraction);
        var maximumDiameter = definition.NominalDiameterMeters *
            (1d + definition.DiameterToleranceFraction);

        var nominalI = SecondMoment(definition.NominalDiameterMeters);
        var minimumI = SecondMoment(minimumDiameter);
        var maximumI = SecondMoment(maximumDiameter);
        var area = (Math.PI * definition.NominalDiameterMeters *
            definition.NominalDiameterMeters) / 4d;
        var modulus = definition.TensileModulus.Value;
        var nominalEi = modulus * nominalI;
        var minimumEi = modulus * minimumI;
        var maximumEi = modulus * maximumI;

        if (!double.IsFinite(minimumDiameter) ||
            minimumDiameter <= 0d ||
            !double.IsFinite(maximumDiameter) ||
            maximumDiameter <= 0d ||
            !double.IsFinite(area) ||
            area <= 0d ||
            !double.IsFinite(nominalI) ||
            nominalI <= 0d ||
            !double.IsFinite(minimumI) ||
            minimumI <= 0d ||
            !double.IsFinite(maximumI) ||
            maximumI <= 0d ||
            !double.IsFinite(nominalEi) ||
            nominalEi <= 0d ||
            !double.IsFinite(minimumEi) ||
            minimumEi <= 0d ||
            !double.IsFinite(maximumEi) ||
            maximumEi <= 0d)
            throw new OverflowException("Circular bristle section properties exceeded the representable positive numeric range.");

        return new Result(
            definition.MaterialId,
            definition.NominalDiameterMeters,
            minimumDiameter,
            maximumDiameter,
            area,
            nominalI,
            minimumI,
            maximumI,
            modulus,
            nominalEi,
            minimumEi,
            maximumEi,
            definition.TensileModulus.EvidenceStatus,
            PropertyEvidenceStatus.Estimated,
            definition.TensileModulus.SourceId,
            definition.TensileModulus.SourceVersion,
            definition.GeometrySourceId,
            definition.GeometrySourceVersion,
            $"{definition.TensileModulus.ValidConditions}; {definition.GeometryValidConditions}",
            CalculationId);
    }

    private static double SecondMoment(double diameter)
    {
        var diameterSquared = diameter * diameter;
        return (Math.PI * diameterSquared * diameterSquared) / 64d;
    }
}
