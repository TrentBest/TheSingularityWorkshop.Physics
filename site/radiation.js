const $ = selector => document.querySelector(selector);
const number = (value, digits = 3) => Number(value).toFixed(digits).replace(/(\.\d*?)0+$/, "$1").replace(/\.$/, "");
const setText = (selector, value) => { $(selector).textContent = String(value); };

function render(record) {
  if (record.modelId !== "physics.radiation.gray-surface-absorption.v1" ||
      record.status !== "computed-from-physics-model" ||
      record.inputs?.material?.absorptance?.status !== "Known" ||
      record.validation?.lowerBoundMatchesAnalyticalExpectation !== true ||
      record.validation?.upperBoundMatchesAnalyticalExpectation !== true ||
      record.sourceRevision === undefined) {
    throw new Error("The observation does not match the expected Physics evidence contract.");
  }
  const input = record.inputs;
  const observation = record.observation;
  const material = input.material.absorptance;
  setText("#record-status", "SOURCE-GENERATED · MODEL V1");
  setText("#source-name", input.source.id);
  setText("#source-revision", input.source.revision);
  setText("#surface-name", input.surface.id);
  setText("#material-name", input.material.id);
  setText("#irradiance", number(input.incidentIrradianceWattsPerSquareMeter, 1) + " W/m²");
  setText("#area", number(input.surface.areaSquareMeters, 2) + " m²");
  setText("#incident-power", number(observation.incidentPowerWatts, 2) + " W");
  setText("#absorptance", number(material.minimum, 2) + "–" + number(material.maximum, 2));
  setText("#absorbed-range-value", number(observation.minimumAbsorbedPowerWatts, 2) + "–" + number(observation.maximumAbsorbedPowerWatts, 2) + " W");
  $("#range-fill").style.width = Math.max(0, Math.min(100, material.maximum * 100)) + "%";
  setText("#range-explanation", "The Physics model preserves the sourced absorptance interval [" + material.minimum + ", " + material.maximum + "] and returns the corresponding absorbed-power interval.");
  setText("#model-id", record.modelId);
  setText("#physics-revision", record.sourceRevision);
  setText("#source-evidence", materialLabel(input.source.provenance));
  setText("#property-id", material.propertyId);
  setText("#material-evidence", materialLabel(material.provenance));
  setText("#uncertainty", material.uncertainty + " " + material.unit);
  setText("#conditions", material.conditions.phase + " · " + material.conditions.temperatureKelvin + " K · " + material.conditions.method);
  setText("#logical-tick", input.logicalTick);
}
function materialLabel(value) { return value.evidenceClass + " · " + value.sourceReference; }

async function main() {
  try {
    const response = await fetch("./data/gray-surface-absorption.run.json", { cache: "no-store" });
    if (!response.ok) throw new Error("HTTP " + response.status);
    render(await response.json());
  } catch (error) {
    console.error("Unable to load the Physics-generated gray absorption record.", error);
    $("#record-status").textContent = "EVIDENCE UNAVAILABLE";
    $("#load-error").hidden = false;
  }
}
main();
