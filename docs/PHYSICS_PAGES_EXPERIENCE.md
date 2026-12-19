# Physics Pages Experience

## Squirrel3 Proving Ground — first-person RNG instrument

The `site/squirrel3.html` experience is the primary Physics Pages entry point for the deterministic-noise tooling initiative. It opens into a native WebGL point field generated from the browser parity implementation of the established Physics Squirrel3 contract. Visitors can move through the field with WASD/arrow keys, capture mouse look, left-click a generated point to inspect its stable identity, change the world seed, trace a sequential stream, and test 20,000 keyed samples under reverse evaluation order. The diagnostic readout also exposes a 32 × 32 input/output bit-influence matrix for Squirrel3. A controlled comparison now evaluates Squirrel3 and the separately named SquirrelNoise5 1D signed-position hash over the same seed and 16,384 sequential positions, reporting matched finite-sample diagnostics. SquirrelNoise5 does not replace Squirrel3 or change existing outputs. The comparison is not a statistical certification or performance benchmark.

The scene is a visualization of deterministic generated data—not a physics solver, not an execution of the C# library in the browser, and not a Renderer/Visualize integration. The JavaScript parity probe is checked against the C# golden vectors by `site/tests/squirrel3-core.test.mjs`. Its output-bin, bit-balance, uniqueness, and avalanche readouts are diagnostics, not a cryptographic or statistical certification. The landing atlas promotes this instrument as the primary Physics entry while retaining the Observatory Fieldwalk and conventional evidence paths as secondary destinations.

The narrative follows StoryBuilder's shared Arrival → Purpose → Composition → Proof → Handoff grammar. Cross-repository coordination is tracked in [StoryBuilder issue #54](https://github.com/TrentBest/StoryBuilder/issues/54) against the shared experience contract. Physics owns the Squirrel3 algorithm/API, generated point data, controls, and factual evidence; StoryBuilder owns shared narrative continuity and destination handoff; the browser's native WebGL path owns this Pages prototype's rendering. The experience does not claim a shared Renderer or Visualize runtime.

**Build/deployment checkpoint (2026-12-19):** Physics Build and Tests #2760 and Physics Pages #302 passed on source revision `628f0df74f3b96eaaad7c274c9b82ceb5c97b394`; the Pages artifact was assembled and the deploy job was skipped. Physics Volcanic Terrain Export #1205 and Physics→Gestures Contract Tests #1320 also passed on that revision. The current `development` head is `610e83b9c8e35f5df6f7220064e43322f6669842`; the two commits after the validated revision only refresh `assets/sith-policy.json`. The current candidate is not claimed as newly deployed or publicly re-observed. Browser/device acceptance and deployment remain separate gates; deployment still requires the explicit manual workflow dispatch with `deploy=true`.



## The visitor experience

The Physics Pages site should feel like entering a small, living physics website—not opening a repository manual. A visitor arrives at a home/atlas, chooses a physical domain, enters an experiment, changes permitted inputs, advances or runs the model, and inspects the resulting observations and evidence.

The site's own navigation is an FSM-driven experience. Pages, domains, experiments, panels, and modal/inspection states are not unrelated booleans scattered through UI code. They are explicit states and validated transitions with stable identities. The browser URL is a projection of navigable state; browser back/forward requests transitions through the same validation path.

A useful first journey:

1. **Enter Physics** — see the domain atlas and a clear distinction between implemented, experimental, proposed, and future capabilities.
2. **Choose an experience** — for example constant acceleration, projectile motion, or the first-order room-reflection model.
3. **Set up the experiment** — inspect the declared inputs, units, coordinate convention, timestep, and bounds.
4. **Run or replay** — execute a supported deterministic model in the browser where practical, or load a run record generated from the actual Physics source.
5. **Observe** — inspect state samples, measurements, charts/visuals, and the exact logical step/time.
6. **Explain** — connect the observed result to the governing model, assumptions, equations, and source tests.
7. **Navigate elsewhere** — retain a meaningful browser history and return to the atlas without losing the distinction between navigation state and experiment state.

## Architecture decision: Pages first, WebApp-style client, ServerApp later

### GitHub Pages

Pages is the first host and public entry point. It can serve the application shell, static assets, versioned run records, generated diagrams, and learning content. It is sufficient for navigation and local deterministic experiments; a visitor should not need an account or server just to explore Physics.

### WebApp

The browser experience should be composed as a WebApp-style client. Its finite navigation domain and experience lifecycle are driven by FSMs. UI components render the current state and submit semantic actions; they do not own hidden parallel state machines. The browser history adapter translates validated navigation transitions to/from URLs and must handle malformed, stale, or unsupported deep links safely.

The initial client can be hosted as static files on Pages. "WebApp" describes the browser application boundary, not a requirement to provision a server.

### ServerApp

Do not couple the first slice to ServerApp. Add ServerApp only when a demonstrated use case requires authoritative shared state or server-side capabilities, such as persistent learner identity, shared/collaborative experiments, saved work across devices, access control, or coordinated computation. When introduced, it should own those server responsibilities; it should not replace the client's FSM navigation model.

## State model

The initial navigation state should be small and explicit. The implemented client currently includes `HOME`, `PROJECTILE`, `INSPECTOR`, `TERRAIN`, and `FSM`; the broader experience lifecycle below remains a candidate model. Candidate conceptual states:

- PhysicsHome
- DomainOverview(domainId)
- ExperienceOverview(experienceId)
- ExperimentSetup(experimentId)
- ExperimentRunning(runId)
- ExperimentResult(runId)
- EvidenceInspector(runId, evidenceId)

Candidate semantic actions include EnterDomain, OpenExperience, ConfigureExperiment, RunExperiment, ReplayRun, InspectEvidence, ReturnToAtlas, and NavigateBack. This list is a design vocabulary, not a claim that these FSM contracts already exist.

Keep separate state domains for:
- **Navigation:** where the visitor is in the site.
- **Experiment lifecycle:** selected definition, run identity, status, and current logical step.
- **Presentation:** selected panel, visualization mode, and inspector visibility.

They may coordinate through explicit events/contracts, but one domain must not silently mutate another.

## First experiences

Prefer a small number of real, verifiable experiences over a broad catalog of decorative simulations:

1. **Constant acceleration** — a simple one-dimensional model with explicit initial state, acceleration, timestep, step count, and recorded samples.
2. **3D projectile** — declared launch parameters, z-up coordinate convention, gravity vector, fixed logical timestep, and trajectory samples.
3. **First-order room reflection** — a bounded analytical acoustic path model with source/listener/room assumptions and source-generated run record.

The Pages UI must not fabricate physical outcomes. A model runs from the actual Physics implementation, or the site loads a checked-in/generated run record. Preserve producing-source identity wherever the record contract supplies it; never invent a source commit or run identity that the record does not contain. If the experience is a visualization of a record rather than a live solver, say so.

## Living evidence

Every experiment should expose, as applicable:

- Model and schema identity/version.
- Run ID and Physics source commit.
- Inputs, parameter bounds, units, and coordinate/frame conventions.
- Logical timestep, step index, and elapsed model time.
- Actual recorded observations and derived quantities.
- Validation/test references and known limitations.
- A clear capability status: implemented, bounded/experimental, proposed, or not implemented.

The state inspector should show the current navigation/experience state, available transitions, and the reason an action is unavailable. It should make the website itself inspectable as an FSM-driven system.

## Build and deployment

Use the Learning Center Pages workflow as a reference: check out exact source repositories, generate or validate artifacts from real source, record the source SHAs, build/test the browser app, assemble a static Pages artifact, and upload it.

- Build and test on pushes and pull requests to development.
- Deploy only after an explicit `workflow_dispatch` on `development` with the `deploy` input set to `true`; pushes and pull requests validate but do not publish. `master` never deploys automatically.
- Do not automatically deploy master.
- Preserve source provenance for every generated run record or catalog.
- Test browser-history/deep-link reconciliation and invalid URL handling.
- Browser/device rendering claims require actual browser/device validation; a successful CI build is not proof of runtime support.

## Dependency boundaries

- Physics core remains independent of UI, browser, WebApp, ServerApp, Renderer, and Visualization.
- The Pages application consumes Physics APIs, source-backed catalogs, and validated run records.
- Renderer and Visualization remain MicroBundle-consumed capabilities, not NuGet consumption targets.
- ServerApp is optional infrastructure, not the owner of the Physics model or the visitor's navigation state.

## Non-goals for the first slice

- User accounts, cloud saves, multiplayer, shared sessions, or server orchestration.
- A general-purpose website builder or CMS.
- A claim that every domain in the Physics atlas is implemented.
- A general rigid-body/articulated mechanics engine before its bounded model and validation gates are met.
- A visual-only simulation that invents results independently of Physics.

## First implementation slice

The initial static client now lives in `site/`. Its landing page follows the evidence-led showcase pattern established in GUI: an explorable domain atlas, source-backed artifact previews, explicit proof/limitation statements, and separate visitor paths for exploration, study, and contribution. A five-beat, 30-second Physics Observatory arrival now introduces the place, domain purpose, Workshop ownership boundaries, a source-generated proof point, and the visitor handoff. It offers skip/replay, reduced-motion behavior, and a silent path; no score, voice-over, or audio playback is claimed.

- `site/index.html` and `site/styles.css` provide the Pages-hosted shell and responsive presentation.
- `site/cinematic-sequence.js` defines the five authored arrival beats and deterministic timing; `site/cinematic.js` presents the sequence with skip/replay, session-level first-visit behavior, and keyboard focus handoff. The sequence is silent and uses the existing cinematic cutaway artwork; it is not a live 3D scene or a Physics simulation.
- `site/app.js` consumes the pure navigation machine in `site/navigation-fsm.js`; implemented states are `HOME`, `PROJECTILE`, `INSPECTOR`, `TERRAIN`, and `FSM`. Browser hash/history navigation uses the same route parser, and `site/tests/navigation-fsm.test.mjs` checks deep links, route mappings, valid transitions, and rejected actions.
- `site/data/terrain-height-field.run.json` is generated from `TerrainHeightField2D`; the terrain experience compares the original bowl and a smooth radial brush edit, renders the recorded grid as an isometric SVG, and exposes per-cell values and a centre-row profile. The browser does not regenerate terrain.
- `site/data/projectile-trajectory.run.json` is the checked-in copy of the canonical projectile fixture. The browser reads and visualizes recorded samples; it does not recalculate the trajectory.
- `site/data/acoustic-observation.run.json` and `site/data/acoustic-observation.svg` expose the actual `FreeFieldAcoustics.Observe` output as a source-backed gallery card. The Pages workflow compares the site record with fresh C# generator output and both SVGs with a fresh render. This is a propagation-metadata observation, not generated audio.
- The sample selector changes the inspected record index, and the evidence inspector exposes position, velocity, units, model/schema identity, timestep, frame, and all recorded samples.
- `.github/workflows/physics-pages.yml` reproduces projectile, terrain, acoustic, vertical-cannon, and electrical-grid evidence with their actual .NET generators; compares generated output with canonical/site fixtures where applicable; checks JavaScript syntax, navigation transitions, vertical-cannon event invariants, and power-record contracts; and packages the static site. Pushes and pull requests validate without publishing. The deploy job calls the pinned CiAi reusable workflow only after an explicit `workflow_dispatch` on `development` with `deploy=true`.

- `site/particulate.html`, `site/particulate.js`, and `site/particulate.css` add **The Conserved Breath**, a three-stage evidence replay of the actual Physics particulate source-accumulation and closed-boundary advection APIs. `.github/workflows/physics-pages.yml` generates `site/data/airborne-particulate-2d.run.json` from the current Physics source revision and validates the analytical cell concentrations, source/velocity identity, Courant fraction, and 1 kg closed-domain mass balance before packaging the site. The browser only replays those generated observations; it does not execute a solver or claim species-specific atmospheric behavior.
- `site/power.html` and `site/power.js` add a bounded electrical-grid experiment. Visitors switch between two source-generated observations: all resistive loads enabled and the workshop heater isolated. The UI displays the recorded per-load current/power, aggregate demand, and remaining declared capacity; it does not calculate a second circuit model in JavaScript.
- `tools/ElectricalGridRunRecordGenerator/` calls the actual `ElectricalGrid.Observe` API to produce both versioned scenario records. The Pages workflow checks the committed records against fresh .NET output and validates the page assets. `site/power-records.js` now validates the complete versioned record contract and the relationship between both scenarios before rendering; `site/tests/power-records.test.mjs` covers valid fixtures, unsupported identities/versions, non-finite values, unexpected loads, and scenario drift. The UI escapes source-record text before inserting it into the evidence view.
- Relevant pushes and pull requests on `development` build and validate the static artifact but do not publish. Deployment is available only through an explicit `workflow_dispatch` on `development` with `deploy=true`; the reusable CiAi deployment workflow is pinned to an exact commit.

**Historical deployment boundary:** the initial Physics Pages slice was published successfully through the pinned CiAi workflow in run [#65](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/47269680232) (commit `c67dced11fc1329b982621602ba934cb64d0b6b3`); run [#64](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/47269668340) is an earlier successful deployment. These are historical deployment confirmations, not evidence that the current `development` candidate is deployed or that the public route has been recently observed. Current artifact builds do not publish: the deploy job remains gated behind an explicit `workflow_dispatch` on `development` with `deploy=true`. Browser/device visual acceptance remains separate. The checked-in projectile record does not currently contain a unique run ID or source revision, so the site deliberately does not invent either. Provenance enrichment belongs in a future versioned run-record contract. The terrain record identifies its Physics source, focused test, and generator path; neither record claims an unrecorded source commit. The Sith policy currently retains exactly the `development` and `master` branches; the historical branch/PR cleanup note is retired.


## Implemented experience: vertical cannon and synchronized graphs

The vertical cannon is now an implemented Pages experience backed by a run record generated during the Pages build from the actual ProjectileTrajectoryExperiment API. It is not a second browser-side solver.

- Declared launch: position (0, 0, 0) m, velocity (0, 0, 19.62) m/s, constant acceleration (0, 0, −9.81) m/s², world Z-up.
- Fixed timestep: 0.25 s; 16 steps; 17 recorded samples.
- The generated record places launch, apex (2 s, 19.62 m), and return to launch height (4 s) on exact sample boundaries.
- The Pages workflow checks model identity, coordinate frame, sample count, apex velocity/height, return height, and equal launch/return speed magnitude.
- Play, pause, step, replay, speed selection, and scrubbing select one sample index. The projectile schematic, height and velocity plots, acceleration marker, event labels, and inspector all follow that same logical time.
- The acceleration plot displays the declared constant acceleration. Energy plots, parameter editing/re-running, and browser-side integration are not implemented.

The cannon drawing is a teaching schematic, not a model of combustion, barrel mechanics, recoil, structural loading, or impact. The experience is ideal one-dimensional point motion with constant gravity and no drag. See the [vertical-cannon experiment contract](experiments/vertical-cannon.md) for exact inputs, expected observations, and validation boundaries.

## Planned experience: train-mounted cannon, air resistance, and curved track

Track this as [issue #55](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/55). This is a proposed experiment, not an implemented simulation.

The straight-track experiment makes the idealization visible. A train travels at constant horizontal velocity and launches a cannonball vertically relative to itself. With air resistance excluded, the horizontal drag term is visibly crossed out/zeroed in the displayed equation. The ball retains the train's horizontal velocity while gravity governs its vertical motion, so it returns to the tube when the train remains on a straight path at constant velocity and the launch/landing geometry is compatible.

Air resistance is a user-controlled model term, not a hidden caveat. Enabling it restores an explicitly parameterized drag force based on the ball's velocity relative to ambient air. For a moving train in stationary air, the ball loses horizontal speed relative to the air and falls behind the continuing train. Disabling drag again restores the ideal result. The UI must regenerate/recompute a validated Physics run; it must never fake the miss by applying a presentation-only offset.

Bounded controls should include train speed, vertical launch speed, launch height, gravity, and the air-resistance toggle. Drag parameters should be exposed when relevant. Animation, world/train-relative positions and velocities, graphs, events, and evidence inspection all derive from one run and one selected logical time.

A curved-track mode then changes the lesson: the train is constrained to turn and therefore accelerates, while the airborne ball initially carries the train's instantaneous velocity and follows its declared free-flight model. The train can move away from the ball's inertial path even with drag disabled. Begin with a bounded planar curve; a globe-wrapping track requires an explicit geometry, reference frame, gravity field, and train constraint model before it can be described as physically validated.

**Scientific boundary:** the ideal straight-track alignment assumes constant train velocity, no horizontal forces on the ball, compatible launch/landing geometry, and a declared ambient-air state. Curved-track behavior must be calculated from specified train constraints and projectile dynamics, not inferred from visual curvature alone.


## Condition-qualified material evidence presentation

The Materials Evidence Instrument formats every declared condition supported by the profile contract, including `relativeHumidityFraction` as a percentage. The formatter lives in `site/material-conditions.js` and is covered by Node tests for 0%, 50%, and 100% RH, mixed temperature/pressure/method conditions, absent conditions, and decimal precision. It is a presentation-only projection: it does not match operating conditions, convert moisture state, interpolate properties, or infer material response. The fictional Ceramosteel specimen remains the only Pages profile fixture until source and redistribution terms for any external real-material dataset are reviewed. The WYTEX 6.12 candidate remains documented separately in [the bristle evidence record](BRISTLE_MATERIAL_EVIDENCE.md). Two manufacturer publications report different 0/50/100% RH modulus series (540/450/400 and 570/490/410 kpsi); they remain distinct source records, are not averaged or substituted, and are not imported into the site fixture pending source reconciliation and redistribution-terms review.


## Immersive Observatory Fieldwalk

The landing atlas now offers an optional `site/observatory.html` fieldwalk. It uses a CSS 3D corridor as a navigable presentation space, with WASD/arrow movement, touch controls, pause/resume, and click-to-inspect stations for mechanics, geology, acoustics, electricity, and materials. Every exhibit links to a repository-owned source-backed experiment or evidence contract; the scene itself is conceptual and performs no physical simulation. The fieldwalk also provides a conventional direct-link list for visitors who do not want or cannot use movement controls. It does not claim WebGL/WebGPU rendering, pointer lock, audio, or a shared live runtime with Renderer/Visualize.

The five-beat cinematic arrival remains the shared StoryBuilder grammar (Arrival → Purpose → Composition → Proof → Handoff), expanded to 30 seconds with a custom planetary cutaway and beat-specific camera framing. Reduced-motion visitors receive a still title card that they dismiss themselves; the normal silent sequence auto-progresses. The SVG is conceptual artwork, not computed data.

## Geological Revision Observatory

The Observatory Fieldwalk's Deep-time Core station now hands off to `site/revision-observatory.html`, a dedicated comparison instrument for the geology revision-diff contract. Its interactive source/result/change-map modes inspect four voxel addresses mirrored from `GeologicalVoxelRevisionDiff3dTests`: one provenance change, one material change, one removal, and one addition. The before/after material IDs and layer/formation-event identifiers are displayed per selected address.

Complete-classification coverage is shown as a separate channel. The deterministic fixture expands its X coverage from [-1, 2] to [-2, 2] while the voxel change list remains independently inspectable. This is an intentionally bounded one-dimensional transect through a test fixture, not a live geological survey, continuous stratigraphic reconstruction, physical process animation, or browser-side solver. The exhibit links directly to the implementation, focused tests, and evidence contract.

The Pages workflow checks that the exhibit entry point, stylesheet, script, and fixture are present, validates JavaScript syntax, and now parses all HTML entry points to verify local links/assets and ordinary fragment anchors remain inside the artifact. The underlying Physics Build and Tests workflow validates the actual comparison implementation and NUnit contract. Build success is not a substitute for browser/device visual acceptance or deployment authorization.


## Worlds in Motion — integrated Physics showcase prototype

The new `site/worlds-in-motion.html` route is the first attempt to make the Physics Pages feel like one connected physical world rather than a directory of individual instruments. It opens with a silent invitation, then presents an interactive perspective stage with six selectable source-backed exhibits:

- **Mechanics:** the projectile path and current state are drawn from `site/data/projectile-trajectory.run.json`; the visitor scrubs the recorded logical steps and inspects position and velocity.
- **Geology:** the edited 17 × 17 terrain surface is drawn from `site/data/terrain-height-field.run.json`; the bounded edit region and changed-sample count remain visible.
- **Acoustics:** the source/listener geometry and 5 m / 14.58 ms observation are drawn from `site/data/acoustic-observation.run.json`; expanding rings are explanatory visuals, not an audio waveform or room solver.
- **Particulate transport:** the source-generated three-state, two-cell mass-concentration record is rendered as cell volumes; visitors inspect emission and closed-boundary advection while total airborne mass remains conserved.
- **Electricity:** the declared 120 V DC bus, 1,500 W generation capacity, 1,800 W demand, and 300 W overload are drawn from `site/data/electrical-grid-all-loads-enabled.run.json`.
- **Contact mechanics:** the coupled-sphere CPU reference record compares static sticking, dynamic sliding, and a pure normal impact. The exhibit draws the two resulting body states and reports normal/tangential impulse, momentum residual, and rotational kinetic-energy change. Its illustrative friction coefficients are not empirical material data; the bounded stepper does not claim arbitrary shapes, persistent contacts, or simultaneous multi-contact solving.

The visitor can orbit and zoom; scrub the projectile's recorded state; blend the terrain from base to edited samples; advance the acoustic wavefront against the recorded propagation delay; switch between the all-loads-enabled and heater-isolated electrical records; compare the three coupled-sphere contact cases; and inspect source/model identifiers and evidence boundaries. The route uses a small hand-authored Canvas 2D perspective projection with no external graphics framework. Its client is isolated in `site/worlds-in-motion.js` and syntax-checked by Pages CI; `site/tests/worlds-in-motion-records.test.mjs` verifies the record identities, sample completeness, terrain edit count, acoustic propagation relation, electrical scenario pair, and exact agreement between the published contact record and its canonical Physics reference fixture. It is a visual integration of existing run records, not a live Physics solver, not a Renderer/Visualize frame, and not a physical-GPU claim. Missing records are reported as unavailable rather than replaced with invented values.

This is a first visual prototype intended for review, not the finished cinematic or final experience. The next iteration should connect the cinematic arrival to the same world-stage language, add additional source-generated Physics stations as their evidence is ready, improve the scene composition and visitor movement, and preserve the existing direct instrument routes as inspectable fallbacks. The existing Squirrel3/SquirrelNoise5 proving ground remains its own dedicated instrument; it is linked from the new stage rather than collapsed into a generic visualization.

The Pages workflow must validate the new HTML route and its local record references before artifact upload. Deployment, public-route observation, and browser/device acceptance remain separate gates.


## 2026-12-19 — current showcase and combustion evidence checkpoint

The current integrated visitor candidate is **Worlds in Motion**, with six stations: projectile mechanics, terrain, acoustics, particulate transport, electrical systems, and coupled-sphere contact mechanics. Visitors can scrub recorded projectile states, blend terrain edits, replay acoustic propagation, switch electrical scenarios, inspect particulate transport, and compare contact regimes. These controls inspect and present Physics-generated records; the Canvas 2D perspective stage is not a live solver, a Workshop Renderer → Visualize frame, or a production 3D host scene.

A source-generated surface-combustion evidence pipeline is now implemented separately:
- `tools/SurfaceCombustionRunRecordGenerator` invokes the actual bounded CPU `SurfaceCombustionSimulationStepper`.
- `tools/validate_surface_combustion_run_record.py` independently checks the generated record, including the conduction-driven ignition/reaction sequence and fuel, oxygen, conduction, and thermal-energy accounting.
- `.github/workflows/surface-combustion-evidence.yml` checks out the exact source revision, runs the .NET 10 generator and validator, and uploads the JSON record.
- Evidence run [#3](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/50461281020) passed on source revision `418431ff4965b0a81882d3b40008697c62afb8a6`. The artifact SHA-256 is `af70923a5acd7798092e6f4a608d9ca2d6c92b6ee1fec1acbd3f797d066ec876`.

The combustion record is an illustrative, deterministic reference experiment. Its conductivity and reaction inputs are not calibrated material data; it is not a general fire predictor and does not establish gas-phase flame, pyrolysis, radiation, smoke, or full fire-front propagation. It is now integrated as a seventh Worlds in Motion station candidate. The Pages workflow generates the record at the exact triggering source revision, independently validates the model record and provenance, then runs the station regression before artifact assembly. The station draws the two explicit cells and conductive connection and exposes the receiving-cell threshold/reaction plus fuel, oxygen, heat, and source-revision readouts. The visualization is a projection of one generated reference step, not a live fire simulation. Exact-head Pages validation is pending at the time of this documentation update.

### StoryBuilder readiness and remaining visitor work

Physics has supplied its owner readiness snapshot to [StoryBuilder issue #62](https://github.com/TrentBest/StoryBuilder/issues/62). The proposed domain-specific cinematic direction is Threshold → Reveal → Proof → Purpose → Invitation, using a source-backed transition as the proof beat and handing control into Worlds in Motion. The seventh station now provides the combustion proof candidate, subject to exact-head Pages CI. StoryBuilder remains authoritative for canonical destination, scene, and beat identities and narrative continuity.

The present cinematic remains a silent 2D presentation layer. The integrated stage remains a Canvas 2D prototype. Neither is the Workshop-native Renderer → Visualize 3D runtime, and FSM_UserIO is not yet the verified semantic interaction surface. Existing visitor actions are inspect/replay/blend/compare; a meaningful author/edit/copy-modify creation action remains outstanding. Browser/device acceptance is also outstanding. These gaps are explicit rather than implied complete.

No new Pages deployment, public-route acceptance, package publication, release, master change, or branch mutation is claimed by this checkpoint. The Sith branch pair remains `development` and `master`; the deployment workflow remains explicitly owner-gated.


### Seventh station implementation checkpoint

The combustion station is now wired into `site/worlds-in-motion.html` and `site/worlds-in-motion.js`. The Pages workflow regenerates `site/data/surface-combustion.run.json` from `SurfaceCombustionSimulationStepper`, sets and validates the exact source revision, and runs a Node contract test covering the conduction transfer, receiver threshold crossing, bounded reaction, accounting residuals, and illustrative limitations. The site does not check in a stale generated copy; the run record is generated inside the exact-source Pages build.

The candidate source revision for this integration is `f46cd9c6d5e4bea20d19e4c958aaadda50c394d1`. [Physics Pages run #50536563430](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/50536563430) is pending; no success is claimed until that run completes. The seventh station is a source-record projection in the existing Canvas 2D stage. It does not close the Workshop-native 3D, FSM_UserIO, visitor-authoring, or browser/device acceptance gaps.
