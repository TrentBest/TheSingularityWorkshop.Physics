![The Singularity Workshop animated moniker](https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.Renderer/development/docs/assets/moniker.svg)

# Physics MicroBundles

This project is a separate adapter assembly. The Physics core stays independent of MicroBundleDomain and host composition.

**Manifest contract:** [versioned JSON Schema](schemas/physics-microbundle.schema.json) · [contract, runtime mapping, scientific declaration rules, and textbook/laboratory traceability](docs/PHYSICS_MICROBUNDLE_MANIFEST_CONTRACT.md). Manifests are descriptive metadata; they do not load providers or prove scientific validity. **SURPS integration:** [Physics rulebook boundary and first provider slice](docs/SURPS_RULEBOOK_PHYSICS_INTEGRATION.md).

## Implemented adapters

| Bundle ID | Provider ID | Actual behavior exposed | Manifest |
|---:|---|---|---|
| 5201 | physics.contact.sphere-sphere.v1 | Calls the tested sphere-sphere narrowphase detector and returns contact evidence. | [SphereSphereContact](microbundles/SphereSphereContact/microbundle.json) |
| 5202 | physics.contact.normal-impulse.v1 | Calls the tested frictionless translational normal-impulse resolver. | [NormalImpulseResponse](microbundles/NormalImpulseResponse/microbundle.json) |
| 5203 | physics.kinematics.prescribed-motion.v1 | Exposes constant-velocity and quintic smooth-step prescribed motion, analytical speed/acceleration ceiling validation, fixed-step/absolute-time evaluation, and achieved-state commit validation through a typed provider contract. | [PrescribedKinematicMotion](microbundles/PrescribedKinematicMotion/microbundle.json) |
| 5204 | physics.collision.swept-aabb.v1 | Performs a continuous swept-AABB query against identified static AABB obstacles and returns earliest impact evidence. | [SweptAabbCollision](microbundles/SweptAabbCollision/microbundle.json) |
| 5205 | physics.kinematics.swept-aabb-stop.v1 | Composes 5204 with bounded stop-at-first-unambiguous-impact response and requested-versus-achieved displacement. | [SweptAabbMovementResponse](microbundles/SweptAabbMovementResponse/microbundle.json) |
| 5206 | physics.kinematics.swept-aabb-slide.v1 | Adds one separately queried, collision-free tangential continuation after a unique first impact plane. | [SweptAabbTangentialSlideResponse](microbundles/SweptAabbTangentialSlideResponse/microbundle.json) |
| 5207 | physics.support.swept-aabb-top-face.v1 | Observes nearest coplanar static AABB top faces beneath a visitor proxy; does not assert dynamic grounding. | [SweptAabbSupportObservation](microbundles/SweptAabbSupportObservation/microbundle.json) |
| 5208 | physics.support.static-aabb-stability.v1 | Evaluates centre-of-mass projection against the convex hull of nearest coplanar static AABB support patches; vertical static-load criterion only. | [StaticAabbSupportStability](microbundles/StaticAabbSupportStability/microbundle.json) |
| 5209 | physics.hydrodynamics.bathymetric-shallow-water-2d.v1 | Creates and advances the tested depth-averaged 2D shallow-water basin over fixed bed elevation, including wet/dry cells, hydrostatic reconstruction, and explicit cell-centred rainfall source application. | [BathymetricShallowWater2D](microbundles/BathymetricShallowWater2D/microbundle.json) |
| 5210 | physics.combustion.surface-simulation-step.v1 | Delegates one coupled CPU reference interval to explicit conductive heat transfer and bounded oxygen-limited surface reaction. | [SurfaceCombustionSimulation](microbundles/SurfaceCombustionSimulation/microbundle.json) |

These adapters expose typed interfaces so a composition host can resolve a loaded bundle instance to a contract. Provider IDs in MicroBundleDescriptor are declarations, not a universal registry. The prescribed-motion, swept-AABB, bathymetric-water, and surface-combustion adapters implement typed provider contracts; the host must explicitly discover and cast the loaded bundle instance. MicroBundleDomain does not perform typed provider resolution.

## Explicit limits

These adapters do not implement a general simulation loop, gravity integration, persistent resting contacts, or a high-count marble solver. The sphere detector reports geometric evidence only; the normal impulse response operates on a supplied active contact and body snapshots. The prescribed-motion provider evaluates either constant-velocity motion (with endpoint velocity discontinuities) or quintic smooth-step motion (with zero endpoint velocity/acceleration and validated analytical peak speed/acceleration ceilings), then validates a separately supplied achieved snapshot. It is not a force-driven solver or collision-aware world-step coordinator.

The 5204 swept-AABB provider is a stateless continuous collision query, not a character controller. It reports clear, impact, or initial-overlap status and earliest impact evidence. Bundle 5205 provides stop-at-first-impact; 5206 adds one verified single-plane tangential continuation but still rejects corners and secondary impacts. Bundle 5207 observes nearest static AABB top-face support using a caller-declared vertical gap and positive-area X/Z overlap. It is not a dynamic grounded-state solver. Bundle 5208 evaluates static support-polygon stability under vertical gravity, calls 5207 with zero maximum separation and rechecks exact zero-gap top-face contact, so its 1e-9 m height tie tolerance cannot admit a positive gap, and reports centre-of-mass projection plus non-double-counted support-area coverage; it does not provide dynamic balance or grounding. These bounded capabilities still do not provide depenetration, capsules, meshes, slopes, stairs, dynamic obstacles, or a production character controller.

The experience projects and the host must not treat these adapters as proof that a domino chain, marble run, or inhabited character controller is fully simulated. See the [capability catalog](docs/PHYSICS_CAPABILITY_CATALOG.md), the [inhabited-world collision audit](docs/INHABITED_WORLD_COLLISION_SOURCE_AUDIT.md), the [Collision Laboratory fixture exhibit](site/collision-lab.html), and the [Experiences ownership contract](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/development/docs/MARBLE_RUN_AND_DOMINO_MICROBUNDLE_BOUNDARY.md).

The 5209 water adapter exposes the existing depth-averaged shallow-water model over a fixed bed and applies caller-supplied rainfall-rate fields as explicit depth sources without advancing solver time or adding horizontal momentum. It does not provide 3D free-surface Navier–Stokes, turbulence, breaking waves, spray droplets, optics, or GPU rendering. The 5210 combustion adapter exposes the existing coupled conductive/reaction reference step; it does not add flame rendering, gas-phase combustion, convection, radiation, smoke, pyrolysis, or material inference. Both are CPU/domain adapters: visual appearance and texture mapping remain consumer responsibilities.

No NuGet publication or release is authorized by this package's existence.

---

<p align="center">
  <a href="https://github.com/TrentBest/TheSingularityWorkshop" aria-label="The Singularity Workshop living avatar">
    <img src="https://raw.githubusercontent.com/TrentBest/WebPage/development/TheSingularityWorkshop/wwwroot/Images/TheSingularityWorkshopLivingAvatar.svg" alt="The Singularity Workshop living avatar — a digital vortex converging on its central eye" width="112" />
  </a><br />
  <strong>The Singularity Workshop</strong><br />
  <em>If a picture is worth a thousand words, what is a living picture worth?</em><br />
  <a href="https://github.com/TrentBest">GitHub</a> · <a href="https://www.patreon.com/TheSingularityWorkshop">Support the Workshop</a>
</p>

The separate 5205 movement-response provider achieves clear translations in full and truncates a single unambiguous impact at its time of impact. It explicitly rejects initial overlap, ambiguous corner entry, and simultaneous obstacle constraints with zero achieved displacement. It is not a sliding character controller; see docs/SWEPT_AABB_STOP_AT_IMPACT_RESPONSE.md.


## Swept-AABB single-plane tangential slide

Bundle 5206 (physics.kinematics.swept-aabb-slide.v1) exposes one bounded static-world movement response: a unique first impact may be followed by one separately queried, collision-free tangential continuation. It preserves both query observations and requested-versus-achieved displacement. A secondary impact is explicitly unsupported and reports only the safe first-contact segment. It does not resolve corners, multi-contact, grounding, depenetration, or general character movement. See docs/SWEPT_AABB_SINGLE_PLANE_SLIDE_RESPONSE.md.


## Static AABB support observation

Bundle 5207 (`physics.support.swept-aabb-top-face.v1`) observes the nearest coplanar static AABB top faces beneath an axis-aligned visitor proxy. It requires positive-area X/Z footprint overlap and a nonnegative vertical gap within the caller-supplied maximum separation; positive-volume initial overlap is unsupported. This is geometric support evidence, not a dynamic grounded-state solution. See `docs/SWEPT_AABB_SUPPORT_OBSERVATION.md` and the [Support Observation Lab](site/support-observation-lab.html).

## Static AABB support-polygon stability

Bundle 5208 (`physics.support.static-aabb-stability.v1`) reuses the 5207 nearest coplanar support patches, clips them to the visitor footprint, computes their rectangle-union area, and builds the convex support polygon. It projects the supplied centre of mass vertically onto that plane and reports signed margin, support-area ratio, and whether the projection lies within the polygon under the caller's distance tolerance. This is a static vertical-load equilibrium criterion—not dynamic balance, frictional stability, or a grounded-state solver. See `docs/STATIC_AABB_SUPPORT_POLYGON_STABILITY.md` and the [Support Stability Lab](site/support-stability-lab.html).


## Bathymetric shallow-water basin

Bundle 5209 (`physics.hydrodynamics.bathymetric-shallow-water-2d.v1`) creates and advances the existing deterministic depth-averaged 2D finite-volume basin over fixed bed elevations. It preserves wet/dry cells and hydrostatic still-water balance over uneven terrain, with closed-wall boundaries and a guarded fixed timestep. Water depth is metres, bed/free-surface elevation is metres, depth-averaged velocity is metres per second, time is seconds, and volume is cubic metres. It is a surface-water model, not a full 3D fluid solver. See [the shallow-water theory and validation](docs/HYDRODYNAMICS_SHALLOW_WATER_2D.md).

## Coupled surface combustion step

Bundle 5210 (`physics.combustion.surface-simulation-step.v1`) exposes one CPU reference interval over supplied surface cells. It conducts heat along explicit cell connections, then evaluates the existing temperature-threshold, maximum-rate, fuel/oxygen-limited reaction. It returns immutable per-cell initial/final observations and explicit transfer/reaction totals. Parameters are declared inputs, not inferred material facts. This is not a general chemical-kinetics or flame-front model. See [the surface combustion model](docs/SURFACE_COMBUSTION_MODEL.md).

## Ownership boundary

Physics owns physical state, equations, units, fixed-step numerical methods, source/transport/reaction accounting, and validation. A host owns lifecycle and composition. Renderer/Visualize own mesh/texture mapping, surface appearance, fluid optics, flame shape, smoke appearance, and presentation particles. A rendered pixel is never authoritative fuel, oxygen, water, temperature, or reaction state.
