# Inertia-aware single-contact normal impulse

**Status:** bounded, frictionless response for one active contact. The resolver supports both diagonal principal inertia and a full symmetric positive-definite body-frame inertia tensor with products of inertia. It does not solve coupled contacts or change position.

## Contract

`ContactAngularImpulseResolver` accepts the shared `IRigidBodyInertia` operator. The built-in implementations are:

- `DiagonalInertia`: positive principal moments aligned with the body-local axes.
- `SymmetricInertiaTensor`: a full symmetric positive-definite tensor with the off-diagonal products of inertia `Ixy`, `Ixz`, and `Iyz`.

The tensor is expressed in the body's local frame. The body's orientation rotates the angular response between body and world coordinates; a full tensor is not silently treated as diagonal.

Contact-point velocity is:

`v_contact = v_origin + omega_world × r_world`

The effective inverse mass along the contact normal includes translational inverse masses and rotational response:

`k = 1/mA + 1/mB + (rA × n) · I_A_world^-1(rA × n) + (rB × n) · I_B_world^-1(rB × n)`

For a closing contact with non-positive signed separation, the normal impulse magnitude is:

`j = -(1 + e) * ((vB_contact - vA_contact) · n) / k`

where restitution `e` is finite and in [0, 1]. Separating contacts and positive tolerance gaps receive no impulse. The impulse vector is applied equal-and-opposite. Each angular impulse is transformed into the body's local frame and solved through its `IRigidBodyInertia` operator before the angular-velocity change is transformed back to world coordinates.

The returned observation carries the achieved relative contact-point velocity and normal impulse. Body pose and logical time are unchanged.

## Deliberate limits

- One active contact only; no accumulated or iterative multi-contact solution.
- Normal response only; no static or dynamic friction.
- Contact geometry and point are supplied by an existing detector/observation.
- No continuous collision detection, positional correction, adhesion, compliance, or brush/paint transfer.
- Inertia is treated as constant over the instantaneous impulse.
- Full-tensor support does not imply a general articulated-body or manifold solver.

## Validation

Focused tests cover an off-centre impact, a central impact that reduces to the translational result, separating contacts, invalid mass/identity/restitution inputs, and a full symmetric tensor with nonzero products of inertia in rotated body frames. The full-tensor regression verifies that the response differs from the diagonal-only tensor with matching diagonal entries and that applying the tensor to each angular-velocity change recovers the corresponding equal-and-opposite contact torque.

This is a bounded algebraic contract, not independent empirical validation of any material coefficient or a general collision-accuracy certification.
