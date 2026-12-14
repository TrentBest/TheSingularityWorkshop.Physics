# Energy Balance: A Shared Conservation Diagnostic

## Purpose

EnergyBalance.Observe provides a small, domain-neutral diagnostic for a declared energy-system boundary. It can be reused by mechanics, thermodynamics, electricity, fluids, reactions, and coupled experiments without forcing those domains into one solver or one storage model.

The accounting convention is:

\[
E_{supplied} = E_{exported} + (E_{stored,final} - E_{stored,initial}) + E_{residual}
\]

All inputs and outputs are expressed in joules. Energy magnitudes must be finite and non-negative. Stored-energy change and residual are signed.

- A positive residual means supplied energy is not accounted for by declared exports or stored-energy change.
- A negative residual means declared exports and stored-energy increase exceed declared supply.
- IsBalanced compares the absolute residual with the larger of the caller's absolute tolerance and relative tolerance multiplied by the largest declared energy magnitude.

## What this contract does—and does not—claim

This is an accounting diagnostic, not a physical model or a proof that a particular system conserves energy. It does not infer whether a residual is heat, friction, radiation, chemical energy, numerical dissipation, measurement error, or omitted work. The caller defines the system boundary and decides which transfers count as supply, export, and stored energy.

The diagnostic does not supply unit conversion, uncertainty propagation, source provenance, a timestep, or a solver. Callers must document those at their experiment boundary. Do not compare energies from different boundaries or intervals without an explicit conversion/accounting model.

## Example

A bounded experiment supplies 250 J, exports 40 J, and increases stored energy from 100 J to 310 J:

- Stored-energy change: 210 J
- Residual: 250 − 40 − 210 = 0 J
- Result: balanced within the declared tolerance

If final stored energy were 300 J instead, the residual would be +10 J. The API reports that gap; it does not label the missing 10 J as heat.

## Numerical policy

The API uses double-precision joules and rejects non-finite or negative energy magnitudes. Absolute tolerance is in joules; relative tolerance is dimensionless. Effective tolerance is max(absoluteTolerance, relativeTolerance × energyScale), where energyScale is the largest of the four declared energy magnitudes. Arithmetic overflow is rejected rather than converted into a misleading finite result.

This is a first reusable conservation diagnostic. It does not complete the broader shared observation/provenance contract tracked in the Physics Gap Register and Roadmap.
