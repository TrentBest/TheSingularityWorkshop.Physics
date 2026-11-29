# Atmospheric entry load reference model

**Status:** implemented first-order load calculation on `development`.

`AtmosphericEntryLoads.Calculate` consumes a local `PlanetaryAtmosphereSample` and vehicle/wind velocities in the same world frame. It returns relative airspeed, dynamic pressure, drag force, local atmospheric state, and a stagnation-region convective heat-flux estimate.

[
q=\frac12\rho v_{rel}^{2}
]

[
\dot q=k\sqrt{\frac{\rho}{R_n}}v_{rel}^{3}
]

The heating coefficient (k) is deliberately caller-supplied and must be calibrated for the selected gas, geometry, and unit convention. The nose radius (R_n) is an effective stagnation radius. The model does not infer vehicle geometry or material response.

This is an initial coupling point between planetary atmospheric density and vehicle loads. It does not model compressible flow fields, shock-layer chemistry, ionization, radiative heating, ablation, thermal protection response, lift, or aerodynamic moments. Those remain explicit future work rather than implied capabilities.
