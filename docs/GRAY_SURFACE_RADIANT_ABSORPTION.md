# Gray surface radiant absorption

**Status:** implemented bounded evaluator. This document describes one gray-band energy-accounting step; it is not a general illumination or radiative-transfer model.

## Purpose

`GraySurfaceAbsorption.Calculate` converts an already-resolved incident irradiance observation into an absorbed radiant-power interval for one identified receiving surface. It composes two explicit inputs:

1. Incident gray irradiance at the surface, in watts per square metre, with source identity, source revision, logical tick, and source provenance.
2. A known, condition-qualified `PropertyValueRecord` for `optical.absorptance.gray`, with dimensionless unit `1`, material identity, uncertainty, and material-property provenance.

For receiving area `A`, incident irradiance `E`, and gray absorptance `alpha`:

```text
P_incident = E * A
P_absorbed ∈ [E * A * alpha_min, E * A * alpha_max]
```

The evaluator preserves an absorptance range as a power range. It does not collapse uncertainty to a midpoint or invent a missing value.

## Executable contract

- Model identity: `physics.radiation.gray-surface-absorption.v1`.
- The source irradiance is already evaluated at the receiving surface. Source geometry, distance, visibility, orientation, incidence angle, and propagation are upstream responsibilities and are not calculated here.
- The supplied irradiance is explicitly gray-band/reduced-order input. No spectrum or wavelength weighting is inferred.
- The property fact must be `Known`, use `optical.absorptance.gray`, have unit `1`, match the receiving material ID, and have bounds inside [0, 1].
- `Unknown`, `NotApplicable`, `NotReportedBySource`, `OmittedFromProfile`, and `OutOfModelRange` are not zero absorptance and are rejected.
- Incident irradiance must be finite and non-negative; area must be finite and positive; the logical tick must be non-negative.
- The result retains source revision and provenance, material-property conditions, declared uncertainty and provenance, source/material/surface identities, model identity, and logical tick.
- Overflow is rejected. The result is immutable and has no hidden timestep or mutable state.

The focused acceptance suite is `tests/TheSingularityWorkshop.Physics.Tests/Radiation/GraySurfaceAbsorptionTests.cs`. Its illustrative fixture is test data only, not an empirical claim about aluminium or any other material.

## Ownership boundary

Physics owns the incident-energy and absorbed-power quantities represented by this evaluator. The caller owns the source observation and its revision. Material-property evidence remains in the existing `PropertyValueRecord` / `MaterialPropertyProfile` system; this evaluator does not interpolate, condition-match, or fill missing material facts.

Visualize may consume the immutable observation to drive a physically labeled display. Renderer owns observer-relative relevance and presentation scheduling. Neither consumer may change the absorbed-power result or reinterpret it as a color, exposure value, or GPU light.

This evaluator does **not** calculate reflected or transmitted power. The unabsorbed remainder must not be labeled reflection: transmission, scattering, and other channels have not been modeled. It does not update `LumpedThermalState` or `PhaseChangeThermalState`; a later energy-coupling step must declare its own timestep, energy ledger, receiving state, and validity checks.

## Explicit exclusions

This is not solar-spectrum integration, atmospheric transmission/scattering, finite-area view factors, enclosure transport, flame radiation, arbitrary light propagation, shadowing, a BRDF/BSDF, refractive optics, a lighting renderer, or a general thermal-radiation solver. The existing `ThermalRadiation` pairwise gray-surface exchange remains a separate model with its own assumptions; it must not be conflated with incident illumination or surface absorption.
