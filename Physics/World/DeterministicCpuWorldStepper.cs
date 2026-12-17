using System.Collections.ObjectModel;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.World;

/// <summary>Immutable sphere-only body model consumed by the deterministic CPU reference stepper.</summary>
public sealed record CpuWorldBodyDefinition
{
    /// <summary>Gets the stable identity shared with the paired body state.</summary>
    public string BodyId { get; }
    /// <summary>Gets the positive translational mass in kilograms.</summary>
    public double MassKilograms { get; }
    /// <summary>Gets the positive spherical collision radius in metres.</summary>
    public double SphereRadiusMetres { get; }
    /// <summary>Gets the constant world-frame acceleration used for this step.</summary>
    public Vector3d ConstantAccelerationMetresPerSecondSquared { get; }

    /// <summary>Creates a validated sphere body definition.</summary>
    public CpuWorldBodyDefinition(
        string bodyId,
        double massKilograms,
        double sphereRadiusMetres,
        Vector3d constantAccelerationMetresPerSecondSquared)
    {
        if (string.IsNullOrWhiteSpace(bodyId))
            throw new ArgumentException("A stable body identity is required.", nameof(bodyId));
        if (!double.IsFinite(massKilograms) || massKilograms <= 0d)
            throw new ArgumentOutOfRangeException(nameof(massKilograms), "Mass must be finite and positive.");
        if (!double.IsFinite(sphereRadiusMetres) || sphereRadiusMetres <= 0d)
            throw new ArgumentOutOfRangeException(nameof(sphereRadiusMetres), "Sphere radius must be finite and positive.");

        BodyId = bodyId;
        MassKilograms = massKilograms;
        SphereRadiusMetres = sphereRadiusMetres;
        ConstantAccelerationMetresPerSecondSquared = constantAccelerationMetresPerSecondSquared;
    }
}

/// <summary>A body definition paired with its immutable achieved input state.</summary>
public sealed class CpuWorldBody
{
    /// <summary>Gets the immutable sphere model definition.</summary>
    public CpuWorldBodyDefinition Definition { get; }

    /// <summary>Gets the achieved body state at the beginning of the step.</summary>
    public RigidBodyState State { get; }

    /// <summary>Pairs a sphere definition with its achieved input state.</summary>
    public CpuWorldBody(CpuWorldBodyDefinition definition, RigidBodyState state)
    {
        Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        State = state;
    }
}

/// <summary>Fixed model identity and numerical tolerances for one CPU world-step configuration.</summary>
public sealed record CpuWorldConfiguration
{
    /// <summary>Gets the stable identity of the physical model/configuration.</summary>
    public string ModelId { get; }
    /// <summary>Gets the fixed positive logical timestep in seconds.</summary>
    public double DeltaTimeSeconds { get; }
    /// <summary>Gets the frictionless normal coefficient of restitution.</summary>
    public double Restitution { get; }
    /// <summary>Gets the endpoint narrowphase contact tolerance in metres.</summary>
    public double ContactToleranceMetres { get; }
    /// <summary>Gets the penetration depth tolerated by positional stabilization.</summary>
    public double PenetrationSlopMetres { get; }
    /// <summary>Gets the fraction of penetration beyond slop requested for correction.</summary>
    public double CorrectionFraction { get; }
    /// <summary>Gets the maximum total separation correction in metres.</summary>
    public double MaximumCorrectionMetres { get; }
    /// <summary>Gets the positive iteration cap for opt-in coupled dynamic-friction solves.</summary>
    public int MaximumCoupledContactIterations { get; }

    /// <summary>Creates a validated immutable CPU world-step configuration.</summary>
    public CpuWorldConfiguration(
        string modelId,
        double deltaTimeSeconds,
        double restitution = 0d,
        double contactToleranceMetres = 0d,
        double penetrationSlopMetres = 0.001d,
        double correctionFraction = 0.8d,
        double maximumCorrectionMetres = 0.2d,
        int maximumCoupledContactIterations = 100_000)
    {
        if (string.IsNullOrWhiteSpace(modelId))
            throw new ArgumentException("A stable model/configuration identity is required.", nameof(modelId));
        if (!double.IsFinite(deltaTimeSeconds) || deltaTimeSeconds <= 0d)
            throw new ArgumentOutOfRangeException(nameof(deltaTimeSeconds), "The fixed timestep must be finite and positive.");
        if (!double.IsFinite(restitution) || restitution < 0d || restitution > 1d)
            throw new ArgumentOutOfRangeException(nameof(restitution), "Restitution must be within [0, 1].");
        if (!double.IsFinite(contactToleranceMetres) || contactToleranceMetres < 0d)
            throw new ArgumentOutOfRangeException(nameof(contactToleranceMetres));
        if (!double.IsFinite(penetrationSlopMetres) || penetrationSlopMetres < 0d)
            throw new ArgumentOutOfRangeException(nameof(penetrationSlopMetres));
        if (!double.IsFinite(correctionFraction) || correctionFraction <= 0d || correctionFraction > 1d)
            throw new ArgumentOutOfRangeException(nameof(correctionFraction));
        if (!double.IsFinite(maximumCorrectionMetres) || maximumCorrectionMetres <= 0d)
            throw new ArgumentOutOfRangeException(nameof(maximumCorrectionMetres));
        if (maximumCoupledContactIterations <= 0)
            throw new ArgumentOutOfRangeException(nameof(maximumCoupledContactIterations));

        ModelId = modelId;
        DeltaTimeSeconds = deltaTimeSeconds;
        Restitution = restitution;
        ContactToleranceMetres = contactToleranceMetres;
        PenetrationSlopMetres = penetrationSlopMetres;
        CorrectionFraction = correctionFraction;
        MaximumCorrectionMetres = maximumCorrectionMetres;
        MaximumCoupledContactIterations = maximumCoupledContactIterations;
    }
}

/// <summary>Explicit limitations reported by the first deterministic CPU world-step slice.</summary>
public enum CpuWorldStepLimitation
{
    /// <summary>Only endpoint sphere poses are tested by narrowphase.</summary>
    DiscreteEndpointNarrowphase,
    /// <summary>Broadphase bounds enclose only linear start-to-end translation.</summary>
    LinearSweptBoundsOnly,
    /// <summary>The default overload applies only frictionless linear normal impulses.</summary>
    FrictionlessTranslationalResponse,
    /// <summary>The default overload does not apply angular impulses or rotational contact response.</summary>
    NoAngularContactResponse,
    /// <summary>Contacts are recomputed per step and are not persisted between steps.</summary>
    NoPersistentContacts,
    /// <summary>Any body with multiple active contacts causes the step to be rejected.</summary>
    NoSimultaneousMultiContactSolver
}


/// <summary>Numerical accounting emitted for one completed CPU world step.</summary>
/// <remarks>
/// Momentum residual compares achieved total linear momentum with input momentum plus
/// the declared constant-acceleration impulse. In the opt-in coupled-friction path,
/// rotational kinetic energy and angular momentum are also reported using the explicit
/// homogeneous-solid-sphere inertia model and world origin. Angular momentum balance
/// includes the declared external angular impulse and the separate positional-stabilization
/// contribution. Kinetic-energy changes are observations, not conservation residuals;
/// external acceleration work, restitution, and frictional dissipation are model-dependent.
/// </remarks>
public sealed class CpuWorldStepDiagnostics
{
    /// <summary>Gets the number of swept-AABB broadphase candidate pairs.</summary>
    public int BroadphaseCandidateCount { get; }
    /// <summary>Gets the number of endpoint sphere contacts detected before response.</summary>
    public int EndpointContactCount { get; }
    /// <summary>Gets the number of isolated contacts passed through response and correction.</summary>
    public int ResolvedContactCount { get; }
    /// <summary>Gets the sum of bounded positional separation corrections in metres.</summary>
    public double TotalPositionCorrectionMetres { get; }
    /// <summary>Gets achieved momentum minus input momentum and declared acceleration impulse.</summary>
    public Vector3d MomentumResidualKilogramMetresPerSecond { get; }
    /// <summary>Gets total translational kinetic energy before the step in joules.</summary>
    public double KineticEnergyBeforeJoules { get; }
    /// <summary>Gets total translational kinetic energy after the step in joules.</summary>
    public double KineticEnergyAfterJoules { get; }
    /// <summary>Gets after-step minus before-step translational kinetic energy in joules.</summary>
    public double KineticEnergyChangeJoules => KineticEnergyAfterJoules - KineticEnergyBeforeJoules;
    /// <summary>Gets rotational kinetic energy before the step when a contact inertia model is active.</summary>
    public double? RotationalKineticEnergyBeforeJoules { get; }
    /// <summary>Gets rotational kinetic energy after the step when a contact inertia model is active.</summary>
    public double? RotationalKineticEnergyAfterJoules { get; }
    /// <summary>Gets after-step minus before-step rotational kinetic energy in joules.</summary>
    public double? RotationalKineticEnergyChangeJoules =>
        RotationalKineticEnergyBeforeJoules is null || RotationalKineticEnergyAfterJoules is null
            ? null : RotationalKineticEnergyAfterJoules.Value - RotationalKineticEnergyBeforeJoules.Value;
    /// <summary>Gets the declared world-frame origin used for angular-momentum accounting.</summary>
    public Vector3d AngularMomentumReferenceOriginWorldMetres { get; }
    /// <summary>Gets the angular-momentum balance residual in kg·m²/s when coupled friction is enabled.</summary>
    public Vector3d? AngularMomentumResidualKilogramMetreSquaredPerSecond { get; }
    /// <summary>Gets external angular impulse from constant acceleration about the declared origin.</summary>
    public Vector3d? ExternalAngularImpulseKilogramMetreSquaredPerSecond { get; }
    /// <summary>Gets the orbital angular-momentum change caused by positional stabilization.</summary>
    public Vector3d? PositionCorrectionAngularMomentumChangeKilogramMetreSquaredPerSecond { get; }

    internal CpuWorldStepDiagnostics(
        int broadphaseCandidateCount,
        int endpointContactCount,
        int resolvedContactCount,
        double totalPositionCorrectionMetres,
        Vector3d momentumResidualKilogramMetresPerSecond,
        double kineticEnergyBeforeJoules,
        double kineticEnergyAfterJoules,
        double? rotationalKineticEnergyBeforeJoules = null,
        double? rotationalKineticEnergyAfterJoules = null,
        Vector3d? angularMomentumResidual = null,
        Vector3d? externalAngularImpulse = null,
        Vector3d? positionCorrectionAngularMomentumChange = null,
        Vector3d angularMomentumReferenceOriginWorldMetres = default)
    {
        BroadphaseCandidateCount = broadphaseCandidateCount;
        EndpointContactCount = endpointContactCount;
        ResolvedContactCount = resolvedContactCount;
        TotalPositionCorrectionMetres = totalPositionCorrectionMetres;
        MomentumResidualKilogramMetresPerSecond = momentumResidualKilogramMetresPerSecond;
        KineticEnergyBeforeJoules = kineticEnergyBeforeJoules;
        KineticEnergyAfterJoules = kineticEnergyAfterJoules;
        RotationalKineticEnergyBeforeJoules = rotationalKineticEnergyBeforeJoules;
        RotationalKineticEnergyAfterJoules = rotationalKineticEnergyAfterJoules;
        AngularMomentumResidualKilogramMetreSquaredPerSecond = angularMomentumResidual;
        ExternalAngularImpulseKilogramMetreSquaredPerSecond = externalAngularImpulse;
        PositionCorrectionAngularMomentumChangeKilogramMetreSquaredPerSecond = positionCorrectionAngularMomentumChange;
        AngularMomentumReferenceOriginWorldMetres = angularMomentumReferenceOriginWorldMetres;
    }
}

/// <summary>Immutable result of one successfully completed deterministic CPU world step.</summary>
public sealed class CpuWorldStepResult
{
    /// <summary>Gets the physical model/configuration identity.</summary>
    public string ModelId { get; }
    /// <summary>Gets the committed zero-based logical step index.</summary>
    public long StepIndex { get; }
    /// <summary>Gets the committed elapsed logical time in seconds.</summary>
    public double ElapsedTimeSeconds { get; }
    /// <summary>Gets the immutable body snapshots in ordinal body-ID order.</summary>
    public IReadOnlyList<RigidBodyState> Bodies { get; }
    /// <summary>Gets the immutable final contact observations in stable identity order.</summary>
    public IReadOnlyList<ContactObservation> Contacts { get; }
    /// <summary>Gets the explicit limitations that apply to this stepper slice.</summary>
    public IReadOnlyList<CpuWorldStepLimitation> Limitations { get; }
    /// <summary>Gets typed friction and angular-impulse evidence for coupled contacts.</summary>
    public IReadOnlyList<CpuWorldContactResponse> ContactResponses { get; }
    /// <summary>Gets whether explicit coupled Coulomb friction was enabled.</summary>
    public bool UsesCoupledFriction { get; }
    /// <summary>Gets per-step broadphase, contact, momentum, energy, and correction accounting.</summary>
    public CpuWorldStepDiagnostics Diagnostics { get; }

    internal CpuWorldStepResult(string modelId, long stepIndex, double elapsedTimeSeconds,
        IEnumerable<RigidBodyState> bodies, IEnumerable<ContactObservation> contacts,
        CpuWorldStepDiagnostics diagnostics, IEnumerable<CpuWorldContactResponse> contactResponses, bool usesCoupledFriction)
    {
        ModelId = modelId; StepIndex = stepIndex; ElapsedTimeSeconds = elapsedTimeSeconds;
        Bodies = new ReadOnlyCollection<RigidBodyState>(bodies.ToArray());
        Contacts = new ReadOnlyCollection<ContactObservation>(contacts.ToArray());
        ContactResponses = new ReadOnlyCollection<CpuWorldContactResponse>(contactResponses.ToArray());
        UsesCoupledFriction = usesCoupledFriction;
        Limitations = Array.AsReadOnly(Enum.GetValues<CpuWorldStepLimitation>()
            .Where(x => !usesCoupledFriction || (x != CpuWorldStepLimitation.FrictionlessTranslationalResponse && x != CpuWorldStepLimitation.NoAngularContactResponse)).ToArray());
        Diagnostics = diagnostics;
    }
}

/// <summary>
/// Deterministic CPU reference composition of free-body integration, swept AABB candidate
/// generation, endpoint sphere contact detection, isolated single-contact response, and
/// post-correction contact recomputation.
/// </summary>
/// <remarks>
/// Bodies are ordered by ordinal stable ID. A step is atomic: all validation and response
/// occurs in local immutable snapshots, and a result is returned only after every stage
/// succeeds. The broadphase sweep is linear endpoint enclosure, not continuous collision
/// detection; endpoint narrowphase can miss a pair that crosses and separates within a step.
/// Any body participating in more than one active contact causes the step to be rejected.
/// </remarks>
public static class DeterministicCpuWorldStepper
{
    /// <summary>Advances a sphere-only world with the original frictionless contact policy.</summary>
    public static CpuWorldStepResult Step(CpuWorldConfiguration configuration, IEnumerable<CpuWorldBody> bodies) =>
        StepCore(configuration, bodies, null);

    /// <summary>Advances a sphere-only world using explicit pair-assigned Coulomb friction.</summary>
    public static CpuWorldStepResult Step(CpuWorldConfiguration configuration, IEnumerable<CpuWorldBody> bodies, CpuWorldContactMaterialPolicy contactMaterialPolicy)
    {
        ArgumentNullException.ThrowIfNull(contactMaterialPolicy);
        return StepCore(configuration, bodies, contactMaterialPolicy);
    }

    private static CpuWorldStepResult StepCore(CpuWorldConfiguration configuration, IEnumerable<CpuWorldBody> bodies, CpuWorldContactMaterialPolicy? contactMaterialPolicy)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(bodies);

        var ordered = bodies.OrderBy(body => body?.Definition?.BodyId, StringComparer.Ordinal).ToArray();
        if (ordered.Length == 0)
            throw new ArgumentException("At least one body is required.", nameof(bodies));

        var ids = new HashSet<string>(StringComparer.Ordinal);
        long inputStep = -1;
        double inputTime = 0d;
        for (var i = 0; i < ordered.Length; i++)
        {
            var body = ordered[i] ?? throw new ArgumentException("World body entries cannot be null.", nameof(bodies));
            if (body.Definition is null)
                throw new ArgumentException("Every world body requires a definition and state.", nameof(bodies));
            if (!ids.Add(body.Definition.BodyId))
                throw new ArgumentException($"Duplicate body identity: {body.Definition.BodyId}.", nameof(bodies));
            if (!body.State.IsValid || !string.Equals(body.Definition.BodyId, body.State.BodyId, StringComparison.Ordinal))
                throw new ArgumentException("Each body definition must match a valid state identity.", nameof(bodies));
            if (!IsFinite(body.State.LinearVelocity) || !IsFinite(body.State.AngularVelocity))
                throw new ArgumentException("Body velocities must be finite.", nameof(bodies));

            if (i == 0)
            {
                inputStep = body.State.StepIndex;
                inputTime = body.State.ElapsedTime;
            }
            else if (body.State.StepIndex != inputStep || body.State.ElapsedTime != inputTime)
            {
                throw new ArgumentException("All world bodies must share exactly one input logical step and time.", nameof(bodies));
            }
        }

        var nextStep = checked(inputStep + 1);
        var nextTime = inputTime + configuration.DeltaTimeSeconds;
        if (!double.IsFinite(nextTime))
            throw new ArithmeticException("The next world time is outside the finite numeric range.");

        var integrated = new Dictionary<string, RigidBodyState>(StringComparer.Ordinal);
        var definitions = new Dictionary<string, CpuWorldBodyDefinition>(StringComparer.Ordinal);
        var proxies = new List<BroadphaseProxy>(ordered.Length);
        for (var i = 0; i < ordered.Length; i++)
        {
            var body = ordered[i];
            var definition = body.Definition;
            var state = body.State;
            var advanced = RigidBodyIntegrator.Advance(
                state, definition.ConstantAccelerationMetresPerSecondSquared, configuration.DeltaTimeSeconds);
            if (advanced.StepIndex != nextStep || advanced.ElapsedTime != nextTime)
                throw new InvalidOperationException("The free-body integrator did not preserve the world clock contract.");

            integrated.Add(definition.BodyId, advanced);
            definitions.Add(definition.BodyId, definition);

            var radius = definition.SphereRadiusMetres;
            var start = state.Pose.Position;
            var end = advanced.Pose.Position;
            var startBounds = new AxisAlignedBounds(
                start.X - radius, start.Y - radius, start.Z - radius,
                start.X + radius, start.Y + radius, start.Z + radius);
            var toleranceMargin = configuration.ContactToleranceMetres * 0.5d;
            var swept = startBounds.SweptBy(end.X - start.X, end.Y - start.Y, end.Z - start.Z)
                .Expanded(toleranceMargin, toleranceMargin, toleranceMargin);
            // IDs are deterministic within this sorted snapshot; no runtime hash is used.
            proxies.Add(new BroadphaseProxy(i + 1L, swept));
        }

        var candidates = SweepAndPruneBroadphase.FindCandidates(proxies);
        var activeContacts = new List<ContactObservation>();
        foreach (var pair in candidates)
        {
            var bodyA = ordered[checked((int)pair.FirstId - 1)];
            var bodyB = ordered[checked((int)pair.SecondId - 1)];
            var stateA = integrated[bodyA.Definition.BodyId];
            var stateB = integrated[bodyB.Definition.BodyId];
            var contact = SphereSphereContactDetector.Detect(
                ContactId(bodyA.Definition.BodyId, bodyB.Definition.BodyId),
                stateA, bodyA.Definition.SphereRadiusMetres,
                stateB, bodyB.Definition.SphereRadiusMetres,
                nextStep, nextTime, configuration.ContactToleranceMetres);

            if (contact is null)
            {
                var delta = stateB.Pose.Position - stateA.Pose.Position;
                if (delta == Vector3d.Zero &&
                    bodyA.Definition.SphereRadiusMetres + bodyB.Definition.SphereRadiusMetres > 0d)
                    throw new NotSupportedException("Coincident sphere centres have no defined contact normal.");
                continue;
            }

            activeContacts.Add(contact.Value);
        }

        var contactCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var contact in activeContacts)
        {
            contactCounts[contact.BodyAId] = contactCounts.GetValueOrDefault(contact.BodyAId) + 1;
            contactCounts[contact.BodyBId] = contactCounts.GetValueOrDefault(contact.BodyBId) + 1;
        }
        var multiplyContacting = contactCounts.Where(pair => pair.Value > 1).Select(pair => pair.Key).ToArray();
        if (multiplyContacting.Length > 0)
            throw new NotSupportedException(
                $"Simultaneous multi-contact response is unsupported; affected bodies: {string.Join(", ", multiplyContacting)}.");

        var finalStates = new Dictionary<string, RigidBodyState>(integrated, StringComparer.Ordinal);
        var resolvedImpulses = new Dictionary<string, ContactObservation>(StringComparer.Ordinal);
        var contactResponses = new List<CpuWorldContactResponse>(activeContacts.Count);
        var positionCorrectionAngularMomentumChange = Vector3d.Zero;
        var totalCorrection = 0d;
        foreach (var contact in activeContacts)
        {
            var definitionA = definitions[contact.BodyAId];
            var definitionB = definitions[contact.BodyBId];
            ContactObservation achievedContact;
            RigidBodyState achievedA;
            RigidBodyState achievedB;
            if (contactMaterialPolicy is null)
            {
                var normal = ContactImpulseResolver.Resolve(
                    contact, finalStates[contact.BodyAId], definitionA.MassKilograms,
                    finalStates[contact.BodyBId], definitionB.MassKilograms, configuration.Restitution);
                achievedContact = normal.Contact;
                achievedA = normal.BodyA;
                achievedB = normal.BodyB;
            }
            else
            {
                if (!contactMaterialPolicy.TryGetFriction(contact.BodyAId, contact.BodyBId, out var friction) || friction is null)
                    throw new InvalidOperationException($"Missing explicit friction assignment for contact '{contact.ContactId}'.");
                var inertiaA = CpuWorldSphereInertia.HomogeneousSolidSphere(definitionA.MassKilograms, definitionA.SphereRadiusMetres);
                var inertiaB = CpuWorldSphereInertia.HomogeneousSolidSphere(definitionB.MassKilograms, definitionB.SphereRadiusMetres);
                var coupled = CoupledContactImpulseResolver.Resolve(
                    contact, finalStates[contact.BodyAId], definitionA.MassKilograms, inertiaA,
                    finalStates[contact.BodyBId], definitionB.MassKilograms, inertiaB, friction,
                    configuration.Restitution, configuration.MaximumCoupledContactIterations);
                if (coupled.Status == CoupledContactSolveStatus.NonConverged)
                    throw new InvalidOperationException($"Coupled friction solve did not converge for '{contact.ContactId}' (residual {coupled.Residual:R}).");
                if (coupled.Status == CoupledContactSolveStatus.NoImpulse)
                {
                    achievedContact = contact;
                    achievedA = finalStates[contact.BodyAId];
                    achievedB = finalStates[contact.BodyBId];
                }
                else
                {
                    achievedContact = coupled.Contact!.Value;
                    achievedA = coupled.BodyA!.Value;
                    achievedB = coupled.BodyB!.Value;
                }

                var contactBasis = ContactSpaceEffectiveMassMatrix.Create(
                    finalStates[contact.BodyAId], definitionA.MassKilograms, inertiaA,
                    finalStates[contact.BodyBId], definitionB.MassKilograms, inertiaB,
                    contact.Point, contact.NormalFromAToB);
                var n = contactBasis.Normal;
                var t1 = contactBasis.Tangent1;
                var t2 = contactBasis.Tangent2;
                var j = n * coupled.ImpulseCoordinatesNewtonSeconds.X
                    + t1 * coupled.ImpulseCoordinatesNewtonSeconds.Y
                    + t2 * coupled.ImpulseCoordinatesNewtonSeconds.Z;
                contactResponses.Add(new CpuWorldContactResponse(
                    contact.ContactId, coupled.MaterialId, coupled.FrictionRegime,
                    coupled.ImpulseCoordinatesNewtonSeconds, j,
                    (contact.Point - achievedA.Pose.Position).Cross(-j),
                    (contact.Point - achievedB.Pose.Position).Cross(j),
                    coupled.Iterations, coupled.Residual,
                    friction.StaticCoefficient.Value, friction.DynamicCoefficient.Value));
            }

            var corrected = ContactPositionCorrector.Correct(
                achievedContact, achievedA, definitionA.MassKilograms, achievedB, definitionB.MassKilograms,
                configuration.PenetrationSlopMetres, configuration.CorrectionFraction, configuration.MaximumCorrectionMetres);
            finalStates[contact.BodyAId] = corrected.BodyA;
            finalStates[contact.BodyBId] = corrected.BodyB;
            if (contactMaterialPolicy is not null)
            {
                positionCorrectionAngularMomentumChange +=
                    (corrected.BodyA.Pose.Position - achievedA.Pose.Position).Cross(achievedA.LinearVelocity * definitionA.MassKilograms) +
                    (corrected.BodyB.Pose.Position - achievedB.Pose.Position).Cross(achievedB.LinearVelocity * definitionB.MassKilograms);
            }
            totalCorrection += corrected.AppliedCorrectionMetres;
            if (!double.IsFinite(totalCorrection))
                throw new ArithmeticException("Total positional correction exceeded the finite numeric range.");
            resolvedImpulses.Add(contact.ContactId, achievedContact);
        }

        // Positional stabilization can move a body into a previously separated
        // neighbour. Rebuild final-pose bounds and reject any newly introduced
        // contact rather than silently returning a world with unresolved overlap.
        var finalProxies = new List<BroadphaseProxy>(ordered.Length);
        for (var i = 0; i < ordered.Length; i++)
        {
            var definition = ordered[i].Definition;
            var position = finalStates[definition.BodyId].Pose.Position;
            var radius = definition.SphereRadiusMetres;
            var toleranceMargin = configuration.ContactToleranceMetres * 0.5d;
            var finalBounds = new AxisAlignedBounds(
                position.X - radius, position.Y - radius, position.Z - radius,
                position.X + radius, position.Y + radius, position.Z + radius)
                .Expanded(toleranceMargin, toleranceMargin, toleranceMargin);
            finalProxies.Add(new BroadphaseProxy(i + 1L, finalBounds));
        }

        var finalCandidates = SweepAndPruneBroadphase.FindCandidates(finalProxies);
        var finalContacts = new List<ContactObservation>(activeContacts.Count);
        foreach (var pair in finalCandidates)
        {
            var bodyA = ordered[checked((int)pair.FirstId - 1)];
            var bodyB = ordered[checked((int)pair.SecondId - 1)];
            var definitionA = bodyA.Definition;
            var definitionB = bodyB.Definition;
            var finalContact = SphereSphereContactDetector.Detect(
                ContactId(definitionA.BodyId, definitionB.BodyId),
                finalStates[definitionA.BodyId], definitionA.SphereRadiusMetres,
                finalStates[definitionB.BodyId], definitionB.SphereRadiusMetres,
                nextStep, nextTime, configuration.ContactToleranceMetres);
            if (finalContact is null)
                continue;

            if (!resolvedImpulses.TryGetValue(finalContact.Value.ContactId, out var resolved))
                throw new NotSupportedException(
                    $"Positional correction introduced a new contact ({definitionA.BodyId}, {definitionB.BodyId}); cascading response is unsupported.");

            var observation = finalContact.Value;
            finalContacts.Add(new ContactObservation(
                observation.ContactId, observation.BodyAId, observation.BodyBId,
                observation.Point, observation.NormalFromAToB, observation.RelativeVelocity,
                observation.SignedSeparation, observation.IsActive, observation.StepIndex,
                observation.ElapsedTime, resolved.NormalForceNewtons,
                resolved.NormalImpulseNewtonSeconds));
        }

        var momentumBefore = Vector3d.Zero;
        var declaredExternalImpulse = Vector3d.Zero;
        var kineticEnergyBefore = 0d;
        var kineticEnergyAfter = 0d;
        var momentumAfter = Vector3d.Zero;
        var rotationalEnergyBefore = 0d;
        var rotationalEnergyAfter = 0d;
        var angularMomentumBefore = Vector3d.Zero;
        var angularMomentumAfter = Vector3d.Zero;
        var declaredExternalAngularImpulse = Vector3d.Zero;
        foreach (var body in ordered)
        {
            var definition = body.Definition;
            var initial = body.State;
            var final = finalStates[definition.BodyId];
            momentumBefore += initial.LinearVelocity * definition.MassKilograms;
            declaredExternalImpulse +=
                (definition.ConstantAccelerationMetresPerSecondSquared * configuration.DeltaTimeSeconds)
                * definition.MassKilograms;
            kineticEnergyBefore += 0.5d * definition.MassKilograms
                * initial.LinearVelocity.MagnitudeSquared;
            momentumAfter += final.LinearVelocity * definition.MassKilograms;
            kineticEnergyAfter += 0.5d * definition.MassKilograms
                * final.LinearVelocity.MagnitudeSquared;
            if (contactMaterialPolicy is not null)
            {
                var inertia = CpuWorldSphereInertia.HomogeneousSolidSphere(
                    definition.MassKilograms, definition.SphereRadiusMetres);
                var initialSpin = inertia.Multiply(initial.AngularVelocity);
                var finalSpin = inertia.Multiply(final.AngularVelocity);
                rotationalEnergyBefore += 0.5d * initial.AngularVelocity.Dot(initialSpin);
                rotationalEnergyAfter += 0.5d * final.AngularVelocity.Dot(finalSpin);
                angularMomentumBefore += (initial.Pose.Position - Vector3d.Zero)
                    .Cross(initial.LinearVelocity * definition.MassKilograms) + initialSpin;
                angularMomentumAfter += (final.Pose.Position - Vector3d.Zero)
                    .Cross(final.LinearVelocity * definition.MassKilograms) + finalSpin;
                declaredExternalAngularImpulse += initial.Pose.Position.Cross(
                    definition.ConstantAccelerationMetresPerSecondSquared
                    * (definition.MassKilograms * configuration.DeltaTimeSeconds));
            }
        }

        if (!double.IsFinite(kineticEnergyBefore) || !double.IsFinite(kineticEnergyAfter) ||
            !double.IsFinite(rotationalEnergyBefore) || !double.IsFinite(rotationalEnergyAfter))
            throw new ArithmeticException("Kinetic-energy accounting exceeded the finite numeric range.");
        var diagnostics = new CpuWorldStepDiagnostics(
            candidates.Count, activeContacts.Count, activeContacts.Count, totalCorrection,
            momentumAfter - (momentumBefore + declaredExternalImpulse),
            kineticEnergyBefore, kineticEnergyAfter,
            contactMaterialPolicy is null ? null : rotationalEnergyBefore,
            contactMaterialPolicy is null ? null : rotationalEnergyAfter,
            contactMaterialPolicy is null ? null : angularMomentumAfter -
                (angularMomentumBefore + declaredExternalAngularImpulse + positionCorrectionAngularMomentumChange),
            contactMaterialPolicy is null ? null : declaredExternalAngularImpulse,
            contactMaterialPolicy is null ? null : positionCorrectionAngularMomentumChange,
            Vector3d.Zero);

        return new CpuWorldStepResult(
            configuration.ModelId, nextStep, nextTime,
            ordered.Select(body => finalStates[body.Definition.BodyId]),
            finalContacts.OrderBy(contact => contact.BodyAId, StringComparer.Ordinal)
                .ThenBy(contact => contact.BodyBId, StringComparer.Ordinal),
            diagnostics, contactResponses.OrderBy(response => response.ContactId, StringComparer.Ordinal), contactMaterialPolicy is not null);
    }

    private static string ContactId(string bodyA, string bodyB) => $"{bodyA.Length}:{bodyA}{bodyB.Length}:{bodyB}";

    private static bool IsFinite(Vector3d value) =>
        double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Z);
}
