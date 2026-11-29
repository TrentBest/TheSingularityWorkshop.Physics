# Planetary stellar irradiance

**Status:** implemented first-order point-source radiation primitive on `development`.

`StellarRadiationSource` represents a configured isotropic source with explicit bolometric luminosity. It deliberately does not claim to solve stellar structure or infer luminosity from stellar mass, age, or composition.

At distance (r), top-of-atmosphere irradiance is:

[
F(r)=\frac{L}{4\pi r^2}
]

`PlanetaryStellarIrradiance.Sample` evaluates direct-beam incidence on a surface element using world-space positions and an outward normal:

[
F_{surface}=F(r)\max(0,\hat n\cdot\hat s)
]

The result is unattenuated direct-beam irradiance before atmospheric transmission, shadows, reflection, and absorption. It is suitable as a deterministic geometric input to a future regional planetary energy budget.

## Explicit limits

- Point-source, isotropic, bolometric luminosity.
- No stellar spectrum, finite angular disc, variability, flares, occultation, or multi-source radiative transfer.
- No atmosphere attenuation, cloud scattering, albedo, absorption, thermal storage, or emission.
- No planetary rotation/time integration; callers provide the current star and surface positions and surface normal.

Tests cover inverse-square distance scaling, cosine incidence, and the unilluminated side.
