import test from "node:test";
import assert from "node:assert/strict";
import {
  arrivalBeats,
  arrivalBeatDurationMs,
  arrivalDurationMs,
  arrivalBeatIndexAt
} from "../cinematic-sequence.js";

test("arrival sequence contains the five shared narrative beats", () => {
  assert.equal(arrivalBeats.length, 5);
  assert.match(arrivalBeats[0].label, /ARRIVAL/);
  assert.match(arrivalBeats[1].label, /PURPOSE/);
  assert.match(arrivalBeats[2].label, /COMPOSITION/);
  assert.match(arrivalBeats[3].label, /PROOF/);
  assert.match(arrivalBeats[4].label, /HANDOFF/);
  assert.equal(arrivalDurationMs, 25_000);
});

test("arrival beat selection changes only at declared five-second boundaries", () => {
  assert.equal(arrivalBeatIndexAt(0), 0);
  assert.equal(arrivalBeatIndexAt(arrivalBeatDurationMs - 1), 0);
  assert.equal(arrivalBeatIndexAt(arrivalBeatDurationMs), 1);
  assert.equal(arrivalBeatIndexAt(arrivalBeatDurationMs * 3), 3);
  assert.equal(arrivalBeatIndexAt(arrivalDurationMs - 1), 4);
  assert.equal(arrivalBeatIndexAt(arrivalDurationMs), 4);
  assert.equal(arrivalBeatIndexAt(arrivalDurationMs * 4), 4);
});

test("arrival beat selection rejects invalid elapsed time", () => {
  assert.throws(() => arrivalBeatIndexAt(-1), RangeError);
  assert.throws(() => arrivalBeatIndexAt(Number.NaN), RangeError);
  assert.throws(() => arrivalBeatIndexAt(Number.POSITIVE_INFINITY), RangeError);
});
