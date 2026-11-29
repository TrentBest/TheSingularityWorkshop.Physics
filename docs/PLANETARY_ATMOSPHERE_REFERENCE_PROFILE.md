# Planetary atmosphere reference profile

**Status:** implemented deterministic first-order Physics primitive on `development`. This is a radial reference atmosphere, not a coupled climate/weather or complete planetary system.

## Model

`PlanetaryAtmosphereDefinition` binds a spherical planet's mass and mean radius to surface atmospheric boundary conditions and a well-mixed ideal-gas composition. Each constituent declares a stable species ID, molar mass (kg/mol), and mole fraction. Fractions must sum to one and species IDs must be unique.

At altitude (h), spherical Newtonian gravity is:

[
g(h)=\frac{GM}{(R+h)^2}
]

The mixture mean molar mass is (\bar M=\sum_i x_iM_i). The temperature profile is a caller-declared linear lapse rate with a declared minimum temperature. Hydrostatic pressure is integrated radially:

[
\frac{dp}{dh}=-\frac{p\bar M g(h)}{R_uT(h)}
]

A fixed-step fourth-order Runge-Kutta integrator provides deterministic pressure samples. The returned state includes pressure, temperature, gravity, mass density, molecular number density, mean molar mass, and local pressure scale height. Density and number density follow the ideal-gas equation of state.

## Explicit limits

- Spherical symmetry; no latitude/longitude or local terrain datum.
- Well-mixed composition; no molecular diffusion, condensation, photochemistry, atmospheric escape, or phase changes.
- Prescribed lapse-rate temperature; no solar radiative transfer, thermal inertia, convection, winds, or weather.
- No coupling to hydrodynamic vehicle forces or thermal protection yet.
- The integration step is an explicit caller input; callers should converge it for their altitude range and accuracy needs.

This primitive is the first reusable environmental input for future atmospheric flow and vehicle-entry models. It intentionally does not replace the existing Newtonian gravity field or orbital stepper.
