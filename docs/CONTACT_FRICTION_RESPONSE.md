# Single-contact Coulomb friction response

**Status:** implemented bounded response contract. The test coefficients are illustrative fixtures only; this repository does not yet contain measured or sourced brush/substrate friction coefficients.

## Provenance-bearing input

`ContactFrictionDefinition` requires two `MaterialPropertyDefinition` records:
- `coefficient-of-static-friction`
- `coefficient-of-dynamic-friction`

Both must use dimensionless unit `1`, identify the same material, carry valid source/evidence/validity metadata, declare non-negative ranges containing their values, and satisfy this model's Coulomb-profile constraint that the dynamic coefficient is no greater than the static coefficient. No coefficient is inferred from composition, material role, or brush geometry.

## Response sequence

1. Resolve the normal impulse using `ContactAngularImpulseResolver`.
2. Calculate relative contact-point velocity after that normal response, including angular velocity.
3. Remove its normal component to obtain the current tangential slip velocity.
4. Calculate the effective inverse mass along the slip direction using translational inverse masses and the diagonal-inertia angular terms.
5. Calculate the impulse required to cancel the slip. If it is within `mu_static * normalImpulse`, apply it and report `Static`; otherwise cap it at `mu_dynamic * normalImpulse` and report `Dynamic`.
6. Apply equal-and-opposite tangential linear and angular impulses and return the achieved relative contact-point velocity.

No tangential impulse is applied without a positive normal impulse. Separating contacts therefore cannot acquire artificial friction support.

## Deliberate limits

- One supplied contact only; no coupled or iterative multi-contact solver.
- Sequential normal-then-tangential response; it does not solve normal/tangent coupling as one constraint system. In particular, anisotropic inertia can couple the two directions, so this split method is a bounded first model, not a general rigid-body friction solver.
- Diagonal principal inertia only; no products of inertia.
- Coulomb friction only; no rolling resistance, torsional friction, adhesion, lubrication, velocity-dependent friction, or contact compliance.
- No empirical coefficient is supplied by this implementation. Illustrative tests validate arithmetic and limits, not a real material's friction behavior.
- No brush, paint, substrate, rheology, or transfer law is embedded here.

## Validation contract

Focused tests exercise static slip cancellation at the static limit, dynamic impulse capping, absence of friction without a normal impulse, zero dynamic coefficient behavior, and rejection of mismatched material identities or invalid property units. Further analytical and measured-data validation is required before this model is used to make material-specific predictions.
