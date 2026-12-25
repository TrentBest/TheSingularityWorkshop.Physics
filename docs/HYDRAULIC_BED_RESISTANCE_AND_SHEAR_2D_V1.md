# Hydraulic bed resistance and shear — V1

## Purpose

This slice calculates a bounded bed-shear observation from the existing immutable depth-averaged shallow-water snapshot. It does not change or add friction to the fixed-bed basin's momentum update. It provides a separately testable forcing observation for later sediment coupling.

## Closure and units

For each supported wet cell, V1 uses the Darcy-Weisbach relation:

`tau_b = f_D rho_w |u|^2 / 8`

- `tau_b`: bed-shear magnitude, pascals (N/m²).
- `f_D`: Darcy friction factor, dimensionless; supplied per cell with an evidence reference and evidence kind.
- `rho_w`: water density, kg/m³; supplied with explicit evidence.
- `u`: depth-averaged horizontal velocity vector, m/s, from the exact water snapshot.

The reported vector is opposite the depth-averaged velocity. The calculation is a depth-averaged resistance closure, not a resolved turbulent boundary layer or a claim that the supplied friction factor is appropriate for every flow regime. The friction factor is not inferred from terrain slope, material name, or shader. Calibration and validity remain the caller's responsibility.

## Analytical hydraulic reference

The test suite includes the idealized, very-wide, steady, fully developed laminar open-channel limit (plane-Poiseuille profile). For flow depth `h`, depth-mean velocity `U`, kinematic viscosity `nu`, and energy slope `S`:

- `U = g S h^2 / (3 nu)`
- Hydraulic diameter `D_h = 4 h`, so `Re_D = 4 h U / nu`
- The corresponding Darcy friction factor is `f_D = 96 / Re_D`
- Bed shear is `tau_b = rho_w g h S = f_D rho_w U^2 / 8`

The controlled test uses `Re_D = 80` and verifies that the implementation reproduces the independently expressed gravity/slope shear. This is an idealized analytical limit, not a general friction-factor correlation for turbulent natural streams. Real channel roughness, vegetation, bedforms, nonuniform flow, and transition effects remain outside V1.

## Wet/dry handling

- Exactly zero depth is reported as `Dry`, with zero shear.
- Positive depth at or below the caller's explicit minimum supported depth is `NearDry`, with zero shear and no calculated claim.
- Only cells deeper than that cutoff receive a calculated shear value.
- The result and resistance are bound to the exact same immutable snapshot instance. A new water state requires new resistance evidence and a new result.

## Boundaries and limitations

This is a cell-centred post-processing closure. It does not alter water momentum, represent wall/obstacle drag, resolve vertical velocity profiles, calculate friction factors, or model open-boundary losses. It is not an erosion threshold test or sediment solver. The existing fixed-bed shallow-water solver remains unchanged.

## Validation

Analytical tests check the Darcy-Weisbach magnitude, direction opposite flow, dry and near-dry outcomes, per-cell dimensionless factor requirements, explicit water-density units, exact snapshot binding, and overflow rejection. The factors and density in tests are explicitly marked assumed controlled-test evidence; they are not empirical material calibration.

Before erosion is implemented, the friction-factor selection and validity range need independent hydraulic references and calibration. A shear value alone does not authorize erosion.
