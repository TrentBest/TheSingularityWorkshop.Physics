import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";

const fixture = JSON.parse(readFileSync(
  new URL("../data/swept-aabb-collision-fixtures.json", import.meta.url),
  "utf8"
));

test("collision laboratory fixture identifies the tested Physics microbundle", () => {
  assert.equal(fixture.modelId, "physics.collision.swept-aabb.v1");
  assert.equal(fixture.provenance.bundleId, 5204);
  assert.equal(fixture.provenance.providerId, fixture.modelId);
  assert.equal(fixture.provenance.execution.includes("does not execute"), true);
});

test("collision laboratory contains all seven deterministic boundary cases", () => {
  const ids = fixture.cases.map(item => item.id);
  assert.deepEqual(ids, ["clear", "impact", "overlap", "corner", "touch-away", "touch-into", "touch-tangent"]);
  assert.equal(new Set(ids).size, ids.length);
});

test("continuous impact fixture exposes earliest time and obstacle normal", () => {
  const item = fixture.cases.find(candidate => candidate.id === "impact");
  assert.equal(item.status, "Impact");
  assert.equal(item.toi, 0.4);
  assert.deepEqual(item.impacts, [{
    obstacleId: "west-bulkhead",
    normal: [-1, 0, 0],
    ambiguous: false
  }]);
  assert.deepEqual(item.scene.visitorEnd, item.displacement);
});

test("corner fixture refuses to invent a unique normal", () => {
  const item = fixture.cases.find(candidate => candidate.id === "corner");
  assert.equal(item.status, "Impact");
  assert.equal(item.toi, 0.4);
  assert.deepEqual(item.impacts[0].normal, [0, 0, 0]);
  assert.equal(item.impacts[0].ambiguous, true);
  assert.deepEqual(item.scene.visitorEnd, item.displacement);
});

test("initial overlap and touching direction remain distinct outcomes", () => {
  const overlap = fixture.cases.find(candidate => candidate.id === "overlap");
  const away = fixture.cases.find(candidate => candidate.id === "touch-away");
  const inward = fixture.cases.find(candidate => candidate.id === "touch-into");
  assert.equal(overlap.status, "InitialOverlap");
  assert.deepEqual(overlap.overlaps, ["overlap-volume"]);
  assert.equal(away.status, "Clear");
  assert.equal(inward.status, "Impact");
  assert.equal(inward.toi, 0);
});

test("touching-face parallel movement remains clear",()=>{
 const item=fixture.cases.find(candidate=>candidate.id==="touch-tangent");
 assert.equal(item.status,"Clear");
 assert.equal(item.toi,null);
 assert.deepEqual(item.impacts,[]);
 assert.deepEqual(item.scene.visitorEnd,[0,2,0]);
});
