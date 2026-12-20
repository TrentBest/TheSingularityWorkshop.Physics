import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
const record=JSON.parse(readFileSync(new URL("../data/oriented-box-contact-evidence.json",import.meta.url),"utf8"));
test("oriented-box evidence identifies current Physics SAT source",()=>{
 assert.equal(record.status,"computed-from-physics-model");
 assert.equal(record.modelId,"physics.collision.oriented-box-sat.v1");
 assert.equal(record.modelSource,"Physics/Collision/OrientedBoxContactDetector.cs");
 assert.match(record.sourceRevision,/^[0-9a-f]{40}$/);
 assert.equal(record.cases.length,4);
});
test("face touch and accepted tolerance gap preserve signed separation",()=>{
 const touch=record.cases.find(item=>item.id==="face-touch");
 const gap=record.cases.find(item=>item.id==="tolerance-gap");
 assert.equal(touch.classification,"Touching");
 assert.equal(Math.abs(touch.observation.signedSeparationMetres),0);
 assert.deepEqual(touch.observation.normalFromAToB,{x:1,y:0,z:0});
 assert.equal(gap.classification,"WithinTolerance");
 assert.ok(Math.abs(gap.observation.signedSeparationMetres-0.05)<1e-12);
 assert.equal(gap.inputs.contactToleranceMetres,0.1);
});
test("separated boxes return no invented observation",()=>{
 const item=record.cases.find(candidate=>candidate.id==="separated");
 assert.equal(item.classification,"Separated");
 assert.equal(item.observation,null);
});
test("rotated thin-box result is a valid unit-normal observation",()=>{
 const item=record.cases.find(candidate=>candidate.id==="rotated-thin");
 assert.equal(item.classification,"Overlapping");
 assert.equal(item.observation.isValid,true);
 const n=item.observation.normalFromAToB;
 assert.ok(Math.abs(Math.hypot(n.x,n.y,n.z)-1)<1e-9);
 assert.equal(item.inputs.bodyB.orientationWxyz.length,4);
});
test("record preserves narrowphase boundaries",()=>{
 assert.ok(record.limitations.some(value=>value.includes("not a clipped face manifold")));
 assert.ok(record.limitations.some(value=>value.includes("No impulse")));
});
