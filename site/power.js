import { validateElectricalGridScenarioPair } from "./power-records.js";

const paths = {
  enabled: "./data/electrical-grid-all-loads-enabled.run.json",
  isolated: "./data/electrical-grid-heater-isolated.run.json"
};
const scenarioHost = document.querySelector("#scenario");
const loadsHost = document.querySelector("#loads");
const evidenceHost = document.querySelector("#evidence");
const buttons = { enabled: document.querySelector("#normal"), isolated: document.querySelector("#shed") };
let records = {};
let selected = "enabled";

const number = (value, digits = 0) => Number(Number(value).toFixed(digits)).toString();
const watts = value => `${number(value)} W`;
const amps = value => `${number(value)} A`;
const escapeHtml = value => String(value).replace(/[&<>"']/g, character => ({
  "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
})[character]);

function render() {
  const record = records[selected];
  if (!record) return;
  const observation = record.observation;
  buttons.enabled.setAttribute("aria-pressed", String(selected === "enabled"));
  buttons.isolated.setAttribute("aria-pressed", String(selected === "isolated"));
  buttons.enabled.classList.toggle("primary", selected === "enabled");
  buttons.isolated.classList.toggle("primary", selected === "isolated");
  const overloaded = observation.isOverloaded;
  scenarioHost.innerHTML = `
    <div class="stats">
      <div class="stat"><span>Bus voltage</span><strong>${number(record.definition.busVoltageVolts)} V</strong></div>
      <div class="stat"><span>Total demand</span><strong>${watts(observation.demandWatts)}</strong></div>
      <div class="stat"><span>Bus current</span><strong>${amps(observation.totalCurrentAmperes)}</strong></div>
      <div class="stat"><span>Capacity remaining</span><strong>${watts(observation.remainingCapacityWatts)}</strong></div>
    </div>
    <p class="notice">${overloaded ? "Demand exceeds declared generation capacity by " + watts(-observation.remainingCapacityWatts) + "." : "Demand is within declared generation capacity, with " + watts(observation.remainingCapacityWatts) + " remaining."} This is the recorded Physics capacity comparison.</p>`;
  loadsHost.innerHTML = `
    <table class="data-table"><thead><tr><th>Load</th><th>State</th><th>Current</th><th>Power</th></tr></thead><tbody>
    ${observation.loads.map(load => `<tr><td>${load.id === "workshop-heater" ? "Workshop heater" : "Lighting bank"}</td><td>${load.isEnabled ? "ON" : "OFF"}</td><td>${amps(load.currentAmperes)}</td><td>${watts(load.powerWatts)}</td></tr>`).join("")}
    </tbody></table>`;
  evidenceHost.innerHTML = `
    <table class="data-table">
      <tr><td>Model</td><td>${escapeHtml(record.modelId)}</td></tr>
      <tr><td>Version</td><td>${record.modelVersion}</td></tr>
      <tr><td>Schema</td><td>${record.schemaVersion}</td></tr>
      <tr><td>Scenario</td><td>${escapeHtml(record.scenarioId)}</td></tr>
      <tr><td>Generation capacity</td><td>${watts(record.definition.generationCapacityWatts)}</td></tr>
      <tr><td>Capacity exceeded</td><td>${String(overloaded)}</td></tr>
    </table>
    <p class="muted">${record.limitations.map(escapeHtml).join(" ")}</p>`;
}
for (const [key, button] of Object.entries(buttons)) {
  button.addEventListener("click", () => { selected = key; render(); });
}

async function start() {
  try {
    const entries = await Promise.all(Object.entries(paths).map(async ([key, path]) => {
      const response = await fetch(path);
      if (!response.ok) throw new Error(`Run record request failed (${response.status}): ${path}`);
      return [key, await response.json()];
    }));
    const candidateRecords = Object.fromEntries(entries);
    validateElectricalGridScenarioPair(candidateRecords);
    records = candidateRecords;
    render();
  } catch (error) {
    scenarioHost.innerHTML = `<p class="notice">Physics evidence unavailable. No substitute measurements will be fabricated. ${escapeHtml(error.message)}</p>`;
    loadsHost.replaceChildren();
    evidenceHost.replaceChildren();
  }
}
start();
