# Swept-AABB single-plane tangential slide response

## Purpose

SweptAabbTangentialSlideResponse extends the query/response sequence with one deliberately limited slide policy. It does not turn the stop-at-impact primitive into a general character controller.

## Contract

Inputs are one visitor AABB in world-frame metres, a requested linear displacement in metres, and a snapshot of uniquely identified static AABB obstacles. The response first runs the existing continuous swept-AABB query.

- A clear first query achieves the complete requested displacement.
- Initial positive-volume overlap is unsupported and achieves zero displacement.
- Multiple earliest obstacle impacts or an ambiguous entry normal are unsupported and achieve zero displacement.
- One unique impact plane preserves the requested segment up to first contact.
- The remaining displacement is decomposed into its normal and tangential components. Only the inward normal component is removed.
- The tangential remainder is queried again from the first-contact bounds against every obstacle except the contacted convex AABB.
- If the second query is clear, the response achieves the first-contact segment plus the tangential remainder.
- If the second query reports another impact or initial overlap, the result is UnsupportedSecondaryImpact; only the safe first-contact segment is reported as achieved.

The contacted AABB is excluded from the tangent query because a straight tangential continuation remains on its single planar face. This exclusion is specific to one convex axis-aligned obstacle and one unambiguous face. It is not a general contact-manifold rule.

## Evidence and limits

The immutable result preserves both query observations, requested displacement, achieved displacement, and status. A secondary collision is not silently ignored: the response returns an unsupported classification and does not claim the tangent leg was achieved.

The model does not resolve two planes, iterative corner sliding, simultaneous contacts, initial overlap, grounding/support, stairs, ramps, capsules, meshes, rotated boxes, dynamic obstacles, forces, friction, impulses, actor-state commits, world revisions, or logical time. A host must treat unsupported outcomes deliberately and apply achieved displacement only under its own snapshot/revision policy.

## Validation

Focused tests cover clear travel, one-wall tangential continuation, repeated tangential movement while already touching a wall, a second obstacle on the tangent leg, initial overlap, ambiguous corner entry, and pure normal motion. A typed MicroBundle adapter exposes bundle 5206 as physics.kinematics.swept-aabb-slide.v1.

The Pages exhibit must remain a fixture viewer unless it actually invokes a supported .NET host bridge. It must not be described as a browser-side Physics solver.