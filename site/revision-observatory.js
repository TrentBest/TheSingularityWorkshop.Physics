const rail = document.querySelector("#voxel-rail");
const kindLabel = document.querySelector("#selection-kind");
const title = document.querySelector("#selection-title");
const address = document.querySelector("#selection-address");
const sourceDetail = document.querySelector("#source-detail");
const resultDetail = document.querySelector("#result-detail");
const note = document.querySelector("#inspection-note");
const coverage = document.querySelector("#coverage-comparison");
const modeButtons = [...document.querySelectorAll("[data-mode]")];
let fixture;
let selected = 0;
let mode = "delta";
const notes = {
  Added: "This address is unoccupied in the source snapshot and occupied in the result snapshot.",
  Removed: "This address is occupied in the source snapshot and absent from the result snapshot. Absence is not a global claim of empty space.",
  MaterialChanged: "The occupied address remains, but its caller-defined material identity changes.",
  ProvenanceChanged: "The material identity remains, while the layer or formation-event provenance changes."
};
function detailMarkup(sample) {
  if (!sample) return '<div class="detail-value">UNOBSERVED / ABSENT</div>';
  return '<div class="detail-value">Material ID <strong>' + sample.materialId + '</strong><br><span>Layer</span> ' + sample.layerId + '<br><span>Formation event</span> ' + sample.formationEventId + '</div>';
}
function visibleState(change) {
  if (mode === "source") return change.source ? "MATERIAL " + change.source.materialId : "ABSENT";
  if (mode === "result") return change.result ? "MATERIAL " + change.result.materialId : "ABSENT";
  return change.kind.replace("Changed", " changed").toUpperCase();
}
function renderSelection() {
  const change = fixture.changes[selected];
  kindLabel.textContent = mode === "delta" ? change.kind.replace("Changed", " changed").toUpperCase() : mode.toUpperCase() + " SNAPSHOT";
  title.textContent = "Voxel (" + change.voxel.join(", ") + ")";
  address.textContent = "X " + change.voxel[0] + " · Y " + change.voxel[1] + " · Z " + change.voxel[2];
  sourceDetail.innerHTML = detailMarkup(change.source);
  resultDetail.innerHTML = detailMarkup(change.result);
  note.textContent = mode === "delta" ? notes[change.kind] : mode === "source" ? "This is the state recorded by the earlier immutable revision." : "This is the state recorded by the later immutable revision.";
  rail.querySelectorAll("[data-index]").forEach(button => button.setAttribute("aria-pressed", String(Number(button.dataset.index) === selected)));
}
function renderRail() {
  rail.replaceChildren();
  fixture.changes.forEach((change, index) => {
    const button = document.createElement("button");
    button.type = "button";
    button.className = "voxel-cell " + (mode === "delta" ? change.kind.toLowerCase().replace("changed", "") : (mode === "source" ? change.source : change.result) ? "occupied" : "empty");
    button.dataset.index = String(index);
    button.setAttribute("aria-pressed", String(index === selected));
    const x = document.createElement("strong");
    x.textContent = "X = " + change.voxel[0];
    const state = document.createElement("small");
    state.textContent = visibleState(change);
    button.append(x, state);
    button.addEventListener("click", () => { selected = index; renderSelection(); });
    rail.append(button);
  });
  renderSelection();
}
function renderCoverage() {
  const entries = [["SOURCE · revision.source", fixture.sourceCoverage], ["RESULT · revision.result", fixture.resultCoverage]];
  coverage.replaceChildren();
  for (const [label, bounds] of entries) {
    const row = document.createElement("div");
    row.className = "coverage-row";
    const heading = document.createElement("strong");
    heading.textContent = label;
    const cells = document.createElement("div");
    cells.className = "coverage-cells";
    const min = bounds.minimumInclusive[0];
    const max = bounds.maximumInclusive[0];
    for (let x = -2; x <= 2; x++) {
      const cell = document.createElement("i");
      if (x < min || x > max) cell.className = "outside";
      cell.title = "X index " + x + ": " + (x >= min && x <= max ? "inside coverage" : "outside coverage");
      cells.append(cell);
    }
    const range = document.createElement("div");
    range.className = "detail-value";
    range.textContent = "X [" + min + ", " + max + "] · Y [" + bounds.minimumInclusive[1] + ", " + bounds.maximumInclusive[1] + "] · Z [" + bounds.minimumInclusive[2] + ", " + bounds.maximumInclusive[2] + "]";
    row.append(heading, cells, range);
    coverage.append(row);
  }
}
function setMode(nextMode) {
  mode = nextMode;
  modeButtons.forEach(button => {
    const active = button.dataset.mode === mode;
    button.setAttribute("aria-pressed", String(active));
    button.classList.toggle("primary", active);
  });
  renderRail();
}
modeButtons.forEach(button => button.addEventListener("click", () => setMode(button.dataset.mode)));
async function start() {
  try {
    const response = await fetch("./data/geological-revision-diff.fixture.json");
    if (!response.ok) throw new Error("Fixture request failed: " + response.status);
    fixture = await response.json();
    if (fixture.fixtureKind !== "source-generated-physics-revision-diff" || fixture.changes.length !== 4) throw new Error("Revision fixture does not match the expected evidence contract.");
    renderCoverage();
    setMode("delta");
  } catch (error) {
    rail.textContent = "Revision evidence is unavailable. Open the linked Physics tests for the authoritative contract.";
    note.textContent = error instanceof Error ? error.message : "Unable to load revision fixture.";
  }
}
start();
