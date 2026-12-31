# Four-corner bogie suspension load accounting V1

## Purpose

`BogieCornerSuspensionLoadSet` composes four independent
`VerticalSuspensionSpringDamper` evaluations at named leading/trailing and
left/right bogie corners. It provides deterministic per-corner results and
sums support force by axle, side, and complete bogie.

## Explicit inputs and outputs

Each input sample identifies exactly one of `LeadingLeft`, `LeadingRight`,
`TrailingLeft`, or `TrailingRight`, and supplies its own suspension
`Definition`, achieved compression in metres, and compression velocity in
metres per second. All four corners are required exactly once; element IDs
must be unique.

The result retains all four element evaluations and reports leading/trailing
axle support, left/right side support, total bogie support, unloaded-corner
count, and minimum/maximum travel-corner counts. Sums are evaluated in a
stable corner order and overflow is rejected.

## Contract and limitations

- Compression and compression velocity are caller-supplied achieved samples.
  They are not inferred from wheel/rail geometry, body pose, track elevation,
  mass, gravity, or contact response.
- Each corner remains an independent one-dimensional compression-only
  spring-damper. The composition adds no cross-corner coupling.
- The bogie total is the arithmetic sum of four reported element support
  forces. It is not proof of equilibrium with an external load, conservation
  against a static bogie load distribution, or dynamic load transfer.
- No suspension geometry, motion ratio, anti-roll bar, pitch/roll coupling,
  unsprung mass, hard-stop impact, wheel/rail normal force, body integration,
  articulated constraints, or derailment decision is implemented.
- This is an accounting adapter, not a four-corner suspension solver.

## Validation

Focused tests cover symmetric corner loads, asymmetric/unloaded corners,
travel-limit counts, input-order determinism, missing/duplicate/invalid
corners, duplicate element identities, null definitions, and arithmetic
overflow. These tests establish composition and force accounting only; they
do not validate a vehicle suspension against measured data.
