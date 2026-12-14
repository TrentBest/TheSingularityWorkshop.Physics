const fixture = await fetch("./data/swept-aabb-movement-response-fixtures.json").then(response => {
  if (!response.ok) throw new Error("Movement-response fixtures could not be loaded.");
  return response.json();
});
const controls = document.querySelector("#motion-cases");
const drawing = document.querySelector("#motion-drawing");
const sx = x => 170 + x * 36;
const sy = y => 275 - y * 36;
const fmt = value => Number(value).toFixed(2).replace(/\.00$/, "");
function draw(item) {
  const [x,y] = fixture.visitorOrigin;
  let svg = "";
  for (const obstacle of item.obstacles) {
    svg += `<rect x="${sx(obstacle.min[0])}" y="${sy(obstacle.max[1])}" width="${(obstacle.max[0]-obstacle.min[0])*36}" height="${(obstacle.max[1]-obstacle.min[1])*36}" rx="4" fill="#e7796e" fill-opacity=".18" stroke="#e7796e" stroke-width="2"><title>${obstacle.id}</title></rect>`;
  }
  const requestedEnd=[x+item.requestedDisplacement[0],y+item.requestedDisplacement[1]];
  const achievedEnd=[x+item.achievedDisplacement[0],y+item.achievedDisplacement[1]];
  svg += `<path d="M ${sx(x+.5)} ${sy(y+.5)} L ${sx(requestedEnd[0]+.5)} ${sy(requestedEnd[1]+.5)}" stroke="#f0c77a" stroke-width="3" stroke-dasharray="8 7" fill="none"/>`;
  svg += `<path d="M ${sx(x+.5)} ${sy(y+.5)} L ${sx(achievedEnd[0]+.5)} ${sy(achievedEnd[1]+.5)}" stroke="#7fe0d0" stroke-width="5" stroke-linecap="round" fill="none"/>`;
  svg += `<rect x="${sx(x)}" y="${sy(y+1)}" width="36" height="36" rx="3" fill="#7fe0d0" fill-opacity=".2" stroke="#7fe0d0" stroke-width="2"/><circle cx="${sx(achievedEnd[0]+.5)}" cy="${sy(achievedEnd[1]+.5)}" r="6" fill="#7fe0d0"/>`;
  drawing.innerHTML=svg;
  document.querySelector("#motion-scene-status").textContent=item.status.toUpperCase();
}
function select(item) {
  for(const button of controls.querySelectorAll("button")) button.setAttribute("aria-pressed",String(button.dataset.case===item.id));
  const status=document.querySelector("#motion-status");
  status.textContent=item.status.replaceAll("_"," ");
  status.className="motion-status"+(item.status==="StoppedAtImpact"?" stopped":item.status.startsWith("Unsupported")?" unsupported":"");
  document.querySelector("#motion-subtitle").textContent=item.subtitle;
  document.querySelector("#motion-requested").textContent=JSON.stringify(item.requestedDisplacement);
  document.querySelector("#motion-achieved").textContent=JSON.stringify(item.achievedDisplacement);
  document.querySelector("#motion-toi").textContent=item.timeOfImpact===null?"—":fmt(item.timeOfImpact);
  document.querySelector("#motion-contact").textContent=item.contactIds.join(", ")||"None";
  document.querySelector("#motion-explanation").textContent=item.explanation;
  draw(item);
}
for(const item of fixture.cases){
  const button=document.createElement("button");
  button.type="button";button.className="motion-case";button.dataset.case=item.id;
  button.textContent=item.title;button.setAttribute("aria-pressed","false");
  button.addEventListener("click",()=>select(item));controls.append(button);
}
select(fixture.cases[0]);
