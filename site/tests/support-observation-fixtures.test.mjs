import test from "node:test";
import assert from "node:assert/strict";
import {readFileSync} from "node:fs";
const fixture=JSON.parse(readFileSync(new URL("../data/swept-aabb-support-observation-fixtures.json",import.meta.url),"utf8"));
test("support exhibit identifies provider and fixture-only execution",()=>{
 assert.equal(fixture.modelId,"physics.support.swept-aabb-top-face.v1");
 assert.equal(fixture.bundleId,5207);
 assert.equal(fixture.providerId,fixture.modelId);
 assert.match(fixture.execution,/does not execute the \.NET Physics provider/);
});
test("support fixtures cover geometric support and explicit unsupported states",()=>{
 assert.deepEqual(fixture.cases.map(x=>x.id),["touching-floor","bounded-gap","edge-only","nearest-height","initial-overlap","outside-gap"]);
 assert.deepEqual(fixture.cases.map(x=>x.status),["Supported","Supported","UnsupportedNoSupport","Supported","UnsupportedInitialOverlap","UnsupportedNoSupport"]);
});
test("support exhibit does not claim a dynamic grounded state or run a browser solver",()=>{
 const html=readFileSync(new URL("../support-observation-lab.html",import.meta.url),"utf8");
 const js=readFileSync(new URL("../support-observation-lab.js",import.meta.url),"utf8");
 assert.match(html,/does not execute the \.NET provider/);
 assert.match(html,/grounded state/);
 assert.match(js,/swept-aabb-support-observation-fixtures\.json/);
 assert.doesNotMatch(js,/SweptAabbSupportQuery\.Observe/);
});
