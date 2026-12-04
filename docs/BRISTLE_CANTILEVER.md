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

## Explicit limitations

This primitive does not model a brush bundle, filament-to-filament interaction, nonlinear large deflection, anisotropic or tapered filaments, bristle dynamics/damping, brush-head geometry, substrate contact, friction, paint rheology, wetting, capillary transport, or paint transfer. It contains no empirical brush parameters. Illustrative test values are analytical fixtures only.

Next, a separate deterministic contact/deposition contract can consume this mechanical response. Physics should own physical bristle/contact state; Experiences owns artist-authored stroke intent and editable history; Visualize owns retained surface updates; Renderer owns presentation. No consumer dependency is introduced.
