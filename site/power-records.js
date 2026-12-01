const MODEL_ID = "electricity.ideal-fixed-voltage-resistive-dc-grid";
const EXPECTED_LOADS = ["lighting", "workshop-heater"];

function requireCondition(condition, message) {
  if (!condition) throw new Error(message);
}

function requireFinite(value, label) {
  requireCondition(typeof value === "number" && Number.isFinite(value), `Invalid finite number: ${label}`);
}

export function validateElectricalGridRecord(record, expectedScenarioId) {
  requireCondition(record && typeof record === "object" && !Array.isArray(record), "Run record must be an object.");
  requireCondition(record.schemaVersion === 1, "Unsupported electrical-grid run-record schema.");
  requireCondition(record.modelId === MODEL_ID, "Unexpected electrical-grid model identity.");
  requireCondition(record.modelVersion === 1, "Unsupported electrical-grid model version.");
  requireCondition(record.status === "computed-from-physics-model", "Run record is not marked as Physics-generated.");
  requireCondition(record.scenarioId === expectedScenarioId, `Unexpected scenario identity: ${expectedScenarioId}`);
  requireCondition(record.units?.voltage === "V DC" && record.units?.resistance === "ohm" &&
    record.units?.current === "A" && record.units?.power === "W", "Run record units do not match the declared contract.");
  requireFinite(record.definition?.busVoltageVolts, "definition.busVoltageVolts");
  requireFinite(record.definition?.generationCapacityWatts, "definition.generationCapacityWatts");
  requireCondition(record.definition.busVoltageVolts > 0 && record.definition.generationCapacityWatts > 0,
    "Bus voltage and generation capacity must be positive.");
  const observation = record.observation;
  requireCondition(observation && typeof observation === "object", "Run record has no observation.");
  for (const field of ["demandWatts", "totalCurrentAmperes", "remainingCapacityWatts"]) {
    requireFinite(observation[field], `observation.${field}`);
  }
  requireCondition(typeof observation.isOverloaded === "boolean", "Overload observation must be boolean.");
  requireCondition(Array.isArray(observation.loads) && observation.loads.length === EXPECTED_LOADS.length,
    "Run record must contain exactly the declared load set.");
  for (let index = 0; index < EXPECTED_LOADS.length; index++) {
    const load = observation.loads[index];
    requireCondition(load?.id === EXPECTED_LOADS[index], `Unexpected load identity at index ${index}.`);
    requireCondition(typeof load.isEnabled === "boolean", `Load state must be boolean: ${load.id}`);
    for (const field of ["resistanceOhms", "currentAmperes", "powerWatts"]) {
      requireFinite(load[field], `loads.${load.id}.${field}`);
    }
    requireCondition(load.resistanceOhms > 0 && load.currentAmperes >= 0 && load.powerWatts >= 0,
      `Invalid physical-domain value for load: ${load.id}`);
  }
  requireCondition(Array.isArray(record.limitations) && record.limitations.length > 0 &&
    record.limitations.every(item => typeof item === "string" && item.length > 0),
    "Run record must declare its model limitations.");
  if (expectedScenarioId === "all-loads-enabled") {
    requireCondition(observation.loads.every(load => load.isEnabled), "All-loads scenario must enable every load.");
  } else if (expectedScenarioId === "heater-isolated") {
    requireCondition(observation.loads[0].isEnabled && !observation.loads[1].isEnabled,
      "Heater-isolated scenario must keep lighting enabled and isolate the heater.");
  } else {
    throw new Error(`Unknown electrical-grid scenario: ${expectedScenarioId}`);
  }
  return record;
}

export function validateElectricalGridScenarioPair(records) {
  requireCondition(records && typeof records === "object", "Electrical-grid scenario set is missing.");
  const enabled = validateElectricalGridRecord(records.enabled, "all-loads-enabled");
  const isolated = validateElectricalGridRecord(records.isolated, "heater-isolated");
  requireCondition(enabled.definition.busVoltageVolts === isolated.definition.busVoltageVolts &&
    enabled.definition.generationCapacityWatts === isolated.definition.generationCapacityWatts,
    "Scenario definitions must use the same bus voltage and generation capacity.");
  for (let index = 0; index < EXPECTED_LOADS.length; index++) {
    const left = enabled.observation.loads[index];
    const right = isolated.observation.loads[index];
    requireCondition(left.id === right.id && left.resistanceOhms === right.resistanceOhms,
      `Scenario load definitions differ: ${left.id}`);
  }
  requireCondition(enabled.observation.loads[0].isEnabled === isolated.observation.loads[0].isEnabled,
    "Lighting state must remain unchanged between scenarios.");
  requireCondition(enabled.observation.loads[1].isEnabled && !isolated.observation.loads[1].isEnabled,
    "The scenario pair must differ only by heater isolation.");
  return true;
}
