import test from "node:test";
import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";

const html = await readFile(new URL("../particulate.html", import.meta.url), "utf8");
const css = await readFile(new URL("../particulate.css", import.meta.url), "utf8");
const script = await readFile(new URL("../particulate.js", import.meta.url), "utf8");
const workflow = await readFile(new URL("../../.github/workflows/physics-pages.yml", import.meta.url), "utf8");

test("particulate instrument exposes accessible, visitor-paced evidence controls", () => {
  assert.match(html, /<h1>The Conserved <em>Breath\.<\/em><\/h1>/);
  assert.match(html, /id="stage-range"[^>]*type="range"/);
  assert.match(html, /id="previous-stage"[^>]*type="button"/);
  assert.match(html, /id="next-stage"[^>]*type="button"/);
  assert.match(html, /aria-live="polite"/);
  assert.match(html, /role="alert"/);
  assert.match(html, /Download exact run record/);
  assert.match(css, /@media\s*\(max-width:\s*760px\)/);
  assert.match(css, /prefers-reduced-motion:\s*reduce/);
});

test("particulate instrument replays exact Physics record data without a browser solver", () => {
  assert.match(script, /fetch\("\.\/data\/airborne-particulate-2d\.run\.json"/);
  assert.match(script, /physics\.airborne-particulate\.source-accumulation-and-closed-advection-2d/);
  assert.match(script, /record\.samples\[stageIndex\]/);
  assert.match(script, /data\.provenance\?\.sourceRevision/);
  assert.doesNotMatch(script, /function\s+(?:transport|advect|integrate|solve)\s*\(/i);
  assert.doesNotMatch(script, /requestAnimationFrame|setInterval|setTimeout/);
});

test("Pages workflow generates and validates the exact-revision record before packaging", () => {
  assert.match(workflow, /AirborneParticulateRunRecordGenerator/);
  assert.match(workflow, /PHYSICS_SOURCE_REVISION:\s*\$\{\{\s*github\.sha\s*\}\}/);
  assert.match(workflow, /site\/data\/airborne-particulate-2d\.run\.json/);
  assert.match(workflow, /massBalanceResidualKilograms/);
  assert.match(workflow, /test -s site\/data\/airborne-particulate-2d\.run\.json/);
});
