# Fixed-temperature thermal boundary exchange

## Implemented model

`FixedTemperatureThermalBoundaryExchange` advances one existing `LumpedThermalState` against an explicitly declared ideal reservoir. The boundary is immutable and carries:

- environment temperature in kelvin;
- non-negative thermal conductance in watts per kelvin;
- model identity and version;
- evidence identity for the caller's boundary declaration.

For a constant body heat capacity (C = mc), conductance (G), initial body temperature (T_0), environment temperature (T_{env}), and interval (t), the analytical lumped-capacitance response is:

[
T(t)-T_{env}=(T_0-T_{env})e^{-Gt/C}
]

The signed energy transfer into the body is evaluated as:

[
Q_{body}=C(T_{env}-T_0)(1-e^{-Gt/C})
]

Positive transfer heats the body; negative transfer cools it. The returned immutable observation preserves the initial and final body snapshots, declared boundary, duration, signed transfer, actual reference-relative body sensible-energy change, equal-and-opposite ideal-boundary energy change, residual, tolerance, and balance decision.

## Numerical behavior

The dimensionless exposure (Gt/C) is evaluated through logarithms so an intermediate product (G t) does not overflow when the final quotient is representable. The factor (1-e^{-x}) uses a short series for small (x) to avoid cancellation and an asymptotic value of one for large (x). Final temperature is advanced directly from the analytical temperature-difference response rather than by inverting a reference-relative energy total; this preserves the reservoir limit when the body's reference temperature is far from its current temperature. All published state and energy values must remain finite; unrepresentable exchanges fail explicitly.

## Assumptions and truth boundaries

- The environment is an ideal fixed-temperature reservoir with unlimited capacity. Its temperature does not change.
- Conductance is caller-declared. The model does not infer area, convection coefficients, emissivity, radiation, fluid flow, or material properties.
- The body uses the constant specific-heat approximation already declared by `LumpedThermalState`.
- This is a lumped boundary condition, not a spatial heat equation, CFD, conjugate heat transfer, or a validated building/facility model.
- Nuclear-source input is not implicitly combined with this boundary. A higher-level experiment must compose independent exchanges explicitly.
- A successful energy audit checks the declared model boundary; it does not validate the real-world accuracy of the supplied conductance.

## Validation

Focused tests cover analytical heating and cooling, zero conductance, equal temperatures, monotonic approach without crossing equilibrium, small-interval stability, large-interval asymptotics, deterministic reruns, provenance preservation, invalid inputs, overflow rejection, and signed energy accounting.

The executable acceptance surface is [`FixedTemperatureThermalBoundaryExchangeTests`](../tests/TheSingularityWorkshop.Physics.Tests/Thermodynamics/FixedTemperatureThermalBoundaryExchangeTests.cs). This primitive is not a convection or radiation implementation.
