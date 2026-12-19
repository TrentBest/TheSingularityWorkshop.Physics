# Thermodynamics: first bounded primitive

## What is implemented

`LumpedThermalState` represents one well-mixed thermal body using:

- mass in kilograms;
- absolute temperature in kelvin;
- constant specific heat capacity in J/(kg·K);
- a declared reference temperature in kelvin;
- sensible energy relative to that reference, in joules.

For this deliberately limited model:

`E_sensible = m × c × (T − T_reference)`

Applying a net energy transfer `Q` updates the temperature through the inverse relation. Positive `Q` heats the body; negative `Q` cools it. State updates return a new immutable snapshot.

## Assumptions and exclusions

- The body is lumped: there are no spatial temperature gradients.
- Specific heat capacity is constant over the modeled temperature range.
- No phase change, latent heat, chemical reaction, pressure dependence, thermal expansion, or heat-transfer rate is modeled.
- The reported energy is **relative sensible energy**, not absolute thermodynamic internal energy.
- This primitive does not decide where energy comes from or goes. A future heat-transfer or reaction model must supply an explicit net energy transfer and account for its other side.

The implementation rejects invalid/non-finite properties, non-finite transfers, overflowed state, and transfers that would place the body below absolute zero.

![Observed two-body thermal conduction: actual run-record temperatures and zero energy-accounting residual](experiments/thermal-conduction.svg)

*The animated markers and displayed temperatures come from the adjacent conduction experiment's run record, not from this state primitive alone. Its material properties are explicitly illustrative.*

![Conceptual sequence from disordered liquid water through freezing to the open hydrogen-bond network of ice Ih](images/water-cooling-freezing-ice-lattice.svg)

*Conceptual teaching schematic, not molecular-dynamics output. The current `LumpedThermalState` explicitly excludes phase change and latent heat; this image illustrates a future domain that must be modeled separately rather than implying that the present thermal primitive simulates freezing.*

## Why start here

A fire scenario needs energy accounting before it needs a flame representation. This primitive gives later conduction, convection, radiation, and reaction models a small, testable thermal state to exchange energy with. It is not yet a heat-transfer solver or a combustion model.

## Fixed-temperature boundary exchange

The next bounded heat-transfer primitive is [`FixedTemperatureThermalBoundaryExchange`](FIXED_TEMPERATURE_THERMAL_BOUNDARY.md). It applies the analytical lumped-capacitance response against an explicitly declared ideal, unlimited fixed-temperature reservoir. Conductance and boundary provenance are caller-supplied; the reservoir does not change temperature. This does not implement convection, radiation, spatial heat transport, or automatic coupling to nuclear sources.

## Validation

Unit tests cover the reference-energy relation, heating, cooling, zero transfer, invalid inputs, overflow, and the absolute-zero boundary. The fixed-temperature boundary has its own focused analytical, asymptotic, determinism, provenance, and signed energy-accounting suite. CI is the authoritative validation result; documentation alone does not establish completion.
