# Declared Nuclear Thermal Source

## Status and purpose

DeclaredNuclearThermalSource is the first executable, macroscopic source-boundary slice for the educational nuclear-energy domain. It integrates a versioned, caller-declared constant thermal power over explicit logical time and records the result as immutable evidence.

This is deliberately not a reactor model. It does not calculate fission rates, neutron populations, reactivity, fuel behavior, reactor kinetics, or the physical origin of a declared power value. The definition carries an evidence reference so callers cannot mistake an unproven scenario assumption for a validated physical prediction.

## Equations and units

For an interval of duration Δt:

E_source = P_declared × Δt

Residual heat is a separate, explicit input:

E_residual = P_residual,declared × Δt

The total heat input at this source boundary is the sum of those two independently reported quantities. Power is in watts (J/s), elapsed time is in seconds, and integrated energy is in joules.

The source definition and state are immutable. Advancing returns an observation containing model identity, version, provenance reference, initial and final cumulative state, interval powers, and interval energies. Repeating an advance with identical inputs produces identical evidence.

## Residual heat is not inferred

Residual heat power is an optional caller-supplied input for each interval. A zero declared source power does not force residual heat to zero, and a positive declared source power does not create residual heat automatically. The API does not provide a decay-heat curve or infer shutdown behavior. Scenario data must remain labelled as scenario data until a separately validated model and public evidence are introduced.

## Composition boundary

The output is an energy input that a host may route into a separately modelled thermal body or heat-transport system. The source model does not decide how much energy is stored, conducted, convected, radiated, converted to shaft work, or rejected to an environment. Those are distinct downstream boundaries and require their own state, constitutive assumptions, and conservation checks.

Existing LumpedThermalState, conduction, phase-change, and ThermalPowerConversion primitives remain separate. In particular, the Carnot-bounded conversion ledger is not a working-fluid or turbine-cycle solver.

## First receiving-body coupling

`NuclearThermalSourceCoupling.Advance` composes the source interval with the existing `LumpedThermalState` API. It transfers the complete declared interval input (fission-source plus caller-supplied residual heat) to one receiver exactly once, then compares the receiver's reference-relative sensible-energy change with the source-side transfer. The immutable coupling observation retains the source observation, initial/final receiver states, transferred energy, receiver energy change, signed balance residual, tolerance, and balance decision.

This is a deliberately closed source-to-lumped-body boundary: the entire source input is assumed to enter the selected receiver. It does not represent pipe/coolant transport, heat loss, environmental exchange, heat-exchanger behavior, spatial gradients, phase change, or a working-fluid cycle. A host must not also apply the same source observation through a second path. The receiver still uses its declared constant specific heat capacity and reference temperature.

## Validation

Focused tests cover analytical constant-power integration, zero declared source power with independent residual heat, cumulative interval composition, deterministic repeatability, invalid definitions and states, and overflow rejection. Coupling tests additionally verify the complete source-to-receiver transfer, the receiver temperature change, the closed-boundary energy residual, independent residual-heat transfer, deterministic reruns, and invalid receiver/tolerance handling.

## Safety and fidelity limits

This is an educational macroscopic energy ledger only. It contains no facility-specific core geometry, fuel loading, enrichment, operating setpoints, control recipes, plant procedures, neutron transport, operational kinetics, protection-system logic, or safety certification. It must not be presented as a real reactor simulator or operational training model.
