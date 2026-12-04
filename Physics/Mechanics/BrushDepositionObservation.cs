using TheSingularityWorkshop.Physics.Materials;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>
/// A deterministic, mass-accounted observation of material transferred from a brush
/// onto a substrate at one logical simulation step.
/// </summary>
/// <remarks>
/// This is an accounting and interchange contract, not a transfer constitutive law.
/// It records a transfer already determined by a caller's supported contact/transfer
/// model. The brush inventory is represented as total wet mixture mass in kilograms;
/// the mixture must use mass fractions so constituent deposited masses can be derived
/// without inventing a conversion from mole or volume fractions. Location is in metres
/// in the explicitly named substrate-local 2D frame. No spreading, film thickness,
/// absorption, evaporation, or drying is inferred.
/// </remarks>
public sealed class BrushDepositionObservation
{
    /// <summary>Stable identity of this deposition observation, assigned by the producer.</summary>
    public string DepositionId { get; }
    /// <summary>Stable identity of the brush or applicator.</summary>
    public string BrushId { get; }
    /// <summary>Stable identity of the contact event that produced this transfer.</summary>
    public string ContactId { get; }
    /// <summary>Stable identity of the receiving substrate.</summary>
    public string SubstrateId { get; }
    /// <summary>Versioned, mass-fraction material composition transferred in this event.</summary>
    public MaterialMixtureDefinition Material { get; }
    /// <summary>Substrate-local coordinate frame; its owner defines origin, axes, and metre convention.</summary>
    public CoordinateFrame2d SubstrateFrame { get; }
    /// <summary>Substrate-local deposition location in metres.</summary>
    public Vector2d PositionMeters { get; }
    /// <summary>Brush-carried wet material mass immediately before transfer, in kilograms.</summary>
    public double BrushMassBeforeKilograms { get; }
    /// <summary>Brush-carried wet material mass immediately after transfer, in kilograms.</summary>
    public double BrushMassAfterKilograms { get; }
    /// <summary>Transferred wet mixture mass, derived as before minus after, in kilograms.</summary>
    public double DepositedMassKilograms { get; }
    /// <summary>Zero-based logical simulation step.</summary>
    public long StepIndex { get; }
    /// <summary>Elapsed logical simulation time in seconds.</summary>
    public double ElapsedTimeSeconds { get; }
    /// <summary>Producer model identity.</summary>
    public string ModelId { get; }
    /// <summary>Producer model version.</summary>
    public string ModelVersion { get; }
    /// <summary>Evidence classification for the transfer amount and its producer model.</summary>
    public PropertyEvidenceStatus EvidenceStatus { get; }
    /// <summary>Source identity/version and validity conditions for the transfer model.</summary>
    public string SourceId { get; }
    /// <summary>Source revision or dataset version.</summary>
    public string SourceVersion { get; }
    /// <summary>Declared conditions and validity boundary of the transfer result.</summary>
    public string ValidConditions { get; }

    /// <summary>
    /// Creates a validated deposition observation. Deposited mass is calculated from
    /// the brush inventory difference; no separate, potentially contradictory amount
    /// is accepted.
    /// </summary>
    public BrushDepositionObservation(
        string depositionId,
        string brushId,
        string contactId,
        string substrateId,
        MaterialMixtureDefinition material,
        CoordinateFrame2d substrateFrame,
        Vector2d positionMeters,
        double brushMassBeforeKilograms,
        double brushMassAfterKilograms,
        long stepIndex,
        double elapsedTimeSeconds,
        string modelId,
        string modelVersion,
        PropertyEvidenceStatus evidenceStatus,
        string sourceId,
        string sourceVersion,
        string validConditions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(depositionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(brushId);
        ArgumentException.ThrowIfNullOrWhiteSpace(contactId);
        ArgumentException.ThrowIfNullOrWhiteSpace(substrateId);
        ArgumentNullException.ThrowIfNull(material);
        if (string.IsNullOrWhiteSpace(substrateFrame.Id))
            throw new ArgumentException("A substrate-local coordinate frame is required.", nameof(substrateFrame));
        if (material.FractionBasis != MaterialCompositionFractionBasis.Mass)
            throw new ArgumentException("Deposition mass accounting requires a material mixture declared with mass fractions.", nameof(material));
        if (!double.IsFinite(brushMassBeforeKilograms) || brushMassBeforeKilograms <= 0d)
            throw new ArgumentOutOfRangeException(nameof(brushMassBeforeKilograms), "Pre-transfer brush mass must be positive and finite.");
        if (!double.IsFinite(brushMassAfterKilograms) || brushMassAfterKilograms < 0d ||
            brushMassAfterKilograms >= brushMassBeforeKilograms)
            throw new ArgumentOutOfRangeException(nameof(brushMassAfterKilograms), "Post-transfer brush mass must be finite, non-negative, and less than pre-transfer mass.");
        if (stepIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(stepIndex));
        if (!double.IsFinite(elapsedTimeSeconds) || elapsedTimeSeconds < 0d)
            throw new ArgumentOutOfRangeException(nameof(elapsedTimeSeconds));
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelVersion);
        if (!Enum.IsDefined(evidenceStatus))
            throw new ArgumentOutOfRangeException(nameof(evidenceStatus));
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(validConditions);

        var depositedMass = brushMassBeforeKilograms - brushMassAfterKilograms;
        if (!double.IsFinite(depositedMass) || depositedMass <= 0d)
            throw new OverflowException("The deposited mass must be representable as a positive finite value.");

        DepositionId = depositionId;
        BrushId = brushId;
        ContactId = contactId;
        SubstrateId = substrateId;
        Material = material;
        SubstrateFrame = substrateFrame;
        PositionMeters = positionMeters;
        BrushMassBeforeKilograms = brushMassBeforeKilograms;
        BrushMassAfterKilograms = brushMassAfterKilograms;
        DepositedMassKilograms = depositedMass;
        StepIndex = stepIndex;
        ElapsedTimeSeconds = elapsedTimeSeconds;
        ModelId = modelId;
        ModelVersion = modelVersion;
        EvidenceStatus = evidenceStatus;
        SourceId = sourceId;
        SourceVersion = sourceVersion;
        ValidConditions = validConditions;
    }

    /// <summary>
    /// Returns deposited constituent masses in the mixture's canonical constituent
    /// order. Each amount is deposited wet-mixture mass multiplied by its declared
    /// mass fraction; no constituent density or volume is inferred.
    /// </summary>
    public IReadOnlyList<DepositedConstituentMass> GetConstituentMasses()
    {
        var result = Material.Constituents
            .Select(constituent => new DepositedConstituentMass(
                constituent.MaterialId,
                constituent.Role,
                DepositedMassKilograms * constituent.Fraction))
            .ToArray();

        var sum = result.Sum(item => item.MassKilograms);
        var tolerance = Math.Max(1e-15d, DepositedMassKilograms * MaterialMixtureDefinition.FractionSumTolerance);
        if (!double.IsFinite(sum) || Math.Abs(sum - DepositedMassKilograms) > tolerance)
            throw new ArithmeticException("Deposited constituent masses do not conserve the declared wet-mixture mass.");

        return Array.AsReadOnly(result);
    }
}

/// <summary>A constituent's portion of one deposited wet-mixture mass.</summary>
/// <param name="MaterialId">Stable constituent material identity.</param>
/// <param name="Role">Declared role in the mixture.</param>
/// <param name="MassKilograms">Derived deposited constituent mass in kilograms.</param>
public sealed record DepositedConstituentMass(
    string MaterialId,
    MaterialConstituentRole Role,
    double MassKilograms);
