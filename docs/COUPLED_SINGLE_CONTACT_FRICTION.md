# Coupled Single-Contact Friction Solve

**Status:** first bounded reference implementation and initial conservation oracles committed on `development`; validation is in progress and the solver is not yet a production-ready general contact solver.

## Why this is the next step

The current contact stack has three distinct pieces:

- `ContactAngularImpulseResolver` applies a single-contact, inertia-aware normal impulse.
- `ContactFrictionImpulseResolver` applies friction sequentially after the normal response, choosing a tangent direction from the post-normal slip and solving one scalar tangential effective mass.
- `ContactSpaceEffectiveMassMatrix` builds and solves the symmetric 3×3 contact-space effective-mass operator.
- `CoupledContactImpulseResolver` now applies a coupled static candidate or a bounded projected-gradient dynamic-cone solve for one contact.

The matrix exposes an important coupling: an off-centre impulse on rotated anisotropic bodies can change both normal and tangential relative contact velocity. Therefore, the sequential friction resolver is a useful bounded baseline, but it is not a simultaneous solution of the contact constraints. The first coupled single-contact step is implemented; this document records its formulation, scope, and evidence boundary.

## Scope

The first coupled implementation remains deliberately narrow:

- One active contact between two rigid bodies.
- Constant body-local diagonal principal inertia during the instantaneous impulse.
- One normal axis and two deterministic tangent axes.
- A circular Coulomb friction cone using explicit, provenance-bearing coefficients.
- A restitution target on the normal relative velocity.
- A deterministic, bounded numerical solve with explicit convergence status.
- Immutable input body states; no partial state publication when the solve fails.

Out of scope: contact manifolds, multiple simultaneous contacts, rolling or torsional friction, compliant contact, full inertia tensors, persistent warm starting, position stabilization, and general articulated constraints.

## Contact-space formulation

Let the contact basis be the orthonormal frame produced by `ContactSpaceEffectiveMassMatrix`:

- `n`: normal from body A toward body B;
- `t₁, t₂`: deterministic tangent axes;
- `v = (vₙ, vₜ₁, vₜ₂)`: relative contact-point velocity of B minus A, expressed in that frame;
- `j = (jₙ, jₜ₁, jₜ₂)`: impulse applied to B, with the opposite impulse applied to A;
- `K`: the symmetric positive-definite contact-space effective inverse-mass matrix.

The post-impulse relative velocity is

`v_post = v_pre + K j`.

For an active, closing contact, define the normal target using restitution `e ∈ [0, 1]`:

`v_target = (-e v_n, 0, 0)`.

Equivalently, the unconstrained impulse objective uses

`q = v_pre - v_target = ((1+e)v_n, v_t1, v_t2)`.

For a separating or inactive contact, do not invoke friction optimization and do not invent a normal support impulse. The initial implementation should preserve the existing contact activation rule: active contact, non-positive signed separation, and negative pre-solve normal speed.

## Static candidate

First solve the unconstrained sticking candidate:

`j_stick = -K^{-1} q`.

It is a valid static-friction solution only when:

- `j_stick,n > 0`;
- `sqrt(j_stick,t1² + j_stick,t2²) <= μ_static * j_stick,n`.

If both conditions hold, the coupled impulse is the sticking candidate. Unlike the sequential resolver, this candidate accounts for all normal/tangent cross terms in `K`.

If it is infeasible, solve the dynamic-friction problem using the dynamic coefficient. Do not clamp the unconstrained tangent vector after independently solving the normal scalar; that would reintroduce the split-axis approximation.

## Dynamic maximum-dissipation problem

For dynamic coefficient `μ_d ≥ 0`, choose the impulse minimizing the strictly convex quadratic objective

`φ(j) = 0.5 * jᵀ K j + qᵀ j`

subject to the Coulomb cone

`j_n >= 0,  ||(j_t1,j_t2)|| <= μ_d * j_n`.

This is a three-variable convex quadratic program over a second-order cone. The positive-definite `K` makes the minimizer unique.

For `μ_d = 0`, the cone reduces to `j_t = 0, j_n ≥ 0`, so use the scalar normal solution and retain zero tangential impulse.

For `μ_d > 0`, transform to a standard second-order cone with

`j = L y,  L = diag(1, μ_d, μ_d)`.

Then `y_n ≥ ||y_t||`, and the transformed objective has Hessian `H = Lᵀ K L` and linear term `c = Lᵀ q`. The implemented deterministic projected-gradient reference solver uses the exact Euclidean projection onto the standard cone:

- return `z` when `||z_t|| ≤ z_n`;
- return zero when `||z_t|| ≤ -z_n`;
- otherwise return `0.5(z_n + ||z_t||) * (1, z_t / ||z_t||)`.

Use a fixed conservative step no larger than `1 / ||H||_F`, where the Frobenius norm is a safe upper bound on the spectral norm. Bound the iteration count. Stop only when the projected-gradient mapping residual meets declared absolute and relative tolerances. If the iteration cap is reached first, report non-convergence and publish no body-state changes. Do not silently return the last iterate as a successful physical response.

This is a bounded deterministic reference algorithm, not a performance claim. A more specialized solver may replace it only after it demonstrates the same contract and validation cases.

## Current implementation boundary

The initial implementation is in `Physics/Collision/CoupledContactImpulseResolver.cs`. It preserves the existing sequential resolver unchanged and returns immutable body snapshots only for a successful solve. Inactive, separated, or non-closing contacts return a no-impulse result. A dynamic iteration that reaches its cap returns a non-converged result with no body snapshots. Invalid input and arithmetic failures remain explicit exceptions rather than being converted into plausible-looking physical states.

The dynamic solve uses the standard-cone transformation described above, starts from the cone apex, uses a fixed step bounded by the scaled Hessian Frobenius norm, and reports the projected-gradient mapping residual. The result retains both provenance-bearing coefficient definitions, not just a copied coefficient value or material label.

This is a first reference implementation. A focused off-centre anisotropic oracle now checks total angular momentum about the world origin and verifies no kinetic-energy increase for a zero-restitution friction solve. Broad conditioning limits, restitution-specific energy behavior, performance suitability, forced non-convergence, and numerical-failure tests remain open.

## Result contract

The eventual resolver should report:

- resulting immutable body snapshots;
- achieved relative contact-point velocity;
- normal and tangential impulse components in contact coordinates;
- selected regime: no impulse, static/sticking, or dynamic/sliding;
- iteration count and convergence residual for the dynamic solve;
- the friction material identity and coefficient evidence used;
- an explicit failure/non-convergence result that does not mutate or publish partial state.

Keep the existing sequential resolver available as a comparison baseline until the coupled path has independent validation. Do not silently change the existing resolver's semantics.

## Acceptance tests

1. **Central isotropic contact:** coupled response agrees with the existing scalar normal/tangent result when cross terms are zero.
2. **Off-centre anisotropic contact:** exercise non-zero `K01` and/or `K02`; show that the coupled response satisfies the target better than the sequential baseline for the same input.
3. **Static regime:** a feasible unconstrained sticking impulse lies inside the static cone and leaves both tangent velocity components within tolerance.
4. **Dynamic regime:** an infeasible static candidate resolves on the dynamic cone boundary, with non-negative normal impulse and `||j_t|| = μ_d j_n` within tolerance.
5. **Zero dynamic friction:** tangential impulse is exactly zero.
6. **Separating/inactive contact:** no normal or tangential impulse is produced.
7. **Momentum:** equal-and-opposite impulses preserve total linear momentum and total angular momentum about a common world origin.
8. **Dissipation:** friction does not add tangential kinetic energy; restitution is checked separately against its declared bound.
9. **Determinism:** repeated identical inputs produce identical regime, iteration count, impulse, residual, and body snapshots under the supported runtime contract.
10. **Failure atomicity:** invalid input, non-finite arithmetic, or non-convergence produces no resolved body snapshots.
11. **Reference comparison:** retain the current sequential implementation as a regression baseline and record the cases where coupling changes the result.

## Acceptance coverage at the first implementation checkpoint

| Acceptance area | Current evidence |
|---|---|
| Central isotropic contact | Covered; compared with the sequential resolver within numerical tolerance |
| Off-centre anisotropic coupling | Covered; exercises the dynamic cone boundary and linear momentum |
| Static sticking regime | Covered by the central isotropic fixture |
| Dynamic cone boundary | Covered by an off-centre anisotropic fixture |
| Zero dynamic friction | Covered; tangent impulse is exactly zero |
| Separating/inactive contact | Covered; no impulse and no body snapshots |
| Linear and angular momentum | Linear momentum and a world-origin angular-momentum oracle covered for an off-centre anisotropic contact |
| Energy / restitution accounting | No kinetic-energy increase covered for one zero-restitution off-centre friction case; restitution-specific bounds and broader energy cases remain outstanding |
| Determinism | Repeated identical input is covered |
| Failure atomicity / non-convergence | Non-convergence returns no snapshots by construction; forced-cap and numerical-failure tests remain outstanding |
| Sequential baseline comparison | Central isotropic comparison covered; broader coupled-vs-sequential case analysis remains outstanding |

## Current evidence boundary

The existing matrix tests establish central-contact scalar agreement, off-centre anisotropic coupling, symmetry, positive energy, a solve/multiply round trip, an independent world-space impulse-response oracle, and cross-axis response. The coupled tests now cover the static and dynamic regimes, cone boundary, zero dynamic friction, inactive/separating contacts, determinism, linear momentum, world-origin angular momentum, and a zero-restitution kinetic-energy non-increase case. This is meaningful initial evidence, not a complete validation envelope: broad conditioning, forced failure paths, restitution-specific energy behavior, and wider sequential comparisons remain open.

---

[Contact observation](CONTACT_OBSERVATION.md) · [Normal impulse response](CONTACT_IMPULSE_RESPONSE.md) · [Numerical validation](NUMERICAL_VALIDATION.md) · [Physics roadmap](ROADMAP.md)
