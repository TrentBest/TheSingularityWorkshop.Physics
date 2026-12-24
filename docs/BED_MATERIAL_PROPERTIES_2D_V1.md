# Bed Material Properties 2D — V1

## Purpose

`BedMaterialProperties2D` is an immutable, evidence-bearing definition of physical parameters that may later be used by a terrain/water/sediment coupling model. It deliberately does not calculate erosion, transport, deposition, or weathering.

The contract follows one non-negotiable rule: **unknown material properties remain unknown**. A material label, visual appearance, terrain shader, or convenient default is not evidence.

## Property evidence

Every supplied numeric parameter is a `MaterialPropertyEvidence` containing:
- a finite value;
- an explicit unit;
- a caller-owned evidence reference (measurement record, publication, calibration dataset, or assumption record);
- an evidence kind: measured, published reference, calibrated, or assumed.

The evidence reference is provenance, not a claim that this library has independently verified the external source. An assumed value remains explicitly marked as assumed.

## Supported fields

| Field | Unit | Validation | Additional definition |
| --- | --- | --- | --- |
| Solid/mineral density | kg/m^3 | greater than zero | Not bulk wet density. |
| Bed porosity | 1 | 0 ≤ n < 1 | Void-volume fraction of the bed bulk volume. |
| Representative grain size | m | greater than zero | Requires a caller-supplied statistic definition, e.g. a documented D50 basis. |
| Critical erosion shear stress | Pa | non-negative | Threshold evidence only; no shear calculation is performed here. |
| Erodibility coefficient | caller-declared law-specific unit | non-negative | Requires a stable governing erosion-law identity. |
| Settling velocity | m/s | non-negative | Validity conditions remain the responsibility of the referenced evidence/model. |

Canonical units are intentionally strict for the fixed-unit fields. The type does not silently convert g/cm^3, percent, millimetres, kPa, or cm/s. Conversion must be explicit upstream and should retain the source units in provenance where needed.

The erodibility coefficient is not assigned a universal unit because its dimensional form depends on the selected constitutive law. A coefficient cannot be supplied without both an explicit unit expression and law identity.

## What this does not provide

This is a material-property definition, not a spatial material map or a sediment state. It does not provide:
- per-cell bed solid volume or erodible inventory;
- pore-water storage, saturation, permeability, cohesion, or strength;
- grain-size distributions or multiple sediment fractions;
- bed shear stress or a hydraulic friction closure;
- erosion, entrainment, suspended/bedload transport, settling, or deposition;
- terrain mutation, weathering, or a coupled water/sediment solver.

In particular, no material density or porosity is guessed from a name such as "sand", "silt", "granite", or "soil".

## Validation expectations

Tests cover:
- preserving absent/unknown values as null;
- preserving each value, unit, evidence reference, and evidence kind;
- finite values and non-empty provenance;
- physical range checks;
- strict canonical units without implicit conversion;
- mandatory grain-statistic definition and erosion-law identity.

A future sediment state must keep solid mineral volume, bed pore volume, suspended sediment mass, and water volume distinct. This contract is only the first material-evidence building block; it does not claim those inventories exist yet.
