# Sparse First-Order Room Impulse Response

## Purpose

Turn the existing direct and first-order reflected path geometry into a reusable time-domain response that an audio engine can apply to a generated or captured source signal.

This is the bridge between acoustic path computation and audible room treatment. It is intentionally a **sparse early-reflection impulse-response approximation**, not a complete room impulse response.

## Mathematical representation

\[
h(t) = \sum_{i=0}^{N-1} g_i\,\delta(t-\tau_i)
\]

where:

- \(\tau_i = r_i/c\) is the propagation delay from path length \(r_i\) and configured sound speed \(c\).
- \(g_i = \gamma_i r_0 / \max(r_i,r_0)\) is the dimensionless pressure gain.
- \(r_0\) is the source's reference distance.
- \(\gamma_i=1\) for the direct path and is the declared wall pressure-reflection coefficient for a first-order reflected path.
- \(\delta\) is the Dirac delta distribution.

For a source pressure signal \(x(t)\) defined at the reference distance, the received signal in this approximation is:

\[
y(t) = (h*x)(t) = \sum_i g_i x(t-\tau_i)
\]

This representation is sample-rate independent. A consuming audio engine chooses the sample rate, block size, interpolation/fractional-delay filter, channel layout, and convolution strategy. Those implementation decisions must be explicit because fractional delays and finite filters affect phase and spectral accuracy.

## Implemented contract

The FirstOrderRoomImpulseResponse.Create method returns:

- Stable source, listener, and room identities.
- Configured sound speed.
- A deterministic list of arrivals ordered by delay.
- A path identity (direct, x-min, x-max, y-min, y-max, z-min, z-max).
- Geometric path length, propagation delay, and dimensionless pressure gain.
- Maximum represented arrival delay.

The response contains only the direct path and geometrically valid first-order specular reflections whose wall intersections lie strictly inside the finite wall face.

## Physical and numerical limits

This first response omits:

- Second and higher-order reflections.
- Diffuse reflections, scattering, diffraction, transmission, and occlusion.
- Frequency-dependent complex wall impedance/absorption and phase shifts.
- Air absorption and atmospheric variation.
- Structural vibration coupling and source directivity.
- Modal room resonances and diffuse reverberant decay.
- Head-related transfer functions, binaural rendering, and device response.

The gains are frequency-independent and real. Therefore this is an early-arrival path model; it cannot reproduce the full frequency-dependent decay or coloration of a measured room impulse response. It is suitable for testing source-to-listener timing and first-order reflection structure, and for a clearly labelled simple delay-line demonstration.

Do not label it a measured room response, full room impulse response, or production-quality reverb. Do not convert the sparse tap list to PCM without documenting the fractional-delay method and its resulting error.

## Validation

The tests verify:

1. A non-reflective room produces only the direct arrival.
2. A known reflective wall produces the expected path length, delay, and gain.
3. Arrivals are sorted deterministically by delay.
4. Changing sound speed changes delay but not geometric gain.
5. Invalid sound speed, source/listener placement, and coincident positions fail explicitly.

## Ownership

- Physics computes the validated geometric path response.
- SingularitySFX (proposed) consumes the response and performs signal convolution, delay-line rendering, playback, and export.
- Experiences authors source/listener/room choices and the user's journey.
- Visualize displays paths, arrival times, and the resulting signal when a real audio consumer exists.

This is not an audio engine or a playback implementation.
