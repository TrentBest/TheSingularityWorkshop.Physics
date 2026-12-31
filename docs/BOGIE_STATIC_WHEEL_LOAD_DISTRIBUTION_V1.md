# Static Bogie Wheel-Load Distribution — Contract v1

**Status:** reduced-order static vertical reaction calculation for a symmetric rigid two-axle bogie. This is not a suspension or dynamic load-transfer solver.

## Inputs and conventions

`BogieStaticWheelLoadDistribution` requires three explicit inputs:

- Total vertical load carried by the bogie, in newtons.
- Leading-to-trailing axle support-line spacing, in metres.
- Signed longitudinal centre-of-gravity offset from the axle midpoint, in metres; positive is toward the leading axle.

The model assumes the supplied load acts vertically downward, the two axle support lines provide vertical reactions, there is no external pitch moment, and the centre of gravity lies between the support lines. The bogie has no roll moment in this calculation, so each axle reaction is split equally between its left and right wheels.

The vertical load is supplied directly. The model does not infer it from mass, gravity, vehicle body state, track inclination, or a previous contact observation.

## Static equilibrium

For total load (W), axle spacing (L), and signed CG offset (x), the reactions are:

- Leading axle: (R_L = W(1/2 + x/L))
- Trailing axle: (R_T = W - R_L)
- Each wheel on an axle: one half of that axle's reaction.

The equations satisfy vertical force balance and the declared pitch-moment balance. A CG offset outside ([-L/2, L/2]) would require a negative reaction at one support in this two-support model, so construction rejects it. At either exact endpoint, one axle reaction is zero and `BothAxlesLoaded` is false.

## Deliberate limits

This is a static load-distribution primitive only. It does not calculate:

- vehicle or bogie mass properties, gravity, acceleration, pitch/roll moments, or dynamic load transfer;
- suspension spring/damper travel, anti-roll response, wheelset/bogie articulation, or coupler loads;
- left/right load imbalance, rail cant, track curvature, wheel/rail profile contact, flange contact, or contact pressure;
- a normal force from geometric coincidence, adhesion, friction, support persistence, or derailment.

The equal left/right split is an explicit symmetry assumption, not a measured or inferred property. The result can supply a declared static per-wheel normal-load assumption to a later isolated longitudinal rolling-contact fixture, but it is not a dynamic wheel/rail normal-load solver.

## Validation

Analytical tests cover centred loading, positive and negative CG offsets, load conservation, equal per-axle wheel split, zero reaction at a support-line CG limit, and rejection of invalid inputs or CG positions outside the support span.
