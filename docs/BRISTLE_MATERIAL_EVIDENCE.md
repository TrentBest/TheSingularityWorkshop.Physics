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

## Recommended first analytical fixture

Use a named fixture configuration (not a universal material constant) that declares:

- Material identity: WYTEX 6.12.
- A selected nominal diameter within the manufacturer's range, with the ±7% tolerance and ovality recorded.
- A selected cut length of at least 1 in, with the stated length tolerance.
- One explicit modulus observation and its humidity/temperature/conditioning method. Do not mix the 450 kpsi and 480 kpsi observations.
- A circular-section approximation flag if the selected geometry is reduced to a nominal diameter.
- A separate evidence record for any derived EI, including the calculation method and propagated geometry/property limitations.

A physical single-filament cantilever measurement under controlled temperature and humidity remains the calibration gate. Until then, report the model as an analytical candidate, not a measured brush prediction.
