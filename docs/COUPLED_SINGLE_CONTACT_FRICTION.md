# Coupled Single-Contact Friction Solve

**Status:** implemented bounded reference solver on `development`. The original solver source commit `3756fd10033ea03e1fadd5f530d675ecac0543d4` passed Build and Tests in [run #47626191233](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/47626191233); the later restitution regression and its clarified sliding-target bound passed the full Build and Tests workflow at `290a7e8` in [run #47694893446](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/47694893446). The subsequent `cf20e1b` head only refreshed Sith-policy evidence; the current documentation-only follow-ups do not change solver source. This is not a production-ready general contact solver.

## Why this exists

The contact stack now contains four distinct layers:

- `ContactAngularImpulseResolver`: one-contact, inertia-aware, frictionless normal impulse.
- `ContactFrictionImpulseResolver`: retained sequential normal-then-tangent Coulomb baseline.
- `ContactSpaceEffectiveMassMatrix`: symmetric 3×3 contact-space effective inverse-mass operator.
- `CoupledContactImpulseResolver`: simultaneous single-contact normal/tangent response using the full contact-space operator.

For off-centre contacts with rotated anisotropic principal inertia, the normal and tangent axes are coupled. A normal impulse can create tangential point velocity; a tangential impulse can change normal point velocity; and the tangent axes can couple. Solving the components sequentially does not in general solve the same constrained problem.

## Scope and assumptions

- One active contact between two rigid bodies.
- Body-frame inertia supplied through `IRigidBodyInertia`: either diagonal principal moments or a full symmetric positive-definite tensor with products of inertia, transformed through each body's orientation.
- One normal axis and two deterministic orthonormal tangent axes.
- Circular Coulomb friction cone with separate, provenance-bearing static and dynamic coefficients.
- Restitution target on the normal relative velocity.
- Deterministic projected-gradient dynamic solve with a fixed iteration bound and explicit residual.
- Immutable input states; no body snapshots are published when the dynamic solve fails to converge.

Not implemented: contact manifolds, multiple simultaneous contacts, rolling/torsional friction, adhesion, compliant contact, persistent warm starting, position stabilization, articulated constraints, or a general-purpose rigid-body engine. The separate frictionless `ContactAngularImpulseResolver` also accepts `IRigidBodyInertia`, including full symmetric tensors with products of inertia.

## Contact-space formulation

Let `n` point from A toward B, and let `t₁,t₂` be the deterministic tangent basis. Let `v` be the relative contact-point velocity of B minus A in that basis, `j` the impulse coordinates applied to B (with the opposite impulse applied to A), and `K` the symmetric positive-definite contact-space effective inverse-mass matrix.

`v_post = v_pre + K j`

For an active, closing contact and restitution `e ∈ [0,1]`:

`v_target = (-e v_n, 0, 0)`

`q = v_pre - v_target`

The unconstrained sticking candidate is:

`j_stick = -K⁻¹ q`

It is accepted only when `j_stick,n > 0` and `||(j_stick,t1,j_stick,t2)|| ≤ μ_static j_stick,n`. This candidate accounts for all normal/tangent and tangent/tangent terms in `K`.

For dynamic friction, the solver minimizes:

`φ(j) = ½ jᵀ K j + qᵀ j`

subject to:

`j_n ≥ 0, ||j_t|| ≤ μ_dynamic j_n`

For `μ_dynamic = 0`, the tangent impulse is exactly zero and the non-negative normal solution is evaluated directly. Otherwise, the solver maps the friction cone to the standard second-order cone using `j = L y`, `L = diag(1, μ, μ)`. It applies deterministic projected-gradient iterations with exact Euclidean projection onto that cone and a fixed step bounded by the scaled Hessian Frobenius norm. The projected-gradient mapping residual is checked against absolute and relative tolerances.

**Sliding-regime restitution nuance:** the restitution velocity is the target used in the quadratic objective, not an unconditional equality guarantee. When the dynamic Coulomb-cone constraint is active, the maximum-dissipation constrained solution can produce a separating normal speed greater than the requested restitution target because the normal and tangent impulse coordinates are optimized together. The solver must not undershoot the target; tests check the lower bound and kinetic-energy bound. Exact restitution equality is covered by a feasible static/sticking fixture, not promised for every sliding solution.

The iteration limit is 100,000. Reaching it returns `NonConverged`, the iteration count and residual, and null body snapshots; the last iterate is not reported as a physical response. Invalid input and non-finite arithmetic remain explicit failures.

## Result contract

A successful result carries:

- immutable resolved body A and B snapshots;
- achieved relative contact-point velocity;
- normal and two tangent impulse coordinates in newton-seconds;
- `Static` or `Dynamic` regime;
- dynamic iteration count and residual (zero for the direct/static paths);
- both complete material-property evidence records and their shared material identity.

Inactive, separated, or non-closing contacts return `NoImpulse` and no body snapshots. A dynamic non-convergence returns `NonConverged` and no body snapshots.

## Validation evidence

The focused tests currently cover:

1. Central isotropic contact agrees with the retained sequential baseline within tolerance.
2. Off-centre rotated anisotropic contact resolves on the dynamic Coulomb-cone boundary.
3. Static sticking candidate is accepted when it lies within the static cone.
4. Zero dynamic coefficient produces exactly zero tangential impulse.
5. Inactive and separating contacts produce no impulse and no snapshots.
6. Repeated identical inputs reproduce regime, iteration count, residual, impulse, and body snapshots.
7. Off-centre unequal-mass response preserves total linear momentum.
8. Off-centre anisotropic response preserves total angular momentum about a common world origin.
9. The zero-restitution friction fixture does not increase total kinetic energy.
10. A static central restitution fixture reaches the requested normal target, removes the tangent velocity, and does not increase kinetic energy.
11. A dynamic sliding/restitution fixture respects the restitution lower bound, lies on the dynamic cone boundary, and does not increase kinetic energy.
12. A forced one-iteration cone-solver test returns non-convergence, a positive residual, and no impulse iterate.\n13. A full symmetric inertia tensor with nonzero products of inertia flows through contact-space effective mass and the coupled single-contact resolver.
14. The frictionless angular impulse resolver uses products of inertia in its contact response and reproduces the expected body-frame angular impulse.

The original coupled-solver source commit `3756fd10033ea03e1fadd5f530d675ecac0543d4` passed [Physics Build and Tests run #47626191233](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/47626191233). The restitution regression and clarified sliding-target bound passed the full Physics Build and Tests workflow at `290a7e8` in [run #47694893446](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/47694893446). That workflow includes the full Physics test suite with coverage, MicroBundle validation/build/tests, executable experiment reproduction, and package-artifact creation. This is code/test evidence only; it is not a package publication or release.

The coupled full-tensor contact extension passed Build and Tests in [run #2600](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/49499348599). Sith Policy passed in [run #1394](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/49499348676), with exactly `development` and `master` present. A later slice extending full-tensor inertia into the frictionless angular impulse resolver is committed on `development`; its Build and Tests run [#2603](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/49693441030) is queued, so that newest slice is not yet validated.

## Remaining validation and engineering gates

- Add broad conditioning and near-degenerate contact cases; record where the projected-gradient reference method becomes slow or fails closed.
- Expand restitution-specific energy bounds and compare static/dynamic solutions against independent analytical or higher-precision references.
- Compare coupled and sequential responses over a wider deterministic anisotropic fixture set.
- Benchmark the solver before making real-time or production suitability claims.
- Keep multi-contact/manifold solving separate, with its own ordering, convergence, stack/resting-contact, and failure-atomicity contract.
- Do not use illustrative friction coefficients as measured brush/substrate data.

The coupled resolver is a useful bounded physical primitive. It does not yet provide brush/canvas contact geometry, filament bundles, paint pickup/deposition, wet-film transport, or drying/curing. Those remain separate Physics models under issue [#70](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/70).

---

[Contact observation](CONTACT_OBSERVATION.md) · [Normal impulse response](CONTACT_IMPULSE_RESPONSE.md) · [Sequential friction response](CONTACT_FRICTION_RESPONSE.md) · [Numerical validation](NUMERICAL_VALIDATION.md) · [Physics Pages experience](PHYSICS_PAGES_EXPERIENCE.md)
