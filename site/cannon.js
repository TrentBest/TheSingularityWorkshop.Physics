const $=selector=>document.querySelector(selector);
const fmt=(value,digits=2)=>Number(value).toFixed(digits);
const tolerance=1e-9;
let record,index=0,playing=false,lastFrame=0,accumulator=0,raf=0;
const playButton=$("#play"),scrubber=$("#scrubber");
const samples=()=>record.samples;
function validate(data){
  if(data.modelId!=="kinematics.constant-acceleration-projectile"||data.schemaVersion!==1)throw new Error("Unsupported Physics run-record identity or schema.");
  if(data.definition.coordinateFrame!=="world, Z-up"||data.definition.initialState.velocity.x!==0||data.definition.initialState.velocity.y!==0||data.definition.acceleration.x!==0||data.definition.acceleration.y!==0)throw new Error("This experience requires a vertical Z-up constant-acceleration record.");
  if(!Array.isArray(data.samples)||data.samples.length!==data.definition.stepCount+1)throw new Error("Run-record sample count does not match its definition.");
  if(data.samples.some((s,i)=>![s.elapsedTime,s.position.z,s.velocity.z].every(Number.isFinite)||(i&&s.elapsedTime<=data.samples[i-1].elapsedTime)))throw new Error("Run record contains invalid or unordered samples.");
  return data;
}
function eventIndices(){
 const apex=samples().reduce((best,s,i)=>Math.abs(s.velocity.z)<Math.abs(samples()[best].velocity.z)?i:best,0);
 const landing=samples().findIndex((s,i)=>i>apex&&Math.abs(s.position.z-record.definition.initialState.position.z)<tolerance&&s.velocity.z<0);
 return {launch:0,apex,landing};
}
function plot(target,key,label,unit){
 const values=samples().map(s=>key.split(".").reduce((value,part)=>value[part],s)),times=samples().map(s=>s.elapsedTime);
 const min=Math.min(...values),max=Math.max(...values),span=max-min||1,W=720,H=230,L=54,R=18,T=18,B=38;
 const x=t=>L+t/(times.at(-1)||1)*(W-L-R),y=v=>H-B-(v-min)/span*(H-T-B);
 const points=values.map((v,i)=>`${x(times[i])},${y(v)}`).join(" ");
 const ticks=[0,.25,.5,.75,1].map(t=>{const v=min+span*t,yy=y(v);return `<line x1="${L}" y1="${yy}" x2="${W-R}" y2="${yy}" stroke="#294055"/><text x="${L-8}" y="${yy+4}" text-anchor="end" fill="#9bb0bf" font-size="11">${fmt(v,1)}</text>`;}).join("");
 const marks=Object.entries(eventIndices()).filter(([,i])=>i>=0).map(([name,i])=>`<line x1="${x(times[i])}" y1="${T}" x2="${x(times[i])}" y2="${H-B}" stroke="#f0c77a" stroke-dasharray="4 5" opacity=".8"/><text x="${x(times[i])}" y="${T+11}" text-anchor="middle" fill="#f0c77a" font-size="10">${name}</text>`).join("");
 const dot=samples().map((s,i)=>`<circle cx="${x(s.elapsedTime)}" cy="${y(s[key])}" r="${i===index?7:3.5}" fill="${i===index?"#f0c77a":"#7fe0d0"}"/>`).join("");
 $(target).innerHTML=`<svg viewBox="0 0 ${W} ${H}" role="img" aria-label="${label} from the recorded run"><title>${label}</title>${ticks}${marks}<polyline points="${points}" fill="none" stroke="#7fe0d0" stroke-width="3"/>${dot}<line x1="${L}" y1="${H-B}" x2="${W-R}" y2="${H-B}" stroke="#91a9b9"/><text x="${(W+L-R)/2}" y="${H-8}" text-anchor="middle" fill="#9bb0bf" font-size="11">Time (s)</text><text x="12" y="${H/2}" transform="rotate(-90 12 ${H/2})" text-anchor="middle" fill="#9bb0bf" font-size="11">${unit}</text></svg>`;
}
function render(){
 const s=samples()[index],events=eventIndices(),height=s.position.z,apex=samples()[events.apex],landing=events.landing>=0?samples()[events.landing]:null;
 $("#time").textContent=`${fmt(s.elapsedTime)} s`;scrubber.value=String(index);scrubber.max=String(samples().length-1);
 $("#event-stats").innerHTML=`<div class="stat"><span>Launch speed</span><strong>${fmt(Math.abs(samples()[0].velocity.z))} m/s</strong></div><div class="stat"><span>Apex height</span><strong>${fmt(apex.position.z)} m</strong></div><div class="stat"><span>Apex time</span><strong>${fmt(apex.elapsedTime)} s</strong></div><div class="stat"><span>Return speed</span><strong>${landing?fmt(Math.abs(landing.velocity.z))+" m/s":"Not sampled"}</strong></div>`;
 const y=350-Math.max(0,Math.min(1,height/(Math.max(apex.position.z,1))))*270;
 $("#projectile").setAttribute("transform",`translate(0 ${y})`);
 $("#trail").setAttribute("d",`M260 350V${y+15}`);
 plot("#height-plot","position.z","Height over time","Height (m)");
 plot("#velocity-plot","velocity.z","Vertical velocity over time","Velocity (m/s)");
 const acceleration=s=>s.definition?.acceleration?.z;
 const a=record.definition.acceleration.z;
 $("#acceleration-plot").innerHTML=`<svg viewBox="0 0 720 230" role="img" aria-label="Constant vertical acceleration over time"><line x1="54" y1="30" x2="702" y2="30" stroke="#294055"/><line x1="54" y1="190" x2="702" y2="190" stroke="#294055"/><line x1="54" y1="110" x2="702" y2="110" stroke="#294055"/><path d="M54 55H702" stroke="#7fe0d0" stroke-width="3"/><circle cx="${54+index/(samples().length-1)*648}" cy="55" r="7" fill="#f0c77a"/><text x="46" y="59" text-anchor="end" fill="#9bb0bf" font-size="11">${fmt(a,2)}</text><text x="378" y="218" text-anchor="middle" fill="#9bb0bf" font-size="11">Time (s)</text><text x="12" y="110" transform="rotate(-90 12 110)" text-anchor="middle" fill="#9bb0bf" font-size="11">Acceleration (m/s²)</text></svg>`;
 $("#sample-title").textContent=`Sample ${index} · ${fmt(s.elapsedTime)} seconds`;
 $("#inspector").innerHTML=`<div><div class="stat"><span>Position · Z</span><strong>${fmt(s.position.z,4)} m</strong></div><div class="stat"><span>Velocity · Z</span><strong>${fmt(s.velocity.z,4)} m/s</strong></div></div><div><div class="stat"><span>Acceleration · Z</span><strong>${fmt(a,4)} m/s²</strong></div><div class="stat"><span>Sample / step</span><strong>${index} / ${record.definition.stepCount}</strong></div></div>`;
 playButton.textContent=playing?"Pause":"Play";
}
function stop(){playing=false;cancelAnimationFrame(raf);raf=0;lastFrame=0;accumulator=0;render();}
function tick(timestamp){
 if(!playing)return;
 if(!lastFrame)lastFrame=timestamp;
 accumulator+=timestamp-lastFrame;lastFrame=timestamp;
 const interval=250/Number($("#speed").value);
 while(accumulator>=interval&&index<samples().length-1){index++;accumulator-=interval;}
 if(index>=samples().length-1){stop();return;}
 render();raf=requestAnimationFrame(tick);
}
playButton.addEventListener("click",()=>{if(playing){stop();return;}if(index===samples().length-1)index=0;playing=true;render();raf=requestAnimationFrame(tick);});
$("#step-back").addEventListener("click",()=>{stop();index=Math.max(0,index-1);render();});
$("#step-forward").addEventListener("click",()=>{stop();index=Math.min(samples().length-1,index+1);render();});
$("#replay").addEventListener("click",()=>{stop();index=0;render();});
scrubber.addEventListener("input",()=>{stop();index=Number(scrubber.value);render();});
fetch("./data/vertical-cannon.run.json").then(r=>{if(!r.ok)throw new Error(`Run record unavailable (${r.status}).`);return r.json();}).then(data=>{record=validate(data);render();}).catch(error=>{$("#inspector").textContent=`Unable to load validated Physics evidence: ${error.message}`;playButton.disabled=true;});
