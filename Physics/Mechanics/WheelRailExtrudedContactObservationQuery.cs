using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>Outcome of converting an explicit extruded wheel/rail side-face witness into contact evidence.</summary>
public enum WheelRailExtrudedContactObservationStatus
{
    /// <summary>The selected geometric features did not establish a valid side-face witness.</summary>
    GeometryUnavailable,
    /// <summary>A world-frame contact observation was constructed from the witness and matched body snapshots.</summary>
    Valid
}

/// <summary>Geometric evidence and, when valid, its corresponding rigid-body contact observation.</summary>
/// <param name="Status">The conversion outcome.</param>
/// <param name="Geometry">The underlying selected-feature geometry evidence.</param>
/// <param name="Contact">The world-frame contact observation, or null when geometry was unavailable.</param>
public sealed record WheelRailExtrudedContactObservationResult(
    WheelRailExtrudedContactObservationStatus Status,
    WheelRailExtrudedMaterialContactNormalResult Geometry,
    ContactObservation? Contact);

/// <summary>
/// Converts a caller-selected constant-prism wheel/rail side-face witness into the existing contact-observation contract.
/// </summary>
/// <remarks>
/// The cross-section uses X=lateral and Y=vertical; <see cref="TrackLocalFrame"/> uses
/// local X=tangent, Y=normal, Z=binormal. Therefore the contact point maps to
/// (longitudinal station, vertical, lateral), and the cross-section normal maps to
/// (0, vertical component, lateral component). Body A is the wheel and body B is the rail.
/// Both supplied body snapshots must share one logical step and elapsed time. The caller
/// must ensure that the supplied prisms represent those same bodies at that sample;
/// this adapter does not register geometry against body poses or verify shape ownership.
/// The observation reports zero signed separation because the geometry query establishes
/// boundary touching. Relative contact-point velocity is recomputed from each body's
/// linear and angular velocity. This is an observation adapter only: it does not calculate
/// penetration, normal load, force, friction, support, or derailment, and it does not
/// transform or advance either body state.
/// </remarks>
public static class WheelRailExtrudedContactObservationQuery
{
    /// <summary>Builds one world-frame observation from explicitly selected side-face features and achieved body states.</summary>
    public static WheelRailExtrudedContactObservationResult Evaluate(
        string contactId,
        WheelRailExtrudedMaterialRegion3D wheel,
        int wheelEdgeIndex,
        WheelRailExtrudedMaterialRegion3D rail,
        int railEdgeIndex,
        Vector2d crossSectionContactPoint,
        double longitudinalStationMetres,
        TrackLocalFrame trackFrame,
        RigidBodyState wheelBody,
        RigidBodyState railBody)
    {
        if (string.IsNullOrWhiteSpace(contactId))
            throw new ArgumentException("A stable contact identity is required.", nameof(contactId));
        ArgumentNullException.ThrowIfNull(wheel);
        ArgumentNullException.ThrowIfNull(rail);
        ArgumentNullException.ThrowIfNull(trackFrame);
        ValidateBody(wheelBody, nameof(wheelBody));
        ValidateBody(railBody, nameof(railBody));
        if (string.Equals(wheelBody.BodyId, railBody.BodyId, StringComparison.Ordinal))
            throw new ArgumentException("Wheel and rail must have distinct body identities.", nameof(railBody));
        if (wheelBody.StepIndex != railBody.StepIndex ||
            wheelBody.ElapsedTime != railBody.ElapsedTime)
            throw new ArgumentException("Wheel and rail body snapshots must share the same logical step and elapsed time.");

        var geometry = WheelRailExtrudedMaterialContactNormalQuery.Evaluate(
            wheel, wheelEdgeIndex, rail, railEdgeIndex,
            crossSectionContactPoint, longitudinalStationMetres);
        if (geometry.Status != WheelRailExtrudedMaterialContactNormalStatus.Valid ||
            geometry.WheelToRailCrossSectionDirection is not { } crossSectionNormal)
            return new(WheelRailExtrudedContactObservationStatus.GeometryUnavailable, geometry, null);

        // WheelRailClosedMaterialRegion2D stores X=lateral and Y=vertical.
        var localPoint = new Vector3d(
            longitudinalStationMetres,
            crossSectionContactPoint.Y,
            crossSectionContactPoint.X);
        var worldPoint = trackFrame.ToWorldPoint(localPoint);
        var localNormal = new Vector3d(0d, crossSectionNormal.Y, crossSectionNormal.X);
        var worldNormal = trackFrame.ToWorldDirection(localNormal);
        if (!IsFinite(worldPoint) || !IsFinite(worldNormal) ||
            Math.Abs(worldNormal.Magnitude - 1d) > 1e-9d)
            throw new ArithmeticException("The track-frame contact transform produced invalid world geometry.");

        var wheelOffset = worldPoint - wheelBody.Pose.Position;
        var railOffset = worldPoint - railBody.Pose.Position;
        var wheelPointVelocity = wheelBody.LinearVelocity + wheelBody.AngularVelocity.Cross(wheelOffset);
        var railPointVelocity = railBody.LinearVelocity + railBody.AngularVelocity.Cross(railOffset);
        var relativeVelocity = railPointVelocity - wheelPointVelocity;
        if (!IsFinite(relativeVelocity))
            throw new ArithmeticException("The contact-point relative velocity is outside the finite numeric range.");

        var contact = new ContactObservation(
            contactId,
            wheelBody.BodyId,
            railBody.BodyId,
            worldPoint,
            worldNormal,
            relativeVelocity,
            0d,
            true,
            wheelBody.StepIndex,
            wheelBody.ElapsedTime);

        if (!contact.IsValid)
            throw new ArithmeticException("The transformed wheel/rail contact observation failed validation.");

        return new(WheelRailExtrudedContactObservationStatus.Valid, geometry, contact);
    }

    private static void ValidateBody(RigidBodyState body, string parameterName)
    {
        if (!body.IsValid || !IsFinite(body.LinearVelocity) || !IsFinite(body.AngularVelocity))
            throw new ArgumentException("A valid body snapshot with finite linear and angular velocity is required.", parameterName);
    }

    private static bool IsFinite(Vector3d value) =>
        double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Z);
}
