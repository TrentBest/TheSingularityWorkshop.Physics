# Brush-filament evidence profile: WYTEX 6.12

**Status:** sourced candidate evidence; not a calibrated brush model.

This record captures a manufacturer-documented candidate for the first single-filament mechanics fixture. It does not define a paint formulation, brush assembly, or universal nylon property set.

## Material identity and application

Monahan Filaments identifies WYTEX 6.12 as a round Nylon 6.12 filament. Its stated typical applications include toothbrush, paintbrush, cosmetic, hairbrush, and industrial applications.

Manufacturer product page: https://monahanfilaments.com/nylon.html

Published production information:

- Available nominal diameter range: 0.006–0.080 in.
- Cut length: 1 in and up.
- Average diameter tolerance: ±7% of specified diameter.
- Cut-length tolerance: ±1/16 in.
- Typical ovality: 1.01–1.10.
- Specific gravity: 1.06.
- Maximum water absorption: 3%; the manufacturer rates retention of stiffness in water as Good.

The manufacturer separately describes QUILL as a hollow Nylon 6.12 filament designed especially for paint brushes. QUILL is a distinct geometry/product and must not be conflated with the round WYTEX 6.12 profile.

## Sourced modulus observations

Manufacturer technical bulletin: https://monahanfilaments.com/technical.html

The manufacturer's humidity-conditioning table reports tensile modulus for WYTEX 6.12 as follows:

| Relative humidity | Tensile modulus | Approximate SI conversion |
|---:|---:|---:|
| 0% RH | 540 kpsi | 3.723 GPa |
| 50% RH | 450 kpsi | 3.103 GPa |
| 100% RH | 400 kpsi | 2.758 GPa |

The manufacturer states these fibers were conditioned for two weeks at 70°F in a desiccator (0% RH), a climate-controlled room (50% RH), or a glass container with free water (100% RH), then tested using an Instron tensile testing machine.

A separate initial-modulus test reports 480 kpsi for WYTEX 6.12 at 50% RH and 72°F. The manufacturer says this test calculates the modulus from the first few percent of strain and notes that different modulus methods can produce different values. Preserve this 480 kpsi result as a separate method/condition record; do not average it with the 450 kpsi humidity-series result.

The source reports average/typical values but does not provide a standard uncertainty or statistical distribution for these observations. This record therefore does not invent one.

## Interpretation boundary

- These are source-reported tensile-modulus observations, not direct single-filament cantilever measurements or brush-tuft bending measurements.
- The manufacturer notes that water acts as a plasticizer and reduces nylon filament stiffness. Humidity/conditioning is therefore part of the material-property identity, not incidental metadata.
- The tensile modulus may be used as an explicitly declared linear-elastic approximation for an analytical single-filament fixture, but the approximation must remain visible and should be calibrated with a cantilever test before claiming predictive brush behavior.
- The current Physics BristleCantilever model consumes flexural rigidity EI. Deriving EI additionally requires a declared filament length and cross-section. A circular-section approximation uses I = πd⁴/64, but the manufacturer's ovality range means this is an approximation, not measured geometry.
- Do not substitute WYTEX 6.12 values into QUILL, WYTEX 6, WYTEX 6.6, WYTEX 6.12S, or another polymer grade without matching product-specific evidence.
- No bristle bundle interaction, crimp, viscoelastic time response, fluid coupling, brush/canvas contact, paint loading, or paint transfer is established by this data.

## Current analytical fixture used by the integration test

The first named analytical fixture now uses the following explicit choices. These are test-fixture inputs, not a claim that a physical brush or filament has been measured:

| Input | Fixture value | Evidence / interpretation |
|---|---:|---|
| Material | WYTEX 6.12 round Nylon 6.12 | Manufacturer product identity and paintbrush application |
| Nominal diameter | 0.010 in (0.254 mm) | Selected nominal input within the published 0.006–0.080 in range |
| Diameter tolerance | ±7% | Manufacturer-published average diameter tolerance; used as a nominal calculation envelope, not an individual-filament measurement or statistical confidence interval |
| Ovality | 1.01–1.10 | Manufacturer typical range; recorded but not represented by the circular-section calculation |
| Nominal cut length | 1.125 in (28.575 mm) | Selected fixture input |
| Cut-length tolerance | ±1/16 in (±1.5875 mm) | Manufacturer-published tolerance; fixture interval is 1.0625–1.1875 in, remaining above the published 1 in minimum |
| Tensile modulus | 450 kpsi (approximately 3.10264 GPa) | Humidity-conditioning series, two weeks at 70°F and 50% RH |
| Cross-section model | Solid circle, I = πd⁴/64 | Explicit approximation; not an ovality-corrected or measured cross-section |

For the selected nominal diameter and the 450 kpsi modulus observation, the derived nominal flexural rigidity is approximately **6.3392 × 10⁻⁷ N·m²**. Propagating only the ±7% diameter tolerance while holding the modulus fixed gives an approximate nominal-diameter tolerance envelope of **4.2152 × 10⁻⁷ to 9.9713 × 10⁻⁷ N·m²**.

These calculated values are not measured bending rigidity. The envelope does not include modulus uncertainty, ovality-specific second moments, filament-to-filament variability, or coupling between moisture conditioning and geometry. Because the source calls this an *average diameter tolerance*, the envelope must not be represented as a guaranteed bound for every individual filament.

The integration test `tests/TheSingularityWorkshop.Physics.Tests/CircularBristleCantileverIntegrationTests.cs` composes the sourced modulus observation, estimated circular-section `EI`, and the existing static cantilever solver at the nominal cut length and both ends of the stated cut-length tolerance. Its 1e-5 N tip load and 0.05 deflection-ratio guard are illustrative analytical test inputs only; neither is an empirically measured brush load or a pressure conversion.

The separate 480 kpsi initial-modulus observation at 50% RH and 72°F remains a distinct property record with its own method conditions. It is not substituted for or averaged with the 450 kpsi humidity-series value.

## Recommended first analytical fixture

Use a named fixture configuration (not a universal material constant) that declares:

- Material identity: WYTEX 6.12.
- A selected nominal diameter within the manufacturer's range, with the ±7% tolerance and ovality recorded.
- A selected cut length of at least 1 in, with the stated length tolerance.
- One explicit modulus observation and its humidity/temperature/conditioning method. Do not mix the 450 kpsi and 480 kpsi observations.
- A circular-section approximation flag if the selected geometry is reduced to a nominal diameter.
- A separate evidence record for any derived EI, including the calculation method and propagated geometry/property limitations.

A physical single-filament cantilever measurement under controlled temperature and humidity remains the calibration gate. Until then, report the model as an analytical candidate, not a measured brush prediction.


## Cross-publication discrepancy and reuse gate

A second Monahan publication must be kept separate from the general technical-bulletin series above. The manufacturer's [toothbrush-filament technical publication](https://monahanfilaments.com/toothbrush.html) reports a WYTEX 6.12 humidity-conditioned tensile-modulus series of 570, 490, and 410 kpsi at 0%, 50%, and 100% RH, respectively. Its conditioning description also specifies two weeks at 70°F and an Instron tensile test. This differs from the general technical bulletin's 540, 450, and 400 kpsi series at the same nominal humidity points.

The two publications are not interchangeable observations. They are distinct source records with different publication/application contexts; the available descriptions do not establish whether the difference is due to specimen lot, filament specification, test revision, or another factor. Do not average the series, overwrite one with the other, or represent the difference as a measured uncertainty interval. Preserve the publication identity and exact source table alongside any future imported fact.

The separate toothbrush publication also reports an initial-modulus value of 490 kpsi for WYTEX 6.12, compared with 480 kpsi in the general technical bulletin. These remain method- and publication-specific observations; neither replaces the 450 kpsi value used by the current explicitly named analytical test fixture.

**Reuse gate remains open:** these pages establish publicly accessible manufacturer statements, not a data redistribution license. Before importing any of these values into a reusable material bundle or redistributing a copied source table, review the applicable website/PDF terms, attribution requirements, and permitted reuse. Until that review and source reconciliation are complete, retain the observations in this research note only. The existing integration fixture remains a documented analytical test input and must not be promoted as a canonical reusable WYTEX profile.
