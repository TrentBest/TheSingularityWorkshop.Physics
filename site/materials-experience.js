const view = document.querySelector("#view");
const route = "#/experience/materials";
let profile = null;
let errorMessage = null;
let selected = 0;

const escapeHtml = value => String(value ?? "").replace(/[&<>"']/g, c => ({
  "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
})[c]);

function describeConditions(conditions) {
  const parts = [];
  if (conditions.temperatureKelvin !== null) parts.push("Temperature: " + conditions.temperatureKelvin + " K");
  if (conditions.pressurePascals !== null) parts.push("Pressure: " + conditions.pressurePascals + " Pa");
  ["phase", "composition", "method", "notes"].forEach(key => {
    if (conditions[key]) parts.push(key + ": " + conditions[key]);
  });
  return parts.length ? parts.join(" · ") : "No additional conditions declared";
}

function render() {
  if (location.hash !== route) return;
  if (!profile) {
    view.innerHTML = '<div data-materials-screen="true" class="panel"><div class="kicker">Material evidence instrument</div><h2>Profile unavailable</h2><p class="muted">' + escapeHtml(errorMessage || "The checked-in profile could not be loaded.") + '</p><p class="notice">No material values will be invented to fill a missing profile.</p><a class="button" href="#/home">← Return to atlas</a></div>';
    view.dataset.materialsRendered = "true";
    return;
  }

  const fact = profile.facts[selected] || profile.facts[0];
  const known = fact.status === "Known";
  const value = known
    ? (fact.minimumValue === fact.maximumValue ? fact.minimumValue : fact.minimumValue + "–" + fact.maximumValue) + " " + fact.unit
    : fact.status.replace(/([a-z])([A-Z])/g, "$1 $2");
  const choices = profile.facts.map((item, index) =>
    '<button class="material-fact-choice ' + (index === selected ? "is-selected" : "") + '" type="button" data-fact="' + index + '" aria-pressed="' + (index === selected) + '">' +
    '<span class="material-fact-status">' + escapeHtml(item.status) + '</span><strong>' + escapeHtml(item.propertyId) + '</strong>' +
    '<span>' + (item.status === "Known" ? "Illustrative value available" : "No numeric value reported") + '</span></button>'
  ).join("");

  view.innerHTML = `
    <div data-materials-screen="true"><div class="crumb"><a href="#/home">ATLAS</a> / MATERIALS / EVIDENCE INSTRUMENT</div>
    <div class="material-hero"><div><div class="kicker">Experience 03 · Materials / evidence literacy</div><h2>Meet the specimen. Question the evidence.</h2><p>Inspect a versioned material identity and the facts attached to it. This instrument reveals what the profile says—and what it does not say.</p></div><span class="tag">SOURCE-GENERATED PROFILE</span></div>
    <section class="material-warning" aria-label="Fictional illustrative material warning"><span class="material-warning-mark" aria-hidden="true">!</span><div><strong>FICTIONAL SPECIMEN · ILLUSTRATIVE ONLY</strong><p>${escapeHtml(profile.material.displayName)} is not a real material and has no measured engineering performance. Every value shown is a UI-contract demonstration, not material science.</p></div></section>
    <div class="material-layout">
      <section class="panel material-specimen"><div class="kicker">Specimen identity</div><div class="material-orbit" aria-hidden="true"><div class="material-core"><span>Cs</span></div><i></i><b></b></div><h3>${escapeHtml(profile.material.displayName)}</h3><p class="muted">${escapeHtml(profile.material.description)}</p>
        <dl class="material-meta"><div><dt>Material ID</dt><dd>${escapeHtml(profile.material.id)}</dd></div><div><dt>Definition version</dt><dd>${escapeHtml(profile.material.version)}</dd></div><div><dt>Identity kind</dt><dd>${escapeHtml(profile.material.identityKind)}</dd></div><div><dt>Profile</dt><dd>${escapeHtml(profile.profile.id)} · v${escapeHtml(profile.profile.version)}</dd></div><div><dt>Material version</dt><dd>${escapeHtml(profile.profile.materialVersion)}</dd></div></dl>
      </section>
      <section class="panel material-evidence"><div class="section-head"><div><div class="kicker">Property evidence</div><h3>Choose a fact to inspect</h3></div><span class="tag">${profile.facts.length} FACTS</span></div><div class="material-fact-list" role="group" aria-label="Property facts">${choices}</div>
        <div class="material-fact-detail" aria-live="polite"><div class="material-fact-heading"><div><span class="kicker">Selected property</span><h3>${escapeHtml(fact.propertyId)}</h3></div><span class="tag">${escapeHtml(fact.status)}</span></div>
          <div class="material-value ${known ? "illustrative" : "unknown"}"><span>${known ? "Illustrative value" : "Availability state"}</span><strong>${escapeHtml(value)}</strong></div>
          <dl class="material-meta"><div><dt>Declared conditions</dt><dd>${escapeHtml(describeConditions(fact.conditions))}</dd></div><div><dt>Uncertainty</dt><dd>${fact.uncertainty === null ? "Not supplied" : escapeHtml(fact.uncertainty + " " + fact.unit)}</dd></div><div><dt>Evidence class</dt><dd>${escapeHtml(fact.provenance.evidenceClass)}</dd></div><div><dt>Source</dt><dd>${escapeHtml(fact.provenance.sourceId)} · v${escapeHtml(fact.provenance.sourceVersion)}</dd></div><div><dt>Reference</dt><dd>${escapeHtml(fact.provenance.sourceReference)}</dd></div><div><dt>License</dt><dd>${escapeHtml(fact.provenance.licenseId)}</dd></div></dl>
        </div>
      </section>
    </div>
    <section class="panel material-boundary"><div class="kicker">The boundary is part of the science</div><h3>What this profile does not calculate</h3><div class="material-limit-grid">
      <div><strong>No condition matching</strong><p>Declared conditions are displayed as recorded; this viewer does not decide whether they match a requested operating point.</p></div>
      <div><strong>No interpolation or estimation</strong><p>Missing or unknown values remain missing. The viewer never fills gaps with zeros or guessed values.</p></div>
      <div><strong>No material behavior solver</strong><p>No stress, deformation, thermal response, failure, or fabrication performance is inferred from this identity/profile.</p></div>
    </div><p class="notice">ConstructorBots may reference the stable material identity and request explicit capabilities. Its fabrication and operational lifecycle remain outside Physics.</p>
    <div class="toolbar"><a class="button" href="https://github.com/TrentBest/TheSingularityWorkshop.Physics/blob/development/docs/COORDINATION.md">Physics / StoryBuilder coordination ↗</a><a class="button" href="https://github.com/TrentBest/TheSingularityWorkshop.Physics/blob/development/docs/CONSTRUCTORBOTS_PHYSICS_CONSUMER_CONTRACT.md">ConstructorBots consumer contract ↗</a><a class="button" href="./data/ceramosteel.material-profile.json" download>Download profile JSON ↓</a></div></section>
    <div class="toolbar"><a class="button primary" href="#/home">← Return to Observatory</a><a class="button" href="https://github.com/TrentBest/TheSingularityWorkshop.Physics/blob/development/Physics/Materials/MaterialPropertyProfile.cs">Inspect the C# contract ↗</a></div></div>`;
  view.dataset.materialsRendered = "true";
  view.querySelectorAll("[data-fact]").forEach(button => button.addEventListener("click", () => {
    selected = Number(button.dataset.fact);
    render();
  }));
}

async function load() {
  try {
    const response = await fetch("./data/ceramosteel.material-profile.json");
    if (!response.ok) throw new Error("Profile fixture request failed: " + response.status);
    const candidate = await response.json();
    if (candidate.schemaVersion !== "1" || candidate.fixtureKind !== "fictional-illustrative-material-profile"
      || candidate.material?.identityKind !== "Fictional" || candidate.material?.evidenceStatus !== "Illustrative"
      || candidate.profile?.materialId !== candidate.material.id || !Array.isArray(candidate.facts) || !candidate.facts.length)
      throw new Error("The material profile failed its structural checks.");
    profile = candidate;
  } catch (error) { errorMessage = error.message; }
  render();
}

function decorateAtlas() {
  if (location.hash !== "#/home") return;
  const tile = [...view.querySelectorAll(".tile")].find(item => item.textContent.includes("Structure & matter"));
  if (!tile || tile.querySelector(".material-entry")) return;
  const link = document.createElement("a");
  link.className = "material-entry";
  link.href = route;
  link.textContent = "Enter material evidence →";
  tile.append(link);
}

const observer = new MutationObserver(() => {
  decorateAtlas();
  if (location.hash === route && !view.querySelector("[data-materials-screen]")) render();
});
observer.observe(view, { childList: true });
window.addEventListener("hashchange", () => {
  view.dataset.materialsRendered = "";
  render();
});
window.addEventListener("popstate", () => {
  if (location.hash === route) { view.dataset.materialsRendered = ""; render(); }
});
load();
