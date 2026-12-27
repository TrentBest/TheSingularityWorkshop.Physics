# Settled Sediment Terrain Deposition 2D v1

SettledSedimentTerrainDeposition2D converts an already-settled, material-resolved surface inventory into an immutable geological terrain candidate.

## Contract

For each terrain cell, the geometry projection supplies bulk deposit volume from evidence-backed material density and porosity. The terrain mapping is:

    elevation_next[cell] = elevation_source[cell]
                         + bulk_deposit_volume[cell] / cell_plan_area

V1 requires metre-based terrain and a declared positive-up vertical convention. It treats each cell-centred terrain sample as the representative surface elevation for that plan-area cell. It preserves grid dimensions, spacing, origin, coordinate frame, vertical datum, units, and vertical direction.

## Accounting and provenance

The result reports total deposited mass (kg), solid volume (m³), pore volume (m³), and bulk volume (m³). The event record captures source/result revision identities, event identity, time interval, model and algorithm versions, and serialized accounting parameters.

The conversion does not create or destroy sediment mass. It maps the already-accounted bulk deposit geometry onto the height field. The candidate remains uncommitted; callers must use GeologicalTerrainRevisionStore2D.TryCommit with the expected source revision identity.

## Explicit limits

This is not an erosion, transport, or settling solver. It does not compact deposits, mix materials, define stratigraphic order, displace substrate, or feed changed bed elevations back into the fixed-bed shallow-water solver. Those require separately validated contracts. The cell-centred height-field representation also cannot express overhangs or multiple exposed surfaces.
