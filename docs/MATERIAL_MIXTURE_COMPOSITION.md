# Material Mixture Composition — First Bounded Contract

**Status:** implemented declaration and validation primitive. This is not a material-property mixing rule, paint formulation database, chemistry solver, or paint simulation.

## Why this primitive exists

The material architecture deliberately separates identity, property facts, mixture definitions, constitutive models, and observations. Before Painter's Studio can ask Physics how a paint behaves, Physics needs a reusable way to state what a material mixture contains without collapsing its composition into a color or an unqualified collection of percentages.

The first implementation is `MaterialMixtureDefinition`:

- A stable identity for the resulting mixture and an independent composition version.
- Stable constituent material identities.
- A declared functional role for each constituent (pigment, binder, vehicle, solvent, additive, filler, reinforcement, component, or other).
- One explicit fraction basis for the entire composition: mass, mole, or volume.
- Composition-level evidence classification, source identity/version, and validity conditions.
- Validation that constituent identities are unique, fractions are finite and positive, and the fractions sum to one within a declared tolerance.
- Canonical constituent ordering and defensive copying for deterministic, immutable consumption.

## What this contract does not infer

- It does not convert between mass, mole, and volume fractions.
- It does not assume additive component volumes.
- It does not derive density, viscosity, heat capacity, surface tension, optical response, rheology, or any other bulk property.
- It does not infer a compound or chemical reaction from a constituent name.
- It does not select a constitutive model or execute a simulation.
- It does not claim that an illustrative fixture is an empirical paint recipe.

A future mixture-property evaluator must declare the property-specific mixing rule, constituent data requirements, applicable conditions, uncertainty treatment, and validation evidence. If these are absent, the property remains unavailable rather than being guessed.

## Source inventory for painting Physics

The following inventory was checked against the `development` source tree and focused tests.

| Domain | Existing implementation and tests | Reusable scope | Missing painting-specific capability |
|---|---|---|---|
| Material identity | `MaterialIdentityArbitrator`; `MaterialIdentityArbitratorTests` | Deterministic resolution from explicit references, structured declarations, aliases, and descriptive evidence | No paint-family or pigment identity dataset |
| Material property facts | `MaterialPropertyDefinition`, `MaterialPropertyRangeEvaluator`; corresponding `Materials` tests | Unit-bearing values, evidence class, source/version, numeric validity range, uncertainty | No populated paint constituent property catalogue or general unit conversion |
| Element/property facts | `PropertyValueRecord`; `PropertyValueRecordTests` | Conditions, availability state, uncertainty, evidence class, provenance | Not a complete element/compound/material data warehouse or importer |
| Mixture composition | `MaterialMixtureDefinition`; `MaterialMixtureDefinitionTests` | Explicit constituent identities, roles, fraction basis, provenance, validation | No mixture-property rules or paint formulation data |
| Thermal storage | `LumpedThermalState`; `LumpedThermalStateTests` | Lumped sensible energy with constant heat capacity | No spatial wet-film thermal field |
| Phase change | `PhaseChangeThermalState`; `PhaseChangeThermalStateTests` | One equilibrium solid/liquid transition with caller-supplied parameters | Not solvent evaporation, binder curing, or a general multi-component phase model |
| Temperature-dependent heat capacity | `TemperatureDependentHeatCapacity`; `TemperatureDependentHeatCapacityTests` | Bounded piecewise-linear heat-capacity curve and integrated sensible enthalpy | No material database, extrapolation, or automatic coupling to paint state |
| Thermal conduction/radiation | `ThermalConduction`, `ThermalRadiation`; corresponding thermodynamics tests | Explicit lumped-body energy exchange under declared parameters | No coupled paint/canvas/ambient heat-and-mass-transfer model |
| Contact mechanics | `ContactImpulseResolver`, `ContactObservation`, `ContactPositionCorrector`, `ContactFrictionDefinition`, `CoupledContactImpulseResolver`; corresponding collision tests | Bounded sphere-contact observations; one-contact coupled normal/tangent friction reference response | No brush-to-canvas contact geometry, bristle contact, or calibrated brush friction |
| Compliant / bristle mechanics | `SpatialDistanceSpringDamper`; `BristleCantilever`; corresponding tests including the sourced-candidate integration fixture | Translational axial link plus a static, linear Euler–Bernoulli cantilever response for one effective bristle using caller-declared EI | No dynamic filament response, bristle bundle, splay, contact distribution, or brush assembly model |
| Hydrodynamics | `ShallowWaterBasin2D`, `BathymetricShallowWaterBasin2D`; hydrodynamics tests | Depth-averaged shallow-water basin flow | Not a thin-film paint solver, non-Newtonian rheology, capillary flow, or pigment transport |
| Surface reactions | `SurfaceReactionProfile`, `SurfaceReactionInventoryStepper`, `SurfaceCombustionThermalTransportStepper`; corresponding combustion tests | Balanced reaction declarations, bounded species inventory changes, and explicit thermal connections in a combustion-oriented cell model | No general paint binder kinetics, oxygen/solvent transport, evaporation law, or curing model |
| Brush deposition accounting | `BrushDepositionObservation`; `BrushDepositionObservationTests` | Records already-determined wet-mixture transfer from brush inventory, derives constituent deposited masses from mass fractions, and validates local mass accounting | Does not calculate pickup/transfer from force, bristle deflection, stroke speed, wetting, viscosity, or substrate response; no spreading or drying |
| Sparse material volumes | `SparseMaterialVoxelVolume3d`; sparse-volume tests | Sparse spatial occupancy/material voxel editing and snapshots | Not a wet-film surface field or brush deposition solver |
| Deterministic world stepping | `DeterministicCpuWorldStepper`; `DeterministicCpuWorldStepperTests` | Fixed-step sphere-body CPU reference world with explicit contact limitations | Not a general deformable-body or fluid-structure solver |

The existing shallow-water solver must not be relabeled as paint flow. Existing reaction inventory and phase-change primitives must not be relabeled as paint curing or solvent evaporation. Existing axial spring/damper mechanics must not be relabeled as bristle bending.

## Next model sequence

1. **Composition and evidence:** expand the generic mixture contract only where concrete consumer requirements justify it; add sourced constituent records separately from composition identity.
2. **Reduced-order brush mechanics:** the static single-effective-bristle primitive `BristleCantilever` now exists, with a manufacturer-sourced modulus candidate, explicit circular-section approximation, and a focused analytical integration fixture. Its response is not dynamic and does not model a bundle. The next step is to define a separately validated contact/bundle abstraction only when the required geometry and load distribution are supported.
3. **Canvas deposition:** define canvas-local coordinates and a deterministic surface-cell or mesh-patch state. Transfer must account for declared brush load, stroke speed, material availability, and substrate parameters. Keep visual pixels outside Physics.
4. **Wet-film transport:** only after inventorying and validating the required rheology, surface-tension, wetting, and capillary models. A thin-film approximation must declare its dimensional assumptions and range.
5. **Drying:** begin with one named, defensible mechanism (for example, volatile-carrier mass transfer) and explicit ambient boundary conditions. Keep evaporation separate from binder curing and oxidation/polymerization.
6. **Run records and evidence:** record material/profile/model versions, source provenance, units, coordinate frame, logical time, timestep, solver settings, diagnostics, and deterministic replay evidence.

## Validation gates

- Analytical and limiting cases before a consumer integration.
- Finite-value and dimensional validation at every public boundary.
- Conservation/accounting for mass and energy wherever those quantities are modeled.
- Deterministic replay from identical declared inputs and model/data versions.
- Timestep/resolution sensitivity before real-time performance claims.
- Explicit unsupported/out-of-range outcomes instead of silent fallback or fabricated properties.

## Ownership boundary

Experiences authors brush intent and editable stroke history. Physics owns material composition and physical response. Visualize owns retained image/surface revisions. Renderer owns presentation. Physics remains independent of all those consumer and presentation repositories.
