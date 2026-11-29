# Icosphere planetary surface foundation

**Status:** deterministic icosphere topology and spherical cell geometry implemented on `development`.

## Why an icosphere

An icosphere starts from twenty approximately uniform triangular faces and recursively subdivides each face into four. Projecting each new midpoint back onto the sphere produces a geodesic triangular surface. Unlike latitude/longitude grids, it avoids a pair of polar singularities and the severe cell-size convergence near the poles.

For subdivision level (n):

[
F_n=20\cdot4^n,\qquad V_n=10\cdot4^n+2
]

The first levels are 20, 80, 320, 1,280, 5,120, and 20,480 triangular cells. This growth is predictable and should be budgeted before selecting a simulation resolution.

## Physics primitive

`IcosphereSurfaceMesh3d.Create(radius, subdivisionLevel)` returns immutable sphere vertices, outward-wound triangle indices, normalized cell-center directions, spherical triangle areas, outward normals, and three neighboring cell indices per cell. Cell areas use spherical excess, so their sum matches the sphere's surface area within floating-point tolerance.

This gives planetary systems stable regional cells on which later models can store surface composition, albedo, heat capacity, temperature, moisture, pressure exchange, and terrain descriptors. The mesh itself does not invent those fields or run a climate model.

## Keep simulation and presentation resolution separate

The icosphere is a world-domain topology, not a command to simulate every cell at every cadence or render every triangle.

- **Physics** owns planetary state and the accuracy/resolution needed for physical interactions. Coarse global cells can be refined in regions where gradients, events, or interactions demand it.
- **Renderer** already has observer-distance horizons and representation targets (semantic, aggregate, distant, near, interactive). It should select an appropriate representation and cadence for each observer; it must not silently alter authoritative physical state.
- **Visualize** consumes the selected geometry and frame through its backend-neutral geometry/frame contracts. It should not become a second planetary simulator.

A later adaptive hierarchy must preserve parent/child area, conservation across refinement boundaries, deterministic identity, and stable neighbor exchange. Rendering LOD may be independent from physical refinement: a distant planet can render as a low-cost silhouette while its atmosphere and orbital state continue at their required physical cadence.

## Deliberate boundaries

This first implementation is a uniform subdivision level, not yet an adaptive icosphere hierarchy. It does not include UV seams, GPU buffers, terrain displacement, climate fields, or renderer-specific LOD. Maximum level is bounded to seven to keep accidental allocations controlled.
