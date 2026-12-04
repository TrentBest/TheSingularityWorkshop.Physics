# Contact mechanics capability inventory

**Status:** source-and-test inventory of the current `development` branch at `cc24c17c6e042e025253d3b081bd56ba1e5996ba`. This records implemented scope and explicit gaps; it does not claim a general-purpose rigid-body or brush-contact solver.

## Existing collision pipeline

| Component | Implemented responsibility | Explicit boundary |
|---|---|---|
| `AxisAlignedBounds` | Finite ordered 3D AABBs; intersection, union, expansion, and linear swept bounds | Broadphase geometry only; no collision response or rotational/curved-path sweep |
| `SweepAndPruneBroadphase` | Deterministic candidate pairs from conservative AABBs | Candidate generation only; overlap does not prove contact |
| `SphereSphereContactDetector` | Sphere/sphere narrowphase; signed separation, world contact point, A-to-B unit normal, relative linear velocity, explicit tolerance | Sphere geometry only; coincident centers return no observation; no force calculation |
| `ContactObservation` | Immutable, validated contact evidence with body IDs, geometry, logical time, and optional normal force/impulse | Observation only; no detection, friction, support, or state mutation |
| `ContactImpulseResolver` | Single-contact frictionless translational normal impulse; restitution in [0, 1] | Ignores angular inertia and friction; retained as the simpler translational-only resolver |
| `ContactAngularImpulseResolver` | Single-contact frictionless normal impulse using contact-point velocity, diagonal principal inertia, angular effective mass, and equal-and-opposite linear/angular impulse | Diagonal inertia only; no friction, positional correction, or coupled-contact solve |
| `ContactPositionCorrector` | Bounded inverse-mass-weighted translational penetration correction | Stabilization only; preserves velocity/orientation; does not resolve angular or coupled penetration |

Focused tests exist for contact observations, sphere/sphere detection, normal impulse response, position correction, and broadphase. These are the relevant existing foundations; do not create a parallel collision pipeline.

## Existing compliant and rotational mechanics

- `AxialSpringDamper` models a one-dimensional two-body compliant link and advances linear motion with semi-implicit Euler.
- `SpatialDistanceSpringDamper` models a three-dimensional central axial spring/damper between body origins and advances translational motion.
- Both are compliant-link models, not rigid joints, contact solvers, or articulated-body solvers.
- `RigidBodyState` carries pose, linear velocity, angular velocity, and logical time; mass and inertia are supplied separately to applicable models.
- The repository has `DiagonalInertia` and `RigidBodyWrenchIntegrator` in `Dynamics/DiagonalInertia.cs`; the integrator evaluates the body-frame Euler rigid-body equation using the gyroscopic term.
- `FlightDynamicsWrenchStepper` composes that inertia/wrench integration with the flight force model.
- `ContactAngularImpulseResolver` now reuses `DiagonalInertia` and the existing body-local/world quaternion convention for instantaneous angular contact response. The older `ContactImpulseResolver` remains translational-only.

## Brush-specific foundations

- `BristleCantilever` is a static, linear Euler–Bernoulli reduced-order model for one effective bristle under a transverse tip load.
- `CircularBristleSection` derives circular-section area, second moment of area, and flexural rigidity from explicitly sourced dimensions/modulus, propagating declared diameter tolerance.
- `BrushDepositionObservation` records an already-determined transfer with mass-accounted brush inventory, mixture fractions, substrate-local coordinates, and provenance.
- None of these components computes filament-resolved brush contact, brush/substrate friction, a brush pressure distribution, pickup, paint transfer, spreading, absorption, or drying.

## Gaps to close before claiming a general contact/material interaction system

1. **Shape coverage:** contact geometry beyond sphere/sphere, including capsules/cylinders or explicit filament/brush geometry, with stable feature identity and well-defined contact frames.
2. **Full inertia support:** the angular contact resolver currently supports diagonal principal inertia only. Products of inertia and arbitrary full tensors remain unsupported.
3. **Tangential response:** a declared friction model with explicit coefficient provenance, static/dynamic regime assumptions, bounded tangential impulse, and tests for sticking/sliding limits.
4. **Multiple contacts:** deterministic contact ordering, accumulated impulses or another documented solver, convergence/iteration controls, and stack/resting-contact validation.
5. **Continuous collision:** rotational and curved-path bounds or a documented limitation; current swept AABBs only cover linear translation.
6. **Material/brush coupling:** keep bristle elasticity, normal contact, tangential friction, wet-mixture rheology, wetting, and mass transfer as separate models until their coupling laws are supported by evidence.
7. **Validation:** analytical limits, conservation/momentum checks, timestep sensitivity, degenerate geometry, and independent reference or measured data for any empirical coefficients.

## Recommended implementation sequence

1. Preserve and reuse the existing detector/observation/response contracts.
2. The single-contact angular normal-impulse slice is implemented; strengthen its analytical, momentum, and rotated-inertia tests before broadening the model.
3. Add tangential friction as a separately named, coefficient-explicit response model, with static/dynamic assumptions and a clear evidence class.
4. Only then consider a deterministic multi-contact solver.
5. Treat brush filament geometry and brush/substrate material coupling as a later consumer of those reusable foundations, not as a reason to hard-code paint behavior into collision primitives.

## Non-goals of this inventory

This document does not select friction coefficients, assert that a general friction model exists, infer rheology from mixture composition, prescribe a solver algorithm beyond the staged gates above, or replace the brush-transfer calibration protocol. No new physical behavior is implemented by this document.
