// Short voiced pulses, not spoken words. Twelve articulations per throat.
// PCM16, 11025 Hz, fixed strides for the Unity 5 client.
const fs=require('fs'), path=require('path');
const hz=11025, frames=1664, pi=Math.PI;
let seed=150;const noise=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/2147483648)-1;
const profiles=[[78,.83,.18],[117,.96,.12],[96,.90,.07],[67,.94,.32],[179,1.08,.26],[88,.78,.38],[109,.86,.22],[61,.79,.43]];
const shapes=[[700,1110,2350],[490,1740,2470],[280,2090,2670],[495,840,2410],[310,765,1980],[465,1260,2090],[342,1510,2380],[580,1640,2230],[620,1010,1940],[295,1940,2740],[394,1060,2090],[380,815,1840]];
const pcm=Buffer.alloc(profiles.length*12*frames*2);
profiles.forEach(([base,length,air],who)=>shapes.forEach((vowel,j)=>{
 const out=new Float64Array(frames);
 const pitch=base*(1+noise()*.18),dur=.051+.012*noise(),hiss=j>7?.21:.055;
 let phase=.16,old=0,low=0;
 const filter=vowel.map((freq,k)=>{
    const f=freq*length*(1+.056*noise()),r=Math.exp(-pi*[120,185,235][k]/hz);
    let a=0,b=0;
    return source=>{
       const sample=source*(1-r)+2*r*Math.cos(2*pi*f/hz)*a-r*r*b;
       b=a;a=sample;return sample;
    }
 });
 for(let i=0;i<frames;i++){
    const t=i/hz,u=t/dur;
    phase+=pitch*(1+.14*Math.sin(4*u+j)+.028*noise())/hz;
    const glottal=Math.pow((1+Math.cos(2*pi*phase))*.5,5);
    const env=u>1?0:Math.pow(Math.sin(pi*u),.64);
    const burst=noise()*hiss*Math.exp(-u*6);
    const source=((glottal-old)*1.96+noise()*air*.55+burst)*env;
    old=glottal;
    const raw=filter[0](source)+filter[1](source)*.83+filter[2](source)*.49+burst*env*.28;
    low+=.65*(raw-low);
    out[i]=low;
    for(const n of [278,413,573])if(i>=n)out[i]+=(n===413?-.16:.14)*out[i-n];
 }
 const scale=.62/Math.max(...out.map(Math.abs));
 for(let i=0;i<frames;i++)pcm.writeInt16LE(Math.round(out[i]*scale*32767*Math.min(1,(frames-i)/170)),((who*12+j)*frames+i)*2);
}));
fs.writeFileSync('HotW-Client/Assets/HotW/Resources/HotW/Voices.bytes',pcm);
