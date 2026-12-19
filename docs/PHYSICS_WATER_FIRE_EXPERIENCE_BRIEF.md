# Physics Water & Fire Experience Brief

**Status:** proposed Pages experience; technical source ownership is implemented, the dedicated Water & Fire destination is planned.
**Owner:** Physics owns all physical models, units, assumptions, and authoritative state. StoryBuilder owns shared narrative continuity and visitor handoff. Visualize/Renderer own downstream representation only.
**Working branch:** `development`
**Current development head at brief creation:** `a4ecd0f24f0c54e8fa0c239faaef668c0b956121`

## Identity

- **Repository:** [TheSingularityWorkshop.Physics](https://github.com/TrentBest/TheSingularityWorkshop.Physics)
- **Purpose:** Provide deterministic, testable physical models and numerical methods whose state and evidence remain independent of presentation.
- **Intended visitor:** Workshop builders, simulation developers, and curious explorers.
- **Visitor takeaway:** Water movement is governed by depth, free-surface pressure, bathymetry, momentum, and source terms; surface fire is governed by heat transfer, fuel inventory, oxygen availability, and explicit reaction accounting.
- **Candidate destination:** `water-fire.html` (planned; do not mark canonical until deployed and independently observed).
- **Return path:** Workshop atlas.

## Opening cinematic concept

**Premise:** Two neighboring chambers in a Physics observatory: a rain-fed terrain basin and a dark thermal laboratory. The visitor sees that a convincing image is not the simulation; the physical state and its accounting are.

| Beat | Visitor sees / hears | Purpose | Evidence classification |
|---|---|---|---|
| Threshold | Rain reaches uneven terrain; water gathers, wets a dry shoreline, and redistributes. | Establish water as a conserved field with explicit sources and boundaries. | Conceptual framing over implemented model behavior |
| Reveal | A cross-section exposes bed elevation, depth, free-surface height, and cell-to-cell flux. | Explain what the shallow-water solver actually represents. | Implemented model; diagram is illustrative |
| Demonstration | Visitor compares source application with solver advancement and inspects water-volume accounting. | Show rainfall source splitting, wet/dry handling, hydrostatic still-water balance, and closed-basin conservation. | Implemented; verification must cite exact passing run |
| Transition | A hot surface transfers energy to a neighboring cell; oxygen availability gates reaction. | Reveal fire as coupled energy and reactant accounting, not a particle effect. | Implemented bounded CPU reference step; fixture parameters may be illustrative |
| Handoff | Water and combustion instruments open with source, assumptions, tests, and limits visible. | Give control to the visitor and connect to the Workshop. | Planned experience around implemented Physics |

- Skip and replay must be available.
- No autoplay audio; all meaning must survive sound-off.
- Respect reduced motion and keyboard access.
- Any dramatic flames, rain, spray, smoke, or environmental audio are presentation assets, never authoritative simulation state.

## Navigation

A domain-specific paired laboratory is preferred over a generic dashboard. FPS may be used only if it materially improves inspection; otherwise use a guided instrument with direct keyboard-accessible controls. Browser visuals must not claim to execute the .NET solver unless a real runtime bridge is implemented and verified.

## Technical truth and evidence

| Claim | Classification | Implementation / evidence |
|---|---|---|
| Fixed-bed, depth-averaged 2D shallow-water basin | Implemented | `Physics/Hydrodynamics/BathymetricShallowWaterBasin2D.cs`; `tests/TheSingularityWorkshop.Physics.Tests/BathymetricShallowWaterBasin2DTests.cs` |
| Wet/dry shorelines and hydrostatic still-water balance | Implemented and covered by tests | Same basin implementation and tests; [theory and validation](HYDRODYNAMICS_SHALLOW_WATER_2D.md) |
| Cell-centred rainfall-rate input | Implemented | `Physics/Hydrodynamics/RainfallRateField2D.cs`; `tests/TheSingularityWorkshop.Physics.Tests/RainfallRateField2DTests.cs` |
| Typed MicroBundle rainfall application | Implemented in development | `Physics/MicroBundles/Hydrodynamics/BathymetricShallowWater2DMicroBundle.cs`; `tests/MicroBundles/DomainMicroBundleTests.cs`; MicroBundle 5209 manifest |
| Coupled surface conduction and oxygen-limited reaction | Implemented bounded CPU reference step | `Physics/Combustion/SurfaceCombustionSimulationStepper.cs`; `Physics/Combustion/SurfaceCombustionThermalTransportStepper.cs`; combustion tests; MicroBundle 5210 |
| Material-general combustion prediction | Not implemented | Current threshold/max-rate law is not Arrhenius kinetics; supplied values require evidence labels |
| Gas-phase flame, convection, radiation, smoke, pyrolysis, and full fire-front propagation | Planned / not implemented in this coupled step | See [surface combustion model](SURFACE_COMBUSTION_MODEL.md) |
| Full 3D fluid dynamics, turbulence, breaking waves, spray, infiltration, runoff routing, and fluid-body coupling | Not implemented by the current shallow-water solver | See [shallow-water model](HYDRODYNAMICS_SHALLOW_WATER_2D.md) |

## Ownership and integration boundaries

- Physics owns equations, state, units, source terms, conservation checks, and numerical validity.
- Visualize consumes model outputs and owns visualization semantics; Renderer owns rendering representation and budgets.
- StoryBuilder owns the narrative grammar, shared continuity, and cross-repository handoff.
- A hyperlink or visual handoff does not imply a package dependency or runtime integration.
- Squirrel3 proofs remain outside this brief and are owned by a separate workstream.

## Readiness gates

- [ ] Source-generated water and fire evidence records exist and are validated against Physics source.
- [ ] The paired laboratory page is implemented with accurate status labels and direct source/test links.
- [ ] StoryBuilder reviews the opening beats and roster placement.
- [ ] Physics Pages artifact build passes at the exact source revision.
- [ ] An authorized deployment succeeds.
- [ ] The public route is independently observed.
- [ ] Keyboard, reduced-motion, sound-off, and responsive acceptance is recorded.

**Do not mark this destination ready or set a canonical route until all relevant gates have evidence.**

## Future water/body interaction observatory

A separate future Physics increment is tracked in [Physics issue #75](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/75): a thrown-object impact laboratory that demonstrates displacement, fluid/body momentum exchange, and shape/orientation-dependent motion. This is not part of the current Water & Fire implementation and must remain labelled planned until the coupling equations, tests, and source-generated run records exist.

The visual concept deliberately separates two budgets. Physics owns the authoritative coupled state and conservation evidence. Renderer may concentrate ripple detail, crossing wave patterns, spray, and reflections near the player's observed region while reducing peripheral presentation cost. View-dependent rendering must not change the underlying fluid state or pretend that a lower-resolution image is a lower-cost physical simulation. Visualize consumes Physics outputs and coordinates the presentation handoff; StoryBuilder owns the visitor journey and continuity.

## Evidence checkpoint · 2026-12-18

The Physics validation baseline was refreshed after the Pages contact-limitation assertion was aligned with the scenario-level record schema.

- [Build and Tests run #2750](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/50449208370) completed successfully on the source revision containing the correction. Its run includes deterministic rainfall generation and water-volume validation, plus the existing combustion and other domain test suites.
- [Pages artifact build #298](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/50449208637) completed successfully. Static JavaScript, navigation, collision fixtures, source-to-Pages records, local links, and embedded assets passed. The deploy job was skipped; this is not a publication.
- [Volcanic Terrain Export #1195](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/50449208323) completed successfully.

This checkpoint does **not** satisfy the Water & Fire destination readiness gates. The rainfall record is source-generated evidence for the declared shallow-water rainfall scenario. A dedicated source-generated combustion record and its independent validation are still missing. The combustion implementation remains a bounded CPU reference model: explicit conductive edges, declared oxygen exchange/boundaries, fuel and oxygen inventory, threshold/max-rate reaction, and heat accounting. It is not a general material combustion predictor, Arrhenius kinetics solver, gas-phase flame model, or smoke/fire-front simulator.

The source-generated combustion evidence increment is now implemented on `development`: `tools/SurfaceCombustionRunRecordGenerator` calls the coupled `SurfaceCombustionSimulationStepper` API, and `tools/validate_surface_combustion_run_record.py` independently checks the generated record's ignition transition, fuel and oxygen inventories, conduction residual, and thermal-energy balance. The dedicated `.github/workflows/surface-combustion-evidence.yml` workflow pins its checkout to the triggering source revision and uploads the generated JSON as an artifact. The first two CI attempts compiled and ran the generator but exposed JSON field-casing mismatches in the independent validator. The serializer was normalized to a consistent camel-case record contract. [Surface Combustion Evidence run #3](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/50461281020) then completed successfully against exact source revision `418431ff4965b0a81882d3b40008697c62afb8a6`: the generator executed, the independent ignition/reactant/conservation validator passed, and the `surface-combustion-run-record` artifact was uploaded (SHA-256 `af70923a5acd7798092e6f4a608d9ca2d6c92b6ee1fec1acbd3f797d066ec876`). This establishes a validated source-generated evidence artifact for the illustrative coupled-step fixture; it does not make the fixture a calibrated material or fire prediction. All fixture material/reaction values are explicitly illustrative. The visual design may depict flame and smoke as clearly labelled presentation, but must not imply those effects are computed by the current model. Keep the Water & Fire route non-canonical until its own evidence, accessible interaction, StoryBuilder review, authorized deployment, and public-route observation gates are met.
