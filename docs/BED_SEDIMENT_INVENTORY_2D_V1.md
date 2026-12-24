# Bed Sediment Inventory 2D — V1

## Purpose

`BedSedimentInventory2D` is an immutable per-cell inventory tied to one exact `GeologicalTerrainRevision2D`. It is the next state boundary after the evidence-backed material definition in [BED_MATERIAL_PROPERTIES_2D_V1.md](BED_MATERIAL_PROPERTIES_2D_V1.md).

It does not yet advance, erode, transport, settle, deposit, weather, or mutate terrain. It establishes where the quantities must live before any such process is implemented.

## Grid and revision identity

- Inventory dimensions and cell alignment come from the exact terrain revision.
- Terrain horizontal coordinates and elevations must declare metres (`LinearUnit == "m"`).
- Row-major indexing is `y * Width + x`.
- Cell area is `CellWidth * CellHeight` in square metres.
- The inventory retains the exact immutable terrain revision and its revision identity.

This does not implicitly align a `BathymetricShallowWaterSnapshot2D`. That snapshot currently exposes basin-local cell-centre arrays and cell dimensions, but no world origin, coordinate-frame identity, vertical datum, or terrain revision. A future coupling boundary must receive and validate an explicit alignment contract.

## Per-cell quantities

Each cell has one material identity in V1 and four independent inventories:

| Quantity | Unit | Meaning |
| --- | --- | --- |
| Bed solid volume | m^3 per cell | Mineral/solid material currently in the bed. |
| Bed pore volume | m^3 per cell | Void volume within the represented bed material. |
| Erodible solid volume | m^3 per cell | Subset of bed solid volume that the selected process may detach. |
| Suspended sediment mass | kg per cell | Sediment currently carried in suspension. |

All quantities are finite and non-negative. Erodible solid volume cannot exceed total bed solid volume. Every cell material ID must resolve to a supplied immutable `BedMaterialProperties2D` definition; dictionary keys must match those definitions' stable identities.

The material definition's density is not silently used to manufacture mass, and terrain elevation is not used to invent bed thickness. A lower bed-layer datum/thickness is not currently represented by `TerrainHeightField2D`; solid volume and pore volume are therefore explicit state inputs. Future conversion between solid volume and bed elevation must state the selected porosity convention and cell area.

## V1 limits

- One material identity per cell; no vertical stratigraphy or mixed grain-size fractions inside a cell.
- No bedload inventory yet.
- No pore-water or soil-moisture inventory.
- No suspended concentration conversion (that requires water volume and a defined mixing convention).
- No density/porosity reconciliation or inferred bed thickness.
- No erosion, hydraulic shear, sediment advection, settling, deposition, or terrain mutation.
- No hydrodynamic-grid alignment claim.

The next coupling step must preserve separate water volume, suspended sediment mass, bed solid volume, and bed pore volume. Every transfer must have a source and destination, and terrain revision plus inventory revision must be committed atomically.