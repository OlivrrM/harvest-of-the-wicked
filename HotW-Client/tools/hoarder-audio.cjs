// West Wood foley. Match the short, mono combat samples and Voices bank.
const {hz,rand,noise,resonance,save}=require('./west-wood-audio.cjs');
const {sin,cos,exp,PI,abs,min,max,pow}=Math, tau=PI*2;
const track=seconds=>new Float64Array(Math.round(hz*seconds));
function layer(out,at,length,sample){
 const start=Math.round(at*hz),n=min(out.length-start,Math.round(length*hz));
 for(let i=0;i<n;i++)out[start+i]+=sample(i/hz,i/n)*min(1,(n-i)/64);
}
// The Hoarder's low, breathy throat pushed up and overdriven. Three separate
// glottal attacks timed to the words on the card, not intelligible speech.
const cry=track(1.04);
for(const [at,len,base,shape,dip] of [
 [0,.255,140,[620,1010,1940],.27],
 [.246,.284,166,[700,1110,2350],.20],
 [.516,.30,149,[490,1740,2470],.45]]){
 const filters=shape.map((f,i)=>resonance(.78*f,[105,150,204][i]));
 const throat=resonance(2870,600);
 let phase=0,old=0;
 layer(cry,at,len,(t,u)=>{
   phase+=base*(1-dip*u+.24*sin(PI*u)+.04*sin(t*113)+.03*noise())/hz;
   const pulse=pow(.5+.5*cos(tau*phase),6)*(1+.27*sin(PI*phase));
   const source=(pulse-old)*2.55+.18*noise();
   old=pulse;
   const formants=filters[0](source)+.92*filters[1](source)+.69*filters[2](source);
   const rasp=throat(noise())*(.11+.7*exp(-t*54));
   return Math.tanh(4.7*formants+rasp)*min(1,t*135)*pow(1-u,.48);
 });
}
for(let i=0;i<cry.length;i++)for(const n of [341,503,955])if(i>=n)cry[i]+=(n===503?-.19:.15)*cry[i-n];
save('hoarder-shout',cry,.88);

// Three little houseflies making uneven passes. Flutter, rough wing edges
// and faster, narrower harmonics keep the buzz local to the can.
const flies=track(6);
for(let j=0;j<3;j++){
 const edge=resonance(2270+180*j,1100);
 const base=[192,213,249][j];
 let p=0,jitter=0;
 for(let i=0;i<flies.length;i++){
   const t=i/hz;
   const pass=.5+.5*cos(j*2+sin(5.5*t+j)*1.3+t*(4.1+j*.38));
   jitter+=.023*(noise()-jitter);
   p+=tau*base*(.946+.095*pass+.018*sin(77*t+j)+.034*sin(26*t+j)+.29*jitter)/hz;
   const air=edge(noise());
   const buzz=.22*sin(p)+.43*sin(2*p)+.42*sin(3*p)+.24*sin(4*p)+.25*sin(6*p)+.17*sin(8*p)+.13*sin(10*p);
   flies[i]+=(.055+.94*pass**4)*(.88+.1*sin(144*t))*(buzz+.49*air*(.8+sin(p)));
 }
}
for(let i=0;i<710;i++){flies[i]*=i/710;flies[flies.length-1-i]*=i/710;}
save('can-flies',flies,.69);

function friction(out,start,len,freq,width,vol,tremor=0){
 const band=resonance(freq,width);
 layer(out,start,len,(t,u)=>vol*band(noise())*pow(sin(PI*u),.67)*(1+tremor*sin(t*113+sin(t*85)*3)));
}
function tap(out,at,freq,decay,vol){
 const r=resonance(freq,freq*.48);
 layer(out,at,decay*6,(t,u)=>vol*exp(-t/decay)*(sin(tau*freq*t+.6*(1-exp(-t*400)))+.47*sin(tau*1.93*freq*t)+.84*r(noise()))*min(1,t*1300));
}
// Keep the old drawcord, brass and timber takes stable. The wet rummage
// belongs to the shared water and flesh synthesis in night-foley.cjs.
require('./west-wood-audio.cjs').reseed(12690225);
let a;
// A sack's drawcord pulling through canvas.
a=track(.45);
friction(a,0,.14,1800,1150,.56,.45);friction(a,.08,.26,745,510,.73,.3);
tap(a,.092,245,.026,.31);tap(a,.24,136,.041,.32);
save('loot-dropped',a,.76);
// Reward: brass latch and a short bright ring of the spring.
a=track(.58);
tap(a,.002,360,.026,.41);tap(a,.075,159,.053,.55);friction(a,.04,.2,1220,690,.55);
for(const f of [1240,1784,2921])tap(a,.086,f,.085,.125);
tap(a,.143,946,.048,.14);
save('loot-reward',a,.82);
// Timber rolling and knocking against a split end.
a=track(.52);
friction(a,.01,.32,510,300,.37,.35);
for(const [at,f,v] of [[0,223,.57],[.071,324,.34],[.17,155,.51],[.25,285,.21]]){
 tap(a,at,f,.039,v);tap(a,at,f*2.8,.018,v*.33);
}
save('loot-timber',a,.81);
