# Singularity Universal Roleplaying System — Physics Sourcebooks

![The Singularity Workshop animated moniker](https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.Visualize/development/docs/assets/moniker.svg)

Physics sourcebooks are owned by the Physics domain. They explain the physical subject, connect theory to authoritative implementation, and distinguish implemented capabilities from research plans. SURPS owns cross-domain rulebook semantics and catalogue composition; it does not duplicate Physics solvers.

## SURPS living rulebook and behavior-adapter standard

This repository is adopting the shared SURPS [Living Rulebook and Experience Standard](https://github.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/blob/development/docs/living-rulebook-standard.md) and [Behavior Model and Adapters](https://github.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/blob/development/docs/behavior-and-adapters.md). Physics owns physical behavior, quantities, simulation, and evidence. Its tabletop procedures must be calibrated from validated Physics behavior; its digital adapter binds live world state to Physics-owned providers.

The standard is the target for new work; full conformance remains in progress until the linked issue is accepted. It requires a big-picture-first guide, concise Player path, deep Game Master/Workshop path, living pictures for major concepts, worked demonstrations for mechanics, and honest status labels. The tabletop adapter is derived from underlying behavior during workshop calibration; the digital adapter uses compiled behavior with live state. Neither is a separate source of truth. Adoption work: [repository issue](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/63).

## Domain sourcebooks — LOD 1

### Power and Industrial Systems

![SURPS Rulebook LOD 1](https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/development/docs/assets/rulebook-lod-1.svg)

![Power and Industrial Systems cover](covers/power-and-industrial-systems.svg)

[Read Power and Industrial Systems](power-and-industrial-systems.md) · [Descriptor](power-and-industrial-systems.book.json)

A map of energy conversion, generation, storage, grids, manufacturing, and industrial facilities. The first sourcebook is an outline linked to existing electrical and thermal capabilities; facility-level simulators remain staged work.

### Ocean, Atmosphere, and Maritime Phenomena

![SURPS Rulebook LOD 1](https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/development/docs/assets/rulebook-lod-1.svg)

![Ocean, Atmosphere, and Maritime Phenomena cover](covers/ocean-atmosphere-maritime-phenomena.svg)

[Read Ocean, Atmosphere, and Maritime Phenomena](ocean-atmosphere-maritime-phenomena.md) · [Descriptor](ocean-atmosphere-maritime-phenomena.book.json)

An evidence-led domain outline covering oceanography, atmospheric science, vessel physics, navigation, maritime hazards, and historical incident investigation. The Bermuda Triangle appears as a case study in evidence, uncertainty, and the boundary between documented history, interpretation, and fiction—not as an assumed physical anomaly.

### Geology and Planetary Evolution

![SURPS Rulebook LOD 1](https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/development/docs/assets/rulebook-lod-1.svg)

![Geology and Planetary Evolution cover](covers/geology-and-planetary-evolution.svg)

[Read Geology and Planetary Evolution](geology-and-planetary-evolution.md) · [Descriptor](geology-and-planetary-evolution.book.json)

Planetary interiors, thermal history, mantle and lithosphere behavior, plate boundaries, fault systems, earthquakes, magmatism, stratigraphy, and geological time. The book defines the domain and validation contracts without claiming a complete planetary solver.

### Weather and Climate

![SURPS Rulebook LOD 1](https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/development/docs/assets/rulebook-lod-1.svg)

![Weather and Climate cover](covers/weather-and-climate.svg)

[Read Weather and Climate](weather-and-climate.md) · [Descriptor](weather-and-climate.book.json)

Atmospheric state, circulation, moisture, clouds, precipitation, storms, climate variability, extremes, and explicit weather forcing contracts. It distinguishes observations, forecasts, reanalysis, and synthetic scenarios.

### Batteries and Energy Storage

![SURPS Rulebook LOD 1](https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/development/docs/assets/rulebook-lod-1.svg)

![Batteries and Energy Storage cover](covers/batteries-and-energy-storage.svg)

[Read Batteries and Energy Storage](batteries-and-energy-storage.md) · [Descriptor](batteries-and-energy-storage.book.json)

A domain outline for electrochemical and mechanical/thermal storage, cell-to-pack composition, grid and factory integration, energy accounting, and evidence-led safety boundaries. The generic Physics storage ledger is implemented; chemistry-specific models remain planned.

### Nuclear Fission Facilities

![SURPS Rulebook LOD 1](https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/development/docs/assets/rulebook-lod-1.svg)

![Nuclear Fission Facilities cover](covers/nuclear-fission-facilities.svg)

[Read Nuclear Fission Facilities](nuclear-fission-facilities.md) · [Descriptor](nuclear-fission-facilities.book.json)

A public-information educational outline for fission physics, delayed response, heat removal, thermal conversion, residual heat, and generic protective concepts. It links to the implemented declared macroscopic thermal-source ledger and its idealized, energy-audited lumped-receiver coupling while explicitly excluding plant-specific operating procedures, setpoints, security details, and safety-critical training. No reactor or facility simulator is claimed implemented.

## Specialist sourcebooks — LOD 2

### Geomorphology and Surface Processes

![SURPS Rulebook LOD 2](https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/development/docs/assets/rulebook-lod-2.svg)

![Geomorphology and Surface Processes cover](covers/geomorphology-and-surface-processes.svg)

[Read Geomorphology and Surface Processes](geomorphology-and-surface-processes.md) · [Descriptor](geomorphology-and-surface-processes.book.json)

A specialist treatment of weathering, hillslopes, mass movement, rivers, groundwater, karst, glaciers, wind, coasts, soils, sediment budgets, and landscape evolution. It explains how geological structure and atmospheric forcing become terrain details.

## Planned book family

These are candidate titles for future descriptor-backed books, not completed sourcebooks:

| Candidate | Intended scope | Current evidence |
|---|---|---|
| Foundations of Physics | Measurement, units, frames, conservation, modeling, uncertainty | Existing theory and primitives across Physics |
| Classical Mechanics | Motion, forces, work, energy, contact, mechanisms | Multiple bounded implementations |
| Gravitation and Orbital Mechanics | Gravity fields, orbits, encounters, tides | Existing bounded astronomy models |
| Thermodynamics and Heat Transfer | Thermal state, heat, phase change, engines, cycles | Partial thermal primitives: lumped sensible energy, phase change, two-body conduction, and an ideal fixed-temperature boundary |
| Electricity and Electrical Grids | Circuits, loads, networks, protection, dispatch | Ideal resistive load accounting |
| Thermal Power Stations | Coal, gas, steam cycles, turbines, generators, rejected heat | Planned |

| Hydroelectric and Water Power | Reservoirs, head, flow, turbines, generation | Planned |
| Renewable Generation | Solar, wind, resource variability, conversion, storage | Planned |
| Industrial Manufacturing | Process energy, machines, material transformation, throughput, automation | Planned |
| Particle, Nuclear, and Collider Physics | Particle identity, collision kinematics, detectors, nuclear processes | Domain map and staged roadmap |

A candidate becomes a separate book when it has a clear scope, descriptor, cover, LOD assignment, chapters, and a traceable link to Physics evidence. Do not assign LOD by guesswork or imply planned models are implemented.

## Editorial contract

- Use the canonical SURPS [rulebook identity and cover standard](https://github.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/blob/development/docs/rulebook-identity-and-covers.md).
- The descriptor is the single source of truth for stable identity, category, LOD, title, version, publisher, cover, and badge.
- Use the shared Workshop moniker and SURPS LOD badge; keep each book's cover artwork distinct from the badge.
- Include theory, assumptions, units, worked examples, implementation links, validation evidence, and explicit limitations.
- Link to Physics source rather than copying solver implementations into SURPS.
- Label content as implemented, partial, experimental, specified, or planned.

## Ownership

Physics owns physical laws, equations, materials, numerical methods, models, solvers, and evidence. SURPS owns shared rulebook semantics, cross-domain ontology, and campaign/tabletop composition. A scenario/game repository owns its narrative, interface, objectives, and player progression.

---

![The Singularity Workshop](https://raw.githubusercontent.com/TrentBest/FSM_API/master/Documentation/Branding/TheSingularityWorkshop.png)
