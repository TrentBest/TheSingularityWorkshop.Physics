using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Materials;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Collision;

/// <summary>
/// A provenance-bearing pair of static and dynamic Coulomb friction coefficients
/// for one declared material.
/// </summary>
/// <remarks>
/// Coefficients are dimensionless and are not inferred from composition. Both
/// property records must identify the same material and explicitly state their
/// source, evidence class, validity domain, and conditions.
/// </remarks>
public sealed class ContactFrictionDefinition
{
    /// <summary>Stable property identity required for the static coefficient.</summary>
    public const string StaticCoefficientPropertyId = "coefficient-of-static-friction";
    /// <summary>Stable property identity required for the dynamic coefficient.</summary>
    public const string DynamicCoefficientPropertyId = "coefficient-of-dynamic-friction";

    /// <summary>Provenance-bearing static friction coefficient definition.</summary>
    public MaterialPropertyDefinition StaticCoefficient { get; }
    /// <summary>Provenance-bearing dynamic friction coefficient definition.</summary>
    public MaterialPropertyDefinition DynamicCoefficient { get; }
    /// <summary>Stable material identity shared by both coefficient definitions.</summary>
    public string MaterialId => StaticCoefficient.MaterialId;

    /// <summary>Creates a validated pair of static and dynamic Coulomb coefficients.</summary>
    /// <param name="staticCoefficient">Static coefficient and its source/validity evidence.</param>
    /// <param name="dynamicCoefficient">Dynamic coefficient and its source/validity evidence.</param>
    public ContactFrictionDefinition(
        MaterialPropertyDefinition staticCoefficient,
        MaterialPropertyDefinition dynamicCoefficient)
    {
        ArgumentNullException.ThrowIfNull(staticCoefficient);
        ArgumentNullException.ThrowIfNull(dynamicCoefficient);
        ValidateCoefficient(staticCoefficient, StaticCoefficientPropertyId, nameof(staticCoefficient));
        ValidateCoefficient(dynamicCoefficient, DynamicCoefficientPropertyId, nameof(dynamicCoefficient));

        if (!string.Equals(staticCoefficient.MaterialId, dynamicCoefficient.MaterialId, StringComparison.Ordinal))
            throw new ArgumentException("Static and dynamic friction properties must identify the same material.");
        if (dynamicCoefficient.Value > staticCoefficient.Value)
            throw new ArgumentException("This Coulomb friction profile requires the dynamic coefficient to be no greater than the static coefficient.", nameof(dynamicCoefficient));

        StaticCoefficient = staticCoefficient;
        DynamicCoefficient = dynamicCoefficient;
    }

    private static void ValidateCoefficient(
        MaterialPropertyDefinition property,
        string expectedPropertyId,
        string parameterName)
    {
        property.EnsureValid();
        if (!string.Equals(property.PropertyId, expectedPropertyId, StringComparison.Ordinal))
            throw new ArgumentException($"Expected property identity '{expectedPropertyId}'.", parameterName);
        if (!string.Equals(property.Unit, "1", StringComparison.Ordinal))
            throw new ArgumentException("Friction coefficients must use the dimensionless unit '1'.", parameterName);
        if (property.Value < 0d || property.ValidMinimum < 0d ||
            property.Value < property.ValidMinimum || property.Value > property.ValidMaximum)
            throw new ArgumentOutOfRangeException(parameterName, "Friction coefficient and validity bounds must be non-negative, and the value must lie within its declared range.");
    }
}

