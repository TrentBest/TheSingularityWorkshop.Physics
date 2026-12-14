# Temperature-Dependent Thermal Conduction

## Status

Implemented bounded two-body reference model with focused tests. The model composes the existing caller-supplied piecewise-linear heat-capacity curves with the existing declared thermal-conductivity evidence contract. It is not a spatial heat equation or a general coupled thermal world.

## Model

For one explicit interval:

\[
Q_{1\rightarrow2}=\frac{kA}{L}(T_1-T_2)\Delta t
\]

where:

- \(k\) is the caller-declared thermal conductivity in W/(m·K);
- \(A\) is effective conducting area in m²;
- \(L\) is conducting path length in m;
- \(T_1,T_2\) are initial absolute temperatures in K;
- \(\Delta t\) is the explicit interval in seconds;
- positive \(Q\) transfers energy from body 1 to body 2.

Each body's final temperature is found by applying the signed energy transfer to its own mass and integrated specific-enthalpy curve. The curve integration and inversion are performed by `TemperatureDependentHeatCapacity`; this model does not approximate a variable heat capacity with its initial point value.

## Evidence and validation

Each body observation preserves the curve's material identity, evidence class, source/fixture identifier, source version, applicability conditions, mass, initial/final temperatures, and signed stored-enthalpy change. The result also preserves the exact conductivity definition, its conductance, geometry, interval, and signed internal transfer.

The focused tests cover:

- unequal initial temperatures and both transfer directions;
- energy cancellation between the two bodies;
- equal-temperature zero transfer;
- rejection of thermal-order reversal;
- heat-capacity curve range enforcement;
- conductivity validity-range enforcement;
- invalid mass, geometry, and conductivity units.

The test curves and conductivity in these fixtures are explicitly illustrative. They demonstrate numerical composition, not empirical predictions for a real material.

## Boundaries

- Bodies are lumped and internally isothermal.
- Conductivity is constant over the interval and is checked against its declared validity range at both initial temperatures.
- Heat capacity is piecewise linear and integrated by the existing curve model; no extrapolation is allowed.
- The transfer is an explicit one-interval update. If it reverses the initial temperature ordering, the interval is rejected rather than silently clamped or substepped.
- The update does not model contact resistance, changing area/path length, spatial gradients, convection, radiation, phase change, pressure dependence, uncertainty propagation, or automatic material-property matching.
- A result's signed pair residual is an energy-accounting diagnostic; it does not establish that the supplied properties represent a real material.

This is a reusable thermal bridge between two existing bounded primitives. It is not evidence of a fully coupled thermal simulation.
