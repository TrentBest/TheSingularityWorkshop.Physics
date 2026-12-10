import {
  arrivalBeats,
  arrivalBeatIndexAt,
  arrivalDurationMs
} from "./cinematic-sequence.js";

const arrival = document.querySelector("#arrival");
const replay = document.querySelector("#replay-arrival");
const skip = document.querySelector("#arrival-skip");
const title = document.querySelector("#arrival-title");
const caption = document.querySelector("#arrival-caption");
const label = document.querySelector("#arrival-label");
const counter = document.querySelector("#arrival-counter");
const progress = document.querySelector("#arrival-progress");
const progressTrack = document.querySelector(".arrival-progress");

if (arrival && replay && skip && title && caption && label && counter && progress && progressTrack) {
  const seenKey = "physics-observatory-arrival-seen";
  let timer = null;

  function markSeen() {
    try {
      window.sessionStorage.setItem(seenKey, "1");
    } catch {
      // The arrival remains fully usable when session storage is unavailable.
    }
  }

  function hasSeen() {
    try {
      return window.sessionStorage.getItem(seenKey) === "1";
    } catch {
      return false;
    }
  }

  function showBeat(index, elapsed) {
    const beat = arrivalBeats[index];
    arrival.dataset.beat = String(index + 1);
    title.textContent = beat.title;
    caption.textContent = beat.caption;
    label.textContent = beat.label;
    counter.textContent = `${String(index + 1).padStart(2, "0")} / ${String(arrivalBeats.length).padStart(2, "0")}`;
    const percent = Math.min(100, Math.max(0, (elapsed / arrivalDurationMs) * 100));
    progress.style.width = `${percent}%`;
    progressTrack.setAttribute("aria-valuenow", String(Math.round(percent)));
  }

  function finish() {
    if (timer !== null) {
      window.clearInterval(timer);
      timer = null;
    }
    markSeen();
    arrival.hidden = true;
    replay.focus({ preventScroll: true });
  }

  function play() {
    if (timer !== null) window.clearInterval(timer);
    arrival.hidden = false;
    const reducedMotion = window.matchMedia?.("(prefers-reduced-motion: reduce)").matches ?? false;
    skip.textContent = reducedMotion ? "Enter Observatory →" : "Skip / Explore now →";
    showBeat(0, 0);
    skip.focus({ preventScroll: true });

    if (reducedMotion) {
      // Keep the opening available as a still, user-dismissed title card.
      return;
    }

    const startedAt = window.performance.now();
    timer = window.setInterval(() => {
      const elapsed = window.performance.now() - startedAt;
      if (elapsed >= arrivalDurationMs) {
        finish();
        return;
      }
      showBeat(arrivalBeatIndexAt(elapsed), elapsed);
    }, 100);
  }

  skip.addEventListener("click", finish);
  replay.addEventListener("click", play);

  const isLandingRoute = !window.location.hash || window.location.hash === "#/home";
  if (!hasSeen() && isLandingRoute) play();
}
