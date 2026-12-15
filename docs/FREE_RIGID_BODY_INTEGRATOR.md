# Free Rigid-Body Reference Integrator

**Status:** implemented bounded numerical primitive; not a collision or constraint solver.

`RigidBodyIntegrator` is the free-motion state advancer. `RigidBodyWrenchIntegrator` composes it with mass, force, torque, and body-frame inertia. The wrench path supports both diagonal principal moments (`DiagonalInertia`) and a full symmetric positive-definite tensor (`SymmetricInertiaTensor`) including products of inertia. This remains a free-body reference path, not a contact or constraint solver.

## State transition

For a fixed logical timestep \(\Delta t > 0\), constant world-frame linear acceleration \(\mathbf{a}\), and incoming state \((\mathbf{x}_n, \mathbf{v}_n)\), the implementation uses semi-implicit Euler:

\[
\mathbf{v}_{n+1} = \mathbf{v}_n + \mathbf{a}\Delta t
\]

\[
\mathbf{x}_{n+1} = \mathbf{x}_n + \mathbf{v}_{n+1}\Delta t
\]

The method advances the logical step by one, increments elapsed logical time by \(\Delta t\), preserves stable body identity, and returns a new immutable snapshot. It does not mutate the input.

Angular velocity is interpreted in world coordinates and held constant during this step. The integrator constructs the axis-angle incremental rotation for \(\boldsymbol{\omega}\Delta t\) and composes it on the left of the existing body-local-to-world orientation. Zero angular velocity preserves the existing orientation.

## Rotational wrench extension

For body-frame angular velocity \\(\\boldsymbol{\\omega}\\), inertia tensor \\(I\\), and supplied body torque \\(\\boldsymbol{\\tau}\\), the angular acceleration is evaluated from the Euler rigid-body equation:

\\[ I\\boldsymbol{\\alpha} = \\boldsymbol{\\tau} - \\boldsymbol{\\omega}\\times(I\\boldsymbol{\\omega}) \\]

`SymmetricInertiaTensor` stores the six independent components of a symmetric 3×3 tensor, rejects non-finite or non-positive-definite tensors, and reuses a scaled Cholesky factorization to solve the inertia system. The integrator transforms the world-frame angular velocity into body coordinates, applies the body-frame torque and gyroscopic term, advances angular velocity with explicit Euler, then delegates pose/time advancement to `RigidBodyIntegrator`.

This extension does not make the contact solvers full-tensor-aware: contact effective-mass, angular impulse, and coupled friction response remain diagonal-inertia-only. It also assumes constant body-frame inertia and does not model changing mass distribution, articulated joints, or external torque generation.

## What this proves

- Invalid snapshots and non-positive/non-finite timesteps are rejected.
- Translational updates follow the declared semi-implicit Euler order.
- Orientation advances for a constant world-frame angular velocity and remains normalized.
- Repeated identical fixed-step runs produce identical snapshots in the tested runtime.
- Logical step and elapsed time travel with the resulting state.

These tests establish the local numerical contract, not cross-platform bitwise determinism, global energy conservation, convergence for every physical system, or real-world accuracy. Semi-implicit Euler is an approximation; choose timestep based on convergence/error measurements for the model being simulated.

## What this does not do

No force accumulation, mass/inertia model, torque integration, collision detection, contact resolution, friction, sleeping, continuous collision detection, or constraint solving is performed. In particular, this primitive alone cannot make a marble roll down a track or make a domino tip into its neighbor. Those behaviors require validated shape/contact models and a documented world-step ordering.

## Next validation steps

1. Compare free fall and constant-acceleration trajectories against analytical solutions across multiple timestep sizes; report error rather than just visual plausibility.
2. Add plane/surface contact observation and a tested response loop.
3. Add deterministic multi-body ordering and replay records before adding broadphase optimization.
4. Add sphere rolling/friction and finite-size domino rotation as separate capabilities, each with analytical or independently checkable tests.

Related: [Numerical Validation Playbook](NUMERICAL_VALIDATION.md) · [Physics Roadmap](ROADMAP.md) · [Marble Run and Domino Studio boundary](MARBLE_RUN_AND_DOMINO_STUDIO.md)
