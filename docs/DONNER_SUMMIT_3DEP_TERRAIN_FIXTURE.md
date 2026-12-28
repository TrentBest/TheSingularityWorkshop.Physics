# Donner Summit USGS 3DEP terrain fixture

## Status

**Status:** Source-backed coarse heightfield sample

This fixture is the first real-world elevation sample for the Sacramento–Ogden Model Railway corridor. It was acquired by the FSM_REST bounded USGS 3DEP workflow and normalized into the existing Physics `TerrainHeightField2D` contract. It is not a second terrain authority, a renderer mesh, or a full-resolution terrain tile.

## Source evidence

- Provider: USGS 3D Elevation Program dynamic ImageServer.
- Acquisition workflow: https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/52223784244
- Workflow artifact ID: `18021760888`; source raster filename: `donner-summit-3dep-dem.tif`.
- Source raster SHA-256: `c79611e80b293952a3667f0bab32fb19c82439cad029453462e940af533d07a6`.
- Source raster: 512 × 550 Float32, EPSG:26910 (NAD83 / UTM zone 10N), 10.4247917 m square output pixels, nodata -9999.
- All 281,600 samples in the acquired raster were valid; observed output range 1814.69–2519.92.

The original GeoTIFF and the service response are retained in the 30-day workflow artifact while durable source storage is decided. The service export is a bounded dynamic-mosaic product, not the original source DEM tile or lidar point cloud. Requested output dimensions do not establish native source resolution.

## Physics fixture

Committed data: `samples/DonnerSummitTerrain/donner-summit-heightfield.v1.json`.

The JSON carries a zlib-compressed, little-endian UInt16 grid. Values reconstruct as:

```text
elevationMetres = baseElevationMetres + quantizedValue * quantizationMetres
```

- Grid: 64 × 64 samples, coarse overview preview.
- Grid spacing: approximately 84.5566 m X × 90.8446 m Y.
- Origin: centre of the southwest sample, EPSG:26910.
- Row order: south-to-north; column order: west-to-east.
- Quantization step: 0.1 m; base elevation: 1815.9 m.
- Coordinate frame: `EPSG:26910`; horizontal/vertical linear unit: `metre`.
- Positive vertical direction: `up`.
- Vertical datum: `UNVERIFIED:USGS-3DEP-CONUS-DYNAMIC-MOSAIC`.

The coarse grid deliberately preserves the datum uncertainty in the Physics object. USGS 3DEP CONUS products typically use metres and NAVD88, but this dynamic export did not embed a vertical CRS/datum tag or per-pixel source-tile lineage. Confirm the underlying source product before using absolute elevations for engineering, grade, clearance or authoritative simulation.

## Tests and next use

`tests/TheSingularityWorkshop.Physics.Tests/Geology/DonnerSummitTerrainHeightFieldTests.cs` decompresses the fixture, verifies its SHA-256, constructs the existing `TerrainHeightField2D`, and exercises bilinear elevation sampling, bounds rejection and surface-normal queries.

This proves that real source-derived elevation data fits the current Physics heightfield contract. It does not yet create a terrain mesh or connect the route line to the surface. The original 10.42 m raster remains the higher-resolution source for later tiled ingestion; this 64 × 64 grid is only the first coarse visual/physics integration sample.


## Terrain-draped reference polylines

`Physics/Geology/TerrainPolylineDraper.cs` adds a reusable consumer for source-backed horizontal route geometry. It requires an explicit coordinate-frame ID matching the `TerrainHeightField2D`, samples each ordered route vertex through the existing bilinear field API, accumulates horizontal measure, and returns terrain elevation plus an optional display offset.

The result preserves:
- horizontal coordinate frame and linear unit;
- vertical datum string and an explicit `IsVerticalDatumVerified` flag;
- sampled terrain elevation separately from offset display elevation;
- horizontal route measure and elevation range.

Callers may require a verified vertical datum for authoritative use. The Donner 3DEP fixture remains tagged `UNVERIFIED:USGS-3DEP-CONUS-DYNAMIC-MOSAIC`, so preview draping is allowed but the result remains explicitly non-authoritative. This is a geographic reference trace sampled on terrain, not a surveyed rail elevation profile.

The route overlay must be clipped to the heightfield's cell-centre sample domain, not the outer GeoTIFF pixel bounds. For this 64×64 fixture the sample domain is:
- X: 727526.4651368331 to 732853.5337017684 m;
- Y: 4352271.245942787 to 4357994.456592786 m.

The FSM_REST workflow now produces a four-edge, 78-vertex Donner route trace in EPSG:26910 clipped to exactly that domain. Physics tests exercise the generic draper; the Experiences integration will next pass the real route segment and this fixture through the browser-hosted runtime.
