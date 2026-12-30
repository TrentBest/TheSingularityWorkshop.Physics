# Extruded wheel/rail contact observation bridge V1

**Status:** implemented bounded observation adapter on `development`.

## Contract

`WheelRailExtrudedContactObservationQuery.Evaluate` converts an explicitly selected pair of constant-section prism side-face features into the existing Physics `ContactObservation` contract.

Inputs include:
- stable contact identity;
- wheel and rail extruded material regions and caller-selected cross-section edge indices;
- a shared cross-section point and longitudinal station;
- one validated `TrackLocalFrame`;
- achieved wheel and rail `RigidBodyState` snapshots.

The geometry query must first establish boundary touching at the selected point/station and opposed outward normals. The adapter maps the local point `(longitudinal, vertical, lateral)` into the track frame and maps the 2D cross-section normal `(lateral, vertical)` into local 3D direction `(0, vertical, lateral)`. It then transforms both into world space.

The emitted observation identifies body A as the wheel and body B as the rail. Relative velocity is calculated at the shared world contact point using each body's linear velocity plus angular velocity crossed with its point offset. The two body snapshots must have the same logical step and elapsed time. The caller is responsible for ensuring that the supplied prism geometry represents those same bodies at that sample; the adapter does not register geometry against body poses or verify shape ownership. The observation uses zero signed separation because the producing geometry predicate establishes boundary touching; optional normal force and impulse remain absent.

## Validation

Focused tests cover:
- track-local point and normal mapping into a rotated/right-handed world frame;
- contact-point relative velocity including angular velocity;
- geometry rejection without publishing an observation;
- mismatched logical-time and non-finite velocity rejection;
- successful handoff of the resulting observation to the existing inertia-aware `CoupledContactImpulseResolver`.

The integration fixture uses explicitly illustrative friction coefficients, not measured wheel/rail material data.

## Deliberate limits

This adapter does not detect or infer which features should contact. It accepts only the existing constant-section, parallel-extruded side-face witness contract. It does not derive signed penetration, a normal load, contact pressure, a physical force, adhesion, suspension load distribution, support, or derailment. It does not advance body states or integrate a world step. It does not cover end-cap response, curved/tapered/swept/deforming geometry, simultaneous wheel contacts, or articulated constraints.

A valid observation is a kinematic/contact-evidence handoff under the caller's geometry-to-body correspondence assumption, not proof that the wheelset is physically supported. The existing coupled resolver remains a single-contact instantaneous impulse solver; it is not an articulated wheel/rail dynamics engine.
