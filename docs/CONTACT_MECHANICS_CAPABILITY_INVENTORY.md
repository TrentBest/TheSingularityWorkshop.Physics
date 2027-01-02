# Contact mechanics capability inventory

**Status:** source-and-test inventory for `development`. The repository now has a bounded coupled single-contact friction reference solver, but it is not a general-purpose rigid-body, manifold, articulated, or brush-contact engine.

## Existing collision pipeline

| Component | Implemented responsibility | Explicit boundary |
|---|---|---|
| `AxisAlignedBounds` | Finite ordered 3D AABBs; intersection, union, expansion, and linear swept bounds | Broadphase geometry only; no rotational/curved-path sweep |
| `SweepAndPruneBroadphase` | Deterministic candidate pairs from conservative AABBs | Candidate generation only; overlap does not prove contact |
| `SphereSphereContactDetector` | Sphere/sphere narrowphase; signed separation, world contact point, A-to-B unit normal, relative linear velocity, explicit tolerance | Sphere geometry only; coincident centers return no observation |
| `ContactObservation` | Immutable, validated contact evidence with body IDs, geometry, and logical time | Observation only; no detection, friction, support, or state mutation |
| `ContactImpulseResolver` | Single-contact frictionless translational normal impulse; restitution in [0, 1] | Ignores angular inertia and friction; retained as a simpler translational resolver |
| `ContactAngularImpulseResolver` | Single-contact frictionless normal impulse using contact-point velocity, diagonal or full symmetric body-frame inertia, angular effective mass, and equal/opposite linear/angular impulse | No friction or positional correction |
| `ContactFrictionDefinition` | Separate static/dynamic dimensionless coefficients with material identity, source, evidence class, validity range, and model constraints | No coefficient database; illustrative fixtures are not measured material values |
| `ContactFrictionImpulseResolver` | Sequential normal-then-tangent single-contact Coulomb response; retained comparison baseline | Split-axis approximation; does not solve normal/tangent coupling simultaneously |
| `ContactSpaceEffectiveMassMatrix` | Symmetric 3×3 contact-space operator for normal and two tangent axes; includes translational and rotated body-frame diagonal or full symmetric inertia response | Mathematical operator only; no cone policy or multi-contact solver |
| `CoupledContactImpulseResolver` | Coupled static sticking candidate and bounded projected-gradient dynamic Coulomb-cone solve for one contact; accepts diagonal or full symmetric positive-definite body-frame inertia; explicit success/no-impulse/non-convergence status | One contact; no manifold, rolling/torsional friction, warm starting, or articulated constraints |
| `ContactPositionCorrector` | Bounded inverse-mass-weighted translational penetration correction | Stabilization only; preserves velocity/orientation |

Focused tests cover contact observations, sphere/sphere detection, broadphase, normal response, position correction, sequential friction, contact-space matrix response, and coupled single-contact response.

## Existing compliant and rotational mechanics

- `AxialSpringDamper` models a one-dimensional two-body compliant link and advances linear motion with semi-implicit Euler.
- `SpatialDistanceSpringDamper` models a three-dimensional central axial spring/damper between body origins and advances translational motion.
- Both are compliant-link models, not rigid joints or articulated-body solvers.
- `RigidBodyState` carries pose, linear velocity, angular velocity, and logical time; mass and inertia are supplied separately.
- `DiagonalInertia` and `SymmetricInertiaTensor` provide diagonal and full symmetric positive-definite body-frame inertia representations. `RigidBodyWrenchIntegrator` supports both, including the gyroscopic term and off-diagonal products of inertia in the free-body path.
- `FlightDynamicsWrenchStepper` composes inertia/wrench integration with the flight force model.
- `IRigidBodyInertia` now gives contact-space and impulse solvers one body-frame operator contract. Both `DiagonalInertia` and `SymmetricInertiaTensor` implement it, so the one-contact effective-mass and coupled impulse paths can use products of inertia as well as diagonal principal moments.

## Brush-specific foundations

- `BristleCantilever` is a static, linear Euler–Bernoulli reduced-order model for one effective bristle under a transverse tip load.
- `CircularBristleSection` derives circular-section area, second moment of area, and flexural rigidity from explicitly sourced dimensions/modulus, propagating declared diameter tolerance.
- `MaterialMixtureDefinition` declares stable constituent identities, functional roles, one fraction basis, provenance, and validity conditions.
- `BrushDepositionObservation` records an already-determined transfer with mass-accounted brush inventory, mixture fractions, substrate-local coordinates, and provenance.
- These components do not compute filament-resolved brush contact, bundle interaction, brush pressure distribution, pickup, paint transfer, spreading, absorption, or drying.

## Gaps to close before claiming a general contact/material interaction system

1. **Shape coverage:** contact geometry beyond sphere/sphere, including capsules/cylinders or explicit filament/brush geometry, with stable feature identity and well-defined contact frames.
2. **Full inertia in contact response:** all three single-contact angular response paths—the contact-space effective-mass matrix, coupled friction resolver, and frictionless angular impulse resolver—accept `IRigidBodyInertia`, including full symmetric tensors with products of inertia. Multi-contact and articulated response remain unimplemented.
3. **Multi-contact constraints:** deterministic contact ordering, accumulated impulses or another documented solver, convergence controls, and stack/resting-contact validation.
4. **Continuous collision:** rotational and curved-path bounds or a documented limitation; current swept AABBs cover linear translation only.
5. **Brush coupling:** combine bristle deformation with supported contact geometry and friction without hiding assumptions or inventing pressure/transfer laws.
6. **Material transfer:** derive pickup/deposition from declared material availability, contact/load, stroke kinematics, and substrate properties with mass accounting.
7. **Wet-film and drying:** implement separate validated transport and evaporation/curing mechanisms; shallow-water flow, equilibrium phase change, and combustion reactions are not substitutes.
8. **Validation:** analytical limits, conservation checks, timestep/conditioning sensitivity, degenerate geometry, and independent reference or measured data for empirical coefficients.

## Recommended implementation sequence

1. Preserve and reuse the existing detector, observation, and response contracts.
2. Keep the coupled single-contact resolver as a bounded reference implementation and strengthen conditioning, restitution, and independent-reference tests before performance optimization.
3. Add richer contact geometry and extend the validated full-tensor single-contact response into multi-contact/manifold solving only under a separate convergence, ordering, and failure-atomicity contract.
4. Only then consider a deterministic multi-contact solver.
5. Compose bristle mechanics, contact, friction, and material transfer only when each contributing model has an explicit contract and validation evidence.

## Validation snapshot

The full symmetric inertia extension through the coupled single-contact resolver passed Physics Build and Tests in [run #2600](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/49499348599), with all 105 workflow steps successful. Sith Policy also passed in [run #1394](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/49499348676); the branch inventory was exactly `development` and `master`. The subsequent frictionless full-tensor resolver and regression test are committed on `development`; their Build and Tests run [#2603](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/49693441030) is queued and must succeed before that newer slice is called validated.

## Non-goals of this inventory

This inventory does not select friction coefficients, assert that a general contact/friction model exists, infer rheology from mixture composition, or replace the brush-transfer calibration protocol. Documentation does not promote a capability beyond the source, tests, and reproducible evidence.


## Deterministic sphere-world composition — opt-in coupled friction

The original `DeterministicCpuWorldStepper.Step(configuration, bodies)` remains
frictionless. A separate overload accepts an immutable explicit body-pair
`CpuWorldContactMaterialPolicy`; it does not infer a material-combination rule.
Every active contact must have a provenance-bearing static/dynamic coefficient
pair or the entire step is rejected. The overload composes the existing coupled
single-contact solver after the world stepper's multi-contact rejection gate,
uses the explicitly named homogeneous-solid-sphere inertia assumption, and
publishes typed contact impulse, angular impulse, material, regime, and residual
evidence. Non-converged solves reject the step before any result is returned.

World-level tests cover tangential-slip spin, pure-normal torque-free impact,
missing-material rejection, and permuted-input determinism. This is an opt-in
isolated-contact composition, not a general rigid-body or multi-contact engine.
The opt-in path also reports rotational kinetic energy and angular-momentum
balance about the declared world origin, with external angular impulse and
positional-stabilization angular-momentum change exposed separately. The legacy
frictionless overload leaves those inertia-dependent fields absent. A world-level dynamic-sliding fixture and atomic non-convergence rejection test
are now present. The iteration cap is caller-configurable and validated as
positive. Generated reference record, stronger analytical accounting checks,
and correctness-gated benchmark evidence remain outstanding.

## Wheel/rail cross-section and bounded prism geometry

The wheel/rail geometry path now includes explicit closed material polygons, rigid placement into a track-local cross-section, same-station 2D relationship classification, selected-edge material-side normal candidates, and a convex-only cross-section penetration-depth candidate. Longitudinal extents are caller-supplied finite intervals; they are not inferred from profile placement.

`WheelRailExtrudedMaterialRegion3D` composes one closed cross-section polygon with one explicit longitudinal interval as a constant-section, axis-aligned prism. Its relationship query classifies separated, boundary-touching, and interior-overlap product sets using the 2D polygon and 1D interval topology. Both regions must already share the same track-local frame and units.

This prism is a narrow exact geometry abstraction, not a curved/tapered rail, swept wheel, 3D contact manifold, or physical contact solver. It produces no contact point, patch, penetration depth, normal load, force, friction, support, or derailment result. Dedicated tests cover factor separation, endpoint contact, cross-section boundary contact, containment, and interior overlap. See [Wheel/Rail Extruded Material Region 3D V1](WHEEL_RAIL_EXTRUDED_MATERIAL_REGION_3D_V1.md).


## Explicitly bounded extruded wheel/rail side-face normal evidence

`WheelRailExtrudedMaterialContactNormalQuery` validates a caller-selected wheel
and rail cross-section edge pair on two constant-section prisms. The caller
supplies the cross-section point and longitudinal station; the station must be
inside both inclusive longitudinal extents. The query reuses the exact 2D
boundary-touching and opposed-normal predicates and reports the selected
cross-section normal components.

This is not a general 3D contact-normal solver. The represented side faces are
parallel extrusions, so their longitudinal normal components are zero by
construction. The query does not infer feature identity, contact location,
physical contact, patch area, load, force, friction, support, or derailment.
It does not cover end caps, tapered/curved profiles, swept wheel geometry, or
deformation. Tests cover valid interior and endpoint stations, extent rejection,
cross-section overlap, selected-edge mismatch, non-opposing features, and
invalid inputs.


## Explicitly bounded extruded wheel/rail end-cap evidence

`WheelRailExtrudedEndCapContactQuery` validates a caller-selected start/end
cap pair on two constant-section prisms. The selected end stations must match
exactly, their longitudinal outward normals must oppose, and the supplied
cross-section point must belong to both closed polygons. The result is a
single point witness with signed longitudinal normal components; it does not
calculate intersection area, contact patch, penetration, load, force, friction,
support, or derailment. See
[Extruded Wheel/Rail End-Cap Contact Evidence V1](WHEEL_RAIL_EXTRUDED_END_CAP_CONTACT_V1.md).

## Explicitly bounded extruded wheel/rail side-face contact-evidence span

`WheelRailExtrudedMaterialContactSpanQuery` intersects the caller-supplied
longitudinal intervals of two constant-section prisms and validates the existing
selected-edge side-face witness at the common interval start. A valid result
reports the positive-length inclusive interval and the selected opposed
cross-section normals. Under the constant-section, parallel-extrusion assumption,
this caller-selected point and normal evidence is invariant throughout that
interval.

Separated intervals and endpoint-only interval contact are distinct unavailable
outcomes. Invalid cross-section evidence retains its underlying status. This is
a longitudinal span of a point witness, not a physical contact patch: it
calculates no area, pressure, load, force, friction, support, or derailment. See
[Extruded Wheel/Rail Side-Face Contact-Evidence Span V1](WHEEL_RAIL_EXTRUDED_CONTACT_SPAN_V1.md).

## Explicit extruded coincident side-face boundary patch

`WheelRailExtrudedMaterialBoundaryPatchQuery` accepts caller-selected cross-
section edges on two constant-section prisms. It measures their exact represented-
coordinate collinear segment overlap and intersects their finite longitudinal
extents. A valid result reports the shared cross-section segment, positive
longitudinal span, and the resulting rectangular coincident boundary area;
selected outward normals must oppose under the existing angular-tolerance
contract.

This is geometric coincidence area only, not a pressure distribution or physical
load-bearing contact solution. It infers no feature and calculates no pressure,
load, force, friction, adhesion, support, or derailment response. Curved, tapered,
swept, and deforming geometry remain outside the contract. See
[Extruded Wheel/Rail Coincident Boundary Patch V1](WHEEL_RAIL_EXTRUDED_BOUNDARY_PATCH_V1.md).


## Extruded wheel/rail side-face contact-observation bridge

`WheelRailExtrudedContactObservationQuery` composes the existing selected-edge
side-face normal witness with `TrackLocalFrame` and two achieved rigid-body
snapshots. It transforms the caller-selected local contact point and wheel-to-rail
normal into world coordinates, computes relative velocity at that point from
linear and angular body velocities, and emits the existing `ContactObservation`
contract. Wheel and rail snapshots must share the same logical step and elapsed
time. The caller must ensure the prisms represent those same bodies at that sample;
the adapter does not register geometry against body poses or verify shape ownership.
Geometry-unavailable cases publish no observation.

The resulting observation has zero signed separation because the source geometry
query establishes boundary touching; it contains no inferred force or impulse.
A focused integration test passes the observation to the existing inertia-aware
`CoupledContactImpulseResolver`, demonstrating the bounded handoff into its
single-contact impulse response.

This adapter is not a contact detector, load model, support test, or articulated
wheelset solver. It does not derive penetration, pressure, normal load, force,
adhesion, suspension distribution, or derailment. It remains limited to
caller-selected constant-section extruded side faces in one supplied track
frame. See [Extruded Wheel/Rail Contact Observation Bridge V1](WHEEL_RAIL_EXTRUDED_CONTACT_OBSERVATION_V1.md).


## Static two-axle bogie vertical load distribution

`BogieStaticWheelLoadDistribution` computes leading and trailing axle reactions from an explicit total vertical bogie load, axle spacing, and signed longitudinal centre-of-gravity offset. It enforces vertical force and pitch-moment equilibrium for a two-support rigid bogie. Each axle reaction is split equally between its two wheels under an explicit zero-roll-moment/symmetric-support assumption. A centre of gravity outside the support span is rejected; at either support-line limit the opposite axle reaction is zero and `BothAxlesLoaded` reports false.

This is a static input-to-reaction calculation only. It does not infer load from mass or gravity, calculate dynamic load transfer, suspension response, left/right imbalance, rail contact pressure, adhesion, friction, or derailment. The output is a declared static per-wheel normal-load assumption for bounded fixtures, not a dynamic wheel/rail load solver. See [Static Bogie Wheel-Load Distribution V1](BOGIE_STATIC_WHEEL_LOAD_DISTRIBUTION_V1.md).


## Bounded vertical suspension force evaluation

`VerticalSuspensionSpringDamper` evaluates a compression-only vertical support force from explicit preload, stiffness, damping, achieved compression, and compression velocity. Compression is clamped to declared minimum/maximum travel and the corresponding travel-limit state is reported. The support force is not allowed to become tensile; a negative raw spring/damper result is reported as zero support and an unloaded element.

This is a force-evaluation primitive, not a suspension integrator or bogie solver. It does not infer compression from wheel/rail geometry, apply hard-stop impulses, distribute load among suspension elements, or decide derailment. See [Vertical Suspension Spring-Damper Force Evaluation V1](VERTICAL_SUSPENSION_SPRING_DAMPER_V1.md).


## Four-corner bogie suspension force accounting

`BogieCornerSuspensionLoadSet` composes four independently evaluated
`VerticalSuspensionSpringDamper` elements at explicit leading-left,
leading-right, trailing-left, and trailing-right corners. It requires exactly
one sample per corner and unique element identities, then reports per-corner
results, leading/trailing axle sums, left/right side sums, total bogie support,
and travel/unloaded corner counts. Corner order is normalized for deterministic
accounting and non-finite sums are rejected.

This is a force-accounting adapter only. Each achieved compression and
compression velocity is caller-supplied; no state is inferred from body pose,
wheel/rail geometry, mass, gravity, or contact response. The sum of four
support forces is not proof of equilibrium against an applied bogie load or
conservation with `BogieStaticWheelLoadDistribution`. There is no corner
coupling, suspension geometry, anti-roll mechanism, body integration, or
articulated solver. See [Four-Corner Bogie Suspension Load Accounting V1](BOGIE_CORNER_SUSPENSION_LOAD_SET_V1.md).


## Bogie vertical force balance

`BogieVerticalForceBalance` combines the total support reported by
`BogieCornerSuspensionLoadSet` with explicit sprung mass, gravity magnitude,
and signed external vertical force. It evaluates the upward-positive equation
`net force = suspension support + external force - weight` and divides by
sprung mass to report vertical acceleration. The result can be transformed
through a supplied `TrackLocalFrame` normal for an explicit caller-controlled
handoff to `RigidBodyIntegrator`.

This is a one-axis force-balance calculation, not a complete bogie dynamics
solver. It does not integrate body state, update suspension compression, solve
pitch/roll or anti-roll coupling, or derive forces from wheel/rail contact. It
does not reconcile dynamic support with the separate static two-axle reaction
calculation. See [Bogie Vertical Force Balance V1](BOGIE_VERTICAL_FORCE_BALANCE_V1.md).


## Explicit vertical bogie body-state stepping

`BogieVerticalStateStepper` maps an already evaluated `BogieVerticalForceBalance` acceleration through the supplied track-frame upward normal and advances an immutable `RigidBodyState` with the existing `RigidBodyIntegrator`. It preserves the integrator's semi-implicit Euler translational update and logical step/time progression. Existing angular velocity is retained and orientation is advanced by the integrator; no angular acceleration is supplied or calculated. The result retains the force-balance and world-acceleration evidence.

This is a vertical-only state-step adapter, not a coupled suspension solver. It does not recompute suspension forces, update corner compression, solve pitch/roll or anti-roll coupling, integrate unsprung masses, or perform wheel/rail contact response. Force sampling and timestep sequencing remain caller-owned. See [Bogie Vertical State Stepper V1](BOGIE_VERTICAL_STATE_STEPPER_V1.md).

## Four-corner bogie suspension kinematic sampling

`BogieCornerSuspensionKinematicSampler` derives the four achieved compression
and compression-velocity samples from explicit body-local attachment points,
one sprung-body snapshot, and distinct leading/trailing wheelset snapshots.
It transforms attachment points through each achieved pose and includes
angular point velocity (`v + omega x r`). All repeated body snapshots must be
identical and all four corners must share one logical step and elapsed time.
The supplied track-frame upward normal is the fixed measurement axis; the
caller supplies the zero-compression separation for each element. The ordered
samples feed directly into `BogieCornerSuspensionLoadSet.Evaluate`.

This is a kinematic sampler, not a suspension or contact solver. It does not
infer attachment geometry or rest separation, rotate the measurement axis with
the body, solve articulation or anti-roll coupling, calculate wheel/rail load,
or integrate either sprung or unsprung bodies. The caller must ensure body
snapshots and attachment definitions describe the same physical assembly.
See [Four-Corner Bogie Suspension Kinematic Sampling V1](BOGIE_CORNER_SUSPENSION_KINEMATIC_SAMPLER_V1.md).


## Stateless four-corner bogie suspension pipeline

`BogieCornerSuspensionPipeline` composes the achieved-geometry kinematic
sampler with the four-corner spring/damper load-set evaluator. One call returns
the synchronized logical step/time/frame, the ordered compression and
compression-rate samples, and the resulting per-corner/axle/side/total support
accounting. The adapter is deterministic and stateless; it propagates
validation and arithmetic failures from its two component contracts.

This does not advance sprung or unsprung bodies, iterate force/geometry
feedback, solve pitch/roll or articulation, couple wheel/rail contact, or prove
dynamic equilibrium. Timestep sequencing and snapshot/geometry ownership remain
caller responsibilities. See
[Four-Corner Bogie Suspension Kinematic Sampling V1](BOGIE_CORNER_SUSPENSION_KINEMATIC_SAMPLER_V1.md).


## Explicit suspension-to-vertical-state dynamics composition
`BogieCornerSuspensionDynamicsPipeline` composes achieved four-corner
kinematics, spring/damper load accounting, one-axis vertical force balance, and
one sprung-body state step. It returns the input-sample suspension/force
observations alongside the next immutable sprung-body snapshot. The force input
(mass, gravity magnitude, and signed external vertical force) and timestep are
explicit caller inputs.

This is a one-pass explicit composition, not an iterated or implicit coupled
bogie solver. It does not advance unsprung wheelsets, re-sample suspension after
integration, solve pitch/roll, update articulation constraints, or perform
wheel/rail contact response. Callers own fixed-step sequencing and must provide
new synchronized body snapshots for the next evaluation. See
[Four-Corner Bogie Suspension Kinematic Sampling V1](BOGIE_CORNER_SUSPENSION_KINEMATIC_SAMPLER_V1.md).


## Single dynamic body against an explicitly fixed surface

`FixedSurfaceContactSpaceEffectiveMassMatrix` constructs the three-axis
contact-space effective inverse-mass operator for one dynamic rigid body and an
immovable surface. Only the dynamic body's finite positive mass and body-frame
inertia contribute; the fixed surface contributes exactly zero inverse mass and
zero rotational response. The normal is oriented from the fixed surface toward
the dynamic body.

`FixedSurfaceContactImpulseResolver` consumes an already-established
`ContactObservation` whose BodyA identity is the fixed surface and BodyB is
the dynamic body. It solves coupled normal/tangent Coulomb response with explicit
restitution and provenance-bearing static/dynamic friction. A successful result
publishes the achieved immutable dynamic-body snapshot, contact-point velocity
evidence, world impulse on the body, and the equal/opposite reaction impulse on
the fixed surface. Inactive, separated, and non-closing contacts publish no
body state; a non-converged friction solve likewise publishes no partial state.

The off-centre full-tensor test checks that the body's world angular-momentum
change equals the moment of the applied contact impulse and that the fixed
surface's equal-and-opposite reaction moment balances it. Repeated identical
inputs are deterministic.

This is an isolated single-contact response primitive. It does not detect
geometry, represent moving or deformable surfaces, solve contact manifolds,
integrate the body, or provide tire/terrain, suspension, wheelset, or vehicle
dynamics. The existing two-dynamic-body `CoupledContactImpulseResolver`
contract is unchanged. Focused tests cover the one-body central effective mass, off-centre matrix
inversion and angular-momentum accounting, static and dynamic friction, central
impact, restitution, deterministic repetition, inconsistent observation
rejection, and inactive/separated no-impulse behavior. These are analytical
fixtures, not a claim of full contact-mechanics validation or empirical material
calibration.
