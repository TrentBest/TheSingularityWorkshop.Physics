# Inhabited-world collision: source audit and implementation boundary

**Status:** bounded static-world query, stop/slide movement responses, geometric support observation, and static support-polygon feasibility are implemented on `development`; this is not a character controller or a complete static-world movement solver.

**Consumer driver:** Physics issue [#73](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/73), coordinated with the SingularityCity consumer handoff at revision `79591d3d6feb3365fc25e46da1c33acf91cb6930`.

## 1. Confirmed implementation inventory

| Existing source | Verified responsibility | Not established by this source |
|---|---|---|
| `Physics/Collision/AxisAlignedBounds.cs` | Finite, ordered, closed 3D AABBs; intersection, union, expansion, and conservative bounds enclosing linear start/end translation | Narrowphase contact, exact swept collision, rotation, or response |
| `Physics/Collision/SweepAndPruneBroadphase.cs` | Deterministic candidate pairs from intersecting conservative AABBs, ordered by stable numeric IDs | Confirmed contact, support, or collision resolution |
| `Physics/Collision/SweptAabbCollisionQuery.cs` | Continuous translational query for one AABB visitor proxy against identified static AABB obstacles; Minkowski expansion, three-axis slab intervals, earliest TOI and stable impact ordering | Movement mutation, sliding, depenetration, corner resolution, support, moving obstacles, or other shapes |
| `Physics/Collision/SphereSphereContactDetector.cs` | Sphere/sphere endpoint narrowphase; signed separation, contact point, normal, relative velocity, tolerance | Sphere/box, capsule/world, mesh/world, or character/static-world contact |
| `Physics/Collision/ContactObservation.cs` | Validated immutable contact evidence with stable body IDs and logical step/time | Detection, support classification, or state mutation |
| `Physics/Collision/ContactImpulseResolver.cs` and related resolvers | Bounded single-contact rigid-body response variants, including friction and coupled single-contact mechanics | General character movement, contact manifolds, or a complete multi-contact world solver |
| `Physics/Dynamics/RigidBodyState.cs` | Immutable achieved pose, linear/angular velocity, and logical time | Collision-aware movement or constraint enforcement |
| `Physics/Dynamics/RigidBodyIntegrator.cs` | Free semi-implicit Euler rigid-body integration | Collision detection, contact response, or obstacle avoidance |
| `Physics/World/DeterministicCpuWorldStepper.cs` | Deterministic CPU reference stepper for spherical dynamic bodies; explicitly documents endpoint narrowphase and rejects unsupported multi-contact cases | Static box world, capsule controller, general mesh collision, or character support |

Focused tests for the new query live at `tests/TheSingularityWorkshop.Physics.Tests/Collision/SweptAabbCollisionQueryTests.cs`. The MicroBundle adapter has independent contract tests at `tests/MicroBundles/Collision/SweptAabbCollisionMicroBundleTests.cs`.

## 2. Implemented first increment: a narrow collision microbundle

The core query is deliberately independent of MicroBundleDomain and any host. The separate adapter assembly exposes it through:

- Bundle ID `5204`.
- Provider ID `physics.collision.swept-aabb.v1`.
- Typed contract `ISweptAabbCollisionProvider`.
- Manifest `microbundles/SweptAabbCollision/microbundle.json`.

The provider accepts one immutable visitor AABB, a requested linear displacement in world metres, and a set of uniquely identified static AABB obstacles. It returns one of three outcomes:

- **Clear:** no obstacle is reached over the requested translation.
- **Impact:** one or more obstacles are reached at the earliest normalized time of impact, with stable obstacle IDs and approach-plane normals.
- **InitialOverlap:** the visitor begins with positive-volume overlap against one or more obstacles; this query does not attempt depenetration.

The implementation expands each obstacle by the visitor half-extents (Minkowski expansion), then sweeps the visitor centre through the expanded bounds using three slab intervals. Equal-time obstacle hits are ordered by ordinal stable ID. A tied entry across axes marks the normal ambiguous; the provider does not invent a unique corner response.

This is a *query microbundle*, not a movement microbundle. It does not mutate the visitor, produce achieved displacement, slide along walls, or decide how a host should respond to simultaneous constraints. The provider ID is descriptive metadata; the composition host must resolve the loaded bundle instance to the typed interface.

## 3. Next implementation gate: compose movement separately

A subsequent movement capability may compose this query with a caller-owned achieved visitor state. It must not be smuggled into this narrow detector. The next movement model should declare its own inputs, outputs, world-revision identity, time semantics, and unsupported outcomes.

The earlier candidate design remains a useful target for that separate capability:

- stable visitor identity and immutable obstacle snapshot/world revision;
- requested displacement in world-frame metres and caller-supplied logical step/time;
- achieved pose/displacement and contact evidence;
- bounded single-plane slide only after it is independently tested;
- explicit blocked/unsupported result for ambiguous corner or multi-plane constraints.

The current query can support flat floors and orthogonal walls as collision *geometry*, but it does not yet provide usable visitor locomotion.

## 4. Explicit limits

Not implemented by this microbundle:

- capsule or articulated visitor geometry;
- rotated boxes, arbitrary meshes, slopes, ramps, or stair stepping;
- dynamic or deforming obstacles;
- initial-overlap depenetration;
- wall-slide or general movement response;
- grounding/support classification;
- friction, forces, impulses, or rigid-body response;
- world-revision storage, scheduling, or host orchestration.

A host supplies one immutable obstacle snapshot per call and owns when world edits become visible. This provider has no clock, scheduler, or mutable state.

## 5. Validation sequence

1. Face touch and separation, including motion into versus away from a touching wall.
2. Fast swept wall impact without endpoint overlap (no tunnelling for the declared linear box path).
3. Clear translation and zero displacement.
4. Initial positive-volume overlap reported separately from a swept impact.
5. Equal-time obstacle candidates returned in stable identity order.
6. Simultaneous slab entry explicitly marked as an ambiguous normal.
7. Invalid/non-finite motion and duplicate obstacle identities rejected before query work.
8. Repeat the same immutable input and compare status, TOI, obstacle identities, and normals.

A reproducible fixture should include visitor bounds, requested displacement, obstacle snapshot, model revision, status, impact fraction, and expected obstacle IDs/normals.

## 6. Consumer and repository boundaries

- **SingularityCity** supplies stable spatial identities, authored transforms, and immutable world revisions. It does not implement collision physics.
- **Physics** interprets supported collision shapes and returns collision evidence.
- **Host / adapter** samples input, maps intent to requested displacement, owns scheduling, chooses movement response, and applies achieved state. The browser Pages prototype cannot directly invoke this .NET assembly; no live runtime claim is made until a supported adapter exists.
- **Renderer** owns observer-relative frame and representation policy. **Visualize** owns proof/presentation execution. Neither decides physical contact.
- **StoryBuilder** owns narrative premise, scene order, beats, and visitor framing; it must cite source-backed Physics evidence rather than invent solver capability.

The City handoff revision `79591d3d6feb3365fc25e46da1c33acf91cb6930` separates authoritative world time, cinematic presentation time, and render/input time, and assigns achieved state/contact observations to Physics.

No Renderer, Visualize, City, StoryBuilder, GUI, host, or game-specific dependency belongs in Physics core.


## 7. Pages evidence exhibit

The [Collision Laboratory](../site/collision-lab.html) replays seven checked-in reference cases corresponding to the focused core tests: clear transit, continuous wall impact, initial overlap, ambiguous corner entry, touching while separating, and touching while moving inward. The browser draws the fixture and exposes the returned classification/TOI/normal. It does **not** execute the .NET provider, calculate new collisions, mutate world state, or provide a character controller. Treat it as an evidence exhibit until a supported host bridge exists.


## 8. Implemented second increment: bounded stop-at-impact movement response

Physics/Collision/SweptAabbMovementResponse.cs composes the 5204 query with one narrow policy. Clear motion achieves the requested displacement; a single unambiguous earliest impact truncates displacement at the contact fraction. Initial overlap, an ambiguous corner normal, or multiple tied obstacle impacts returns an explicit unsupported status and zero achieved displacement. The separate adapter is bundle 5205 / physics.kinematics.swept-aabb-stop.v1, with core and adapter tests. This is not wall sliding or a general character controller. It owns no world revision, logical time, actor state, or scheduler. See SWEPT_AABB_STOP_AT_IMPACT_RESPONSE.md.


## Follow-on response evidence — one-plane tangential continuation

The swept query also has a regression for motion parallel to an already-touching face: it remains clear, while inward motion from that face remains a time-zero impact. This prevents repeated movement requests from misclassifying a valid wall slide as a new collision. A further bounded capability now exists in the development source: SweptAabbTangentialSlideResponse, exposed as MicroBundle 5206 / physics.kinematics.swept-aabb-slide.v1. It accepts only one unique unambiguous first impact plane, preserves the first-contact segment, projects the remaining displacement onto that plane, and runs a second swept query against the other static obstacles. A clear tangent leg may complete; a secondary impact is explicitly unsupported and returns only the safe first-contact segment. Initial overlap and ambiguous first impact remain unsupported. This is not iterative corner/multi-contact resolution, grounding, step/ramp handling, or a production character controller. See SWEPT_AABB_SINGLE_PLANE_SLIDE_RESPONSE.md. The Pages exhibit includes checked-in reference cases for clear slide and secondary impact, not a live .NET bridge.


## Bounded support observation — MicroBundle 5207

`SweptAabbSupportQuery.Observe` reports nearest static AABB top faces beneath an axis-aligned visitor proxy. World Y is vertical; X/Z footprint overlap must have positive area; the top face must be at or below the visitor bottom; and the vertical gap must be within the caller's finite nonnegative tolerance. Adjacent coplanar nearest surfaces are returned in stable ID order. Positive-volume initial overlap is explicitly unsupported. The observation does not move the visitor and does not establish dynamic grounding, centre-of-mass stability, friction, gravity response, persistent contact, or jump eligibility. Bundle 5207 exposes `physics.support.swept-aabb-top-face.v1`; focused tests and the [Support Observation Lab](../site/support-observation-lab.html) fixtures cover the bounded proximity-aware geometric contract. Bundle 5208 adds a separate static support-polygon test: the supplied centre of mass is projected vertically onto the nearest coplanar support plane, support patches are union-counted, and the projection is tested against their convex hull. 5207 groups eligible near-equal candidate heights within a 1e-9 m geometric tie tolerance. 5208 calls 5207 with zero maximum separation, so a positive-gap surface is not eligible, and rechecks exact zero-gap top-face contact at the composition boundary before calculating the static support polygon; a separated surface cannot carry a static support reaction. This is static vertical-load equilibrium feasibility, not dynamic balance or a character grounded state. See [Static AABB Support-Polygon Stability](STATIC_AABB_SUPPORT_POLYGON_STABILITY.md). The exhibits are fixture replay, not a live .NET bridge.
