# Static AABB support-polygon stability

## Purpose

MicroBundle 5208 extends the geometric support observation in bundle 5207 with the classical static support-polygon criterion. It answers whether a supplied centre-of-mass projection can be supported by the nearest coplanar static AABB top faces under vertical gravity.

This is a static equilibrium feasibility observation. It is not a dynamic balance model or a character grounded-state solver.

## Contract

Inputs are:
- one visitor AABB in world-frame metres;
- the body's actual centre-of-mass position in the same frame (the visitor AABB centre is not substituted);
- uniquely identified static AABB obstacles; and
- a distance tolerance in metres for projection-on-boundary classification.

Unlike the 5207 proximity observation, this query requires actual top-face contact (zero geometric gap) for every patch included in the support polygon. The 5207 query groups eligible near-equal heights within a 1e-9 m tie tolerance, but 5208 calls it with a maximum separation of zero, so a positive-gap surface is not an eligible candidate. 5208 also rechecks exact top-face equality at the composition boundary as a fail-closed invariant before calculating area or the hull. A separated surface cannot carry a static support reaction.

World Y is vertical; X/Z form the support plane. The query first reuses bundle 5207 to select the nearest eligible coplanar top faces. It clips each selected support rectangle to the visitor's X/Z footprint.

Two geometric summaries are then calculated:

1. **Support-area union.** A deterministic X-slab sweep computes the rectangle-union area of the clipped rectangles. Overlapping support patches are counted once. The result is reported in square metres and as a dimensionless ratio of visitor footprint area.
2. **Support polygon.** The convex hull of all clipped support-patch corners is returned in counter-clockwise order. The supplied centre of mass is projected vertically onto the support plane. The signed margin to the nearest polygon edge is positive inside, zero on the boundary, and negative outside.

The projection is statically supportable when the signed margin is no less than the negative of the caller's boundary tolerance. A centre of mass outside the polygon is classified as statically unstable. Initial positive-volume overlap and missing support remain explicitly unsupported.

## Physical interpretation

For a rigid body under a purely vertical static load, the resultant support force can act somewhere within the convex hull of the contact patches. Static moment balance is feasible when the vertical line through the centre of mass intersects that support polygon. This is the classical support-polygon criterion.

The support-area ratio is an additional geometric diagnostic, not a universal stability threshold. A narrow beam can have a small coverage ratio and still statically support a centred load in this idealized model. Conversely, a large patch on one side can have high area coverage while the centre of mass lies outside its support polygon.

## What this does not establish

This model does not solve:
- dynamic balance, angular momentum, gait, or time-varying centre-of-mass motion;
- friction, lateral loads, shear, impact, tipping dynamics, or contact impulses;
- pressure distribution, compliant deformation, material failure, or contact stress;
- moving/deforming supports, world revision, logical time, or actor-state commit;
- grounded actor state, persistent contact, or jump eligibility; or
- capsules, rotated boxes, ramps, stairs, or arbitrary meshes.

The model assumes static coplanar AABB supports and vertical gravity. Hosts must combine this result with their own dynamics, contact, time, and world-revision policies before making any broader claim about a character or articulated body.

## Validation

Focused tests cover full-footprint support, a narrow central beam, centre of mass outside a ledge, disjoint pads supporting a centre of mass inside their convex hull, overlapping patches without double-counting, boundary tolerance, initial overlap, missing support, positive-gap rejection (including a near-contact surface inside 5207's nominal tie band while 5208 requests zero separation), invalid tolerance, and duplicate identities. The seven-case Support Stability Lab includes a dedicated near-contact exclusion fixture.

MicroBundle 5208 exposes the typed provider `physics.support.static-aabb-stability.v1`. The Support Stability Lab replays committed reference fixtures; it does not execute the .NET implementation in the browser.
