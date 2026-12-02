import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import {
  validateElectricalGridRecord,
  validateElectricalGridScenarioPair
} from "../power-records.js";

const enabled = JSON.parse(readFileSync(new URL("../data/electrical-grid-all-loads-enabled.run.json", import.meta.url), "utf8"));
const isolated = JSON.parse(readFileSync(new URL("../data/electrical-grid-heater-isolated.run.json", import.meta.url), "utf8"));

test("checked-in Physics run records satisfy the versioned scenario contract", () => {
  assert.equal(validateElectricalGridRecord(enabled, "all-loads-enabled"), enabled);
  assert.equal(validateElectricalGridRecord(isolated, "heater-isolated"), isolated);
  assert.equal(validateElectricalGridScenarioPair({ enabled, isolated }), true);
});

test("unsupported schemas, models, and scenario identities fail closed", () => {
  for (const mutation of [
    record => { record.schemaVersion = 2; },
    record => { record.modelId = "browser-made-up-model"; },
    record => { record.modelVersion = 2; },
    record => { record.status = "estimated"; },
    record => { record.scenarioId = "unexpected"; }
  ]) {
    const candidate = structuredClone(enabled);
    mutation(candidate);
    assert.throws(() => validateElectricalGridRecord(candidate, "all-loads-enabled"));
  }
});

test("non-finite values, unknown loads, and invalid load states are rejected", () => {
  const nonFinite = structuredClone(enabled);
  nonFinite.observation.loads[0].powerWatts = Number.NaN;
  assert.throws(() => validateElectricalGridRecord(nonFinite, "all-loads-enabled"), /finite number/);

  const unknownLoad = structuredClone(enabled);
  unknownLoad.observation.loads[0].id = "unregistered-load";
  assert.throws(() => validateElectricalGridRecord(unknownLoad, "all-loads-enabled"), /load identity/);

  const invalidState = structuredClone(enabled);
  invalidState.observation.loads[0].isEnabled = "yes";
  assert.throws(() => validateElectricalGridRecord(invalidState, "all-loads-enabled"), /boolean/);
});

test("scenario validation rejects changed supply assumptions, invalid states, and unrelated load changes", () => {
  const changedCapacity = structuredClone(isolated);
  changedCapacity.definition.generationCapacityWatts = 1800;
  assert.throws(() => validateElectricalGridScenarioPair({ enabled, isolated: changedCapacity }), /same bus voltage/);

  const changedLighting = structuredClone(isolated);
  changedLighting.observation.loads[0].isEnabled = false;
  assert.throws(() => validateElectricalGridScenarioPair({ enabled, isolated: changedLighting }), /Heater-isolated scenario/);

  const heaterStillOn = structuredClone(isolated);
  heaterStillOn.observation.loads[1].isEnabled = true;
  assert.throws(() => validateElectricalGridScenarioPair({ enabled, isolated: heaterStillOn }), /Heater-isolated scenario/);

  const changedResistance = structuredClone(isolated);
  changedResistance.observation.loads[0].resistanceOhms += 1;
  assert.throws(() => validateElectricalGridScenarioPair({ enabled, isolated: changedResistance }), /Scenario load definitions differ/);
});
