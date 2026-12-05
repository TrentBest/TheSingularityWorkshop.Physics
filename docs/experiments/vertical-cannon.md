# Vertical cannon: synchronized constant-acceleration experiment

The vertical cannon is a one-dimensional teaching view over the existing Physics constant-acceleration projectile solver. It is deliberately not a second solver or a model of the internal mechanics of a real cannon.

## Declared run

The Pages build generates the run record from `ProjectileTrajectoryExperiment` using:

| Input | Value |
|---|---:|
| Initial position | (0, 0, 0) m |
| Initial velocity | (0, 0, 19.62) m/s |
| Constant acceleration | (0, 0, −9.81) m/s² |
| Coordinate frame | world, Z-up |
| Fixed timestep | 0.25 s |
| Completed steps | 16 |
| Recorded samples | 17 |

The source-generated record is written to `site/data/vertical-cannon.run.json` during the Pages build. The browser loads the record and only selects/plots its recorded samples.

## Expected observations

The chosen inputs place the apex and return exactly on recorded sample boundaries:

- Launch: t = 0 s, z = 0 m, vz = +19.62 m/s.
- Apex: t = 2 s, z = 19.62 m, vz = 0 m/s.
- Return to launch height: t = 4 s, z = 0 m, vz = −19.62 m/s.

The workflow validates sample count, apex state, return height, velocity sign change, and equal launch/return speed magnitudes. These are acceptance checks for this declared fixture, not claims about real-world artillery.

## Shared logical time

One selected sample index drives the projectile position, height plot, velocity plot, acceleration marker, scrubber, and state inspector. Play, pause, step, replay, and scrub change that index; they do not integrate equations or synthesize physical states in JavaScript.

The acceleration plot displays the declared constant acceleration from the record. Kinetic/potential energy accounting and user-adjustable parameter reruns are not included in this first slice.

## Scientific boundary

This is ideal one-dimensional point motion with constant gravity and no air resistance. It does not model drag, wind, spin, combustion, barrel dynamics, recoil, structural loads, launch transients, or impact response. The drawn cannon is a schematic anchor for the lesson, not a geometry or mechanical simulation.

The Pages build checks the generated record against these declared event invariants before packaging the site. Browser/device validation remains separate from a successful build.
