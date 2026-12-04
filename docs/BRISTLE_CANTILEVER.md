# Reduced-order bristle bending: static cantilever

`BristleCantilever` is the first explicit bending-capable brush-filament mechanics primitive in Physics. It is a static, linear Euler–Bernoulli cantilever response, not a complete brush model.

## Contract

- One effective bristle is represented as a homogeneous, slender, linearly elastic beam, clamped at its root and loaded transversely at its tip.
- Inputs: stable bristle identity; length (m); effective flexural rigidity EI (N·m²); a caller-declared maximum tip-deflection/length ratio; evidence class; source identity/version; valid conditions; unit bristle axis; tip force (N).
- Outputs: transverse force (N), tip deflection (m), root bending moment (N·m), strain energy (J), and the resulting deflection/length ratio.
- Axial force is projected out of the bending calculation. It is not an axial-compression, buckling, torsion, shear, distributed-load, or contact-along-span model.
- The declared ratio limit is a model-domain guard, not a universal material constant. Exceeding it rejects the response rather than silently extrapolating linear beam theory.

## Analytical basis

For a cantilever of length L, flexural rigidity EI, and transverse tip load F:

- Tip deflection magnitude: δ = F L³ / (3 EI)
- Root bending moment magnitude: M = F L
- Elastic strain energy: U = F² L³ / (6 EI)

The vector response uses the supplied unit axis and the transverse component of the applied tip force. The root moment follows r × F with r directed along the bristle axis.

## Evidence-backed section-property derivation

`CircularBristleSection` derives the nominal flexural rigidity from a separately identified tensile-modulus observation and an explicitly approximate circular cross-section:

- Area moment: I = πd⁴/64
- Flexural rigidity: EI = E I
- Manufacturer diameter tolerance is propagated through d⁴ to provide lower and upper EI bounds while holding E fixed.
- The source modulus retains its own `Sourced` (or other declared) evidence status. Derived EI is marked `Estimated`, because the circular-section geometry and tensile-to-bending approximation are not direct cantilever measurements.
- The result preserves distinct modulus-source and geometry-source identities/versions and combines their validity conditions.

The initial candidate evidence is recorded in [BRISTLE_MATERIAL_EVIDENCE.md](BRISTLE_MATERIAL_EVIDENCE.md). It documents Monahan Filaments WYTEX 6.12 as round Nylon 6.12, with a manufacturer-reported ±7% average diameter tolerance and distinct tensile-modulus observations under declared conditioning/methods. The 450 kpsi humidity-series observation and the separate 480 kpsi initial-modulus observation must remain distinct; the model does not average them. The nominal diameter is a fixture choice, not an asserted measured filament diameter.

This is a reduced-order analytical candidate, not a calibrated brush prediction. In particular, the circular approximation must not be applied to hollow QUILL filament or another non-circular grade. Diameter tolerance is not a statistical distribution, and the current bounds do not include modulus uncertainty, ovality-specific section geometry, or correlations between material conditioning and geometry.

## Explicit limitations

This primitive does not model a brush bundle, filament-to-filament interaction, nonlinear large deflection, anisotropic or tapered filaments, bristle dynamics/damping, brush-head geometry, substrate contact, friction, paint rheology, wetting, capillary transport, or paint transfer. It contains no empirical brush parameters. Illustrative test values are analytical fixtures only.

Next, a separate deterministic contact/deposition contract can consume this mechanical response. Physics should own physical bristle/contact state; Experiences owns artist-authored stroke intent and editable history; Visualize owns retained surface updates; Renderer owns presentation. No consumer dependency is introduced.
