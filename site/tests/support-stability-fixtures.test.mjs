import test from "node:test";
import assert from "node:assert/strict";
import {readFileSync} from "node:fs";
const fixture=JSON.parse(readFileSync(new URL("../data/static-aabb-support-stability-fixtures.json",import.meta.url),"utf8"));
test("support stability exhibit identifies provider and fixture-only execution",()=>{
 assert.equal(fixture.modelId,"physics.support.static-aabb-stability.v1");
 assert.equal(fixture.bundleId,5208);
 assert.equal(fixture.providerId,fixture.modelId);
 assert.match(fixture.execution,/does not execute the \.NET Physics provider/);
});
test("support stability fixtures cover stable and unstable centre-of-mass cases",()=>{
 assert.deepEqual(fixture.cases.map(x=>x.id),["full-floor","narrow-beam","off-centre-ledge","split-pads","overlap-union","outside-beam","near-contact-excluded"]);
 assert.deepEqual(fixture.cases.map(x=>x.status),["StableUnderVerticalGravity","StableUnderVerticalGravity","UnstableCentreOfMassOutsideSupportPolygon","StableUnderVerticalGravity","StableUnderVerticalGravity","UnstableCentreOfMassOutsideSupportPolygon","UnstableCentreOfMassOutsideSupportPolygon"]);
 assert.ok(fixture.cases.every(x=>x.supportAreaRatio>=0&&x.supportAreaRatio<=1));
});
test("near-contact fixture proves geometric height ties are not static support",()=>{
 const item=fixture.cases.find(x=>x.id==="near-contact-excluded");
 assert.deepEqual(item.supportingObstacleIds,["contact"]);
 assert.deepEqual(item.excludedObstacleIds,["near-contact"]);
 assert.equal(item.status,"UnstableCentreOfMassOutsideSupportPolygon");
 assert.equal(item.supportAreaRatio,0.25);
 assert.equal(item.signedMarginMetres,-1.25);
});
test("support stability page makes static-only and source-provenance limits explicit",()=>{
 const html=readFileSync(new URL("../support-stability-lab.html",import.meta.url),"utf8");
 const js=readFileSync(new URL("../support-stability-lab.js",import.meta.url),"utf8");
 assert.match(html,/purely vertical static load/);
 assert.match(html,/does not run the \.NET solver/);
 assert.match(html,/not a dynamic solver/);
 assert.match(html,/Seven equilibrium cases/);
 assert.match(html,/Near-contact excluded/);
 assert.match(js,/static-aabb-support-stability-fixtures\.json/);
});
