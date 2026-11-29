# Pairwise thermal radiation exchange

## Purpose

`ThermalRadiation.CalculateParallelSurfaceExchange` computes net radiant heat-transfer power between two identified, facing, large parallel diffuse-gray surfaces. It is a reusable physical interaction for vehicle hull layers, thermal test fixtures, and idealized surface/environment exchanges.

This is a calculation primitive. It does not advance a thermal state by itself. A time-integrated energy transfer is power multiplied by an explicitly chosen duration, and applying that energy to a material must use a supported thermal-state model with its own property-validity range.

## Governing equation

For two large parallel gray surfaces with unit view factor and a transparent, non-participating gap:

[
\dot Q_{1\rightarrow2} =
\frac{\sigma A (T_1^4-T_2^4)}
{1/\epsilon_1+1/\epsilon_2-1}
]

where:

- `Q-dot` is signed net radiant power in watts (W); positive means surface 1 loses energy to surface 2.
- `sigma` is the Stefan-Boltzmann constant, (5.670374419\times10^{-8}\;W/(m^2 K^4)).
- `A` is the common facing exchange area in square metres.
- `T1` and `T2` are absolute surface temperatures in kelvin.
- `epsilon1` and `epsilon2` are hemispherical emissivity fractions in [0, 1].

The denominator represents the two-surface radiative resistance. If either emissivity is zero, the effective emissivity and net exchange are zero in this model.

## Scope and assumptions

- Both surfaces are large, parallel, and fully facing one another (unit view factor).
- Surface temperature and emissivity are spatially uniform and constant during the observation.
- Surfaces are diffuse-gray; spectral dependence is not represented.
- The intervening medium is transparent and non-participating.
- The result is net pairwise exchange, not gross emission from either surface.

This model does **not** calculate atmospheric greenhouse absorption/emission, clouds, spectral radiative transfer, finite-surface view factors, enclosure reflections, solar absorption, conduction, convection, ablation, or transient spatial temperature gradients. Those are separate models and must be coupled through explicit energy boundaries.

## Determinism and validation

The operation is an algebraic evaluation with no hidden time step or mutable state. Inputs are finite and unit-bounded; temperatures are non-negative, emissivities lie in [0, 1], area is positive, and surface IDs are distinct. Non-finite results are rejected.

The NUnit suite checks the blackbody limit, sign reversal, equal-temperature equilibrium, zero-emissivity limit, identity validation, invalid inputs, and overflow rejection.

## Composition path

A future surface-energy step can combine separately modeled terms:

1. Direct stellar irradiance and an explicit atmospheric-transmission model.
2. Absorbed shortwave energy using material/surface albedo.
3. Longwave radiation exchange using this pairwise primitive or a more general enclosure model.
4. Convection with a declared atmosphere/wind boundary condition.
5. Conduction between material layers.
6. Sensible and latent storage using the existing lumped and phase-change thermal states.

The combined step must publish an energy ledger that distinguishes incident, reflected, emitted, absorbed, conducted, convected, stored, and unaccounted energy. Do not add these terms until their boundaries and signs are explicit.
