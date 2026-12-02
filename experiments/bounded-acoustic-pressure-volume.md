# Bounded Acoustic Pressure Volume — First Frequency-Domain Experiment

## Purpose

This experiment turns the existing free-field and first-order image-source geometry into a spatially inspectable **steady-state pressure field for one pure tone**.

It is deliberately smaller than a general room-acoustics solver. The goal is to make the first pressure-volume result mathematically explicit, deterministic, testable against simple references, and useful as a stepping stone toward reusable room responses.

This experiment computes acoustic evidence. It does not generate, play, record, or export audio.

## Why start in the frequency domain?

A single continuous sine tone has one frequency and a stable steady state. Each propagation path contributes a pressure phasor whose phase depends on path length. Summing those phasors exposes constructive and destructive interference throughout the room.

This gives us a real spatial pressure pattern without pretending that a static heatmap is a time-domain waveform. It also avoids the cost and complexity of starting with a full 3D transient wave-equation solver.

## Declared model

Inputs:

- Axis-aligned room bounds in metres.
- One point source strictly inside the room.
- One tone frequency in hertz.
- Source reference level in dB SPL at a declared reference distance.
- Constant speed of sound in metres per second.
- Six real, non-negative, frequency-independent wall pressure-reflection coefficients.
- A bounded, explicitly dimensioned set of sample positions inside the room.

For each sample position, construct these candidate paths:

1. The direct source-to-sample path.
2. At most one specular reflection from each of the six room walls, using the existing image-source geometry.

A path is included only when its wall intersection lies strictly inside that wall face. This is the same first-order limitation as the existing reflection observation.

## Coherent pressure calculation

Let:

- (L_0) be source reference level in dB SPL.
- (r_0) be source reference distance in metres.
- (r_i) be path length in metres.
- (c_i) be the product of pressure-reflection coefficients along path (i) (one coefficient for a first-order reflection; 1 for the direct path).
- (f) be tone frequency in hertz.
- (c) be sound speed in metres per second.
- (p_{ref}=20\,\mu Pa) be the standard SPL reference pressure.

Convert the source reference SPL to RMS pressure:

[
p_{0,rms}=p_{ref}\,10^{L_0/20}
]

Use a declared far-field spreading clamp:

[
a_i=p_{0,rms}\,c_i\,\frac{r_0}{\max(r_i,r_0)}
]

The wave number is:

[
k=\frac{2\pi f}{c}
]

With the initial model's real, non-negative reflection coefficients (no wall phase shift), the path phasor is:

[
P_i=a_i e^{-jkr_i}
]

The total steady-state RMS pressure phasor is:

[
P=\sum_i P_i
]

The reported values at each sample position are:

- Complex pressure phasor (real and imaginary components, in Pa RMS).
- RMS pressure magnitude (|P|), in Pa.
- SPL (20\log_{10}(|P|/p_{ref})), in dB SPL.
- Tone frequency, sample position, room/source identities, and model provenance.
- Number and identity of contributing paths.

The equivalent time-varying pressure for this one steady-state tone can be reconstructed from the phasor and a time coordinate. The stored spatial field itself is not an instantaneous signed-pressure snapshot.

## Numerical and physical boundaries

This first experiment intentionally excludes:

- Frequency-dependent material coefficients and complex wall phase response.
- Diffuse scattering, diffraction, transmission and edge effects.
- More than one reflection per path.
- Air absorption, temperature/humidity gradients and moving sources/listeners.
- Modal damping, transient build-up, reverberant decay and broadband signals.
- Head-related transfer functions, microphones and device response.

The pressure spreading clamp is a practical guard inherited from the existing point-source approximation; it is not a near-field source model. A point exactly at the source must not be treated as a physically valid finite-pressure sample.

The computed field is a steady-state single-frequency approximation under declared assumptions. Do not label it a measured room response, broadband impulse response, transient wave simulation, or production-quality room solver.

## Validation fixtures

1. **Free-field baseline:** with all wall reflection coefficients zero, the field magnitude follows the existing point-source pressure-spreading rule.
2. **Single-path phase:** verify phase change against (2\pi f r/c) for a known path length.
3. **Two-path interference:** construct a fixture where direct and one reflected path arrive in phase, then another where they are half a wavelength out of phase. Verify expected constructive/destructive behaviour.
4. **Zero-reflection wall:** setting a wall coefficient to zero removes that path without changing the direct path.
5. **Frequency change:** doubling frequency doubles phase accumulation for the same path length.
6. **Grid determinism:** identical inputs and grid settings produce identical ordered samples.
7. **Refinement:** compare coarse and fine spatial sampling at selected reference points; report spatial spacing rather than claiming convergence from visual smoothness.
8. **Input validation:** reject non-finite or non-positive frequency/sound speed, invalid room bounds, invalid coefficients, and unbounded grid dimensions.

## Output and provenance

A field result should record:

- Schema/model version.
- Room bounds and wall coefficients.
- Source identity, position, reference SPL and reference distance.
- Tone frequency and speed of sound.
- Grid origin, dimensions and spacing.
- Solver/model identifier and implementation version.
- Path inclusion rules and path count.
- Units and SPL reference.
- Deterministic input fingerprint.

This is sufficient provenance for reproducing this analytic experiment. It is not yet a cacheable room impulse response. A later impulse-response bake must preserve time-domain information and declare its sample rate, duration, source/receiver configuration, solver settings, and validation error.

## Performance reporting

Report sample count, path evaluations, elapsed time, allocated bytes, and field resolution. Keep the first fixture small and deterministic. Performance targets must be established from measurements, not assumed from the fact that the model is analytic.

## Relationship to the wider audio studio

- **Physics:** owns this pressure-field model and its validation.
- **SingularitySFX (proposed):** will own source signal generation, live capture, DSP, mixing, playback, rendering and export.
- **Experiences:** owns the authored room/source/listener journey and capability selection.
- **Visualize:** may display the pressure field, paths and wave/phase views, but does not become the source of acoustic truth.

The first useful visual is a slice through the volume with pressure magnitude and phase shown separately. A magnitude-only heatmap is useful for locating peaks and nulls, but phase is essential to understand why they occur.


## Next step: sparse early-arrival response

The separate [sparse first-order room impulse-response experiment](sparse-first-order-room-impulse-response.md) now converts one source/listener configuration into a sample-rate-independent list of direct and first-order reflected arrivals. It retains delay and pressure gain for each path, so an audio consumer can apply those paths to a source waveform.

This does not change the scope of the pressure-field sampler above: a steady-state spatial tone field remains distinct from a time-domain source signal and from the sparse early-arrival response. Neither experiment claims a full reverberant room response or audible playback.
