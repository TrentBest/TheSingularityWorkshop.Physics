# Bogie Vertical State Stepper V1

## Purpose

`BogieVerticalStateStepper` connects an already evaluated `BogieVerticalForceBalance` result to the repository's existing `RigidBodyIntegrator`. It is a narrow state-advance adapter: it does not calculate suspension forces or infer a new contact state.

For one force-balance sample, the track-local upward acceleration is transformed through the supplied `TrackLocalFrame` normal into world coordinates. The adapter passes that acceleration and the caller's positive fixed timestep to `RigidBodyIntegrator.Advance`.

## Integration contract

- The input `RigidBodyState` must be a valid achieved snapshot.
- The force-balance result must provide finite vertical acceleration.
- The supplied track frame must be valid.
- The timestep must be finite and strictly positive.
- The existing rigid-body integrator's semi-implicit Euler behavior is preserved: linear velocity is updated first, then position is advanced using the updated velocity.
- Logical step and elapsed time are advanced by the existing integrator.
- Existing angular velocity is retained and the integrator advances orientation from it; this adapter supplies no angular acceleration or torque.
- The result returns the next state, original force-balance evidence, and transformed world acceleration.

## Scope and limitations

This adapter advances the translational state using one constant vertical acceleration sample over the caller-supplied timestep, while preserving the existing integrator's angular-state behavior. It does not recompute the four corner suspension forces during the step, update compression or compression velocity, solve pitch/roll, model anti-roll coupling, update unsprung masses, detect or resolve wheel/rail contact, or enforce articulated constraints. The caller owns the ordering and synchronization of force evaluation, body stepping, and subsequent suspension sampling.

A successful state step is not evidence that the bogie is in equilibrium or that the selected timestep is stable for a coupled suspension system. It is a deterministic composition of the existing vertical force-balance and rigid-body integration contracts.
