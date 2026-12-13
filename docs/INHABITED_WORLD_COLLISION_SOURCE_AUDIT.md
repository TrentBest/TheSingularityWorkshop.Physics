# Inhabited-world collision: source audit and first vertical slice

**Status:** implementation inventory and model-selection decision for development at SHA 700fd95a94e05425563b10cdfc8dd8f9baeb1f76 (2026-12-12). This document does not claim that a character controller or static-world collision solver is implemented.

**Consumer driver:** Physics issue [#73](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/73), coordinated with the SingularityCity consumer handoff at revision 79591d3d6feb3365fc25e46da1c33acf91cb6930.

## 1. Confirmed implementation inventory

| Existing source | Verified responsibility | Not established by this source |
|---|---|---|
| Physics/Collision/AxisAlignedBounds.cs | Finite, ordered, closed 3D AABBs; intersection, union, expansion, and conservative bounds enclosing linear start/end translation | Narrowphase contact, exact swept collision, rotation, or response |
| Physics/Collision/SweepAndPruneBroadphase.cs | Deterministic candidate pairs from intersecting conservative AABBs, ordered by stable numeric IDs | Confirmed contact, support, or collision resolution |
| Physics/Collision/SphereSphereContactDetector.cs | Sphere/sphere endpoint narrowphase; signed separation, contact point, normal, relative velocity, tolerance | Sphere/box, capsule/world, mesh/world, or character/static-world contact |
| Physics/Collision/ContactObservation.cs | Validated immutable contact evidence with stable body IDs and logical step/time | Detection, support classification, or state mutation |
| Physics/Collision/ContactImpulseResolver.cs and related resolvers | Bounded single-contact rigid-body response variants, including friction and coupled single-contact mechanics | General character movement, contact manifolds, or a complete multi-contact world solver |
| Physics/Dynamics/RigidBodyState.cs | Immutable achieved pose, linear/angular velocity, and logical time | Collision-aware movement or constraint enforcement |
| Physics/Dynamics/RigidBodyIntegrator.cs | Free semi-implicit Euler rigid-body integration | Collision detection, contact response, or obstacle avoidance |
| Physics/World/DeterministicCpuWorldStepper.cs | Deterministic CPU reference stepper for spherical dynamic bodies; explicitly documents endpoint narrowphase and rejects unsupported multi-contact cases | Static box world, capsule controller, general mesh collision, or character support |

Relevant focused tests exist for AABB/broadphase, sphere/sphere detection, contact observations and response, and the deterministic CPU world stepper. Their existence does not extend the tested shape vocabulary.

## 2. Decision: smallest defensible static-world slice

Start with **axis-aligned box visitor proxy against immutable axis-aligned static box obstacles**. This is deliberately less ambitious than a capsule controller, but it uses a shape the existing AABB contract can represent without pretending a sphere or broadphase candidate is a capsule/box contact.

The first model should be a deterministic *kinematic query/stepper*, not an extension of the dynamic rigid-body solver:

- Inputs: stable visitor ID, current achieved box pose/bounds, requested displacement in world-frame metres, static obstacle identities/bounds, logical step and elapsed time, and a versioned model/configuration identity.
- Output: achieved pose/displacement, stable contact observations with obstacle IDs and normals, requested-versus-achieved displacement, and an explicit outcome (Completed, Blocked, Unsupported, or InvalidInput).
- Shape and frame: axis-aligned boxes only; world-frame metres; no rotation of collision proxies in this slice.
- Time: caller-supplied logical step/time; no render-frame clock or implicit wall-clock progression.
- Collision: use a continuous swept-AABB/slab query against static AABBs; broadphase may screen candidates but never promotes a candidate to a contact. Deterministic tie-breaking must use stable obstacle IDs.
- Response: permit a bounded single-plane slide by removing the inward component of remaining displacement. If simultaneous/ambiguous corner contacts cannot be resolved under the declared model, return an explicit blocked/unsupported result rather than inventing a successful path.
- Static-world revisions: obstacle snapshots are immutable for one query/step and carry a stable world revision. A host applies world edits at a logical-step boundary and supplies the new revision on the next call.

This first slice can support flat floors and orthogonal walls as boxes. It does **not** support capsule geometry, arbitrary meshes, rotated obstacles, slopes, ramps, stair stepping, dynamic obstacles, frictional locomotion, balance, gait, or a general multi-contact solver. Grounding/support classification should be a separately named, tested capability rather than inferred from any overlap.

## 3. Validation sequence

1. Exact face touch and separation; zero and axis-aligned displacements.
2. Swept wall impact without tunnelling for the declared linear box motion.
3. Tangential wall sliding with achieved displacement and contact normal checked.
4. Orthogonal corner and simultaneous-contact cases; deterministic explicit rejection where unsupported.
5. Narrow gaps: exact fit, insufficient clearance, and stable boundary behavior.
6. Ground/floor contact distinct from side-wall contact; no step/ramp claims in this slice.
7. Invalid/non-finite inputs, duplicate IDs, stale/mismatched world revision, and atomic failure.
8. Repeat the same query sequence and compare achieved states, contact identities, and diagnostics byte-for-byte or within the explicitly declared numeric contract.

A reproducible fixture must include the static obstacle snapshot, visitor definition, requested displacement, logical step/time, model revision, achieved result, contacts, and validation expectations.

## 4. Consumer and repository boundaries

- **SingularityCity** supplies stable district/parcel/street/building/terrain references, authored transforms, and immutable world revisions. It does not implement collision physics.
- **Physics** interprets supported collision shapes and returns achieved movement/contact evidence.
- **Host / adapter** samples input, maps intent to requested displacement, owns scheduling and applies world revisions at logical-step boundaries. The browser Pages prototype cannot directly invoke this .NET assembly; no live runtime claim is made until a supported adapter exists.
- **Renderer** owns observer-relative frame and representation policy. **Visualize** owns proof/presentation execution. Neither decides physical contact.
- **StoryBuilder** owns narrative premise, scene order, beats, and visitor framing; it must cite source-backed Physics evidence rather than invent solver capability.

The superseding City handoff revision is 79591d3d6feb3365fc25e46da1c33acf91cb6930. It explicitly separates authoritative world time, cinematic presentation time, and render/input time, and assigns achieved state/contact observations to Physics.

## 5. Capability status

| Capability | Status after this audit |
|---|---|
| AABB bounds and conservative linear swept bounds | Implemented and tested |
| Sweep-and-prune candidate generation | Implemented and tested |
| Sphere/sphere endpoint narrowphase | Implemented and tested |
| Static AABB obstacle narrowphase | Not implemented |
| Swept kinematic box-vs-static-box query | Not implemented |
| Wall-slide response | Not implemented |
| Ground/support classification | Not implemented |
| Capsule, mesh, ramp, stair, dynamic-world character controller | Not implemented |

Do not mark these future capabilities implemented in the capability catalog or roadmap until source, focused tests, and a reproducible run record establish them.

## 6. Next implementation gate

Implement the static AABB visitor proxy and continuous swept AABB query as a small independent Physics collision capability, with deterministic contact evidence and a conservative explicit unsupported path. Only after its focused tests pass should it be composed into a movement stepper and documented as a usable flat-floor/orthogonal-wall visitor movement slice. Do not expand the shape vocabulary until the corresponding narrowphase and validation exist.

No Renderer, Visualize, City, StoryBuilder, GUI, host, or game-specific dependency belongs in Physics core.