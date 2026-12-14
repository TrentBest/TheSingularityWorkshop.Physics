import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
const fixture=JSON.parse(readFileSync(new URL("../data/swept-aabb-movement-response-fixtures.json",import.meta.url),"utf8"));
test("movement response exhibit identifies provider and fixture-only execution",()=>{
 assert.equal(fixture.modelId,"physics.kinematics.swept-aabb-slide.v1");
 assert.equal(fixture.bundleId,5206);
 assert.equal(fixture.providerId,fixture.modelId);
 assert.match(fixture.execution,/does not execute the \.NET Physics provider/);
});
test("fixtures cover supported and unsupported response outcomes",()=>{
 assert.deepEqual(fixture.cases.map(x=>x.id),["clear","single-impact","initial-overlap","corner","simultaneous","single-plane-slide","secondary-impact","normal-stop"]);
 assert.deepEqual(fixture.cases.map(x=>x.status),["Completed","StoppedAtImpact","UnsupportedInitialOverlap","UnsupportedAmbiguousImpact","UnsupportedAmbiguousImpact","SlidAlongSinglePlane","UnsupportedSecondaryImpact","StoppedAtImpact"]);
});
test("single impact records requested and achieved displacement",()=>{
 const x=fixture.cases.find(x=>x.id==="single-impact");
 assert.equal(x.timeOfImpact,0.4);
 assert.deepEqual(x.requestedDisplacement,[10,0,0]);
 assert.deepEqual(x.achievedDisplacement,[4,0,0]);
});
test("unsupported cases never claim achieved displacement",()=>{
 for(const x of fixture.cases.filter(x=>x.status==="UnsupportedInitialOverlap"||x.status==="UnsupportedAmbiguousImpact")) assert.deepEqual(x.achievedDisplacement,[0,0,0]);
});
test("exhibit declares the static fixture boundary and links its module",()=>{
 const html=readFileSync(new URL("../movement-response-lab.html",import.meta.url),"utf8");
 const js=readFileSync(new URL("../movement-response-lab.js",import.meta.url),"utf8");
 assert.match(html,/movement-response-lab\.js/);
 assert.match(html,/does not execute the \.NET solver/);
 assert.match(js,/swept-aabb-movement-response-fixtures\.json/);
 assert.doesNotMatch(js,/SweptAabbMovementResponse\.Resolve|SweptAabbCollisionQuery\.Query/);
});

test("single-plane slide fixture preserves a verified tangent continuation",()=>{
 const x=fixture.cases.find(x=>x.id==="single-plane-slide");
 assert.equal(x.timeOfImpact,0.4);
 assert.deepEqual(x.requestedDisplacement,[10,4,0]);
 assert.deepEqual(x.achievedDisplacement,[4,4,0]);
});
test("secondary impact fixture reports only the safe first-contact segment",()=>{
 const x=fixture.cases.find(x=>x.id==="secondary-impact");
 assert.equal(x.status,"UnsupportedSecondaryImpact");
 assert.deepEqual(x.achievedDisplacement,[4,1.6,0]);
});

test("Motion Response Lab names the current bundle and slide capability",()=>{
 const html=readFileSync(new URL("../movement-response-lab.html",import.meta.url),"utf8");
 assert.match(html,/PHYSICS MICROBUNDLE 5206/);
 assert.match(html,/Eight movement decisions/);
 assert.match(html,/SweptAabbTangentialSlideResponse/);
});
