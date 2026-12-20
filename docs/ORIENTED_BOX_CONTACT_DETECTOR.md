# Oriented-Box Contact Detection

**Status:** Implemented narrowphase query; Pages evidence instrument tracked by [Issue #83](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/83).

## Capability

`OrientedBoxContactDetector.Detect` performs a deterministic 15-axis separating-axis test (SAT) for two rigid-body oriented boxes. The box half-extents are expressed in each body's local frame.

The detector tests, in order:

1. The three face axes of body A.
2. The three face axes of body B.
3. The nine pairwise cross products between A and B face axes.

Degenerate cross-product axes are skipped. A candidate axis separates the boxes when the projected overlap is less than the negative contact tolerance. If any axis separates, the query returns `null`. Otherwise it returns a `ContactObservation` on the minimum-overlap axis.

## Returned observation

The result carries:

- Stable contact and body identities.
- A normal directed from body A toward body B.
- Signed separation (negative for penetration, zero for touching, positive for a tolerated gap).
- Relative linear velocity, step index, and elapsed time.
- A representative point formed from the midpoint of the two extreme support points along the selected normal.

The axis iteration order is fixed, making tie selection deterministic for a given input.

## Deliberate limits

This is a narrowphase geometry observation, not a contact solver.

- The representative support-point midpoint is **not** a clipped face-contact manifold.
- No impulse is applied.
- No body pose or velocity is mutated.
- No persistent contact or support state is established.
- No friction, restitution, depenetration, or multi-contact resolution is performed.

Consumers must apply their own response policy and must not interpret this single point as a complete manifold.

## Validation

Focused NUnit coverage is in `tests/TheSingularityWorkshop.Physics.Tests/Collision/OrientedBoxContactDetectorTests.cs`, including face touching, a separated pair inside tolerance, a pair beyond tolerance, and a rotated thin-box case.

The source-backed Pages run-record and Collision Lab presentation are tracked in [Issue #83](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/83). The browser exhibit must consume generated C# evidence; it must not reimplement SAT or invent missing results.
