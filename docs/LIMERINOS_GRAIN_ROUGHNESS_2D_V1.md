# Limerinos grain roughness and Darcy resistance — V1

## Purpose

This is the first empirical, bounded friction-factor predictor in the terrain-evolution chain. It estimates the grain-related Manning roughness from a measured bed-particle D84 and hydraulic radius, then converts that result to the Darcy-Weisbach friction factor consumed by `HydraulicBedResistance2D`.

It does not infer roughness from a material name, shader, terrain slope, or representative D50. It requires a D84 observation and an explicit declaration that the empirical reach conditions apply.

## Published relation

Limerinos (1970), USGS Water-Supply Paper 1898-B, studied 11 California stream sites and 50 current-meter discharge measurements. The SI form used here is:

`n = 0.0926 × 1.219 × R^(1/6) / (1.16 + 2 log10(R / D84))`

- `n`: grain-related Manning coefficient, s/m^(1/3).
- `R`: hydraulic radius, m.
- `D84`: intermediate particle diameter at the 84th percentile, m.

The Darcy-Weisbach open-channel conversion is:

`f_D = 8 g n² / R^(1/3)`

The calculation retains the measured D84 evidence and reach-applicability reference in the output provenance. The factor is dimensionless and can be supplied to the per-cell `HydraulicBedResistance2D` field for the matching water snapshot.

## Enforced applicability

V1 refuses extrapolation beyond the reported data envelope:
- hydraulic radius: 1–6 ft (0.3048–1.8288 m);
- D84: 1.5–250 mm (0.0015–0.25 m);
- subcritical flow: Froude number below 1.

The caller must also explicitly attest, with an evidence reference, that the reach is high in-bank, straight, gravel-bed, minimally vegetated, and has small bed-material transport. These are not inferred from the shallow-water grid.

This is a grain-roughness estimate, not total channel resistance. It excludes vegetation, meandering, obstructions, cross-section irregularity, bedforms, and other form drag. It is not a universal river law and should not be applied to low-gradient fine-sand beds, steep headwaters, floodplains, vegetated banks, supercritical flow, or shallow overland flow without a separately justified method.

## Relationship to bed shear

The resulting Darcy factor is used with the existing depth-averaged observation:

`tau_b = f_D rho_w |u|² / 8`

This provides a bounded hydraulic forcing estimate only. It does not change the fixed-bed shallow-water solver and does not establish that a material erodes. Critical shear, erodibility, bed inventory, sediment transport, and mass conservation remain separate gates.

## Validation

Tests reproduce the published SI equation and independently apply the Darcy conversion, verify provenance and units, and reject out-of-range hydraulic radius, particle size, unsupported reach conditions, supercritical flow, and invalid gravity. These are equation/contract tests, not field calibration or a claim of natural-stream prediction accuracy.

## References

- Limerinos, J. T. (1970). *Determination of the Manning coefficient from measured bed roughness in natural channels*. USGS Water-Supply Paper 1898-B. https://doi.org/10.3133/wsp1898B
- USACE HEC-RAS Hydraulic Reference Manual, section on Limerinos (1970) applicability and reported data range: https://www.hec.usace.army.mil/software/hec-ras/documentation/HEC-RAS_6.0_Reference_Manual.pdf
- USACE HEC-RAS 2D Sediment Technical Reference, Limerinos applicability (high in-bank, straight gravel-bed, Fr < 1): https://www.hec.usace.army.mil/confluence/rasdocs/d2sd/ras2dsedtr/6.4/model-description/bedform-geometry-and-hydraulic-roughness/bed-roughness-predictors

## Per-cell resistance-field construction

`HydraulicBedResistance2D.FromLimerinosGrainRoughness` builds a complete row-major Darcy-factor field bound to the exact `BathymetricShallowWaterSnapshot2D`. It requires three explicit per-cell inputs, each with exactly `Width × Height` entries:

- independently established hydraulic radius in metres;
- evidence-bearing D84 in metres;
- caller-declared Limerinos applicability with a reach evidence reference.

No hydraulic radius is inferred from depth, and no reach condition is inferred from water state. A missing cell input or any cell outside the empirical envelope rejects the whole field; no partial resistance observation is returned. The resulting factor at each cell retains its D84 and reach-declaration provenance. The exact snapshot identity is preserved for the subsequent bed-shear calculation.

Tests verify per-cell correspondence, provenance retention, snapshot binding, and rejection of incomplete arrays. This is still a closure assembly step, not a coupled hydraulic calibration or erosion model.
