const {hz,rand,noise,resonance,save}=require('./west-wood-audio.cjs');
const {sin,exp,PI,min,abs}=Math;
for(let key of ['locker-open','locker-close','locker-rent','locker-page','locker-shift','wire','fault','embers','coal','coin-lift','coin-place','pawn-bell','pawn-till','pawn-tray','maw-draft','maw-roar','scrap','pawn-tick','pawn-tock','pawn-glass','pawn-rustle','pawn-clutter','pawn-static','pawn-wind','atm-ready','atm-denied','atm-cash','barrel']){
 const track=new Float64Array(hz*(key==='embers'?2.27:key==='wire'?1.58:.93));
 function tap(at,d,f,q,level,metal=0){
  const body=resonance(f,q),i0=Math.floor(hz*at);
  for(let i=i0;i<track.length && i<i0+hz*d;i++){
   let t=(i-i0)/hz;
   track[i]+=level*exp(-t*6/d)*min(1,650*t)*(body(noise())+metal*sin(2*PI*f*t));
  }
 }
 if(key==='wire'||key==='fault'){
  let zap=key==='fault',live=0;
  const band=resonance(900,750);
  for(let i=0;i<track.length;i++){
   let t=i/hz;
   if(rand()<.005)live=rand();
   let phase=2*PI*t*60;
   track[i]=min(1,t*230)*exp(-t*(zap?6:1.2))*(.12*sin(phase)+.16*sin(phase*2)+live*live*(.18*sin(phase*9)+band(noise())*(zap?2.5:.68)));
  }
  if(zap)tap(.02,.68,122,80,3);
 }else if(key==='coal'||key==='embers'){
  for(let i=0;i<120;i++)tap(rand()*track.length/hz,.017+rand()*.1,400+2300*rand(),600,rand()*.36);
  for(let t=0;t<2.3;t+=.078)tap(t,1.25,97+rand()*90,93,.67);
  if(key==='coal')tap(.44,.54,144,120,4);
 }else{
  if(key.startsWith('atm-')){
   // Relay, sagging flyback and an uneven motor inside the steel cabinet.
   const cash=key==='atm-cash', deny=key==='atm-denied';
   const fan=resonance(208,77), grit=resonance(1890,690);
   let phase=0;
   tap(.001,.16,148,80,1.3,.21);
   tap(.032,.085,640,270,.36);
   for(let i=0;i<track.length;i++){
    const t=i/hz,drive=min(1,t*26)*exp(-t*(cash?2.2:3.7));
    phase+=2*PI/hz*(deny?89+18*exp(-t*5):cash?129+21*sin(27*t):161+37*exp(-t*11)-30*t);
    const wow=sin(t*13)*.8+.07*sin(t*61);
    const motor=.1*sin(phase)+.06*sin(phase*2.04+wow)+fan(noise())*.21;
    const whine=sin(phase*4.3+wow)+sin(phase*4.37-wow);
    track[i]+=drive*(motor+whine*(cash?.012:.031)+grit(noise())*(.122+.079*sin(t*51)));
   }
   if(cash){
    for(let i=0;i<19;i++){
     const at=.049+i*.026+.001*i*sin(i*.41);
     tap(at,.061,267+38*sin(i*.4),65,.49);
     tap(at,.057,1380,540,i%5?.18:.39);
    }
    tap(.578,.27,94,70,1.12,.22);
    tap(.621,.21,464,168,.49);
   }else if(deny){
    tap(.06,.4,96,46,1,.29);tap(.28,.41,79,51,1,.3);
   }else{
    tap(.06,.34,812,18,.13,.21);
    tap(.086,.43,791,17,.13,.19);
   }
   // A tired CRT whine, data chatter and a decaying, unstable power rail.
   // Gate the speaker like a modem. All pitches drift down under load.
   let carrier=0,brownout=0;
   const rate=deny?34:cash?68:46;
   for(let i=0;i<track.length;i++){
    const t=i/hz,j=Math.floor(t*rate);
    const bit=(Math.imul(j+17,0x45d9f3b)>>>12)&7;
    const load=deny?1:cash?.78:.61;
    const speed=deny?149:cash?387:466;
    carrier+=2*PI/hz*speed*(1-.13*t-.023*(1-exp(-t*14))+.008*sin(t*46));
    brownout+=2*PI/hz*(76-16*t+1.8*sin(t*19));
    const edge=min(1,t*95),drop=exp(-t*(cash?12:15))*edge;
    const chatter=sin(3*carrier)+sin(3.081*carrier+.41*sin(39*t))+.33*sin(5*carrier);
    const gate=bit<3?.08:bit*.145;
    const envelope=deny?.85+.15*sin(t*109):.47+.44*gate;
    const rasp=sin(carrier)+.61*sin(carrier*1.057)+.36*sin(carrier*2.06);
    const supply=.15*sin(brownout)+.069*sin(2*brownout)+.026*sin(7*brownout);
    const scan=sin(2*PI*(1710*t-206*t*t)+.25*sin(171*t));
    const signal=(deny?.27:.115)*rasp*envelope+.113*chatter*gate+supply*load
     +scan*(deny?.015:.07)*(.2+.8*gate);
    track[i]=track[i]*(cash?.58:.32)*exp(-t*(cash?5:9))+drop*signal;
    if(i>503)track[i]+=.11*track[i-504];
   }
  }else if(key==='pawn-static'){
   tap(.01,.12,405,115,.86);
   for(let i=0;i<97;i++){
    let at=.12+rand()*.61;
    tap(at,.057,570+rand()*1600,535,.36*abs(sin(at*11)));
   }
   tap(.39,.29,226,60,.7,.33);
   tap(.74,.14,311,115,1.02);
  }else if(key==='pawn-wind'){
   for(let k of [.11,.49])for(let i=0;i<5;i++){
    tap(k+i*.043,.078,1130+i*112,183,.48,.18);
    tap(k+i*.043+.01,.17,430,94,.71);
   }
  }else if(key==='barrel'){
   for(let i=0;i<18;i++)tap(rand()*.79,.219,87+rand()*109,131,.76);
   for(let i=0;i<27;i++)tap(rand()*.79,.062,660+rand()*1890,730,rand()*.27);
  }else if(key==='pawn-tick'||key==='pawn-tock'){
   const hi=key==='pawn-tick';
   tap(0,.022,hi?2970:2510,547,.74,.23);
   tap(.004,.052,hi?1840:1320,106,.93,.28);
   tap(.014,.064,hi?917:615,128,.26,.083);
   tap(.022,.025,3100,617,.36);
   tap(.024,.081,282,76,.15);
  }else if(key==='pawn-glass'){
   // A rim tips, rolls faster on its base and is caught in a handful of cloth.
   for(let [i,at] of [0,.16,.29,.39,.463,.516,.555].entries()){
    tap(at,.21,1560+4*i,101,.41-i*.045,.19);
    tap(at,.28,3290-i*4,53,.21-i*.019,.32);
    tap(at,.093,549,269,1.18-i*.114);
   }
   tap(.57,.34,153,105,1.45);
   for(let i=0;i<28;i++)tap(.527+rand()*.159,.065,375+rand()*980,512,.21);
  }else if(key==='pawn-rustle'){
   for(let at of [0,.196,.489]) {
    for(let i=0;i<53;i++)tap(at+.17*rand(),.045+rand()*.066,450+rand()*2300,600,rand()*.24);
    tap(at+.107,.24,191+rand()*60,111,.46);
   }
  }else if(key==='pawn-clutter'){
   for(let at of [0,.03,.127,.22,.246,.41,.55]){
    tap(at,.16,256+rand()*230,112,.76);
    tap(at,.12,1500+rand()*880,113,.34,.13);
   }
   tap(.576,.31,135,69,1.54);
  }else if(key.startsWith('coin')||key==='pawn-till'){
   const till=key==='pawn-till',lift=key==='coin-lift';
   if(till){tap(0,.4,151,87,1.6);tap(.32,.27,264,85,1.2,.22);}
   for(let i=0;i<(till?8:lift?3:5);i++){
    const at=(till?.07:0)+i*(lift?.024:.038)+rand()*.012;
    tap(at,.14,486,360,.74);
    tap(at,lift?.09:.26,1570+rand()*310,41,.56,.56);
    tap(at,.17,3120+rand()*330,35,.32,.33);
   }
  }else if(key==='pawn-bell'){
   for(let at of [0,.096]){
    tap(at,.64,870,32,.45,.64);tap(at,.77,1202,20,.22,.41);tap(at,.35,2325,20,.25,.25);
    tap(at,.17,213,155,.65);
   }
  }else if(key==='pawn-tray'||key==='scrap'){
   for(let i=0;i<12;i++)tap(rand()*.24,.15,280+rand()*750,213,.47);
   tap(.22,.24,key==='scrap'?165:110,93,1.4);
   if(key==='scrap')tap(.32,.45,506,48,.69,.21);
  }else if(key.startsWith('maw')){
   const big=key==='maw-roar';
   for(let i=0;i<28;i++)tap(.018*i,.55,(big?76:145)+i*5,113,.84*Math.sin(i*.112));
   for(let i=0;i<32;i++)tap(.12+rand()*.66,.18,470+rand()*1900,453,rand()*.34);
   if(big){tap(.055,.87,77,62,2.6,.19);tap(.12,.73,219,47,.75,.12);}
  }else{
  const soft=key==='locker-page'||key==='locker-shift';
  tap(0,.45,soft?460:155,140,1);
  for(let i=0;i<7;i++)tap(i*.02,.12,500+i*87,340,.22);
  if(!soft)tap(.13,.37,key==='locker-close'?96:250,78,1.31,.072);
  if(key==='locker-rent')for(let i=0;i<4;i++)tap(.11+.066*i,.59,1490+i*167,39,.52,.38);
  if(key==='locker-shift')tap(.095,.34,117,96,1.23);
  }
 }
 if(key.startsWith('atm-')){
  const seconds=key==='atm-ready'?.213:key==='atm-denied'?.168:.245;
  save(key,track.subarray(0,Math.round(hz*seconds)),.72);
 }else save(key,track,key==='wire'?.52:key==='pawn-rustle'?.46:.8);
}
// Rubber keys over a faint electrical contact. Keep these out of the shared
// sequence above so variation here doesn't change any environmental sounds.
for(let take=0;take<4;take++){
 const samples=new Float64Array(Math.round(hz*(.052+.005*take)));
 const body=resonance([298,254,344,282][take],156),snap=resonance(1410+121*take,610);
 for(let i=0;i<samples.length;i++){
  const t=i/hz,n=noise(),click=exp(-105*t),release=exp(-Math.abs(t-.022-.003*take)*225);
  samples[i]=min(1,1300*t)*(.95*body(n)*exp(-62*t)+.33*snap(n)*(click+.44*release)
   +.032*sin(2*PI*(523-22*take)*t)*exp(-99*t));
 }
 save('atm-key-'+(1+take),samples,.53);
}
