// Two original nonmusical 11,025 Hz effects. Run from the repository root.
const {hz,noise,resonance,save}=require('./west-wood-audio.cjs');
const {sin,exp,PI,max,min,tanh}=Math;
const wave=(name,d,peak,fn)=>save(name,Float64Array.from({length:Math.floor(hz*d)},(_,i)=>fn(i/hz)),peak);
const bump=(t,p,w)=>exp(-(((t-p)/w)**2)),tau=2*PI;
const air=resonance(1830,1220),spark=resonance(2843,163),blast=resonance(367,159);
wave('level-pulse',1.04,.72,t=>{
 const x=noise();
 const core=sin(tau*(58*t-1.11*exp(-49*t)))*exp(-t*14);
 const edge=air(x)*.51*bump(t,.075,.065)+blast(x)*.29*bump(t,.102,.084);
 const shimmer=spark(x)*.27*bump(t,.23,.18)+
   sin(tau*1451*t+.28*sin(t*55))*.074*exp(-t*5.1)+sin(tau*2193*t)*.037*exp(-t*6.3);
 return tanh((core+edge+shimmer)*1.6)*min(1,t*230);
});
const hollow=resonance(157,53),mouth=resonance(515,144),teeth=resonance(1590,950);
wave('last-breath',1.88,.78,t=>{
 const x=noise(),pull=bump(t,1.46,.363),bite=max(0,t-1.615);
 const rush=x*.024+mouth(x)*.066+hollow(x)*.089;
 const shut=bite>0?exp(-bite*23)*(.9*sin(tau*(54*bite-1.46*exp(-137*bite)))+.24*teeth(x)):0;
 const rattle=air(x)*(.22*bump(t,.732,.018)+.15*bump(t,.773,.021)+.38*bump(t,1.59,.027));
 const deep=sin(tau*(51*t+11*t*t)+1.35*sin(t*12))*.19;
 return tanh(1.48*((rush+deep)*(pull+.32*bump(t,.66,.31))*min(1,max(0,(1.62-t)*24))+shut+rattle));
});
