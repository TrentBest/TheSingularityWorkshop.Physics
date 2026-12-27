# Settled Sediment Layer Geometry 2D — V1

## Purpose

`SettledSedimentLayerGeometry2D.Project` converts the material-resolved settled surface inventory from integrated mass into per-material solid/pore/bulk volume contributions and per-cell deposit thickness. It is the first geometric interpretation of the mass-only settled surface store.

## Governing conversion

For each cell/material fraction:

\[
V_s = \frac{M}{\rho_s}
\qquad
V_b = \frac{V_s}{1-\phi}
\qquad
V_p = V_b - V_s
\qquad
\Delta z = \frac{\sum_m V_{b,m}}{A_{cell}}
\]

where:

- \(M\) is settled mass in kg;
- \(\rho_s\) is evidence-backed solid density in kg/m³;
- \(\phi\) is evidence-backed bed porosity in [0,1);
- \(V_s\), \(V_p\), and \(V_b\) are solid, pore, and bulk deposit volumes in m³;
- \(A_{cell}\) is terrain cell plan area in m²;
- \(\Delta z\) is bulk deposit thickness in metres.

Each material contribution remains separately addressable in the result. Per-cell volume arrays are deterministic row-major sums of those contributions.

## Evidence and failure behavior

- The source settled inventory must already be bound to a metre-based immutable terrain revision.
- Every material with nonzero settled mass must provide positive solid density in exact kg/m³ units and porosity in exact dimensionless units.
- Missing density or porosity is an explicit failure; no material-name defaults are inferred.
- Non-finite/overflowed volume or thickness calculations fail rather than emit invalid geometry.
- Empty cells produce zero volume and zero thickness.

## Deliberate limits

This is a projection, not a terrain mutator or sediment transport solver. It does not change the source inventory, terrain revision, substrate bed, or water state. Material bulk volumes are added within a cell; V1 does not model mixing, compaction, sorting, grain packing, stratigraphic order, lateral spreading, substrate displacement, or a lower deposit datum. The reported thickness is a cell-average bulk thickness over the plan area, not a resolved free-surface shape.

A later terrain-evolution transaction must explicitly decide how this layer is combined with substrate geometry, how deposits are spatially redistributed, how porosity evolves, and how event/revision identity is committed. This projection alone does not authorize an elevation update.

## Validation

Focused tests cover the mass-to-volume equations, non-square cell area, additive multi-material contributions, deterministic material ordering, missing density/porosity evidence, zero porosity, and empty inventories.
