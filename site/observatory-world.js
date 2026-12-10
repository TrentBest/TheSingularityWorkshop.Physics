export const observerLimits = Object.freeze({
  maximumDistance: 2550,
  maximumLateralOffset: 190,
  forwardSpeed: 310,
  lateralSpeed: 280,
  maximumFrameSeconds: 0.05
});

export function advanceObserver(camera, movement, elapsedSeconds) {
  if (!Number.isFinite(camera?.x) || !Number.isFinite(camera?.distance) ||
      !Number.isFinite(movement?.forward) || !Number.isFinite(movement?.lateral) ||
      !Number.isFinite(elapsedSeconds) || elapsedSeconds < 0) {
    throw new RangeError("Observer state, movement, and elapsed time must be finite; elapsed time cannot be negative.");
  }

  const delta = Math.min(observerLimits.maximumFrameSeconds, elapsedSeconds);
  const clamp = (value, minimum, maximum) => Math.max(minimum, Math.min(maximum, value));

  return Object.freeze({
    x: clamp(
      camera.x + movement.lateral * observerLimits.lateralSpeed * delta,
      -observerLimits.maximumLateralOffset,
      observerLimits.maximumLateralOffset
    ),
    distance: clamp(
      camera.distance + movement.forward * observerLimits.forwardSpeed * delta,
      0,
      observerLimits.maximumDistance
    )
  });
}

export function observerZoneIndex(distance) {
  if (!Number.isFinite(distance) || distance < 0) {
    throw new RangeError("Observer distance must be finite and non-negative.");
  }
  return Math.min(4, Math.floor(distance / 490));
}
