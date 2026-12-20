import test from "node:test";
import assert from "node:assert/strict";
import { advanceObserver, observerZoneIndex, observerLimits } from "../observatory-world.js";

test("observer advances forward and laterally using bounded deterministic input", () => {
  const next = advanceObserver({ x: 0, distance: 0 }, { forward: 1, lateral: -1 }, 0.05);
  assert.equal(next.distance, 15.5);
  assert.equal(next.x, -14);
  assert.ok(Object.isFrozen(next));
});

test("observer clamps the corridor and cannot move beyond its ends", () => {
  const forward = advanceObserver(
    { x: 190, distance: observerLimits.maximumDistance },
    { forward: 1, lateral: 1 },
    0.05
  );
  const backward = advanceObserver({ x: -190, distance: 0 }, { forward: -1, lateral: -1 }, 0.05);
  assert.deepEqual(forward, { x: 190, distance: observerLimits.maximumDistance });
  assert.deepEqual(backward, { x: -190, distance: 0 });
});

test("observer caps long frame deltas to avoid movement jumps", () => {
  const capped = advanceObserver({ x: 0, distance: 0 }, { forward: 1, lateral: 0 }, 10);
  const maximumFrame = advanceObserver(
    { x: 0, distance: 0 },
    { forward: 1, lateral: 0 },
    observerLimits.maximumFrameSeconds
  );
  assert.deepEqual(capped, maximumFrame);
});

test("observer zone boundaries are deterministic", () => {
  assert.equal(observerZoneIndex(0), 0);
  assert.equal(observerZoneIndex(489.999), 0);
  assert.equal(observerZoneIndex(490), 1);
  assert.equal(observerZoneIndex(1960), 4);
  assert.equal(observerZoneIndex(2450), 5);
  assert.equal(observerZoneIndex(observerLimits.maximumDistance), 5);
});

test("observer rejects non-finite state and negative elapsed time", () => {
  assert.throws(() => advanceObserver({ x: Number.NaN, distance: 0 }, { forward: 1, lateral: 0 }, 0.01), RangeError);
  assert.throws(() => advanceObserver({ x: 0, distance: 0 }, { forward: 1, lateral: 0 }, -1), RangeError);
  assert.throws(() => observerZoneIndex(Number.POSITIVE_INFINITY), RangeError);
});
