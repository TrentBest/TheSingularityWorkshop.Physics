const fixtureUrl="./data/swept-aabb-collision-fixtures.json";
const controls=document.querySelector("#case-controls");
const drawing=document.querySelector("#scene-drawing");
const fmt=n=>Number(n).toFixed(2).replace(/\.00$/,"");
const sx=x=>200+x*35;
const sy=y=>320-y*35;
let fixture,current;
function rect(bounds,klass,id){const [x0,y0]=bounds.min,[x1,y1]=bounds.max;return `<rect class="${klass}" data-id="${id}" x="${sx(x0)}" y="${sy(y1)}" width="${(x1-x0)*35}" height="${(y1-y0)*35}" rx="3"><title>${id}</title></rect>`;}
function renderScene(item,replay=false){
 const [x,y]=item.scene.visitorStart;
 const [ex,ey]=item.scene.visitorEnd;
 const impact=item.impacts[0];
 const fraction=item.toi??1;
 const endX=x+(ex-x)*fraction,endY=y+(ey-y)*fraction;
 const dx=(endX-x)*35,dy=-(endY-y)*35;
 let html=`<g opacity=".45"><path d="M ${sx(x+.5)} ${sy(y+.5)} L ${sx(ex+.5)} ${sy(ey+.5)}" stroke="#f0c77a" stroke-width="3" stroke-dasharray="8 8" fill="none"/><text x="24" y="34" fill="#91a9b9" font-size="12" font-family="monospace">REQUESTED TRANSLATION</text></g>`;
 for(const obstacle of item.obstacles) html+=rect(obstacle,"obstacle-shape",obstacle.id).replace('class="obstacle-shape"','fill="#e7796e" fill-opacity=".18" stroke="#e7796e" stroke-width="2"');
 const startBounds={min:[x,y,0],max:[x+1,y+1,1]};
 html+=rect(startBounds,"visitor-proxy","visitor");
 if(item.status==="InitialOverlap") html+=rect(item.obstacles[0],"overlap-glow","overlap");
 if(item.status==="Impact"&&impact){
   const markerX=sx(x+1)+dx, markerY=sy(y+.5)+dy;
   html+=`<path class="impact-marker" d="M ${markerX} 18 V 402"/><circle class="impact-dot" cx="${markerX}" cy="${markerY}" r="8"/><text x="${Math.min(760,markerX+12)}" y="30" fill="#f0c77a" font-size="12" font-family="monospace">TOI ${fmt(item.toi)}</text>`;
 }
 drawing.innerHTML=html;
 const proxy=drawing.querySelector(".visitor-proxy");
 if(proxy&&replay){
   proxy.style.transform=`translate(${dx}px,${dy}px)`;
   proxy.classList.add("replaying");
   proxy.addEventListener("animationend",()=>proxy.classList.remove("replaying"),{once:true});
 } else if(proxy) proxy.style.transform="translate(0,0)";
 document.querySelector("#scene-status").textContent=item.status.toUpperCase();
}
function select(id){
 current=fixture.cases.find(x=>x.id===id)||fixture.cases[0];
 for(const button of controls.querySelectorAll("button")) button.setAttribute("aria-pressed",String(button.dataset.case===current.id));
 document.querySelector("#case-subtitle").textContent=current.subtitle;
 const status=document.querySelector("#result-status");
 status.textContent=current.status;
 status.className="result-status"+(current.status==="Impact"?" impact":current.status==="InitialOverlap"?" overlap":"");
 document.querySelector("#metric-toi").textContent=current.toi===null?"—":fmt(current.toi);
 document.querySelector("#metric-delta").textContent=`(${current.displacement.join(", ")}) m`;
 document.querySelector("#metric-obstacle").textContent=current.impacts[0]?.obstacleId||current.overlaps[0]||"None";
 const normal=current.impacts[0]?.normal;
 document.querySelector("#metric-normal").textContent=normal?(current.impacts[0].ambiguous?"AMBIGUOUS":`(${normal.join(", ")})`):"—";
 document.querySelector("#evidence-note").textContent=current.status==="Clear"?"No obstacle is reached over the requested linear translation.":current.status==="InitialOverlap"?"Positive-volume overlap exists at query start. The query reports the obstacle identity and deliberately does not invent a depenetration vector.":current.impacts[0].ambiguous?"The X and Y slab entry times tie. No unique corner normal is returned; movement policy is outside this microbundle.":`First impact at normalized time ${fmt(current.toi)} against ${current.impacts[0].obstacleId}. Normal ${normal.join(", ")} points outward from the obstacle.`;
 document.querySelector("#scene-caption").textContent=current.status==="Impact"?"Visitor proxy starts at the origin; Replay animates it to first impact while the dotted line shows the full request.":"Visitor proxy starts at the origin; Replay animates the requested translation.";
 renderScene(current);
}
function replay(){
 const proxy=drawing.querySelector(".visitor-proxy");
 if(!proxy)return;
 proxy.classList.remove("replaying");
 proxy.style.transform="translate(0,0)";
 void proxy.getBoundingClientRect();
 const [x,y]=current.scene.visitorStart,[ex,ey]=current.scene.visitorEnd;
 const fraction=current.toi??1;
 const dx=(ex-x)*fraction*35,dy=-(ey-y)*fraction*35;
 proxy.style.setProperty("--dx",`${dx}px`);
 proxy.style.setProperty("--dy",`${dy}px`);
 proxy.classList.add("replaying");
 proxy.addEventListener("animationend",()=>proxy.classList.remove("replaying"),{once:true});
}
async function start(){
 try{
  const response=await fetch(fixtureUrl);
  if(!response.ok)throw new Error(`Fixture request failed: ${response.status}`);
  fixture=await response.json();
  document.querySelector("#fixture-provenance").textContent=fixture.provenance.source;
  controls.innerHTML=fixture.cases.map(item=>`<button class="case-button" type="button" data-case="${item.id}" aria-pressed="false">${item.title}</button>`).join("");
  controls.addEventListener("click",event=>{const button=event.target.closest("button[data-case]");if(button)select(button.dataset.case);});
  document.querySelector("#replay-sweep").addEventListener("click",replay);
  select("impact");
 }catch(error){
  document.querySelector("#result-status").textContent="FIXTURE UNAVAILABLE";
  document.querySelector("#case-subtitle").textContent=String(error.message);
  document.querySelector("#scene-status").textContent="NO DATA";
 }
}
start();
