# Vertical suspension spring-damper force evaluation V1

## Contract

`VerticalSuspensionSpringDamper` evaluates one explicitly parameterized, one-dimensional compression-only support element from an achieved compression and compression velocity. Compression is positive in the spring's shortening direction; positive compression velocity means the spring is shortening.

The reported support force is:

`max(0, preload + stiffness * clampedCompression + damping * compressionVelocity)`

The element clamps compression to its declared minimum and maximum travel and reports which travel boundary is active. It reports no hard-stop force or impact impulse: reaching a travel limit is evidence of a limit state, not a solved collision.

## Inputs and units

- Preload: newtons, finite and non-negative.
- Stiffness: newtons per metre, finite and non-negative.
- Damping: newton-seconds per metre, finite and non-negative.
- Minimum and maximum compression: metres; minimum is non-negative and maximum must exceed minimum.
- Achieved compression: metres; finite.
- Compression velocity: metres per second; finite.

## Boundaries

This is a force-evaluation primitive only. It does not integrate vehicle or bogie motion, infer compression from wheel/rail geometry, infer spring parameters, calculate unsprung mass, resolve hard-stop impacts, distribute load across multiple suspension elements, or solve coupled/articulated constraints. A zero reported support force means this element is unloaded under the declared one-sided support rule; it is not by itself a derailment decision.

Existing `AxialSpringDamper` remains the two-body bilateral compliant-link stepper. This vertical element is intentionally separate because a compression-only support law and explicit travel reporting are not equivalent to a freely acting axial link.

## Validation

Analytical tests cover preload, spring and damper contributions, rebound unloading, both travel limits, deterministic repeatability, invalid values, and arithmetic overflow.
