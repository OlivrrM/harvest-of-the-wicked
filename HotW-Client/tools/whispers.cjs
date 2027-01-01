// Original non-musical effects for conversations and the West Wood console.
// From the project root, run node HotW-Client/tools/whispers.cjs.
const {hz,rand,noise,resonance,save}=require('./west-wood-audio.cjs');
const {sin,exp,floor,min,max,abs,PI,tanh}=Math, tau=2*PI;
const empty=seconds=>new Float64Array(Math.round(seconds*hz));
const pulse=(x,width)=>exp(-(x*x)/(width*width));
const fade=x=>min(1,max(0,x));
function vault(){
  // Wind in a shaft, then iron dragging out of sight. A pair of slightly
  // detuned resonances lose tension at different speeds as the sound travels.
  const a=empty(3.54),low=resonance(128,54),wind=resonance(388,183);
  const grit=resonance(1070,291),rumble=resonance(70,15);
  const modes=[117,121,232,341,488,711,1001].map((f,k)=>({
    f, phase:rand()*tau, drift:.6+rand(), friction:resonance(22+4*k,12),
    gain:[.58,.47,.26,.18,.2,.17,.057][k]
  }));
  let wire=0,shadow=0;
  for(let i=0;i<a.length;i++){
    const t=i/hz,x=noise();
    // The first dull knock is almost lost in the intake of air.
    const knock=sin(tau*(53*t-1.7*exp(-t*13)))*exp(-t*5.4)*fade(t*21);
    let s=low(x)*.68*pulse(t-.34,.4)+wind(x)*.18*pulse(t-.82,.46)+rumble(x)*.8*pulse(t-.94,.8);
    s+=knock*.085+grit(x)*.055*pulse(t-.72,.15);
    const drag=fade((t-.14)/.57)*exp(-max(t-.79,0)*2.28);
    for(let m of modes){
      const q=m.f/500;
      const pitch=1+.26*exp(-t*2.64)-.25*fade((t-.65)/1.36)+.011*sin(9*m.drift*t+q)+.002*noise();
      m.phase+=tau*m.f*pitch/hz;
      s+=m.gain*drag*(.071+.46*m.friction(x))*sin(m.phase+.12*sin(1.61*m.phase));
    }
    a[i]=s*fade(t*9);
    // Brief groan of a second, more distant surface. Let it catch then buckle
    // well after the knock, so the tail has a direction of its own.
    const flex=421+86*exp(-t*1.9)-169*fade((t-.83)/1.14)+4.8*sin(14*t);
    wire+=tau*(flex+noise()*3)/hz;
    shadow+=tau*(flex*.47+noise()*2)/hz;
    const bloom=pulse(t-1.04,t<1?.42:.61)*fade(5*t);
    a[i]+=bloom*(.044*sin(wire+.18*sin(wire*1.97))+.046*sin(shadow));
  }
  // Uneven return times from the walls, then a dispersed, darker tail.
  const wet=empty(3.54);
  for(const delay of [683,971,1223,1471,1789,2089,2587,3473]){
    const line=new Float64Array(delay);
    let back=0;
    for(let i=0;i<a.length;i++){
      const j=i%delay;
      back=.37*back+.63*line[j];
      line[j]=a[i]+back*exp(-delay/(hz*.51));
      wet[i]+=back*.29;
    }
  }
  for(const delay of [51,127,321,496,751]){
    let line=new Float64Array(delay);
    for(let i=0;i<a.length;i++){
      const j=i%delay, v=wet[i]+line[j]*.63;
      wet[i]=line[j]-.63*v;line[j]=v;
    }
  }
  for(let i=0;i<a.length;i++)a[i]=(.48*a[i]+wet[i])*fade((a.length-i)/(.62*hz));
  save('aside',a,.32);
}
vault();

function deck(name,length,peak,build){
  const a=empty(length);
  function put(at,seconds,sample){
    const k=Math.round(at*hz);
    for(let j=0;j<seconds*hz && j+k<a.length;j++)a[k+j]+=sample(j/hz,j);
  }
  // Contact with a rubber dome and the travel of a plastic shell. Short
  // pressure envelopes keep the button soft, with no ringing case modes.
  function press(at,level,down){
    const pad=resonance(429,396),edge=resonance(1640,900);
    put(at,.058,t=>{
      const x=noise(),p=t/(down ? .011 : .008);
      return level*(.36*pad(x)*p*exp(1-p*1.45)+.34*edge(x)*pulse(t-.011,.0047));
    });
  }
  function slide(at,duration,level,out){
    const shell=resonance(1140,610),hiss=resonance(2440,1150);
    const friction=resonance(114,123);
    put(at,duration,t=>{
      const f=t/duration,s=out?1-f:f;
      const x=noise(),v=.46+.54*s;
      const grain=.78+.16*sin(83*t+2*sin(36*t))+.06*tanh(friction(noise()));
      return level*grain*(shell(x)*.57+hiss(x)*.68*v)*sin(PI*f)*(.5+s);
    });
  }
  function seat(at){
    slide(at,.187,.36,false);
    press(at+.178,1.05,true);
    press(at+.204,.39,false);
  }
  function release(at){
    press(at,.98,false);
    slide(at+.019,.19,.43,true);
  }
  // A brief change in the voltage underneath the switch. The flyback
  // whine dies away into television snow, faster when the power cuts.
  function tube(up){
    press(.002,.73,up);
    const snow=resonance(2180,2430),air=resonance(782,860);
    put(.025,up ? .54 : .39,t=>{
      const body=sin(tau*(83*t+(up ? -.18 : .28)*exp(-32*t)))+.4*sin(tau*167*t);
      const glass=sin(tau*t*(up?2080+683*t:1820-2600*t));
      const haze=.13*snow(noise())+.05*air(noise());
      return fade(t*66)*(.26*body*exp(-t*8)+.033*glass*exp(-t*12)+
        haze*(pulse(t-(up ? .107 : .04),up ? .081 : .037)+.34*exp(-t*7)));
    });
  }
  // Fleeting electrical feedback from the keypad. No percussive attack.
  function key(f,drift,duration,gain){
    put(.002,duration,t=>{
      const v=t/duration;
      return gain*sin(tau*t*(f+drift*v*.5))*fade(t*280)*(1-v)**2;
    });
  }
  build({press,slide,seat,release,tube,key,put});
  save('console-'+name,a,peak);
}
deck('open',.13,.31,({press,key})=>{press(0,.45,false);key(510,318,.104,.135);});
deck('close',.12,.28,({press,key})=>{press(0,.5,true);key(467,-198,.09,.138);});
deck('select',.074,.21,({press,key})=>{press(0,.42,true);key(879,-96,.047,.13);});
deck('insert',.27,.46,({seat})=>seat(0));
deck('eject',.245,.43,({release})=>release(0));
deck('swap',.558,.45,({release,seat})=>{release(0);seat(.256);});
deck('power',.58,.46,({tube})=>tube(true));
deck('stop',.43,.41,({tube})=>tube(false));
deck('jam',.21,.28,({press,put})=>{
  press(0,.48,true);
  put(.008,.18,t=>.18*tanh(2.7*sin(tau*t*(151-115*t)))*(.69+.31*sin(111*t))*fade(156*t)*fade((.18-t)*21));
});
