# Bogie Vertical Force Balance V1

## Purpose

`BogieVerticalForceBalance` connects the accounted four-corner suspension support from `BogieCornerSuspensionLoadSet` to a one-dimensional sprung-body equation of motion.

The declared positive vertical axis is the upward normal of the supplied `TrackLocalFrame`. Suspension support and external vertical force are positive upward. Gravity is supplied as a non-negative downward acceleration magnitude.

For sprung mass (m), gravity magnitude (g), four-corner suspension support (S), and signed external vertical force (F_e):

[
F_{net} = S + F_e - mg
]

[
a_{vertical} = F_{net}/m
]

The result exposes support, weight, external force, net force, and upward-positive acceleration. `Result.ToWorldAcceleration(trackFrame)` maps the scalar vertical acceleration onto the frame's world-space normal so a caller can explicitly pass that vector to `RigidBodyIntegrator.Advance`.

## Inputs and validation

- Four-corner support must be a finite non-negative total from a completed `BogieCornerSuspensionLoadSet` evaluation.
- Sprung mass must be finite and strictly positive, in kilograms.
- Gravity must be finite and non-negative, in metres per second squared.
- External vertical force must be finite and signed, in newtons.
- Non-finite intermediate force or acceleration arithmetic is rejected.

## Scope and limitations

This is a one-axis force-balance calculation, not a complete bogie dynamics solver. It does not integrate a body or update corner compression; the caller supplies achieved corner compression and compression velocity to the preceding suspension evaluation. It does not solve pitch, roll, anti-roll coupling, unsprung mass, wheel/rail contact, articulated constraints, hard-stop impacts, or derailment. It assumes the supplied corner support acts along the declared track-frame normal and that the supplied sprung mass is the mass represented by this vertical equation.

It does not reconcile dynamic support with `BogieStaticWheelLoadDistribution`; that remains a separate static two-support reaction calculation. No dynamic equilibrium is implied unless the computed net force is zero for the explicit inputs.
