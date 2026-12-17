using System.Collections.ObjectModel;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Dynamics;

namespace TheSingularityWorkshop.Physics.World;

/// <summary>
/// Explicit friction evidence assigned to one stable unordered pair of sphere bodies.
/// </summary>
/// <remarks>
/// No material-combination rule is inferred. A caller must provide the complete
/// provenance-bearing friction profile for each contact pair that should use
/// friction. Body-pair identities are canonicalized with ordinal string ordering.
/// </remarks>
public sealed record CpuWorldContactMaterialAssignment
{
    /// <summary>Gets the stable contact identity used by the world stepper.</summary>
    public string ContactId { get; }

    /// <summary>Gets the explicitly supplied, provenance-bearing friction profile.</summary>
    public ContactFrictionDefinition Friction { get; }

    /// <summary>Creates an assignment for one unordered pair of distinct body identities.</summary>
    public CpuWorldContactMaterialAssignment(
        string bodyAId,
        string bodyBId,
        ContactFrictionDefinition friction)
    {
        if (string.IsNullOrWhiteSpace(bodyAId))
            throw new ArgumentException("A stable body A identity is required.", nameof(bodyAId));
        if (string.IsNullOrWhiteSpace(bodyBId))
            throw new ArgumentException("A stable body B identity is required.", nameof(bodyBId));
        if (string.Equals(bodyAId, bodyBId, StringComparison.Ordinal))
            throw new ArgumentException("A contact material assignment requires two distinct bodies.");
        Friction = friction ?? throw new ArgumentNullException(nameof(friction));
        ContactId = CreateContactId(bodyAId, bodyBId);
    }

    /// <summary>Creates the canonical identity for an unordered pair of distinct bodies.</summary>
    public static string CreateContactId(string bodyAId, string bodyBId)
    {
        if (string.IsNullOrWhiteSpace(bodyAId))
            throw new ArgumentException("A stable body A identity is required.", nameof(bodyAId));
        if (string.IsNullOrWhiteSpace(bodyBId))
            throw new ArgumentException("A stable body B identity is required.", nameof(bodyBId));
        if (string.Equals(bodyAId, bodyBId, StringComparison.Ordinal))
            throw new ArgumentException("A contact requires two distinct body identities.");

        var first = string.CompareOrdinal(bodyAId, bodyBId) <= 0 ? bodyAId : bodyBId;
        var second = string.CompareOrdinal(bodyAId, bodyBId) <= 0 ? bodyBId : bodyAId;
        return $"{first.Length}:{first}{second.Length}:{second}";
    }
}

/// <summary>
/// Immutable explicit mapping from unordered body pairs to friction evidence.
/// </summary>
/// <remarks>
/// Missing assignments are not silently defaulted. The consuming friction-enabled
/// step must reject an active contact without an assignment. Extra assignments may
/// be present for pairs that do not contact during a particular step.
/// </remarks>
public sealed class CpuWorldContactMaterialPolicy
{
    private readonly IReadOnlyDictionary<string, ContactFrictionDefinition> _assignments;

    /// <summary>Gets the immutable pair-to-friction mapping.</summary>
    public IReadOnlyDictionary<string, ContactFrictionDefinition> Assignments => _assignments;

    /// <summary>Creates a policy with at most one explicit profile per unordered body pair.</summary>
    public CpuWorldContactMaterialPolicy(IEnumerable<CpuWorldContactMaterialAssignment> assignments)
    {
        ArgumentNullException.ThrowIfNull(assignments);
        var map = new Dictionary<string, ContactFrictionDefinition>(StringComparer.Ordinal);
        foreach (var assignment in assignments)
        {
            if (assignment is null)
                throw new ArgumentException("Material assignments cannot contain null entries.", nameof(assignments));
            if (!map.TryAdd(assignment.ContactId, assignment.Friction))
                throw new ArgumentException(
                    $"Duplicate friction assignment for contact '{assignment.ContactId}'.",
                    nameof(assignments));
        }

        _assignments = new ReadOnlyDictionary<string, ContactFrictionDefinition>(map);
    }

    /// <summary>Attempts to retrieve explicit friction evidence for an unordered body pair.</summary>
    public bool TryGetFriction(
        string bodyAId,
        string bodyBId,
        out ContactFrictionDefinition? friction)
    {
        var contactId = CpuWorldContactMaterialAssignment.CreateContactId(bodyAId, bodyBId);
        var found = _assignments.TryGetValue(contactId, out var value);
        friction = value;
        return found;
    }
}

/// <summary>Named inertia assumptions for the sphere-only CPU world model.</summary>
public static class CpuWorldSphereInertia
{
    /// <summary>
    /// Creates isotropic body-frame inertia for a homogeneous solid sphere:
    /// Ixx = Iyy = Izz = 2/5 m r².
    /// </summary>
    /// <remarks>
    /// This assumption is not valid for hollow shells, layered spheres, or arbitrary
    /// mass distributions. Callers needing those models must supply a separately
    /// justified inertia tensor to a compatible mechanics API.
    /// </remarks>
    public static DiagonalInertia HomogeneousSolidSphere(double massKilograms, double radiusMetres)
    {
        if (!double.IsFinite(massKilograms) || massKilograms <= 0d)
            throw new ArgumentOutOfRangeException(nameof(massKilograms), "Mass must be finite and positive.");
        if (!double.IsFinite(radiusMetres) || radiusMetres <= 0d)
            throw new ArgumentOutOfRangeException(nameof(radiusMetres), "Radius must be finite and positive.");

        var moment = 0.4d * massKilograms * radiusMetres * radiusMetres;
        if (!double.IsFinite(moment) || moment <= 0d)
            throw new ArithmeticException("The solid-sphere inertia is outside the finite positive numeric range.");

        return new DiagonalInertia(moment, moment, moment);
    }
}
