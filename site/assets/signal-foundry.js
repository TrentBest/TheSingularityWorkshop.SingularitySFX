import { analyzeSpectrum } from "./signal-foundry-spectrum.mjs";

const stages = {
  source: {
    kicker: "SOURCE GENERATION", title: "Begin with an explicit source.",
    description: "Sine, additive harmonic, seeded uniform-noise, and linear swept-sine renderers create bounded offline mono float32 signals from explicit requests.",
    status: "IMPLEMENTED · TESTED", owner: "SINGULARITYSFX CORE",
    note: "A swept sine is an excitation stimulus—not an acoustic measurement. Seeded noise is repeatable, not cryptographic."
  },
  shape: {
    kicker: "AMPLITUDE & MODULATION", title: "Give the signal a contour.",
    description: "The current processor set includes a linear ADSR envelope, linear gain, and deterministic sinusoidal tremolo. Each transforms an existing signal without mutating its input.",
    status: "IMPLEMENTED · TESTED", owner: "SINGULARITYSFX CORE",
    note: "These are bounded offline transforms. They are not a real-time automation lane, modulation matrix, or performance scheduler."
  },
  filter: {
    kicker: "FREQUENCY SHAPING", title: "Choose what passes through.",
    description: "Four second-order biquad processors provide low-pass, high-pass, band-pass, and notch responses with explicit frequency and Q constraints.",
    status: "IMPLEMENTED · TESTED", owner: "SINGULARITYSFX CORE",
    note: "A tested starter set—not a complete DSP suite. Filter behavior is verified with focused response and validation tests."
  },
  pipeline: {
    kicker: "ORDERED PROCESSING", title: "Order is part of the sound.",
    description: "SignalProcessorPipeline snapshots named stages and executes them in order, preserving sample rate, channel count, and frame count while identifying a failing stage.",
    status: "IMPLEMENTED · TESTED", owner: "SINGULARITYSFX CORE",
    note: "This is an immutable offline sequence, not a live graph editor, plug-in host, or real-time scheduler."
  },
  analysis: {
    kicker: "SPECTRAL ANALYSIS", title: "See the frequencies inside the signal.",
    description: "The .NET analysis domain includes a bounded one-sided Hann-windowed radix-2 FFT plus full-band and caller-selected frequency-band impulse-response energy-decay analysis. Results preserve explicit frame/time coordinates and bounded output sizes.",
    status: "IMPLEMENTED · TESTED", owner: "SINGULARITYSFX CORE",
    note: "A separate .NET consumer maps actual SpectrumAnalyzer bins into Visualize geometry through the C# frame exporter. CI validates the generated envelope with the pinned browser decoder and renders the actual frame through the upstream WebGPU backend in headless Chromium with SwiftShader, capturing PNG evidence. The visible chart remains an independent browser FFT reference, not a calibrated venue measurement."
  },
  encode: {
    kicker: "FINALIZED ARTIFACT", title: "Make the result portable.",
    description: "Pcm16WaveEncoder emits a mono PCM16 RIFF/WAVE artifact with canonical little-endian headers and a SHA-256 content digest.",
    status: "IMPLEMENTED · TESTED", owner: "SFX → CREATORNETWORK HANDOFF",
    note: "CreatorNetwork's pinned integration test verifies byte/digest read-back and immutable project-revision handoff. The test host is not production authorization or public media hosting."
  }
};

const buttons = [...document.querySelectorAll("[data-stage]")];
const fields = {
  kicker: document.querySelector("#stage-kicker"),
  title: document.querySelector("#stage-title"),
  description: document.querySelector("#stage-description"),
  status: document.querySelector("#stage-status"),
  owner: document.querySelector("#stage-owner"),
  note: document.querySelector("#stage-note")
};

function selectStage(key) {
  const stage = stages[key];
  if (!stage) return;
  for (const button of buttons) {
    const selected = button.dataset.stage === key;
    button.classList.toggle("active", selected);
    button.setAttribute("aria-pressed", String(selected));
  }
  for (const [field, value] of Object.entries(stage)) fields[field].textContent = value;
}

for (const button of buttons) {
  button.addEventListener("click", () => selectStage(button.dataset.stage));
}


// Browser-side reference chain. This mirrors the documented stage equations and
// parameter contract, but it is not a call into the .NET assembly and does not
// claim cross-runtime byte-for-byte equivalence.
function roundAwayFromZero(value) {
  return Math.sign(value) * Math.floor(Math.abs(value) + 0.5);
}
function applyBiquad(input, sampleRate, kind, frequency, q) {
  const omega = 2 * Math.PI * frequency / sampleRate;
  const cosine = Math.cos(omega);
  const alpha = Math.sin(omega) / (2 * q);
  const a0 = 1 + alpha;
  let b0, b1, b2;
  if (kind === "low-pass") {
    b0 = ((1 - cosine) / 2) / a0; b1 = (1 - cosine) / a0; b2 = b0;
  } else if (kind === "high-pass") {
    b0 = ((1 + cosine) / 2) / a0; b1 = -(1 + cosine) / a0; b2 = b0;
  } else if (kind === "band-pass") {
    b0 = alpha / a0; b1 = 0; b2 = -alpha / a0;
  } else {
    b0 = 1 / a0; b1 = (-2 * cosine) / a0; b2 = 1 / a0;
  }
  const a1 = (-2 * cosine) / a0;
  const a2 = (1 - alpha) / a0;
  const output = new Float32Array(input.length);
  let x1 = 0, x2 = 0, y1 = 0, y2 = 0;
  for (let i = 0; i < input.length; i++) {
    const x0 = input[i];
    const y0 = b0*x0 + b1*x1 + b2*x2 - a1*y1 - a2*y2;
    output[i] = y0;
    x2=x1; x1=x0; y2=y1; y1=y0;
  }
  return output;
}
async function renderReferenceSignal() {
  const sampleRate = 48000, frequency = 440, duration = 0.125, amplitude = 0.35;
  const frames = Math.floor(duration * sampleRate + 0.5);
  const angularStep = 2 * Math.PI * frequency / sampleRate;
  let samples = new Float32Array(frames);
  for (let i=0;i<frames;i++) samples[i] = amplitude * Math.sin(angularStep * i);

  const attack = Math.floor(0.01 * sampleRate + 0.5);
  const decay = Math.floor(0.015 * sampleRate + 0.5);
  const release = Math.floor(0.02 * sampleRate + 0.5);
  const sustain = 0.65, sustainStart = attack + decay, releaseStart = frames - release;
  let shaped = new Float32Array(frames);
  const interpolate = (a,b,frame,count) => count <= 1 ? b : a + (b-a)*(frame/(count-1));
  for(let i=0;i<frames;i++) {
    let gain;
    if(i<attack) gain=interpolate(0,1,i,attack);
    else if(i<sustainStart) gain=interpolate(1,sustain,i-attack,decay);
    else if(release>0 && i>=releaseStart) gain=interpolate(sustain,0,i-releaseStart,release);
    else gain=sustain;
    shaped[i]=samples[i]*gain;
  }
  samples=shaped;
  let gained=new Float32Array(frames);
  for(let i=0;i<frames;i++) gained[i]=samples[i]*0.8;
  samples=gained;
  const tremolo=new Float32Array(frames), step=2*Math.PI*5/sampleRate;
  for(let i=0;i<frames;i++) {
    const modulation=0.5*(1-Math.sin(step*i));
    tremolo[i]=samples[i]*(1-0.15*modulation);
  }
  samples=tremolo;
  samples=applyBiquad(samples,sampleRate,"low-pass",8000,Math.SQRT1_2);
  samples=applyBiquad(samples,sampleRate,"high-pass",40,Math.SQRT1_2);
  samples=applyBiquad(samples,sampleRate,"band-pass",440,1);
  samples=applyBiquad(samples,sampleRate,"notch",60,2);
  const spectrum=analyzeSpectrum(samples,sampleRate);
  const peakBin=spectrum.bins.slice(1,-1).reduce((peak,bin)=>bin.peakAmplitude>peak.peakAmplitude?bin:peak,spectrum.bins[1]);

  const dataLength=frames*2, bytes=new ArrayBuffer(44+dataLength), view=new DataView(bytes);
  const ascii=(offset,value)=>{for(let i=0;i<value.length;i++)view.setUint8(offset+i,value.charCodeAt(i));};
  ascii(0,"RIFF"); view.setUint32(4,bytes.byteLength-8,true); ascii(8,"WAVE"); ascii(12,"fmt ");
  view.setUint32(16,16,true); view.setUint16(20,1,true); view.setUint16(22,1,true);
  view.setUint32(24,sampleRate,true); view.setUint32(28,sampleRate*2,true);
  view.setUint16(32,2,true); view.setUint16(34,16,true); ascii(36,"data"); view.setUint32(40,dataLength,true);
  for(let i=0;i<frames;i++) {
    const sample=Math.max(-1,Math.min(1,samples[i]));
    const scaled=sample<0?sample*32768:sample*32767;
    const quantized=Math.max(-32768,Math.min(32767,roundAwayFromZero(scaled)));
    view.setInt16(44+i*2,quantized,true);
  }
  const digestBytes=await crypto.subtle.digest("SHA-256",bytes);
  const digest=[...new Uint8Array(digestBytes)].map(x=>x.toString(16).padStart(2,"0")).join("");
  return {blob:new Blob([bytes],{type:"audio/wav"}),digest,frames,bytes:bytes.byteLength,sampleRate,spectrum,peakBin};
}
let previousWaveUrl=null;
const renderButton=document.querySelector("#render-signal");
if(renderButton) {
  renderButton.addEventListener("click",async()=>{
    const status=document.querySelector("#render-status");
    const link=document.querySelector("#download-wave");
    renderButton.disabled=true; link.hidden=true;
    if(previousWaveUrl) URL.revokeObjectURL(previousWaveUrl);
    status.textContent="Rendering the seven-stage offline reference chain…";
    try {
      const result=await renderReferenceSignal();
      previousWaveUrl=URL.createObjectURL(result.blob);
      link.href=previousWaveUrl; link.hidden=false;
      document.querySelector("#render-format").textContent="Mono PCM16 WAV";
      document.querySelector("#render-rate").textContent=result.sampleRate.toLocaleString()+" Hz";
      document.querySelector("#render-frames").textContent=result.frames.toLocaleString();
      document.querySelector("#render-bytes").textContent=result.bytes.toLocaleString();
      document.querySelector("#render-digest").textContent=result.digest;
      document.querySelector("#spectrum-peak").textContent=result.peakBin.frequencyHz.toFixed(1)+" Hz · "+result.peakBin.peakAmplitude.toFixed(3)+" peak";
      document.querySelector("#spectrum-resolution").textContent="BIN SPACING "+result.spectrum.frequencyResolutionHz.toFixed(2)+" Hz";
      document.querySelector("#spectrum-bin-count").textContent=result.spectrum.bins.length.toLocaleString()+" BINS";
      const visibleBins=result.spectrum.bins.filter(bin=>bin.frequencyHz<=12000);
      const maximum=Math.max(...visibleBins.map(bin=>bin.peakAmplitude),1e-12);
      const step=Math.max(1,Math.floor(visibleBins.length/360));
      const points=[];
      for(let i=0;i<visibleBins.length;i+=step) {
        const bin=visibleBins[i];
        points.push((bin.frequencyHz/12000*720).toFixed(2)+","+(148-128*bin.peakAmplitude/maximum).toFixed(2));
      }
      document.querySelector("#spectrum-trace").setAttribute("points",points.join(" "));
      status.textContent="Specimen ready. Download is visitor initiated; no audio has been played.";
    } catch(error) {
      status.textContent="Reference render unavailable: "+(error?.message||String(error));
    } finally { renderButton.disabled=false; }
  });
}
