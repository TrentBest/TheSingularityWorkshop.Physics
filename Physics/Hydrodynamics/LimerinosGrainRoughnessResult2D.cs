using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Hydrodynamics;

/// <summary>Explicit caller declaration of the field conditions required by the Limerinos grain-roughness relation.</summary>
/// <remarks>
/// The original relation is limited to high in-bank flow in straight gravel-bed reaches with little
/// vegetation and small bed-material transport. Froude number must be subcritical. These declarations
/// are caller-supplied evidence, not conditions inferred from a 2D depth-averaged snapshot.
/// </remarks>
public sealed class LimerinosApplicability2D
{
    /// <summary>Creates an explicit applicability declaration for one hydraulic observation.</summary>
    public LimerinosApplicability2D(
        double froudeNumber,
        bool highInBankFlow,
        bool straightReach,
        bool gravelBed,
        bool negligibleVegetation,
        bool smallBedMaterialTransport,
        string evidenceReference)
    {
        if (!double.IsFinite(froudeNumber) || froudeNumber < 0d || froudeNumber >= 1d)
            throw new ArgumentOutOfRangeException(nameof(froudeNumber), "The Limerinos relation is restricted here to subcritical flow (Fr < 1).");
        if (!highInBankFlow || !straightReach || !gravelBed || !negligibleVegetation || !smallBedMaterialTransport)
            throw new ArgumentException("The declared reach must be high in-bank, straight, gravel-bed, minimally vegetated, and have small bed-material transport.");
        if (string.IsNullOrWhiteSpace(evidenceReference))
            throw new ArgumentException("An evidence reference for the reach applicability declaration is required.", nameof(evidenceReference));

        FroudeNumber = froudeNumber;
        EvidenceReference = evidenceReference;
    }

    /// <summary>Gets the caller-declared subcritical Froude number.</summary>
    public double FroudeNumber { get; }
    /// <summary>Gets the caller's evidence reference for the reach conditions.</summary>
    public string EvidenceReference { get; }
}

/// <summary>One bounded Limerinos grain-roughness calculation and its Darcy-Weisbach conversion.</summary>
/// <remarks>
/// The SI Limerinos relation estimates a grain-related Manning n from hydraulic radius and D84.
/// The resulting n is converted to a Darcy-Weisbach factor using f = 8 g n² / R^(1/3).
/// This estimates bed-grain resistance only; it excludes vegetation, channel irregularity,
/// meandering, obstructions, bedforms, and other form drag.
/// </remarks>
public sealed class LimerinosGrainRoughnessResult2D
{
    /// <summary>Stable schema identity for this calculation.</summary>
    public const string SchemaId = "physics.hydrodynamics.limerinos-grain-roughness-2d.v1";

    private LimerinosGrainRoughnessResult2D(
        double hydraulicRadiusMeters,
        MaterialPropertyEvidence d84,
        LimerinosApplicability2D applicability,
        double manningN,
        double darcyFactor)
    {
        HydraulicRadiusMeters = hydraulicRadiusMeters;
        D84 = d84;
        Applicability = applicability;
        ManningN = new MaterialPropertyEvidence(manningN, "s/m^(1/3)",
            $"USGS-WSP-1898B; D84:{d84.EvidenceReference}; applicability:{applicability.EvidenceReference}",
            MaterialEvidenceKind.PublishedReference);
        DarcyFrictionFactor = new MaterialPropertyEvidence(darcyFactor, "1",
            $"USGS-WSP-1898B; converted with f=8*g*n^2/R^(1/3); D84:{d84.EvidenceReference}; applicability:{applicability.EvidenceReference}",
            MaterialEvidenceKind.PublishedReference);
    }

    /// <summary>Gets the stable schema identity.</summary>
    public string Schema => SchemaId;
    /// <summary>Gets the supplied hydraulic radius in metres.</summary>
    public double HydraulicRadiusMeters { get; }
    /// <summary>Gets the evidence-bearing intermediate diameter D84 in metres.</summary>
    public MaterialPropertyEvidence D84 { get; }
    /// <summary>Gets the explicit caller declaration of empirical applicability.</summary>
    public LimerinosApplicability2D Applicability { get; }
    /// <summary>Gets the calculated grain-related Manning coefficient in s/m^(1/3).</summary>
    public MaterialPropertyEvidence ManningN { get; }
    /// <summary>Gets the dimensionless Darcy-Weisbach factor converted from Manning n.</summary>
    public MaterialPropertyEvidence DarcyFrictionFactor { get; }

    /// <summary>Calculates Limerinos grain roughness within the published data and applicability bounds.</summary>
    /// <param name="hydraulicRadiusMeters">Hydraulic radius in the published 0.3048–1.8288 m data range.</param>
    /// <param name="d84">Evidence-bearing intermediate particle diameter D84 in the published 0.0015–0.25 m range.</param>
    /// <param name="applicability">Caller evidence that the straight gravel-bed reach satisfies the method's conditions.</param>
    /// <param name="gravityMetersPerSecondSquared">Local gravitational acceleration in m/s².</param>
    public static LimerinosGrainRoughnessResult2D Calculate(
        double hydraulicRadiusMeters,
        MaterialPropertyEvidence d84,
        LimerinosApplicability2D applicability,
        double gravityMetersPerSecondSquared = 9.80665d)
    {
        ArgumentNullException.ThrowIfNull(applicability);
        if (!double.IsFinite(hydraulicRadiusMeters) || hydraulicRadiusMeters < 0.3048d || hydraulicRadiusMeters > 1.8288d)
            throw new ArgumentOutOfRangeException(nameof(hydraulicRadiusMeters), "Hydraulic radius must remain within the reported 1–6 ft data range.");
        if (!string.Equals(d84.Unit, "m", StringComparison.Ordinal) || d84.Value < 0.0015d || d84.Value > 0.25d)
            throw new ArgumentOutOfRangeException(nameof(d84), "D84 must be expressed in metres and remain within the reported 1.5–250 mm data range.");
        if (!double.IsFinite(gravityMetersPerSecondSquared) || gravityMetersPerSecondSquared <= 0d)
            throw new ArgumentOutOfRangeException(nameof(gravityMetersPerSecondSquared));

        // Limerinos SI form: n = 0.0926 * 1.219 * R^(1/6) / (1.16 + 2 log10(R/D84)).
        var relativeSmoothness = hydraulicRadiusMeters / d84.Value;
        var denominator = 1.16d + (2d * Math.Log10(relativeSmoothness));
        if (!double.IsFinite(denominator) || denominator <= 0d)
            throw new ArgumentOutOfRangeException(nameof(d84), "The Limerinos relation is undefined for this relative smoothness.");
        var manningN = (0.0926d * 1.219d * Math.Pow(hydraulicRadiusMeters, 1d / 6d)) / denominator;
        var darcyFactor = (8d * gravityMetersPerSecondSquared * manningN * manningN)
            / Math.Pow(hydraulicRadiusMeters, 1d / 3d);
        if (!double.IsFinite(manningN) || manningN <= 0d || !double.IsFinite(darcyFactor) || darcyFactor <= 0d)
            throw new ArithmeticException("Limerinos grain-roughness calculation produced a non-finite or non-positive result.");

        return new LimerinosGrainRoughnessResult2D(
            hydraulicRadiusMeters, d84, applicability, manningN, darcyFactor);
    }
}
