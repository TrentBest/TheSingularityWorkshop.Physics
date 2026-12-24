# Paired Bogie Wheelset Geometry — Contract v1

**Status:** deterministic four-wheel nominal geometry for a rigid two-axle bogie at one supplied track sample. This is not a contact solver or a multibody bogie model.

## Coordinate and dimension contract

The geometry consumes the existing validated `TrackLocalFrame`:

- X / tangent: longitudinal route direction.
- Y / normal: upward from the local track plane.
- Z / binormal: lateral direction.
- Rail gauge: distance between left and right rail reference lines, metres.
- Wheel contact offset: outward lateral distance from each rail reference line to the wheel-centre plane, metres.
- Wheel radius: nominal wheel radius, metres.
- Axle spacing: longitudinal distance between leading and trailing wheelset axes, metres.

The four wheel centres are placed at:

- X = +axleSpacing/2 for the leading axle and -axleSpacing/2 for the trailing axle.
- Y = wheelRadius above the rail reference plane.
- Z = ±(railGauge/2 + wheelContactOffset), with left negative and right positive.

The nominal rail reference candidates use the same axle X, Y = 0, and Z = ±railGauge/2. The outward contact offset is explicit rather than inferred from an HO standard or silently assumed to be zero.

## Output

`PairedBogieWheelsetGeometry.CreateContactCandidates(frame)` returns four immutable candidate records in stable order: leading-left, leading-right, trailing-left, trailing-right. Each record contains local wheel-centre and rail-reference positions plus both points transformed into world metres by the supplied frame.

All dimensions must be finite. Gauge, radius, and axle spacing must be positive; contact offset may be zero but cannot be negative. A null frame is rejected.

## Deliberate limits

These are nominal geometry references, not detected physical contacts. This slice does not model rail-head or wheel-tread cross-sections, conicity, flange contact, rail cant, track curvature, bogie yaw/roll/pitch, suspension, wheelset rotational state, normal-load distribution, friction, or derailment. In particular, the rail reference point is not proof that the wheel is supported or touching the rail.

Experiences/GameSystems continue to own route geometry and the sampled track frame. Physics owns the explicit geometry dimensions and later contact/force calculations. The next model must add rail/wheel profiles and independently validated contact candidates before calculating normal and lateral loads.

## Validation

Tests verify the four-wheel ordering, gauge/offset/radius/axle-spacing placement, world-frame transforms on a rotated track sample, invalid dimensions, and null-frame rejection.
