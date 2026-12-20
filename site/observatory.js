import { advanceObserver, observerZoneIndex } from "./observatory-world.js";

const world = document.querySelector("#walk-world");
const locationLabel = document.querySelector("#walk-location");
const pauseButton = document.querySelector("#walk-pause");
const pauseOverlay = document.querySelector("#walk-paused");
const resumeButton = document.querySelector("#walk-resume");
const dialog = document.querySelector("#station-dialog");
const dialogTitle = document.querySelector("#station-title");
const dialogKicker = document.querySelector("#station-kicker");
const dialogDescription = document.querySelector("#station-description");
const dialogEvidence = document.querySelector("#station-evidence");
const dialogLink = document.querySelector("#station-link");
const closeButton = document.querySelector("#station-close");

const exhibits = Object.freeze({
  motion: {
    kicker: "01 / MECHANICS · SOURCE-GENERATED EXPERIMENT",
    title: "Motion chamber",
    description: "Follow a vertical launch through a fixed logical clock. Position, velocity, acceleration, event markers, and the inspector all select the same recorded sample.",
    evidence: "Physics generates the run record from its constant-acceleration projectile API. This is ideal point motion: no drag, combustion, barrel mechanics, recoil, collision response, or browser-side solver.",
    href: "./cannon.html",
    link: "Enter the vertical cannon experiment ↗"
  },
  geology: {
    kicker: "02 / GEOLOGY · REVISION-BOUND OBSERVATION",
    title: "Deep-time core",
    description: "Trace a geological voxel from point observation through bounded column inspection, versioned revision/history interchange, and deterministic before/after comparison. The Revision Observatory opens a test-backed change map with coverage uncertainty kept separate.",
    evidence: "Physics now preserves geological provenance and optional complete-coverage metadata in geology-specific revision and root-to-head history interchange formats. Adjacent compatible snapshots can be compared deterministically; sparse state differences do not infer geological causes or material properties.",
    href: "./revision-observatory.html",
    link: "Enter the Revision Observatory ↗"
  },
  waves: {
    kicker: "03 / ACOUSTICS · ANALYTICAL OBSERVATION",
    title: "Wave gallery",
    description: "Follow a declared source-to-listener path through a bounded acoustic model. Distance, propagation delay, direction, and estimated received level remain tied to the declared environment.",
    evidence: "The current evidence is propagation metadata from Physics APIs, not synthesized audio. Complex room acoustics, absorption, occlusion, spectrum, and Doppler remain outside this bounded exhibit.",
    href: "https://github.com/TrentBest/TheSingularityWorkshop.Physics/blob/development/docs/ACOUSTIC_WORLD_MODEL.md",
    link: "Inspect the acoustic world model ↗"
  },
  energy: {
    kicker: "04 / ELECTRICITY · TWO SOURCE-GENERATED SCENARIOS",
    title: "Power station",
    description: "Compare the workshop electrical bus with all declared resistive loads enabled and with the heater isolated. Trace per-load current and power into aggregate demand and declared capacity.",
    evidence: "The model performs bounded resistive-load accounting. An overload is a capacity comparison—not a prediction of voltage collapse, breaker operation, or a real facility's behavior.",
    href: "./power.html",
    link: "Operate the power systems exhibit ↗"
  },
  materials: {
    kicker: "05 / MATERIALS · CONDITION-QUALIFIED EVIDENCE",
    title: "Specimen vault",
    description: "Inspect versioned material identity, property records, declared conditions, uncertainty, and provenance. The instrument distinguishes known values from unknown properties rather than filling gaps with zeros.",
    evidence: "The current Pages specimen is fictional and illustrative. It is not an engineering material specification, and its demonstration index is not a physical property.",
    href: "./index.html#/experience/materials",
    link: "Open the material evidence instrument ↗"
  },
  radiation: {
    kicker: "06 / RADIATION · SOURCE-GENERATED ENERGY OBSERVATION",
    title: "Radiant chamber",
    description: "Follow an already-resolved gray irradiance observation to an identified receiving surface. A condition-qualified material absorptance interval determines the bounded absorbed-power result.",
    evidence: "Physics generates the immutable observation and preserves source/material provenance and uncertainty. The fixture is illustrative; source geometry, spectra, reflection, transmission, and thermal-state updates are not calculated.",
    href: "./radiation.html",
    link: "Inspect gray surface absorption ↗"
  }
});

const pressed = new Set();
const camera = { x: 0, distance: 0 };
let paused = false;
let previousFrame = 0;
let lastZone = "";
let lastStationButton = null;

const keyDirections = new Map([
  ["KeyW", "forward"], ["ArrowUp", "forward"],
  ["KeyS", "back"], ["ArrowDown", "back"],
  ["KeyA", "left"], ["ArrowLeft", "left"],
  ["KeyD", "right"], ["ArrowRight", "right"]
]);

function setPaused(value) {
  paused = value;
  pauseOverlay.hidden = !paused;
  pauseButton.textContent = paused ? "Resume walk" : "Pause walk";
  pressed.clear();
  if (paused) resumeButton.focus({ preventScroll: true });
}

function openExhibit(id) {
  const exhibit = exhibits[id];
  if (!exhibit) return;
  lastStationButton = Array.from(document.querySelectorAll("[data-station]")).find(button => button.dataset.station === id) ?? null;
  dialogKicker.textContent = exhibit.kicker;
  dialogTitle.textContent = exhibit.title;
  dialogDescription.textContent = exhibit.description;
  dialogEvidence.textContent = exhibit.evidence;
  dialogLink.href = exhibit.href;
  dialogLink.textContent = exhibit.link;
  if (!dialog.open) dialog.showModal();
  closeButton.focus({ preventScroll: true });
}

function updateWorld() {
  world.style.setProperty("--camera-x", `${-camera.x}px`);
  world.style.setProperty("--camera-z", `${camera.distance}px`);
}

function updateLocation() {
  const labels = [
    "ZONE 00 · MOTION CHAMBER",
    "ZONE 01 · DEEP-TIME APPROACH",
    "ZONE 02 · WAVE GALLERY",
    "ZONE 03 · POWER SYSTEMS",
    "ZONE 04 · SPECIMEN VAULT",
    "ZONE 05 · RADIANT CHAMBER"
  ];
  const label = labels[observerZoneIndex(camera.distance)];
  if (label !== lastZone) {
    locationLabel.textContent = label;
    lastZone = label;
  }
}

function frame(timestamp) {
  const delta = previousFrame === 0 ? 0 : Math.min(0.05, (timestamp - previousFrame) / 1000);
  previousFrame = timestamp;

  if (!paused && !dialog.open && !document.hidden && delta > 0) {
    const forward = Number(pressed.has("forward")) - Number(pressed.has("back"));
    const lateral = Number(pressed.has("right")) - Number(pressed.has("left"));
    if (forward !== 0 || lateral !== 0) {
      const next = advanceObserver(camera, { forward, lateral }, delta);
      camera.x = next.x;
      camera.distance = next.distance;
      updateWorld();
      updateLocation();
    }
  }
  requestAnimationFrame(frame);
}

document.addEventListener("keydown", event => {
  if (dialog.open) return;
  if (event.key === "Escape") {
    event.preventDefault();
    setPaused(!paused);
    return;
  }
  const direction = keyDirections.get(event.code);
  if (direction) {
    event.preventDefault();
    if (!paused) pressed.add(direction);
  }
});

document.addEventListener("keyup", event => {
  const direction = keyDirections.get(event.code);
  if (direction) pressed.delete(direction);
});

window.addEventListener("blur", () => pressed.clear());
pauseButton.addEventListener("click", () => setPaused(!paused));
resumeButton.addEventListener("click", () => setPaused(false));
closeButton.addEventListener("click", () => dialog.close());

document.querySelectorAll("[data-station]").forEach(button => {
  button.addEventListener("click", () => openExhibit(button.dataset.station));
});

document.querySelectorAll("[data-move]").forEach(button => {
  const direction = button.dataset.move;
  button.addEventListener("pointerdown", event => {
    event.preventDefault();
    if (!paused) pressed.add(direction);
    button.setPointerCapture?.(event.pointerId);
  });
  for (const eventName of ["pointerup", "pointercancel", "lostpointercapture"]) {
    button.addEventListener(eventName, () => pressed.delete(direction));
  }
});

dialog.addEventListener("close", () => {
  lastStationButton?.focus({ preventScroll: true });
});

updateWorld();
requestAnimationFrame(frame);
