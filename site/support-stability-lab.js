const fixture=await fetch("./data/static-aabb-support-stability-fixtures.json").then(response=>{if(!response.ok)throw new Error("Support stability fixtures could not be loaded.");return response.json();});
const controls=document.querySelector("#stability-cases"),drawing=document.querySelector("#stability-drawing");
const sx=x=>150+x*210,sz=z=>70+z*150,fmt=n=>Number(n).toFixed(3).replace(/0+$/,"").replace(/\.$/,"");
function draw(item){
 let svg="";
 for(const obstacle of item.obstacles){
  const x=sx(Math.max(fixture.visitor.min[0],obstacle.min[0]));
  const z=sz(Math.max(fixture.visitor.min[2],obstacle.min[2]));
  const maxX=Math.min(fixture.visitor.max[0],obstacle.max[0]),maxZ=Math.min(fixture.visitor.max[2],obstacle.max[2]);
  const width=(maxX-Math.max(fixture.visitor.min[0],obstacle.min[0]))*210;
  const height=(maxZ-Math.max(fixture.visitor.min[2],obstacle.min[2]))*150;
  const supports=item.supportingObstacleIds.includes(obstacle.id);
  const fill=supports?"#f0c77a":"#ef8c82";
  const dash=supports?"":" stroke-dasharray=\"5 4\"";
  const role=supports?"support patch":"near-contact patch excluded from support";
  svg+=`<rect x="${x}" y="${z}" width="${width}" height="${height}" rx="3" fill="${fill}" fill-opacity=".28" stroke="${fill}" stroke-width="2"${dash}><title>${obstacle.id}: ${role}</title></rect>`;
 }
 const points=item.polygon.map(p=>`${sx(p[0])},${sz(p[1])}`).join(" ");
 svg+=`<polygon points="${points}" fill="#7fe0d0" fill-opacity=".1" stroke="#7fe0d0" stroke-width="3" stroke-dasharray="8 5"/>`;
 svg+=`<rect x="${sx(0)}" y="${sz(0)}" width="420" height="300" fill="none" stroke="#7fe0d0" stroke-width="2" stroke-opacity=".8"/>`;
 const cx=sx(item.centreOfMass[0]),cz=sz(item.centreOfMass[2]),stable=item.status==="StableUnderVerticalGravity";
 svg+=`<path d="M ${cx-10} ${cz} H ${cx+10} M ${cx} ${cz-10} V ${cz+10}" stroke="${stable?"#7fe0d0":"#ef8c82"}" stroke-width="3"/><circle cx="${cx}" cy="${cz}" r="7" fill="${stable?"#7fe0d0":"#ef8c82"}" stroke="#0b1724" stroke-width="3"><title>Centre of mass projection</title></circle>`;
 drawing.innerHTML=svg;
 document.querySelector("#stability-scene-state").textContent=item.status.toUpperCase();
}
function select(item){
 for(const button of controls.querySelectorAll("button"))button.setAttribute("aria-pressed",String(button.dataset.case===item.id));
 const status=document.querySelector("#stability-status"),stable=item.status==="StableUnderVerticalGravity";
 status.textContent=stable?"STATICALLY STABLE":"UNSTABLE · CENTRE OUTSIDE SUPPORT POLYGON";
 status.className="stability-status"+(stable?"":" unstable");
 document.querySelector("#stability-subtitle").textContent=`Centre of mass: (${item.centreOfMass.join(", ")}) m`;
 document.querySelector("#stability-area").textContent=fmt(item.supportAreaSquareMetres);
 document.querySelector("#stability-footprint").textContent=fmt(item.visitorFootprintAreaSquareMetres);
 document.querySelector("#stability-ratio").textContent=fmt(item.supportAreaRatio);
 document.querySelector("#stability-margin").textContent=fmt(item.signedMarginMetres);
 document.querySelector("#stability-ids").textContent=item.supportingObstacleIds.join(", ");
 document.querySelector("#stability-explanation").textContent=item.explanation;
 draw(item);
}
for(const item of fixture.cases){const button=document.createElement("button");button.type="button";button.className="stability-case";button.dataset.case=item.id;button.textContent=item.title;button.setAttribute("aria-pressed","false");button.addEventListener("click",()=>select(item));controls.append(button);}
select(fixture.cases[0]);
