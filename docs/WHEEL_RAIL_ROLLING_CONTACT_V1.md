# Wheel–Rail Rolling Contact — Reduced-Order Contract v1

**Status:** first analytical wheelset/contact primitive. This is not yet a multi-wheel bogie, lateral rail-guidance, suspension, or derailment solver.

## Scope and conventions

`WheelRailRollingContact` couples one vehicle's longitudinal translation to one equivalent wheelset's rotation through a single Coulomb-limited tangential contact impulse.

- Vehicle mass: kg.
- Wheelset rotational inertia about its axle: kg·m².
- Wheel radius: m.
- Normal load: N.
- Adhesion coefficient: dimensionless.
- Vehicle speed: m/s in the positive route-coordinate direction.
- Wheel angular velocity: rad/s, positive when the wheel rolls forward.
- Timestep: s, finite and positive.
- Impulse: N·s; reported average contact force: N.

The wheel/rail contact-point slip speed is:

`slip = vehicleSpeed - wheelRadius * wheelAngularVelocity`

The model assumes one equivalent wheelset and a constant supplied normal load over the step. It does not calculate the normal load, lateral flange force, rail profile, suspension travel, wheel conicity, or vehicle pose.

## Solver

The generalized inverse mass for the coupled longitudinal and wheel-spin coordinates is:

`K = 1 / vehicleMass + wheelRadius² / wheelsetRotationalInertia`

The impulse required to eliminate initial slip is:

`J_required = -slip / K`

The Coulomb adhesion bound over the timestep is:

`|J| <= adhesionCoefficient * normalLoad * deltaTime`

The applied impulse is the required impulse clamped to that bound. Positive impulse acts on vehicle translation in the positive route direction and applies the equal/opposite tangential impulse to wheel spin. The result reports pre/post slip, requested/applied/maximum impulse, average contact force, and contact regime.

Frictional energy dissipation is calculated from the kinetic-energy change of the coupled translational/rotational system. Negative or non-finite energy loss is rejected (apart from tiny floating-point roundoff at zero).

## Contact regimes

- **NoSlip:** initial contact-point slip is exactly zero; no impulse is applied.
- **Sticking:** the required impulse is within the adhesion bound and post-step slip is removed within numerical precision.
- **Sliding:** the required impulse exceeds the adhesion bound; residual slip remains.

This is a one-step impulse projection, not a continuous compliant contact law. The supplied normal load and adhesion coefficient are explicit inputs; no material coefficient is inferred.

## Validation

Analytical fixtures cover:
- a sticking impulse that removes slip while conserving generalized momentum;
- an adhesion-limited impulse that leaves residual slip and reports force;
- an already-rolling state that remains unchanged;
- invalid mass, adhesion, and timestep inputs.

## Next articulated slice

Extend from this equivalent wheelset to explicit wheel pairs and bogies only after track-local tangent/normal/binormal frames, lateral contact candidates, load distribution, and suspension/constraint assumptions are supplied by the owning track/vehicle model. Derailment must remain a calculated loss-of-support transition with evidence, not a route-marker event.
