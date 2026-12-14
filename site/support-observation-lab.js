const fixture=await fetch("./data/swept-aabb-support-observation-fixtures.json").then(response=>{if(!response.ok)throw new Error("Support fixtures could not be loaded.");return response.json();});
const controls=document.querySelector("#support-cases"),drawing=document.querySelector("#support-drawing");
const sx=x=>260+x*45,sy=y=>300-y*45,fmt=n=>Number(n).toFixed(3).replace(/0+$/,"").replace(/\.$/,"");
function draw(item){
 let svg="";
 for(const obstacle of item.obstacles){
  const active=item.supportingObstacleIds.includes(obstacle.id);
  const x=sx(obstacle.min[0]),y=sy(obstacle.max[1]),w=(obstacle.max[0]-obstacle.min[0])*45,h=(obstacle.max[1]-obstacle.min[1])*45;
  svg+=`<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="4" fill="${active?"#f0c77a":"#e7796e"}" fill-opacity=".18" stroke="${active?"#f0c77a":"#e7796e"}" stroke-width="${active?3:2}"><title>${obstacle.id}</title></rect>`;
 }
 const v=item.visitor;
 svg+=`<rect x="${sx(v.min[0])}" y="${sy(v.max[1])}" width="${(v.max[0]-v.min[0])*45}" height="${(v.max[1]-v.min[1])*45}" rx="4" fill="#7fe0d0" fill-opacity=".13" stroke="#7fe0d0" stroke-width="3"><title>Visitor proxy</title></rect>`;
 const y=sy(v.min[1]);
 svg+=`<path d="M 30 ${y} H 730" stroke="#7fe0d0" stroke-opacity=".35" stroke-dasharray="5 7"/>`;
 if(item.verticalGapMetres!==null){const top=item.obstacles.filter(o=>item.supportingObstacleIds.includes(o.id)).reduce((m,o)=>Math.max(m,o.max[1]),-Infinity);const py=sy(top);svg+=`<path d="M ${sx(v.min[0]+.5)} ${y} V ${py}" stroke="#f0c77a" stroke-width="3" stroke-dasharray="5 4"/><circle cx="${sx(v.min[0]+.5)}" cy="${py}" r="5" fill="#f0c77a"/>`;}
 drawing.innerHTML=svg;
 document.querySelector("#support-scene-status").textContent=item.status.toUpperCase();
}
function select(item){
 for(const button of controls.querySelectorAll("button"))button.setAttribute("aria-pressed",String(button.dataset.case===item.id));
 const status=document.querySelector("#support-status");status.textContent=item.status.replaceAll("Unsupported","UNSUPPORTED · ").toUpperCase();status.className="support-status"+(item.status==="Supported"?"":" unsupported");
 document.querySelector("#support-subtitle").textContent=item.subtitle;
 document.querySelector("#support-limit").textContent=fmt(item.maximumSeparationMetres);
 document.querySelector("#support-gap").textContent=item.verticalGapMetres===null?"—":fmt(item.verticalGapMetres);
 document.querySelector("#support-ids").textContent=item.supportingObstacleIds.join(", ")||"None";
 document.querySelector("#support-overlaps").textContent=item.initialOverlapObstacleIds.join(", ")||"None";
 document.querySelector("#support-explanation").textContent=item.explanation;
 draw(item);
}
for(const item of fixture.cases){const button=document.createElement("button");button.type="button";button.className="support-case";button.dataset.case=item.id;button.textContent=item.title;button.setAttribute("aria-pressed","false");button.addEventListener("click",()=>select(item));controls.append(button);}
select(fixture.cases[0]);
