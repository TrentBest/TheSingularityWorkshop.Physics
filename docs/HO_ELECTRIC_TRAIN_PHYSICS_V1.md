# HO Electric Train Motion — Physics Contract v1

**Status:** first reduced-order model implementation. This is a model-scale HO electric locomotive path, not a scaled-down prototype diesel-electric model and not a general multibody rail simulator.

## Ownership and causality

Experiences owns authored HO track-piece geometry, connector topology, layout revisions, selected locomotive/car identities, and player/controller intent. Physics owns the force and energy calculations and the resulting train state. Renderer and Visualize consume calculated state; they do not place the train on a spline or overwrite its position.

The controller submits throttle in [0, 1], brake force in newtons, and direction (-1, 0, +1). It never supplies speed or position. Physics integrates distance and speed from calculated forces over a bounded fixed timestep.

The route coordinate is a scalar distance state. The accepted track layout supplies local grade and track power at the train's current route location. A route centreline or spline may be used to map the calculated distance to a world-space pose for presentation, but it is not the movement solver and must not pull the train back onto the curve.

## Implemented model

HoElectricTrainStepper currently models:

- One equivalent DC motor with resistance, torque constant, back-EMF constant, current limit, gear ratio, and gear efficiency.
- Explicit locomotive mass, driven-wheel radius, equivalent driven-wheel rotational inertia, adhesion coefficient, and rolling resistance.
- A consist snapshot of passive car masses and rolling-resistance coefficients.
- Explicit track supply voltage and current limit.
- Local grade force, normal load, adhesion-limited tractive effort, brake force, wheel angular speed, wheel surface speed, and a reported slip ratio. Requested and achieved tractive-force observations are signed in the positive route-coordinate direction, including reverse propulsion.
- Electrical input power and cumulative electrical energy consumed.
- Fixed-step longitudinal state evolution and a reversal policy that brakes to rest before propulsion in the opposite direction.

The locomotive profile carries a stable parameter-set identity, a provenance/rationale string, and a maturity classification (illustrative, derived, fitted, or validated). These are surfaced in every step observation. The default profile is explicitly illustrative and not manufacturer-calibrated; callers must replace it with source-backed or fitted parameters before making product-performance claims. The same maturity currently applies to the complete parameter set rather than to each individual parameter independently. The electrical model is a reduced-order DC motor model. It is not a circuit-level model of a controller, PWM waveform, pickup contact, wiring resistance, track voltage drop, motor thermal state, or current protection. Supply voltage and current limit are explicit inputs supplied by the track/power integration layer.

## Equations

For motor angular speed omega_m, supply voltage V_s, throttle u, back-EMF constant K_e, motor resistance R, and current limit I_max:

I = clamp((u V_s - K_e |omega_m|) / R, 0, I_max)

T_m = K_t I,  T_w = eta G T_m,  F_requested = T_w / r_w

The rail contact force is bounded by the declared Coulomb adhesion envelope:

|F_rail| <= mu N,  N = m g cos(theta)

The grade load is F_grade = m g sin(theta). Rolling resistance uses the mass-weighted consist coefficient and the local normal load. The resulting net longitudinal force advances train velocity and route distance using a semi-implicit fixed step. When requested tractive effort exceeds the adhesion envelope, the contact force is capped and the residual wheel torque increases wheel rotation; this is reported as wheel slip.

## Current limits

This first vertical slice is intentionally one-dimensional. It does not yet solve individual wheel/rail contact patches, bogie yaw/roll/pitch, lateral guidance, wheel profile/flange contact, track gauge defects, switch frogs, rail joints, suspension travel, coupler slack, draft/buff forces, derailment, rigid-body collisions, impact damage, or permanent deformation. Those must be added as independently validated models rather than implied by this longitudinal result.

The current consist aggregates passive car mass and rolling resistance. It does not yet calculate separate car positions or coupler loads. A train collision/deformation model therefore does not exist yet; no crash animation should be presented as a Physics result until contact, impact, material response, and post-impact state are calculated.

## Validation

HoElectricTrainStepperTests checks zero-supply behavior, bounded motor output, adhesion overload and wheel slip, consist-mass effects, safe direction reversal, deterministic fixed-step repeated route progression, and invalid command/timestep rejection. The repeated-route test derives route progress from integrated distance; it does not assign vehicle position or use a spline as the motion authority.

## Next physical slices

1. Track-supply distribution, pickup contact, voltage drop, and multiple locomotives.
2. Individual wheelsets/bogies and 3D wheel-rail contact with lateral and vertical constraint forces.
3. Per-car rigid-body motion and compliant couplers, including draft/buff load and slack.
4. Swept collision detection and contact response for train-to-train, train-to-obstacle, and derailment events.
5. Material-specific wheel, rail, body, and coupler deformation/failure with energy accounting and recoverable wreck state.

Each slice must expose units, frames, assumptions, deterministic replay evidence, and explicit maturity. The first parameter-set metadata is a whole-profile maturity label; per-parameter source records and calibration evidence remain a follow-up before any fitted/validated claim.
