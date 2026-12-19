# Deterministic CPU Reference World Stepper

## Purpose and supported model

`DeterministicCpuWorldStepper` composes the existing bounded mechanics primitives into an authoritative, fixed-step CPU reference path. It accepts finite-mass spherical bodies with constant world-frame linear acceleration over one fixed timestep. Free angular velocity is integrated into body orientation; an explicit contact-material-policy overload additionally composes coupled Coulomb friction and angular contact response using the named homogeneous-solid-sphere inertia assumption. The original two-argument overload remains source-compatible and frictionless.

This is a deliberately bounded interacting-world contract, not a universal rigid-body engine. It does not yet provide static/kinematic body kinds, arbitrary collision shapes, rolling resistance, persistent contact caches, simultaneous multi-contact islands, joints, CCD, or articulated mechanics.

## Authoritative stage order

For one call to `Step(configuration, bodies)`, the implementation performs:

1. **Validate and canonicalize input.** Require at least one body; unique ordinal string IDs; matching definition/state identities; positive finite mass and sphere radius; finite velocities; and exactly matching input logical step/time across all bodies.
2. **Advance free motion.** Integrate every body in ordinal body-ID order with `RigidBodyIntegrator.Advance`, using its declared constant acceleration and the one configured fixed timestep. The integrator advances orientation from the body's existing world-frame angular velocity; the world stepper does not derive angular acceleration or apply contact torque.
3. **Build conservative swept bounds.** Create a sphere AABB at each input pose, expand each side by half the configured contact tolerance, and linearly sweep it to the integrated endpoint. The sweep encloses the segment between endpoints; it does not model curved trajectories or rotation.
4. **Generate broadphase candidates.** Assign numeric proxy IDs from the sorted body order (never runtime hash codes), then use `SweepAndPruneBroadphase`. Candidate pairs are stable and sorted.
5. **Confirm endpoint contacts.** Run `SphereSphereContactDetector` on integrated endpoint states only. A swept candidate that is separated at the endpoint is not a contact.
6. **Fail closed on unsupported contact graphs.** If any body participates in more than one active endpoint contact, reject the entire step before response. This prevents order-dependent sequential resolution from being misrepresented as a coupled solver.
7. **Resolve each isolated contact.** The legacy overload applies the frictionless translational normal impulse. The explicit material-policy overload requires a provenance-bearing pair assignment and applies the coupled normal/tangent Coulomb solve with sphere angular response. Both paths then apply bounded inverse-mass-weighted positional correction.
8. **Rebuild final broadphase and recompute contact geometry.** Do not return stale pre-correction contact point, normal, separation, or relative velocity. If positional correction introduces a new contact with a previously separated body, reject the step; cascading response is not supported.
9. **Account and publish.** Both paths report linear momentum and translational kinetic-energy accounting. The opt-in friction path additionally reports rotational kinetic energy and angular-momentum balance about the declared world origin, with external angular impulse and positional-stabilization contributions identified separately. Return immutable, ordinally ordered body states, final contact observations, and typed contact responses. No partial result is returned if a stage fails.

The output tick is the common input tick plus one; elapsed time is the common input time plus exactly one configured timestep. Rendering cadence is not consulted.

## Numerical and diagnostic contract

- Free translation uses semi-implicit Euler as defined by `RigidBodyIntegrator`. Free orientation advances by the integrator's world-frame angular-velocity rotation. Angular velocity remains constant during this unconstrained step.
- The legacy overload applies a single frictionless normal impulse. The explicit material-policy overload solves one coupled normal/tangent Coulomb contact using caller-supplied static/dynamic coefficients and an explicitly named homogeneous-solid-sphere inertia model.
- Position correction is stabilization, not a force or physical impulse; it can introduce non-conservative positional changes.
- Momentum residual is:

  `achieved total linear momentum - (input total linear momentum + declared constant-acceleration impulse)`.

  For isolated internal contacts, this should be near floating-point roundoff when no overflow occurs.
- Translational kinetic energy before and after is reported, along with its change. It is not called a conservation residual: external acceleration work and restitution dissipation affect it, and potential energy is not modeled here.
- The diagnostics include broadphase candidate count, endpoint contact count, resolved contact count, and total positional correction distance.
- Normal force remains unavailable. The contact resolver reports normal impulse only.

## Reproducible reference run

The companion record [cpu-world-two-sphere-reference.json](records/cpu-world-two-sphere-reference.json) specifies the complete model identity, timestep, body definitions, initial states, stable ordering, output states, contact observation, diagnostics, and limitations for a two-sphere inelastic impact. `CpuWorldReferenceRecordTests.TwoSphereReferenceRecord_MatchesExecutableStepperOutput` loads this checked-in JSON at test runtime, constructs the input world from its model and input fields, executes the production stepper, and compares the resulting body states, contact geometry/impulse, and diagnostics against the recorded outputs. The test project copies the source record into its output directory, so changing the fixture without matching executable behavior fails CI.

## Benchmark baseline

`DeterministicCpuWorldStepperBenchmarks` separates:
- free-body integration over the configured body count;
- broadphase candidate generation;
- one sphere-sphere narrowphase observation;
- one isolated normal contact response;
- the complete no-contact world-step call.

`DeterministicCpuWorldContactScalingBenchmarks` adds complete-world cases with 1, 4, 16, and 64 independent contact pairs (2, 8, 32, and 128 bodies). Pairs are spatially isolated so no body participates in more than one contact. Its global setup executes a correctness gate before timing: endpoint and resolved contact counts must equal the declared pair count, and the momentum residual must remain within the stated tolerance. BenchmarkDotNet's memory diagnoser reports allocations alongside wall time for both classes. These are sparse, disjoint-contact measurements only; they do not represent dense-contact throughput, contact islands, piles, chains, or simultaneous multi-contact response.

### Initial CI measurements

The first complete benchmark run is [workflow run 44672475782](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/44672475782), source commit `7bae5e2d8803a5fc675f29e0c347b5a97ef74e27`. Its uploaded artifact contains the full BenchmarkDotNet reports and environment manifest. The runner reported AMD EPYC 7763 (4 logical / 2 physical cores), Ubuntu 24.04.5, BenchmarkDotNet 0.15.2, .NET SDK 10.0.404, and .NET runtime 10.0.15 (x64 RyuJIT AVX2). These are measurements from that hosted runner/runtime, not portable performance guarantees.

No-contact full-world baseline:

| Bodies | Mean | Allocated |
| ---: | ---: | ---: |
| 2 | 1.885 μs | 5,960 B |
| 8 | 5.911 μs | 16,392 B |
| 32 | 18.417 μs | 41,937 B |
| 128 | 66.937 μs | 174,939 B |

Independent-contact complete-world scaling:

| Independent pairs | Bodies | Mean | Allocated |
| ---: | ---: | ---: | ---: |
| 1 | 2 | 3.810 μs | 8.81 KB |
| 4 | 8 | 12.785 μs | 25.97 KB |
| 16 | 32 | 45.255 μs | 77.67 KB |
| 64 | 128 | 181.717 μs | 327.68 KB |

The stage-separated no-contact results and full confidence/error statistics are retained in the same CI artifact. Compare like-for-like runner/runtime provenance, and retain body count and contact-pair count with every future result.

## Explicit contact-material and sphere-inertia groundwork

The opt-in friction integration has a separate policy foundation in
`CpuWorldContactMaterialPolicy`. Assignments identify an unordered pair of stable
body IDs and carry a caller-supplied `ContactFrictionDefinition`; the policy does
not infer a coefficient or invent a material-combination rule. Pair identity is
canonicalized with ordinal string ordering, so input enumeration order does not
change the lookup key. A future friction-enabled world-step overload must reject
an active contact for which the caller supplied no assignment.

`CpuWorldSphereInertia.HomogeneousSolidSphere` provides the explicit isotropic
body-frame inertia assumption (I = 2/5\,mr^2). It validates finite positive
mass, radius, and resulting moment. This helper is specifically for homogeneous
solid spheres; it is not a model for hollow shells or arbitrary mass distributions.

**Current opt-in integration:** the original
`Step(configuration, bodies)` overload remains frictionless and source-compatible.
The overload accepting `CpuWorldContactMaterialPolicy` requires an explicit
provenance-bearing friction profile for every active unordered body pair, applies
`CoupledContactImpulseResolver` only after the multiple-contact rejection gate,
and rejects missing material evidence or non-converged solves before publishing a
result. It uses the explicitly named homogeneous-solid-sphere inertia
I = 2/5 mr², applies bounded positional correction to the coupled snapshots, and
publishes `CpuWorldContactResponse` records with material identity, friction
regime, contact-space and world impulse, angular impulses about both sphere
centres, iteration count, residual, and coefficient values.

The opt-in overload removes the frictionless/no-angular-contact limitations from
its reported limitation set; the original overload retains them. The world-level
tests cover static sticking with tangential spin (including an analytical
effective-mass and angular-velocity assertion), torque-free pure normal impact,
dynamic sliding and the Coulomb bound, non-increasing total translational-plus-
rotational kinetic energy, missing-material rejection, permutation determinism,
and atomic rejection when a deliberately constrained dynamic solve does not
converge. The standalone coupled resolver retains its own dynamic-cone and
full-tensor tests.

**Accounting now included in the opt-in path:** rotational kinetic energy is
reported separately from translational energy. Angular momentum is evaluated
about the declared world origin (0,0,0), including spin angular momentum,
the external angular impulse from the declared constant-acceleration model,
and the explicitly reported orbital angular-momentum change caused by
positional stabilization. The resulting angular-momentum residual is exposed
separately. The legacy frictionless overload leaves rotational/angular
accounting fields null because it does not declare a contact inertia model.

**Validation checkpoint (2026-12-18):** the mechanics/docs source checkpoint `e16c81ea8fa9f0b758b17d874fcd5fdd7e403ae5` passed Build and Tests, Volcanic Terrain Export, Inclined Plane Vector Contract, Physics-to-Gestures Contract Tests, and Sith Policy. The subsequent analytical fixture strengthening initially failed Build and Tests run `50206129563`: tangential translation also shifted the second sphere laterally, so the endpoint normal was tilted and the simplified aligned-contact effective-mass expectation did not apply. The fixture has since been corrected by offsetting the initial body position so the endpoint centres align while preserving tangential slip. The corrected test and documentation reconciliation are committed on `development`. Exact-head validation for source checkpoint `941c5ffa13a18858b9f76d39f016d312aee6a890` completed successfully: Build and Tests, Volcanic Terrain Export, Inclined Plane Vector Contract, Physics-to-Gestures Contract Tests, and Sith Policy all passed. A benchmark run on the earlier source checkpoint `65483e8ecaa7c613be3db5d48b1cd4e252446f4a` completed build, correctness tests, and benchmark execution, but it is not a benchmark of the final iteration-cap checkpoint.

**Reference-record checkpoint:** `tools/CpuWorldCoupledFrictionRunRecordGenerator` executes static sticking, dynamic sliding, and pure-normal impact through the production world stepper. The CI artifact from source checkpoint `941c5ffa13a18858b9f76d39f016d312aee6a890` was inspected and committed as `docs/records/cpu-world-coupled-friction-reference.json`. The generator's `--check` mode now compares parsed JSON structurally (so harmless whitespace/number-format differences do not invalidate the fixture, while a missing or changed record fails), and Build and Tests invokes that comparison before the analytical regime checks. The corrected analytical fixture and documentation checkpoint passed all five exact-head workflows listed above. The committed reference-record comparison and analytical regime gates subsequently passed in [Build and Tests run #50416615943](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/50416615943) at source commit `7db8d35c2785eee968ef3111ad8cd82067fc403a`. The maximum coupled-solver iteration count is an explicit positive world-configuration value; a one-iteration forced non-convergence test verifies that the opt-in step rejects rather than publishing partial body states.

**Coupled-friction scaling benchmark reviewed (2026-12-19):** [Physics Benchmarks run #50416400365](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/50416400365) completed successfully, including source/test build, correctness tests, and the complete BenchmarkDotNet suite. The uploaded artifact's environment manifest records the actual checked-out source and benchmark commit as `951acc6a4bf8e657f1327078cbe9cd54774cd24d` (the workflow's triggering push SHA differs because checkout intentionally follows the live `development` branch). The benchmark implementation and coupled-friction world-stepper code were unchanged between that source and the current development tip; the seven commits after the successful Build and Tests checkpoint `7db8d35` change only README/Sith evidence, the gap register, and a site test assertion. The benchmark is therefore applicable to the current opt-in contact implementation.

The correctness-gated harness measures the complete opt-in world step for spatially independent contact pairs, separately exercising static sticking and dynamic sliding:

| Independent pairs | Static sticking mean | Dynamic sliding mean | Allocated per operation |
| ---: | ---: | ---: | ---: |
| 1 | 8.220 μs | 8.380 μs | 10.13 KB |
| 4 | 27.885 μs | 30.669 μs | 29.82 KB |
| 16 | 106.355 μs | 113.103 μs | 90.85 KB |
| 64 | 423.551 μs | 451.573 μs | 378.18 KB |

The 64-pair case is approximately 51.5× the one-pair static-sticking time and 53.9× the one-pair dynamic-sliding time for 64× as many independent pairs, consistent with near-linear growth over this sparse, disjoint-contact sample. Allocation grows substantially (about 37.3× from 1 to 64 pairs) and is the clearest optimization target. The runner was Ubuntu 24.04.5 on an AMD EPYC 9V74 allocation reporting 1 CPU / 4 logical and 2 physical cores, BenchmarkDotNet 0.15.2, .NET SDK 10.0.405, and .NET runtime 10.0.16. These are hosted-runner observations, not portable latency guarantees. The suite also emitted a bimodal-distribution warning for an unrelated volumetric-terrain benchmark and could not raise process priority in the hosted environment; neither warning was reported for the coupled-friction benchmark rows.

The benchmark's global setup correctness gate checks pair count, friction regime, momentum residuals, and total translational-plus-rotational kinetic energy before timing. This evidence supports only the measured sparse independent-pair workload. It does not validate dense contact graphs, piles/chains, simultaneous multi-contact response, or performance on other hardware. The benchmark review is recorded in [cpu-world-coupled-friction-benchmark-review.md](records/cpu-world-coupled-friction-benchmark-review.md).


## Explicit limitations

- **Discrete endpoint narrowphase:** fast bodies can cross and separate within one step without an endpoint contact. Swept AABB candidates do not provide continuous collision detection.
- **Linear swept bounds:** bounds enclose only start/end linear translation for the integrated state.
- **Single isolated contacts only:** any body in two or more active contacts rejects the step. No piles, chains, stacks, or simultaneous contact islands.
- **Sphere-only geometry:** no planes, ramps, rails, capsules, meshes, or arbitrary shapes.
- **Default overload remains frictionless:** `Step(configuration, bodies)` applies only translational normal impulses. The explicit material-policy overload applies coupled angular/tangential response for isolated sphere contacts; it does not add rolling resistance or general rigid-body contact.
- **No persistence:** contacts are rediscovered each step; no warm starting, sleeping, or persistent manifolds.
- **No static or prescribed kinematic body type:** every accepted body has positive finite mass and is integrated as a dynamic body.

A marble-on-ramp, loop, domino pile, or escalator/elevator interaction must not be claimed from this slice. Those need additional shape, kinematic, contact, friction/rolling, and coupled-solver contracts with their own evidence.

---

## Resources & Support

[Physics home](../README.md) · [Physics Across Scales](PHYSICS_ACROSS_SCALES.md) · [Roadmap](ROADMAP.md)

*If a picture is worth a thousand words… then what is a living picture worth?*
