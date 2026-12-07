# ConstructorBots Physics Consumer Contract

**Status:** consumer integration contract over existing Physics-owned primitives. This document does not claim that ConstructorBots is currently consuming these types or that Physics provides a complete material database or general structural solver.

**Ownership:** Physics owns physical identities, property evidence, material composition, supported constitutive models, units, validity, and observations. ConstructorBots owns its construction-element archetypes, design plans, project prerequisites, fabrication recipes, build progress, operational realization, and strategy. ConstructorBots must not duplicate Physics equations or treat a visual/gameplay label as a physical material model.

## 1. Keep three meanings separate

| Meaning | Owner | Contract |
|---|---|---|
| Chemical element | Physics / Chemistry | `ChemicalElementDefinition` identifies an element by atomic number, symbol, name, and source attribution. It is not an isotope, bulk material, or behavior model. |
| Material or fictional substance | Physics / Materials | A stable material identity is referenced by material/property records. Mixtures use `MaterialMixtureDefinition`; individual facts use `MaterialPropertyDefinition` or the more expressive `PropertyValueRecord`. |
| Construction element / world archetype | ConstructorBots | A wall, foundation, bridge, turret, factory, road segment, or other designed object is a simulation archetype. It may reference one or more Physics material identities, but is not itself a chemical element. |

Do not overload the word *element* across these layers. A ConstructorBots bridge is a construction element composed from declared materials; iron is a chemical element; steel is a material; a fictional alloy is a fictional material unless a chemical composition and evidence are explicitly supplied.

## 2. Existing Physics contracts available to consumers

- [`MaterialDefinition`](../Physics/Materials/MaterialDefinition.cs) — new stable, versioned, provenance-bearing material identity. Elemental substances link to a valid `ChemicalElementDefinition`; fictional materials must be explicitly illustrative. It does not supply composition, properties, or a constitutive law.
- [`ChemicalElementDefinition`](../Physics/Chemistry/ChemicalElementDefinition.cs) — source-attributed chemical identity, atomic numbers 1–118. It does not validate a populated periodic-table dataset or supply element properties.
- [`PropertyValueRecord`](../Physics/Chemistry/PropertyValueRecord.cs) — condition-qualified point/range facts or explicit unavailable states, with units, uncertainty, evidence class, and provenance. Missing values are not zero.
- [`MaterialPropertyProfile`](../Physics/Materials/MaterialPropertyProfile.cs) — immutable, versioned grouping of validated property facts for one exact material-definition version. It enforces subject identity and unique property/condition pairs while retaining source-level provenance; it does not interpolate, estimate, reconcile sources, or evaluate behavior.
- [`MaterialMixtureDefinition`](../Physics/Materials/MaterialMixtureDefinition.cs) — versioned constituent identities, roles, and fractions on one declared mass/mole/volume basis. It does not infer chemistry or derive mixture behavior.
- [`MaterialPropertyDefinition`](../Physics/Materials/MaterialPropertyDefinition.cs) — one material property with unit, evidence classification, source/version, validity range, conditions, and optional uncertainty.
- [`MaterialIdentityArbitrator`](../Physics/Materials/MaterialIdentityArbitrator.cs) — resolves part-to-material identity from explicit references, structured declarations, known aliases, and descriptive evidence. Conflicts remain ambiguous; identity resolution does not provide properties.
- [`PlanetaryAtmosphereDefinition`](../Physics/Astronomy/PlanetaryAtmosphereDefinition.cs) — a bounded radial, well-mixed ideal-gas atmosphere profile with hydrostatic pressure integration. It is not a weather or climate model.
- [`TerrainHeightField2D`](../Physics/Geology/TerrainHeightField2D.cs) and sparse voxel primitives — bounded terrain/volume representations with explicit coordinate and material boundaries.

The [element/material architecture](ELEMENT_AND_MATERIAL_DATA_ARCHITECTURE.md) and [capability catalog](PHYSICS_CAPABILITY_CATALOG.md) remain authoritative for current limits.

## 3. Recommended ConstructorBots reference shape

ConstructorBots should persist construction intent and refer to Physics by stable IDs rather than copying physical constants into each archetype. A construction archetype may carry:

- stable construction-element ID and schema version;
- geometry/footprint and coordinate-frame identity, owned by ConstructorBots;
- one or more material IDs and explicit part-to-material assignments;
- required property/model capabilities, not hard-coded assumptions that every material supplies them;
- declared operating conditions (temperature, pressure, environment, loading context);
- fabrication recipe, resource requirements, prerequisites, and work units, owned by ConstructorBots;
- explicit unresolved/unsupported states when a referenced material, property, or model is unavailable.

A consumer can request the material facts it needs and fail closed when a required fact is unknown, ambiguous, not reported, omitted, or outside model range. The absence of a property must never be interpreted as a favorable default.

## 4. Fictional and science-fiction materials

Fictional materials are valid worldbuilding inputs, but they must remain epistemically distinct from measured real-world substances.

- Give each fictional substance a stable namespaced identity, e.g. `fictional:constructorbots/ceramosteel`.
- Mark invented property values as illustrative and identify the fictional setting/profile and revision as their provenance.
- Declare units, operating conditions, and intended game-world scope.
- Do not attach a real chemical-element identity unless the composition actually declares one.
- Do not pass illustrative values into a model presented as validated real-world Physics. A model may consume them only under an explicitly declared fictional/illustrative profile and must preserve that status in its outputs.
- If no defensible constitutive model exists for a fictional material, Physics can preserve its identity and declared facts while reporting behavior as unsupported. ConstructorBots may still use abstract game rules, clearly owned by ConstructorBots rather than Physics.

## 5. What Physics can facilitate next

The most useful shared progression is:

1. Establish stable, versioned material identities and evidence-backed property profiles that ConstructorBots can reference. `MaterialPropertyProfile` now supplies the first validated grouping contract; population of sourced material datasets and condition matching remain separate work.
2. Add or select constitutive models only where inputs and validation support them (for example thermal conduction, density-dependent mass, or bounded elastic response).
3. Define structural/contact/failure behavior as separate validated capabilities; do not infer strength, fracture, weldability, conductivity, or heat resistance from a material name.
4. Publish immutable observations with model identity, units, conditions, validity, and diagnostics so ConstructorBots can decide whether a build is feasible.
5. Keep fabrication and operational realization in ConstructorBots. Physics supplies material/structural behavior; it does not decide whether a factory can manufacture a turret or whether a construction project is complete.

## 6. Current exclusions

The current Physics primitives do not constitute a complete material warehouse, complete periodic table/property dataset, universal alloy/compound database, general structural-design solver, fracture/failure engine, welding model, or science-fiction technology simulator. Each capability must be added and tested before either repository advertises it as implemented.

## 7. Integration acceptance

- ConstructorBots construction archetypes retain their own identity and lifecycle.
- Material references use stable IDs and do not duplicate Physics property values.
- Real sourced facts and fictional illustrative facts remain distinguishable end-to-end.
- Required unknown or ambiguous properties block any Physics-dependent calculation rather than silently defaulting.
- Any consumed model declares units, conditions, validity range, assumptions, and tests.
- No dependency from Physics core to ConstructorBots, Renderer, Visualize, Experiences, GUI, or a host framework.
