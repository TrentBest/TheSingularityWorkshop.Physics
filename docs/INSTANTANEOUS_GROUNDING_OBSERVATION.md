# Instantaneous Grounding Observation — Contract Proposal

**Status: proposed contract for review; not an implemented Physics capability.**

This document defines the next narrow boundary after MicroBundles 5204–5208. It is deliberately a design proposal. Implementation must wait until the contract and its consumer boundary have been reviewed.

## 1. Purpose

Provide a host-neutral, instantaneous observation that answers:

> At this identified world revision and logical tick, does the supplied visitor state have exact static top-face contact beneath it, with no initial overlap and no upward or downward vertical motion that makes the contact a takeoff or incoming impact?

This is not a persistent grounded flag. It is not a character controller, jump-eligibility decision, contact-force solver, friction model, or movement integrator.

## 2. Proposed query identity and inputs

The proposed query is an immutable value containing:

| Input | Contract |
|---|---|
| Visitor identity | Nonblank stable caller-owned visitor/shape identity. |
| Visitor bounds | Finite, valid world-space \`AxisAlignedBounds\`, in metres; this proposal supports the existing Y-up AABB visitor only. |
| Expected world revision | Nonblank revision token the caller expects to observe. |
| Observed world revision | Nonblank revision token attached to the immutable obstacle snapshot supplied to this query. |
| Logical tick | Nonnegative integer from the authoritative simulation clock; render and cinematic time are not accepted. |
| Achieved world velocity | Finite world-frame velocity in metres/second, after the host's prior movement application. |
| Gravity acceleration | Finite world-frame acceleration vector in metres/second², nonzero and aligned with world −Y within the documented angular tolerance. |
| Vertical velocity tolerance | Finite, nonnegative metres/second threshold for treating vertical velocity as settled. |

The query must echo visitor identity, observed world revision, and logical tick in its immutable result. The Physics library cannot independently establish that a revision token is globally current; it can only reject a mismatch between the caller's expected revision and the snapshot's observed revision.

## 3. Proposed result classifications

The exact enum names are provisional. The semantic distinctions are normative.

| Classification | Meaning |
|---|---|
| \`GroundedAtObservation\` | Expected and observed revisions match; no initial positive-volume overlap; an exact zero-gap top-face support observation exists; vertical velocity is within the settled tolerance. |
| \`IncomingImpact\` | Exact contact exists, but achieved vertical velocity is downward beyond tolerance. This is an approaching impact state, not grounded. |
| \`SeparatingOrTakeoff\` | Exact contact geometry exists, but achieved vertical velocity is upward beyond tolerance. This is separating, not grounded. |
| \`UnsupportedNoExactContact\` | No exact zero-gap support face exists beneath the visitor. A 5207 proximity candidate is not sufficient. |
| \`UnsupportedInitialOverlap\` | The visitor begins in positive-volume overlap with an obstacle. |
| \`UnsupportedWorldRevisionMismatch\` | Expected and observed world revision tokens differ. |
| \`UnsupportedGravityDirection\` | Gravity is zero or outside the supported world −Y alignment tolerance; non-finite components are invalid query input. |

A result is a single observation at one logical tick. Repeated observations may differ; this contract does not define contact persistence or continuity.

## 4. Contact and motion semantics

1. Grounding requires exact geometric contact: the selected static obstacle top face has \`Bounds.Max.Y == visitorBounds.Min.Y\`.
2. The query composes the existing 5207 support observation with a zero maximum separation, preserving 5207's separate caller-bounded proximity capability. Because 5207 intentionally groups nearest-height candidates within a fixed 1e-9 m tie tolerance, the grounding composition must then independently filter the returned IDs by exact contact (`obstacle.Bounds.Max.Y == visitorBounds.Min.Y`) before reporting support IDs or a grounded classification. A zero maximum separation alone does not remove a positive-gap candidate admitted by the tie tolerance; follow the fail-closed exact-contact filter already used by 5208.
3. The 5208 static support-polygon rule remains unchanged: only actual contact can carry a static vertical support reaction.
4. Positive-volume initial overlap is unsupported and must not be converted into grounding.
5. Let world Y be up and achieved vertical velocity be \(v_y\):
   - \(v_y < -\epsilon_v\): incoming impact;
   - \(v_y > +\epsilon_v\): separating/takeoff;
   - \(|v_y| \leq \epsilon_v\): settled vertical motion, eligible for \`GroundedAtObservation\` if all other conditions pass.
6. Horizontal velocity is preserved as input evidence but is not evaluated as frictional support, lateral stability, or dynamic balance. This query must not claim that lateral motion is safe or arrested.
7. The query does not move the visitor, zero velocity, apply impulses, correct penetration, or change host state.

## 5. Determinism and validation

- Obstacle identities remain unique and ordinally ordered, using the established static AABB query rules.
- Identical query inputs, revision tokens, and obstacle snapshot must produce identical classifications and ordered support IDs.
- Reject blank identities/revision tokens, negative logical ticks, invalid bounds, non-finite velocity/gravity/tolerances, negative tolerances, and duplicate obstacle IDs. Zero or non-vertically-aligned finite gravity is a classified unsupported condition, not a malformed numeric input.
- Revision mismatch is a classified observation outcome, not a geometry query against a silently substituted revision.
- The gravity-alignment tolerance must be fixed and documented by the reviewed implementation; it must not silently widen the supported vertical-gravity model.

## 6. Proposed evidence matrix

Focused analytical tests should cover:

1. Exact floor contact with zero vertical velocity → grounded observation.
2. Exact floor contact with a small downward velocity beyond tolerance → incoming impact.
3. Exact floor contact with upward velocity beyond tolerance → separating/takeoff.
4. Exact floor contact with vertical velocity exactly at each tolerance boundary → settled classification.
5. No support, including a positive gap that would be visible only to a nonzero 5207 proximity query.
6. Edge-only X/Z footprint contact → no support.
7. Positive-volume initial overlap → unsupported overlap.
8. Mismatched expected/observed world revisions → explicit mismatch.
9. Vertical, zero, non-finite, and laterally inclined gravity vectors → supported or unsupported classification as specified.
10. Duplicate obstacle IDs, invalid tolerances, non-finite velocity, negative logical tick, and blank identity/revision values → validation failure.
11. Stable support-ID ordering and identical-input repeatability.
12. A pair of observations at different ticks demonstrating that the API itself does not retain or infer persistent grounded state.
13. An exact-contact floor plus a second positive-gap platform whose gap is below 5207's 1e-9 m height-tie tolerance; only the exact-contact obstacle may be reported as support. A positive-gap-only variant remains unsupported.

A checked-in reference record should capture query identity, visitor bounds, achieved velocity, gravity, tolerances, obstacle snapshot identity and geometry, result, and limitations. A Pages exhibit may replay these records, but must not imply a live .NET browser bridge.

## 7. Ownership and integration

- **Physics** owns the geometric/kinematic observation and its deterministic evidence.
- **SingularityCity / world producer** owns stable obstacle identities and immutable world-revision provenance.
- **Host** owns authoritative tick scheduling, input sampling, movement application, and any future persistent actor-state policy.
- **Renderer / Visualize** may present the result but do not decide contact.
- **StoryBuilder** owns authored scene/beat identity and narrative framing, not physical truth.

No City, Renderer, Visualize, StoryBuilder, GUI, browser, or game-host dependency belongs in Physics core.

## 8. Explicit non-goals and future gates

This proposal does not define:

- persistent grounded state, contact continuity, or revision invalidation policy;
- jump eligibility, coyote time, jump buffering, or input policy;
- contact forces, impulses, friction, traction, or pressure distribution;
- dynamic balance, lateral acceleration, slopes, stairs, moving platforms, or arbitrary collision shapes;
- a general character controller or full rigid-body contact solver.

A future persistent-state owner must define continuity, logical-time expiry, world-revision invalidation, and authoritative host commit semantics before claiming persistent grounding.
