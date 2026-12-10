export const arrivalBeatDurationMs = 6_000;

export const arrivalBeats = Object.freeze([
  Object.freeze({
    title: "Enter a world governed by causes.",
    caption: "The Physics Observatory opens above a cutaway world: orbital paths overhead, waves at the horizon, and matter, heat, and terrain beneath your feet. This is conceptual artwork—the real instruments are waiting inside.",
    label: "01 / ARRIVAL · THE OBSERVATORY"
  }),
  Object.freeze({
    title: "Everything changes for a reason.",
    caption: "Motion, force, energy, fields, fluids, materials, and geological change are not disconnected effects. Physics makes their assumptions, governing models, units, and state changes explicit.",
    label: "02 / PURPOSE · PHYSICAL CAUSES"
  }),
  Object.freeze({
    title: "A universe of domains. One Workshop.",
    caption: "Mechanics, geology, hydrodynamics, acoustics, thermodynamics, and electrical systems retain their own physical authority. FSM_API coordinates state; Physics computes; Renderer and Visualize present; StoryBuilder connects the journey.",
    label: "03 / COMPOSITION · DISTINCT AUTHORITIES"
  }),
  Object.freeze({
    title: "The spectacle must survive inspection.",
    caption: "Follow a deterministic experiment from its declared inputs to recorded observations, or inspect a geological revision down to material identity and formation provenance. Unknown is not empty. A picture is not proof.",
    label: "04 / PROOF · INSPECTABLE EVIDENCE"
  }),
  Object.freeze({
    title: "Step inside. Choose what to investigate.",
    caption: "Enter the atlas, descend into an experiment, move through the evidence, and trace every conclusion to its model, source, and tests. The observatory is yours to explore.",
    label: "05 / HANDOFF · THE RABBIT HOLE"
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
