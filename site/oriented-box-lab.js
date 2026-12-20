const target=document.querySelector("#sat-cases");
const status=document.querySelector("#sat-model-status");
const revision=document.querySelector("#sat-source-revision");
const number=value=>Number(value).toPrecision(5).replace(/(?:\.0+|(?:(\.\d*?)0+))$/,"$1");
const vector=value=>value?"("+number(value.x)+", "+number(value.y)+", "+number(value.z)+")":"—";
function card(item){
 const result=item.observation;
 const details=result?[
  ["Signed separation",number(result.signedSeparationMetres)+" m"],
  ["Normal A → B",vector(result.normalFromAToB)],
  ["Representative point",vector(result.pointMetres)],
  ["Relative velocity",vector(result.relativeVelocityMetresPerSecond)+" m/s"],
  ["Step / elapsed",result.stepIndex+" / "+number(result.elapsedTimeSeconds)+" s"]
 ]:[["Result","No contact candidate"],["Tolerance",number(item.inputs.contactToleranceMetres)+" m"]];
 return '<article class="sat-case"><h3>'+item.title+'</h3><span class="sat-class">'+item.classification.toUpperCase()+'</span><dl>'+details.map(pair=>'<dt>'+pair[0]+'</dt><dd>'+pair[1]+'</dd>').join("")+'</dl></article>';
}
async function start(){
 try{
  const response=await fetch("./data/oriented-box-contact-evidence.json");
  if(!response.ok)throw new Error("Evidence request failed: "+response.status);
  const record=await response.json();
  if(record.status!=="computed-from-physics-model"||record.modelId!=="physics.collision.oriented-box-sat.v1"||!Array.isArray(record.cases)||record.cases.length!==4)throw new Error("Physics evidence record failed its schema identity check.");
  status.textContent=record.modelId+" · "+record.cases.length+" source-computed cases";
  revision.textContent="SOURCE "+record.sourceRevision;
  target.innerHTML=record.cases.map(card).join("");
 }catch(error){
  status.textContent="SOURCE EVIDENCE UNAVAILABLE";
  revision.textContent=String(error.message);
  target.innerHTML="<p>No fallback physics values are displayed. The source-generated record is required.</p>";
 }
}
start();
