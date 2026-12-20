let context;
const $=selector=>document.querySelector(selector);
const tail=$("#tail"),delay=$("#delay");
const kernelFraction=$("#kernel-fraction");
function refreshKernel(){
 const fraction=Number(kernelFraction.value)/100,gain=1-fraction;
 $("#kernel-fraction-value").textContent=kernelFraction.value+"%";
 $("#kernel-explanation").textContent=Math.round(gain*100)+"% of the gain lands at sample n; "+kernelFraction.value+"% lands at sample n + 1.";
 const canvas=$("#kernel-wave"),ctx=canvas.getContext("2d"),w=canvas.width,h=canvas.height;
 ctx.clearRect(0,0,w,h);ctx.strokeStyle="#29414b";ctx.lineWidth=1;
 for(let y=30;y<h;y+=30){ctx.beginPath();ctx.moveTo(0,y);ctx.lineTo(w,y);ctx.stroke();}
 const base=h-28,scale=h*.68,barWidth=112,centers=[w*.34,w*.66],values=[gain,fraction];
 ctx.strokeStyle="#78909b";ctx.beginPath();ctx.moveTo(70,base);ctx.lineTo(w-70,base);ctx.stroke();
 values.forEach((value,index)=>{
  const x=centers[index]-barWidth/2,barHeight=value*scale;
  ctx.fillStyle=index===0?"#75d6d0":"#e7b36b";ctx.fillRect(x,base-barHeight,barWidth,barHeight);
  ctx.fillStyle="#e9f1f2";ctx.font="14px ui-monospace,monospace";ctx.textAlign="center";
  ctx.fillText((value*100).toFixed(0)+"%",centers[index],base-barHeight-10);
  ctx.fillStyle="#9fb1b8";ctx.font="12px ui-monospace,monospace";
  ctx.fillText(index===0?"sample n":"sample n + 1",centers[index],base+18);
 });
}

function fixture(sampleRate=48000){
 const late=Number(tail.value)/100,offset=Math.round(Number(delay.value)*sampleRate/1000);
 const near=new Float32Array(4096),far=new Float32Array(4096);
 near[0]=1;near[420]=late*.55;near[980]=late*.28;near[1850]=late*.12;
 far[offset]=.72;far[Math.min(4095,offset+620)]=late*.7;far[Math.min(4095,offset+1450)]=late*.38;far[Math.min(4095,offset+2600)]=late*.17;
 return {near,far,offset};
}
function draw(canvas,samples){
 const ctx=canvas.getContext("2d"),w=canvas.width,h=canvas.height;ctx.clearRect(0,0,w,h);ctx.strokeStyle="#29414b";ctx.lineWidth=1;
 for(let y=30;y<h;y+=30){ctx.beginPath();ctx.moveTo(0,y);ctx.lineTo(w,y);ctx.stroke();}
 ctx.strokeStyle="#75d6d0";ctx.lineWidth=2;ctx.beginPath();
 const max=Math.max(.001,...Array.from(samples,Math.abs));
 for(let x=0;x<w;x++){const i=Math.floor(x/w*samples.length),v=samples[i]/max,y=h/2-v*(h*.42);if(x===0)ctx.moveTo(x,y);else ctx.lineTo(x,y);}ctx.stroke();
}
function refresh(){
 const f=fixture();draw($("#near-wave"),f.near);draw($("#far-wave"),f.far);
 $("#tail-value").textContent=tail.value+"%";$("#delay-value").textContent=delay.value+" ms";
 $("#far-arrival").textContent=delay.value+" ms";$("#near-tail").textContent=Number(tail.value)<15?"Very short":"Short synthetic tail";$("#far-tail").textContent=Number(tail.value)>55?"Extended":"Longer synthetic tail";
}
tail.addEventListener("input",refresh);delay.addEventListener("input",refresh);kernelFraction.addEventListener("input",refreshKernel);
$("#reset").addEventListener("click",()=>{tail.value="35";delay.value="18";refresh();refreshKernel();$("#status").textContent="Synthetic fixture reset. No venue measurements loaded.";});
$("#audition").addEventListener("click",async()=>{
 try{
  const AudioCtor=window.AudioContext||window.webkitAudioContext;if(!AudioCtor)throw new Error("Web Audio is unavailable in this browser.");
  context??=new AudioCtor();if(context.state==="suspended")await context.resume();
  const f=fixture(context.sampleRate),now=context.currentTime,source=context.createOscillator(),envelope=context.createGain(),mix=context.createGain();
  source.type="triangle";source.frequency.setValueAtTime(220,now);source.frequency.exponentialRampToValueAtTime(880,now+.32);
  envelope.gain.setValueAtTime(.0001,now);envelope.gain.exponentialRampToValueAtTime(.18,now+.015);envelope.gain.exponentialRampToValueAtTime(.0001,now+.65);
  source.connect(envelope);
  for(const [samples,pan] of [[f.near,-.65],[f.far,.65]]){
   const buffer=context.createBuffer(1,samples.length,context.sampleRate);buffer.copyToChannel(samples,0);
   const convolver=context.createConvolver();convolver.normalize=false;convolver.buffer=buffer;
   const panner=context.createStereoPanner();panner.pan.value=pan;envelope.connect(convolver);convolver.connect(panner);panner.connect(mix);
  }
  mix.gain.value=.55;mix.connect(context.destination);source.start(now);source.stop(now+.7);
  $("#status").textContent="Auditioning the same generated tone through two independent synthetic response paths. Browser audio only.";
 }catch(error){$("#status").textContent="Could not audition: "+error.message;}
});
refresh();refreshKernel();
