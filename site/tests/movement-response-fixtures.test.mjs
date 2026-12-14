import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
const fixture=JSON.parse(readFileSync(new URL("../data/swept-aabb-movement-response-fixtures.json",import.meta.url),"utf8"));
test("movement response exhibit identifies provider and fixture-only execution",()=>{
 assert.equal(fixture.modelId,"physics.kinematics.swept-aabb-stop.v1");
 assert.equal(fixture.bundleId,5205);
 assert.equal(fixture.providerId,fixture.modelId);
 assert.match(fixture.execution,/does not execute the \.NET Physics provider/);
});
test("fixtures cover supported and unsupported response outcomes",()=>{
 assert.deepEqual(fixture.cases.map(x=>x.id),["clear","single-impact","initial-overlap","corner","simultaneous"]);
 assert.deepEqual(fixture.cases.map(x=>x.status),["Completed","StoppedAtImpact","UnsupportedInitialOverlap","UnsupportedAmbiguousImpact","UnsupportedAmbiguousImpact"]);
});
test("single impact records requested and achieved displacement",()=>{
 const x=fixture.cases.find(x=>x.id==="single-impact");
 assert.equal(x.timeOfImpact,0.4);
 assert.deepEqual(x.requestedDisplacement,[10,0,0]);
 assert.deepEqual(x.achievedDisplacement,[4,0,0]);
});
test("unsupported cases never claim achieved displacement",()=>{
 for(const x of fixture.cases.filter(x=>x.status.startsWith("Unsupported"))) assert.deepEqual(x.achievedDisplacement,[0,0,0]);
});
test("exhibit declares the static fixture boundary and links its module",()=>{
 const html=readFileSync(new URL("../movement-response-lab.html",import.meta.url),"utf8");
 const js=readFileSync(new URL("../movement-response-lab.js",import.meta.url),"utf8");
 assert.match(html,/movement-response-lab\.js/);
 assert.match(html,/does not execute the \.NET solver/);
 assert.match(js,/swept-aabb-movement-response-fixtures\.json/);
 assert.doesNotMatch(js,/SweptAabbMovementResponse\.Resolve|SweptAabbCollisionQuery\.Query/);
});
