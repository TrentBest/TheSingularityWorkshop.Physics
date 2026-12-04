# Inertia-aware single-contact normal impulse

**Status:** first bounded angular contact-response slice. This model is frictionless, resolves one active contact, and assumes constant diagonal principal inertia in each body's local frame. It does not solve coupled contacts or change position.

## Contract

`ContactAngularImpulseResolver` reuses `DiagonalInertia` and the body's local-to-world quaternion convention. It computes contact-point velocity as:

`v_contact = v_origin + omega_world × r_world`

The effective inverse mass along the contact normal includes both translational inverse masses and the rotational terms:

`k = 1/mA + 1/mB + (rA × n) · I_A_world^-1(rA × n) + (rB × n) · I_B_world^-1(rB × n)`

For a closing contact with non-positive signed separation, the normal impulse magnitude is:

`j = -(1 + e) * ((vB_contact - vA_contact) · n) / k`

where restitution `e` is finite and in [0, 1]. Separating contacts and positive tolerance gaps receive no impulse. The impulse vector is applied equal-and-opposite; each angular velocity change is obtained by transforming its world angular impulse into the body's local frame, solving with `DiagonalInertia`, then transforming the result back to world coordinates.

The returned observation carries the achieved relative contact-point velocity and normal impulse. Body pose and logical time are unchanged.

## Deliberate limits

- Diagonal principal inertia only; no products of inertia.
- One contact only; no accumulated or iterative multi-contact solution.
- Normal response only; no static or dynamic friction.
- Contact geometry and point are supplied by an existing detector/observation.
- No continuous collision detection, positional correction, adhesion, compliance, or brush/paint transfer.
- Inertia is treated as constant over the instantaneous impulse.

## Validation

Focused tests cover an off-centre impact that changes angular velocity and removes closing contact-point normal velocity, a central impact that reduces to the translational result, a separating contact that receives no pulling impulse, and invalid mass/identity/restitution inputs. This is a bounded algebraic contract, not independent empirical validation of any material coefficient.
