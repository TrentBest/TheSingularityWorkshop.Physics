import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";

const read = name => JSON.parse(readFileSync(new URL("../data/" + name, import.meta.url), "utf8"));
const projectile = read("projectile-trajectory.run.json");
const terrain = read("terrain-height-field.run.json");
const acoustics = read("acoustic-observation.run.json");
const powerEnabled = read("electrical-grid-all-loads-enabled.run.json");
const powerIsolated = read("electrical-grid-heater-isolated.run.json");
const particulate = read("airborne-particulate-2d.run.json");
const combustion = read("surface-combustion.run.json");

test("Worlds in Motion projectile station consumes the complete recorded Physics trajectory", () => {
  assert.equal(projectile.modelId, "kinematics.constant-acceleration-projectile");
  assert.equal(projectile.samples.length, projectile.completedSteps + 1);
  assert.deepEqual(projectile.finalState, projectile.samples.at(-1));
  assert.equal(projectile.definition.coordinateFrame, "world, Z-up");
});

test("Worlds in Motion terrain station receives a complete base/edited height field", () => {
  const expected = terrain.definition.width * terrain.definition.height;
  assert.equal(terrain.modelId, "geology.terrain-height-field-2d");
  assert.equal(terrain.samples.baseElevations.length, expected);
  assert.equal(terrain.samples.editedElevations.length, expected);
  assert.equal(terrain.editSummary.changedSampleCount, 25);
});

test("Worlds in Motion acoustic station preserves the recorded propagation observation", () => {
  assert.equal(acoustics.modelId, "acoustics.free-field-point-source-observation");
  assert.equal(acoustics.observation.distanceMeters, 5);
  assert.ok(Math.abs(
    acoustics.observation.propagationDelaySeconds -
    acoustics.observation.distanceMeters / acoustics.definition.speedOfSoundMetersPerSecond
  ) < 1e-12);
  assert.equal(acoustics.units.receivedLevel, "dB SPL");
});

test("Worlds in Motion power control switches between the two Physics-generated scenarios", () => {
  assert.equal(powerEnabled.modelId, powerIsolated.modelId);
  assert.equal(powerEnabled.observation.isOverloaded, true);
  assert.equal(powerEnabled.observation.demandWatts, 1800);
  assert.equal(powerEnabled.definition.generationCapacityWatts, 1500);
  assert.equal(powerIsolated.observation.isOverloaded, false);
  assert.equal(powerIsolated.observation.demandWatts, 600);
  assert.equal(powerIsolated.observation.remainingCapacityWatts, 900);
  assert.equal(powerIsolated.observation.loads.find(load => load.id === "workshop-heater").isEnabled, false);
});

test("Worlds in Motion particulate station preserves source identity and closed-domain mass", () => {
  assert.equal(particulate.modelId, "physics.airborne-particulate.source-accumulation-and-closed-advection-2d");
  assert.equal(particulate.status, "computed-from-physics-model");
  assert.equal(particulate.samples.length, 3);
  assert.equal(particulate.definition.grid.width, 2);
  assert.equal(particulate.definition.grid.height, 1);
  assert.equal(particulate.samples[1].totalAirborneMassKilograms, 1);
  assert.equal(particulate.samples[2].totalAirborneMassKilograms, 1);
  assert.equal(particulate.result.cumulativeEmittedMassKilograms, 1);
  assert.ok(Math.abs(particulate.result.massBalanceResidualKilograms) <= 1e-12);
  assert.ok(particulate.provenance.sourceRevision.length > 0);
});

test("Worlds in Motion contact station matches the canonical deterministic CPU reference record", () => {
  const canonical = JSON.parse(readFileSync(new URL("../../docs/records/cpu-world-coupled-friction-reference.json", import.meta.url), "utf8"));
  const contact = read("cpu-world-coupled-friction-reference.json");
  assert.deepEqual(contact, canonical);
  assert.equal(contact.model.modelId, "coupled-sphere-world-v1");
  assert.equal(contact.scenarios.length, 3);
  assert.deepEqual(contact.scenarios.map(s => s.contactResponses[0].frictionRegime), ["Static", "Dynamic", "Static"]);
  for (const scenario of contact.scenarios) {
    assert.equal(scenario.inputBodies.length, 2);
    assert.equal(scenario.outputBodies.length, 2);
    assert.equal(scenario.diagnostics.resolvedContactCount, 1);
    assert.ok(Math.hypot(...Object.values(scenario.diagnostics.momentumResidualKilogramMetresPerSecond)) <= 1e-12);
    assert.equal(scenario.contacts[0].normalForceNewtons, null);
    assert.ok(scenario.limitations.includes("NoSimultaneousMultiContactSolver"));
  }
  assert.equal(contact.material.evidenceStatus, "Illustrative");
});


test("Worlds in Motion combustion station exposes source-generated conduction, ignition, and bounded reaction evidence", () => {
  assert.equal(combustion.modelId, "combustion.coupled-surface-conduction-and-oxygen-limited-reaction");
  assert.equal(combustion.status, "computed-from-physics-model");
  assert.equal(combustion.provenance.sourceRevision.length, 40);
  assert.equal(combustion.result.thermalTransport.transfers.length, 1);
  const cells = Object.fromEntries(combustion.result.combustion.cells.map(cell => [cell.cellId, cell]));
  assert.ok(cells["receiving-cell"].initialTemperatureKelvin >= 305);
  assert.ok(cells["receiving-cell"].fuelConsumedKilograms > 0);
  assert.equal(cells["hot-source"].fuelConsumedKilograms, 0);
  assert.ok(Math.abs(combustion.accounting.fuelResidualKilograms) <= 1e-12);
  assert.ok(Math.abs(combustion.accounting.oxygenResidualKilograms) <= 1e-12);
  assert.ok(Math.abs(combustion.accounting.heatResidualJoules) <= 1e-9);
  assert.ok(Math.abs(combustion.accounting.conductionResidualJoules) <= 1e-9);
  assert.ok(combustion.assumptions.some(value => value.toLowerCase().includes("illustrative")));
  assert.ok(combustion.limitations.some(value => value.toLowerCase().includes("not a calibrated")));
});
