// Deterministic 11,025 Hz mono PCM for the West Wood interface.
const fs=require('fs'),dir='HotW-Client/Assets/HotW/Resources/HotW/Combat/';
const hz=11025, {sin,cos,exp,PI,min,abs}=Math;
let seed=151;
const rand=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
const noise=()=>rand()*2-1;
function resonance(f,width){
 const r=exp(-PI*width/hz),k=2*r*cos(2*PI*f/hz);
 let a=0,b=0;
 return x=>{const v=x*(1-r)+k*a-r*r*b;b=a;a=v;return v;};
}
function save(name,samples,peak,loop=false){
 const bytes=samples.length*2,b=Buffer.alloc(44+bytes);
 b.write('RIFF');b.writeUInt32LE(bytes+36,4);b.write('WAVEfmt ',8);b.writeUInt32LE(16,16);
 b.writeUInt16LE(1,20);b.writeUInt16LE(1,22);b.writeUInt32LE(hz,24);b.writeUInt32LE(hz*2,28);
 b.writeUInt16LE(2,32);b.writeUInt16LE(16,34);b.write('data',36);b.writeUInt32LE(bytes,40);
 let top=1e-8;
 for(const v of samples)top=Math.max(top,abs(v));
 const gain=32767*peak/top;
 samples.forEach((v,i)=>b.writeInt16LE(Math.round(v*gain*(loop?1:min(1,(samples.length-i)/230))),44+i*2));
 fs.writeFileSync(dir+name+'.wav',b);
}
module.exports={hz,rand,noise,resonance,save,reseed:n=>{seed=n}};
