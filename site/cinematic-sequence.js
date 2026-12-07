export const arrivalBeatDurationMs = 5_000;

export const arrivalBeats = Object.freeze([
  Object.freeze({
    title: "Welcome to the Physics Observatory",
    caption: "Enter a laboratory devoted to the causes behind motion, energy, matter, and change.",
    label: "01 / ARRIVAL · PHYSICS OBSERVATORY"
  }),
  Object.freeze({
    title: "Make physical causes inspectable",
    caption: "Physics owns the models, assumptions, units, deterministic state changes, and numerical evidence—not just the image of an outcome.",
    label: "02 / PURPOSE · DOMAIN AUTHORITY"
  }),
  Object.freeze({
    title: "One Workshop. Distinct authorities.",
    caption: "FSM_API coordinates stateful work. Physics computes physical outcomes. Visualize and Renderer present observations. Experiences gives people a place to explore.",
    label: "03 / COMPOSITION · WORKSHOP ARCHITECTURE"
  }),
  Object.freeze({
    title: "Proof is a recorded state—not a painted effect.",
    caption: "The vertical-cannon experience is generated from the Physics projectile experiment: 17 recorded samples, a measured apex, and a return to launch height.",
    label: "04 / PROOF · SOURCE-GENERATED EXPERIMENT"
  }),
  Object.freeze({
    title: "The instruments are yours.",
    caption: "Explore the atlas, inspect recorded states, compare evidence, and follow each result back to its model and tests.",
    label: "05 / HANDOFF · EXPLORE"
  })
]);

export const arrivalDurationMs = arrivalBeatDurationMs * arrivalBeats.length;

export function arrivalBeatIndexAt(elapsedMilliseconds) {
  if (!Number.isFinite(elapsedMilliseconds) || elapsedMilliseconds < 0) {
    throw new RangeError("Arrival elapsed time must be finite and non-negative.");
  }

  return Math.min(
    arrivalBeats.length - 1,
    Math.floor(elapsedMilliseconds / arrivalBeatDurationMs)
  );
}
