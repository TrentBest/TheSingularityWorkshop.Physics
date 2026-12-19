# Physics Pages client

This directory is the static WebApp-style client for the Physics repository and is designed for GitHub Pages hosting without ServerApp.

## Run locally

Generate the particulate evidence first with `dotnet run --project tools/AirborneParticulateRunRecordGenerator/AirborneParticulateRunRecordGenerator.csproj --configuration Release -- site/data/airborne-particulate-2d.run.json`. Then serve this directory over HTTP (for example, `python3 -m http.server 8000 --directory site`) and open `http://localhost:8000`. A local HTTP server is required because the client fetches JSON evidence records.

## Experiences

- **Worlds in Motion:** interactive perspective-stage prototype. It reads the source-generated projectile, terrain, acoustic, electrical-grid, and airborne-particulate records plus the canonical coupled-sphere CPU contact reference; lets visitors orbit/zoom, scrub projectile states, blend base/edited terrain, advance an explanatory acoustic wavefront, and isolate the workshop heater in a paired recorded grid scenario; and keeps each exhibit's limitations visible. It is a record-driven browser visualization, not a live solver or Renderer/Visualize runtime integration. The new route is `worlds-in-motion.html`; its browser logic is isolated in `worlds-in-motion.js`, syntax-checked by Pages CI, and its source-record assumptions are covered by `site/tests/worlds-in-motion-records.test.mjs`. The contact station compares static sticking, dynamic sliding, and pure normal impact; the checked-in Pages copy must exactly match `docs/records/cpu-world-coupled-friction-reference.json`.
- **Revision Observatory:** an interactive before/after voxel-address inspector driven by a deterministic fixture mirrored from the Physics NUnit contract. It exposes added, removed, material-changed, and provenance-changed cells while rendering complete-classification coverage as a separate evidence channel. It is a test-fixture exhibit, not a live geological survey or browser-side solver.
- **Observatory Fieldwalk:** optional CSS-3D corridor with WASD/arrow and touch movement, pause/resume, click-to-inspect exhibits, and conventional direct links. Five stations lead to Physics-owned mechanics, geology, acoustics, electricity, and materials evidence. The scene is presentation/navigation only; it is not a Physics solver or a claim of WebGL/WebGPU rendering.

- **Cinematic arrival:** a five-beat, 30-second Physics Observatory introduction with a cinematic planetary cutaway, beat-specific camera framing, skip/replay controls, reduced-motion support, and no autoplay audio. The artwork is conceptual; the experiments and evidence inside remain source-backed. Presentation only; it does not simulate Physics.
- **Atlas and evidence gallery:** domain entry points with explicit implementation status and source-backed previews.
- **Projectile and vertical cannon:** source-generated trajectory records with synchronized plots, event markers, scrubbing, and state inspection; the browser does not integrate the equations.
- **Terrain:** a Physics-generated 17 × 17 height field with base/edited comparisons and per-cell inspection.
- **Collision Laboratory:** a deterministic fixture exhibit for the swept-AABB MicroBundle 5204. It replays clear, impact, initial-overlap, corner-ambiguity, and touching/separating cases. The browser displays checked-in reference outcomes; it does not execute the .NET provider or act as a character controller.
- **Material evidence instrument:** a selectable, source-generated `MaterialPropertyProfile` fixture with material/profile versions, conditions, uncertainty, evidence class, provenance, and explicit unknown-state handling. The specimen is fictional and illustrative only; no physical behavior is calculated.
- **Acoustic evidence:** source-generated free-field and first-order room-reflection metadata, not synthesized audio.
- **Navigation FSM:** hash-routed screens and transitions are exposed through the System inspector and covered by Node tests.

- **The Conserved Breath:** `particulate.html` replays three source-generated states from the actual `AirborneParticulateField2D` and `ParticulateMediumVelocityField2D` APIs: empty field, source emission, and conservative closed-boundary advection. It exposes cell concentrations, airborne-mass accounting, the donor-cell Courant fraction, and the producing Physics revision. It is a run-record viewer, not a browser solver or an atmospheric plume prediction.

## Planned Water & Fire Observatory

The proposed paired destination is specified in [the Physics Water & Fire experience brief](../docs/PHYSICS_WATER_FIRE_EXPERIENCE_BRIEF.md). The brief distinguishes implemented Physics models from conceptual visuals and the still-planned browser experience. Water is a fixed-bed, depth-averaged 2D solver with wet/dry handling and explicit rainfall source application; fire is a bounded CPU surface-conduction and oxygen-limited reaction step. Neither should be represented as full 3D fluid dynamics or a gas-phase flame solver. The destination remains planned until source-generated evidence, Pages artifact validation, authorized deployment, public-route observation, and accessibility/device acceptance are complete.

- **Squirrel3 / SquirrelNoise5 proving ground:** `squirrel3.html` is the primary first-person deterministic-noise instrument. It preserves Squirrel3's established 32-bit contract and keyed/stream demonstrations while presenting SquirrelNoise5 as a separately named 1D signed-position candidate. Visitors can run matched 16,384-position finite-sample diagnostics, inspect output buckets, distinct-output ratio, per-bit balance, mean avalanche distance, and high-input/low-output influence paths. The comparison is a diagnostic—not a statistical certification or throughput benchmark. The browser translations are checked against C# golden vectors; the C# implementation and tests remain authoritative.
 
## Evidence contract

The Pages copies of the projectile, terrain, acoustic, and material artifacts must match their canonical records and fresh output from the corresponding Physics generators. The material profile generator instantiates the actual `MaterialDefinition`, `PropertyValueRecord`, and `MaterialPropertyProfile` types. CI checks identity/version alignment, explicit fictional/illustrative classification, provenance, and the preservation of `Unknown` with null bounds. The Pages workflow also parses every HTML entry point and verifies that local `href`, `src`, and `poster` targets and ordinary fragment anchors resolve inside the artifact; this catches links that escape the GitHub Pages repository path.

The client does not invent run IDs, source revisions, conditions, or property values. Unknown values remain explicit. No browser-side solver or material behavior inference is implemented.

## Deployment

`.github/workflows/physics-pages.yml` builds and validates the artifact on relevant development pushes and pull requests. The latest completed artifact run [#50206179112](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/50206179112) passed artifact assembly/upload after the Squirrel3 documentation-link correction; its deployment job was skipped because it was a push. The new local-link/anchor validator is queued for its first Pages CI run and is not accepted until that check passes. Deployment remains gated behind an explicit workflow dispatch on `development` with `deploy=true`, invoking the pinned CiAi reusable workflow. This implementation update does not authorize or trigger deployment.
