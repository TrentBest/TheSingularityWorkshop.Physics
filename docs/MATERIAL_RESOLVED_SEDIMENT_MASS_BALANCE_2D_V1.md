# Material-resolved sediment mass balance (2D) — V1

## Purpose

`MaterialResolvedSedimentMassBalance2D` audits total sediment mass between two immutable `MaterialResolvedSedimentInventory2D` states. It is additive: the existing `SedimentMassBalance2D` API and schema remain unchanged.

The audit counts:

- Bed solid volume in each cell multiplied by that cell's evidence-backed solid density.
- Every sparse suspended fraction, in its already-integrated kilograms, retaining its material identity.

It excludes pore volume and erodible capacity. The composed inventory contract requires the legacy aggregate suspended-mass field to be zero, so suspended mass is not counted twice.

## Contract

```csharp
var audit = MaterialResolvedSedimentMassBalance2D.Evaluate(
    initialInventory,
    finalInventory,
    boundaryInputKilograms,
    boundaryOutputKilograms,
    absoluteToleranceKilograms);
```

The signed residual is:

`final mass − initial mass − boundary input + boundary output`

A positive residual is unexplained gain; a negative residual is unexplained loss. `IsBalanced` compares the absolute residual with the caller-supplied tolerance. The audit never normalizes, repairs, or otherwise mutates either inventory.

## Evidence and spatial requirements

- Every bed material used by a cell must provide positive solid density with the exact unit `kg/m^3`.
- Every material represented by a nonzero suspended fraction must also resolve to a material definition with positive evidence-backed density in `kg/m^3`. Suspended mass itself is already in kilograms; density is required to keep material definitions physically complete and auditable, not to reconvert that mass.
- When a material identity has density evidence in both compared states, conflicting density values or units are rejected.
- Initial and final grids must match in dimensions, cell dimensions, origin, coordinate frame, vertical datum, linear unit, and positive vertical direction. Terrain revision identities may differ.
- Boundary input, boundary output, and absolute tolerance must be finite and non-negative.

Mass accumulation uses compensated summation and checks conversion, accumulation, compensation, and residual for non-finite overflow.

## Scope and limits

This is a state-to-state conservation audit, not a transport or erosion solver. It does not calculate fluxes, infer boundary exchange, predict erosion, settle or deposit particles, alter bed volumes, or create terrain revisions. It does not validate the scientific quality of cited density evidence. Material identities are caller-owned stable identifiers; inconsistent density definitions for the same identity are rejected when both sides provide evidence.

## Validation

The focused tests cover closed-system bed-to-suspension conservation across multiple suspended materials, explicit boundary input/output, unexplained bed-mass changes, missing and wrong-unit density evidence, incompatible grids, tolerance behavior, invalid boundary values, and overflow.
