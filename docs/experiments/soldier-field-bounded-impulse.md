# Deterministic soldier-field bounded-impulse experiment

This experiment compares a no-effect baseline with one explicitly declared, bounded external impulse applied to abstract instrumented sphere bodies.

## Executable model

- Formation: five stable-ID bodies on a deterministic X-axis line, from 0 m to 8 m at 2 m spacing.
- Body model: 2 kg spheres with 0.25 m radius.
- Field selection: body-centre distance from (4, 0, 0) m is less than or equal to 2.1 m.
- Applied event: each selected body receives the same instantaneous external impulse vector (4, 0, 0) N·s.
- Initial velocity change: impulse divided by mass, producing 2 m/s in +X for selected bodies.
- Time integration: the original checked-in fixture advances one 0.1 s step; the replay evidence advances five 0.1 s steps.
- Evidence: per-entity baseline/variant positions and velocities, per-step contact counts, momentum residuals, and kinetic-energy accounting are emitted from the C# experiments.

The checked-in [run record](soldier-field-bounded-impulse.run.json) remains the reproducible one-step fixture. CI also generates a five-step replay record directly from `SoldierFieldReplayExperiment`, generates it twice, byte-compares the outputs, and uploads the replay JSON as an artifact. Neither path performs browser-side simulation.

## Replay semantics

`SoldierFieldReplayExperiment.Run(configuration, stepCount)` creates identical baseline and variant formations. The configured impulse is applied exactly once to selected variant bodies before step one. Both worlds then advance from their prior immutable result states, preserving the stepper's logical clock. Every completed step records stable-ID per-entity positions/velocities, contacts, kinetic-energy before/after, and momentum-accounting residuals. The bounded replay count is 1–10,000 steps.

## Interpretation boundary

The impulse is a declared instantaneous external event applied through Physics' reusable `LinearImpulseApplier` contract, which implements the impulse-momentum state transition and preserves pose, angular velocity, and logical time. It is not derived from detonation, blast pressure, propagation, fragment trajectories, thermal transfer, or any real-world weapon model. Bodies are abstract test instruments, not biological or tactical entities. The experiment makes no injury or lethality claims.

The world stepper remains sphere-only and retains its documented limitations: discrete endpoint narrowphase, frictionless translational response, no angular contact response, no persistent contacts, and no simultaneous multi-contact solver. The replay composes those limitations; it does not add a new integrator or contact solver.
