# Powered Flight Dynamics Stepper

**Status:** implemented on `development`; build and focused tests pass on the current branch.

The powered-flight stepper composes existing spatial state, aerodynamic drag, and the semi-implicit rigid-body reference integrator into one auditable translational flight step. It is renderer-independent and accepts environmental conditions from its caller.

## State and inputs

The vehicle definition supplies:

- mass \(m\), in kg;
- maximum thrust \(T_{max}\), in N;
- throttle \(u\), dimensionless and bounded to [0, 1];
- a normalized body-local thrust direction;
- drag coefficient \(C_D\), dimensionless;
- aerodynamic reference area \(A\), in m².

Each step supplies world-frame gravity acceleration \(\mathbf g\), wind velocity \(\mathbf v_w\), air density \(\rho\), and a positive fixed timestep \(\Delta t\). Vehicle state supplies world position, orientation, linear velocity, angular velocity, step index, and elapsed logical time.

## Governing equations

The body-local thrust axis is rotated into world coordinates by the achieved body orientation:

\[
\mathbf F_T = R(q)\hat{\mathbf d}_{local}\,T_{max}u
\]

Relative air velocity is:

\[
\mathbf v_r = \mathbf v - \mathbf v_w
\]

The constant-coefficient quadratic drag model is:

\[
\mathbf F_D = -\frac12\rho C_D A\lVert\mathbf v_r\rVert\mathbf v_r
\]

Gravity force and net translational acceleration are:

\[
\mathbf F_g=m\mathbf g,\qquad
\mathbf a=\frac{\mathbf F_T+\mathbf F_D+\mathbf F_g}{m}
\]

The existing semi-implicit Euler integrator advances velocity first and position using the newly achieved velocity:

\[
\mathbf v_{n+1}=\mathbf v_n+\mathbf a_n\Delta t
\]
\[
\mathbf x_{n+1}=\mathbf x_n+\mathbf v_{n+1}\Delta t
\]

The integrator also advances orientation from the supplied world-frame angular velocity, which this flight stepper holds constant. The stepper returns the force breakdown and achieved state so callers can inspect the cause of the motion rather than receiving only a new position.

## What this model does not claim

This is a deliberately bounded flight model, not a complete aircraft, spacecraft, or planetary-entry solver.

- No lift, angle-of-attack model, control surfaces, aerodynamic moments, or stability derivatives.
- No thrust-vector steering, engine spool-up, propellant depletion, changing vehicle mass, or fuel accounting.
- No changing drag coefficient, Reynolds/Mach regime transition, compressibility, shock interaction, or wake model.
- No atmospheric profile lookup, winds aloft, turbulence, density variation during a step, or coupling to the planetary atmosphere model.
- No convective/radiative vehicle heating, thermal protection system, ablation, structural stress, or failure.
- No terrain contact, landing gear, collision response, or landing validation.
- No torque integration: angular velocity is carried and integrated as a prescribed constant over the step.

The caller must supply gravity, wind, density, throttle, and timestep. Those values are boundary conditions, not values inferred by this stepper. The drag coefficient and reference area are caller-provided constants; they must be selected for the intended configuration and validated regime. The quadratic drag law is not a substitute for a high-speed compressible aerodynamics model.

## Verification

The focused test suite checks:

- body-fixed thrust transformed by the achieved orientation;
- force and acceleration composition for thrust and gravity;
- drag opposition to relative airflow and wind-driven motion;
- deterministic repeated stepping without mutation of the input snapshot;
- invalid throttle, density, timestep, and state rejection.

The repository's Physics Build and Tests workflow passed for the commit containing this slice. That verifies implementation and tests, not the real-world accuracy of an arbitrary vehicle configuration.

## Planetary environment composition now available

`PlanetaryFlightEnvironment.Sample` composes the existing radial atmosphere model with a world-space vehicle position and planet-center position. It derives altitude from spherical radius, samples the atmospheric state, and constructs inward radial gravity. The caller supplies local wind in the same world frame. `ToFlightDynamicsInput` then creates the density, wind, gravity, and throttle boundary conditions consumed by `FlightDynamicsStepper`.

This adapter does not provide planetary rotation, wind fields, terrain elevation, latitude/longitude, weather, or a global coordinate-frame service. The atmosphere's reference surface is the mean spherical radius; a vehicle below that surface is rejected. The caller remains responsible for consistent world-frame placement and wind sampling.

## Next coupling gates

1. Replace caller-supplied wind with a versioned position/time-sampled wind field and explicit interpolation semantics.
2. Couple atmospheric entry heat flux to vehicle thermal state and report an energy ledger.
3. Add variable-mass propulsion only with explicit propellant flow, exhaust velocity, and mass conservation.
4. Add lift and attitude-control models with a declared aerodynamic validity envelope.
5. Add terrain-relative landing and contact only after the supported contact model is sufficient for the scenario.

A raWWar planetary descent can use this stepper as an initial deterministic translational reference, but must not present the above future couplings as already simulated.
