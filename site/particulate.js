const $ = (selector) => document.querySelector(selector);
const number = (value, digits=4) => Number(value).toFixed(digits).replace(/(\.\d*?)0+$/,"$1").replace(/\.$/,"");
const setText = (selector, value) => { $(selector).textContent = String(value); };
let record;
let stageIndex = 0;

function renderStage() {
  const sample = record.samples[stageIndex];
  const concentrations = sample.concentrationsKilogramsPerCubicMeter;
  const max = Math.max(0.5, ...concentrations);
  $("#field-grid").innerHTML = concentrations.map((value, index) => {
    const fill = Math.max(0, Math.min(100, value / max * 100));
    return `<div class="field-cell" style="--fill:${fill}%"><span>CELL 0${index}</span><strong>${number(value)}</strong><small>kg/m³</small></div>`;
  }).join("");
  setText("#field-time", `T = ${number(sample.elapsedTimeSeconds, 2)} s · TICK ${sample.tick}`);
  setText("#stage-count", `${stageIndex + 1} / ${record.samples.length}`);
  setText("#airborne-mass", `${number(sample.totalAirborneMassKilograms, 6)} kg`);
  const emitted = sample.cumulativeEmittedMassKilograms ?? sample.emittedMassKilograms ?? 0;
  setText("#emitted-mass", `${number(emitted, 6)} kg`);
  setText("#mass-residual", `${number(record.result.expectedEmittedMassKilograms - sample.totalAirborneMassKilograms, 8)} kg`);
  setText("#courant-value", number(record.result.courantFraction, 6));
  const annotation = stageIndex === 0
    ? "NO SOURCE · NO MASS · INITIAL CONDITION"
    : stageIndex === 1
      ? "SOURCE → CELL 00 · +1.000 kg"
      : "CELL 00 → CELL 01 · 0.0625 kg/m³ TRANSFERRED";
  setText("#transfer-annotation", annotation);
  const descriptions = [
    "The immutable field begins at tick zero. Both cells contain zero kg/m³; no source has yet emitted mass.",
    "The identified source adds 1 kg to cell 00 over 0.25 s. Its 2 m³ control volume now contains 0.5 kg/m³. The second cell remains empty.",
    "The independent 1 m/s medium-velocity observation moves mass across the internal face. The concentration changes, but the closed-domain airborne mass remains exactly 1 kg."
  ];
  setText("#stage-description", descriptions[stageIndex]);
  $("#stage-range").value = String(stageIndex);
  $("#previous-stage").disabled = stageIndex === 0;
  $("#next-stage").disabled = stageIndex === record.samples.length - 1;
}

function loadRecord(data) {
  if (data.modelId !== "physics.airborne-particulate.source-accumulation-and-closed-advection-2d" ||
      data.status !== "computed-from-physics-model" ||
      !Array.isArray(data.samples) || data.samples.length !== 3 ||
      !data.provenance?.sourceRevision) {
    throw new Error("The run record does not match the expected Physics evidence contract.");
  }
  record = data;
  setText("#record-status", "SOURCE-GENERATED · MODEL V1");
  setText("#model-id", data.modelId);
  setText("#model-version", data.modelVersion);
  setText("#field-identity", `${data.definition.fieldId} / ${data.definition.coordinateFrameId}`);
  setText("#source-revision", data.definition.sourceRevision);
  setText("#velocity-revision", data.definition.mediumVelocity.sourceRevision);
  setText("#physics-revision", data.provenance.sourceRevision);
  $("#stage-range").disabled = false;
  $("#previous-stage").disabled = false;
  $("#next-stage").disabled = false;
  renderStage();
}

async function main() {
  try {
    const response = await fetch("./data/airborne-particulate-2d.run.json", {cache:"no-store"});
    if (!response.ok) throw new Error(`HTTP ${response.status}`);
    loadRecord(await response.json());
    $("#stage-range").addEventListener("input", event => {
      stageIndex = Number(event.target.value);
      renderStage();
    });
    $("#previous-stage").addEventListener("click", () => {
      stageIndex = Math.max(0, stageIndex - 1);
      renderStage();
    });
    $("#next-stage").addEventListener("click", () => {
      stageIndex = Math.min(record.samples.length - 1, stageIndex + 1);
      renderStage();
    });
  } catch (error) {
    console.error("Unable to load source-generated particulate evidence.", error);
    $("#load-error").hidden = false;
    setText("#record-status", "EVIDENCE UNAVAILABLE");
  }
}

main();
