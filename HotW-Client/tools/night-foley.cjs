// Non-musical foley. Original mono 11,025 Hz, one tile is one yard.
const {hz,rand,noise,resonance,save,reseed}=require('./west-wood-audio.cjs');
const {PI,sin,cos,exp,pow,min,max,abs,tanh,round}=Math,T=2*PI;
const buf=d=>new Float64Array(round(d*hz));
function mix(a,at,d,fn){
 const s=round(at*hz),n=min(round(d*hz),a.length-s);
 for(let i=0;i<n;i++)a[s+i]+=fn(i/hz,i/n)*min(1,i/11,(n-i)/52);
}
function air(a,at,d,f,b,v,shape=(u,t)=>sin(PI*u)){
 const filter=resonance(f,b);
 mix(a,at,d,(t,u)=>filter(noise())*v*shape(u,t));
}
function thud(a,at,f,vol,decay,grain=.64){
 const r=resonance(f*1.68,.9*f);
 mix(a,at,decay*6,(t,u)=>vol*exp(-t/decay)*(grain*r(noise())+sin(T*f*t+.9*(1-exp(-285*t)))));
}
function drops(a,at,span,count,freq,v){
 for(let k=0;k<count;k++){
  const f=freq*(.48+rand()*1.55),gain=v*(.08+.92*rand()),len=.008+rand()*.036;
  mix(a,at+span*rand(),len,(t,u)=>gain*sin(T*f*t*(1+.31*u))*sin(PI*u)*exp(-u*2));
 }
}
function wet(a,at,d,v,f){
 const r=resonance(650,480);
 let phase=0;
 mix(a,at,d,(t,u)=>{
  phase+=T*f*(.76+.51*sin(u*PI*1.4)+.08*noise())/hz;
  const suction=tanh(1.6*sin(phase)+.3*noise());
  return v*(suction*.21+r(noise())*(.64+.38*sin(phase)))*sin(PI*u);
 });
 drops(a,at,d,round(d*196),f*4.7,v*.65);
}
function echo(a,scale){
 for(const [time,gain] of [[.041,.27],[.078,-.25],[.137,.18],[.216,.14]]){
  const n=round(time*hz);let low=0;
  for(let i=n;i<a.length;i++){low+=.53*(a[i-n]-low);a[i]+=low*scale*gain;}
 }
}
// Rummaging through remains. Pull, rake, wrench loose. No pitched water drops.
reseed(917);
{
 const a=buf(.78);
 for(const [at,d,v] of [[0,.138,.93],[.085,.19,.69],[.286,.235,1],[.532,.16,.57]]){
   // Muffled weight on contact, then fibres snag and give under tension.
   air(a,at,.17,148,145,.26*v,(u,t)=>exp(-23*t));
   air(a,at,d,363,315,.45*v,(u,t)=>sin(PI*pow(u,.62)));
   air(a,at,d,1180,920,.12*v);
   let pos=.01;
   while(pos<d){
     const strength=(.12+rand()**2*1.22)*v*pow(sin(PI*pos/d),.54);
     const width=.006+.021*rand();
     air(a,at+pos,width,490+680*rand(),700,strength,(u,t)=>exp(-3*u));
     for(let k=0;k<4;k++)
       air(a,at+pos+rand()*.01,.003+.008*rand(),1750+1440*rand(),1240,strength*.75);
     pos+=.003+.022*rand()*(1-pos/d);
   }
 }
 air(a,.493,.175,162,155,.46,(u,t)=>exp(-t*20));
 save('loot-remains',a,.82);
}
reseed(1923);
for(const kind of ['road','grass','earth','boards','tile','wade','sand','snow','mud','paws','scurry']){
 for(let take=1;take<=4;take++){
  const a=buf(.33),r=1+.115*noise();
  const soft=['sand','snow','grass','earth','mud'].includes(kind);
  if(kind==='paws'||kind==='scurry'){
    for(const t of [0,.021,.065]){thud(a,t,kind==='paws'?186*r:428*r,.22,.009);air(a,t,.046,1660,1450,.52);}
  }else if(kind==='wade'){
    wet(a,.008,.134,.44,128*r);
    air(a,.031,.195,1490,1170,.63);drops(a,.05,.21,67,1200,.32);
  }else{
    thud(a,.004,95*r,soft?.26:.44,.025);
    thud(a,.056*r,153*r,.18,.017);
    air(a,0,.12,390,340,1.17,(u,t)=>exp(-t*28));
    if(soft){
      const f={grass:2140,sand:1560,snow:2480,earth:1100,mud:770}[kind];
      air(a,0,.135*r,f,f*.64,.98,(u,t)=>sin(PI*pow(u,.58))*(.72+.3*sin(144*t)));
      for(let j=0;j<24;j++)air(a,.11*rand(),.007+rand()*.021,f*(.38+rand()),600,.2+rand()*.6);
      if(kind==='mud')wet(a,.075,.112,.52,133*r);
      if(kind==='grass')air(a,.07,.122,3100,1700,.31);
      if(kind==='snow')air(a,.056,.111,688,210,.37);
    }else{
      const f={boards:174,road:313,tile:490}[kind]*r;
      thud(a,0,f,.4,kind==='boards'?.037:.012);
      thud(a,.058*r,f*1.4,.18,.013);
      air(a,.001,.054,f*3.8,950,.58);
      if(kind==='road')for(let j=0;j<15;j++)air(a,.088*rand(),.012,980+rand()*1190,930,.56);
      if(kind==='tile')echo(a,.55);
      if(kind==='boards')air(a,.036,.11,705*r,73,.25);
    }
  }
  save('step-'+kind+'-'+take,a,.7);
 }
}
for(const kind of ['enter','leave']){
 const a=buf(.52);
 air(a,0,.28,660,540,.76);air(a,.034,.29,1880,1460,.48);
 drops(a,0,.384,135,kind==='enter'?734:1288,.36);
 thud(a,.014,99,kind==='enter'?.64:.31,.04);
 save('water-'+kind,a,.73);
}
// Roof leak striking damp boards. A tiny spray, soft contact and a dull
// floor resonance, without the rising whistle of a drop hitting a pool.
reseed(4315);
for(let take=1;take<=3;take++){
 const a=buf(.48),scale=1+.13*noise();
 air(a,.001,.042,2310*scale,715,.32,(u,t)=>exp(-130*t));
 air(a,0,.08,825*scale,235,.24,(u,t)=>exp(-71*t));
 air(a,.003,.119,349*scale,180,.104,(u,t)=>exp(-43*t));
 const ring=1120*scale;
 mix(a,.002,.039,(t,u)=>.205*sin(T*ring*t)*exp(-131*t));
 for(let i=0;i<19;i++){
   const s=rand();
   air(a,.006+.062*s*s,.004+.012*rand(),1550+1950*rand(),1280,.13*(1-s));
 }
 air(a,.021,.075,2410,1170,.08);
 echo(a,.59);
 save(take===1?'roof-drip':'roof-drip-'+take,a,.66);
}
reseed(1627231277);
{
 const a=buf(.97);
 for(const t of [0,.105,.218,.346,.494,.667]){
   const v=.95-t*.84;
   air(a,t,.086,322,299,v);air(a,t+.035,.096,1290,1230,.47*v);
   thud(a,t,92,.28*v,.02);
 }
 save('perch-flight',a,.73);
}
// Alert calls use a jagged voice source, breaths and species-specific resonances.
function call(a,at,d,start,end,curve,rough,peaks,v){
 let ph=0;
 const tract=peaks.map((f,i)=>resonance(f,i?214:117));
 mix(a,at,d,(t,u)=>{
   const f=start+(end-start)*u+curve*sin(PI*u)+rough*start*.08*sin(113*t);
   ph+=T*f*(1+rough*.21*noise())/hz;
   const src=(pow(.5+.5*cos(ph),5)-.245)*(1+rough*sin(.5*ph))+.25*rough*noise();
   let b=0;
   for(const r of tract)b+=r(src);
   return tanh(2.2*b+.28*src)*v*pow(sin(PI*u),.57);
 });
}
// Stable per-species seeds so changing one voice does not regenerate the rest.
const alertSeed={dog:9001,rat:8219,grub:817,crow:3832378083,wild:1384806507,human:3549261363};
for(const kind of ['dog','rat','grub','crow','wild','human'])for(let i=1;i<=2;i++){
 const a=buf(.91),r=i===1?1:.85;
 if(i===1)reseed(alertSeed[kind]);
 switch(kind){
 case 'dog':
  air(a,0,.39,720,420,.23);
  call(a,.018,.53*r,82,74,31,1,[326,683,1430],.81);
  call(a,.386,.155,111,79,17,.78,[354,945],.53);break;
 case 'rat':
  // Incisors rasp under a ripped, descending screech. Avoid the upward squeak.
  air(a,0,.36,2750,1530,.88,(u,t)=>pow(sin(PI*u),.6)*(.7+.3*sin(211*t)));
  air(a,.085,.426,1340,960,1.08,(u,t)=>sin(PI*pow(u,.63)));
  call(a,.006,.274*r,956*r,372,i===1?177:65,.84,[1190,2100,2920],.88);
  call(a,.021,.345*r,319*r,128,37,1.26,[571,1390,2190],.51);
  for(const t of [.002,.027,.061,.294,.32])air(a,t,.034,2350,1170,1.47);
  break;
 case 'grub':
  // A throat opening in two stages, buzzing through a constriction.
  air(a,0,.22,432,328,1.08);
  call(a,.01,.153,65,97*r,8,1.1,[219,670,1740],.66);
  call(a,.126,.468*r,153*r,50,25,1.23,[310,715,1240],1.02);
  call(a,.14,.381*r,76*r,44,-9,1.2,[168,381,1480],.48);
  for(const [f,b] of [[761,445],[1610,855],[2410,1330]])
    air(a,.095,.532*r,f,b,1.86,(u,t)=>sin(PI*u)*(.64+.36*sin(231*t-95*t*t)));
  break;
 case 'crow':
  air(a,0,.31,1550,970,.49);
  call(a,.042,.364,494*r,352*r,96,.77,[1130,1712,2550],1);
  call(a,.412,.14,390,261,46,.92,[884,1711],.44);break;
 case 'wild':
  call(a,0,.42,107,81,51*r,1.28,[323,623,1900],.93);air(a,.21,.33,1420,1030,.5);break;
 case 'human':
  air(a,0,.17,1310,900,.37);call(a,.042,.119,111,136*r,19,.48,[475,1340,2010],.78);
  call(a,.162,.16,133*r,83,21,.59,[420,950,1940],.87);break;
 }
 echo(a,kind==='rat'||kind==='grub'?.32:.61);save('alert-'+kind+'-'+i,a,.77);
}

// Out-of-phase loops of air through trees, broken wire and an empty room.
// Bake a two-second equal-power overlap so gusts keep moving across the join.
function bed(name,length,bands){
 const a=buf(length+2),n=round(length*hz),pad=a.length-n;
 for(const [f,b,v,speed] of bands){
  const r=resonance(f,b),p=rand()*T;
  for(let i=0;i<a.length;i++){
    const t=i/hz, gust=.57+.24*sin(t*speed+p)+.19*cos(t*speed*1.79+.6*sin(t*1.86));
    a[i]+=r(noise())*gust*v;
  }
 }
 if(name==='night'){
   for(let s of [1,4,8,14,18,23])for(let j=0;j<6;j++){
     const at=s+.137*j+.017*noise();
     air(a,at,.084,3290+noise()*160,72,.082);
     air(a,at+.03,.074,2850,94,.044);
   }
   // Wind through a slack power line. Narrow, sliding resonances, a
   // second distant reflection bending away from the first, then silence.
   for(const [s,d,f0,sign] of [[2.3,5,354,1],[12.4,6.3,302,-1],[21.3,4.4,231,1]]){
     for(let j=0;j<2;j++){
       let ph=0,breath=0;
       mix(a,s+.41*j,d,(t,u)=>{
         const f=f0+sign*43*sin(PI*u)-u*(21+25*j)+2*sin(5*t)+sin(13*t);
         ph+=T*(f+2*noise())/hz;
         breath+=.007*(noise()-breath);
         return (.058-.018*j)*sin(PI*u)**2*(.77+3*breath)*(.75*sin(ph)+.17*sin(ph*1.978));
       });
     }
   }
   // Breath moving along an open drain, distant and too slow to be human.
   for(let s of [3.6,15.3]){
     air(a,s,6.85,205,6,.23);
     air(a,s+.361,5.7,393,17,.13);
     air(a,s+1.28,4.11,1140,157,.047);
   }
 }
 if(name==='day')for(let j=0;j<22;j++){
    let t=rand()*length+.56;
    air(a,t,.27+rand()*1.63,1720,1480,.06);
    for(let k=0;k<9;k++)air(a,t+rand()*.32,.016,2260,1460,.09);
 }
 if(name==='room'){
   mix(a,0,length+2,(t,u)=>.071*sin(T*60*t)+.025*sin(T*120*t+.8*sin(t*1.8)));
 }
 for(let i=0;i<pad;i++)a[i]=a[i]*sin(PI*.5*i/pad)+a[n+i]*cos(PI*.5*i/pad);
 save('air-'+name,a.subarray(0,n),.8,true);
}
reseed(1661);
bed('day',19,[[111,78,.61,.7],[309,170,.26,.39],[856,530,.23,.8],[2100,970,.096,1.4]]);
bed('night',27,[[73,33,.87,.49],[134,77,.27,.79],[230,41,.21,.6],[570,202,.19,.82],[1380,851,.10,.97]]);
bed('room',13,[[94,85,.51,.64],[315,104,.23,.55],[1375,720,.103,.73]]);
for(let i=1;i<=3;i++){
 const a=buf(4.6);
 if(i===1){ // Wind bending a corroded metal gate.
   air(a,.05,2.73,171,8,.7);air(a,.26,2.08,501,14,.34);
   for(let j=0;j<19;j++)air(a,.32+j*.085+rand()*.1,.169,790+j*13,71,.19);
   thud(a,2.31,121,.36,.115);thud(a,2.52,166,.15,.086);
 }else if(i===2){ // Distant movement behind the tree line.
   for(let t of [.1,.47,.91,1.93]){
    air(a,t,.42,384,281,.42);air(a,t,.29,1170,940,.22);
    thud(a,t+.048,84,.3,.09);
   }
   air(a,.69,2.36,267,16,.35);
 }else{ // A breath catching in the wind. No words.
   for(let [at,d] of [[.1,1.45],[1.77,.22],[2.03,.96]]){
     air(a,at,d,420,130,.68);air(a,at,d,1640,590,.29);
     air(a,at+.045,d*.76,2540,610,.15);air(a,at,d,181,11,.53);
   }
 }
 echo(a,1.44);save('air-far-'+i,a,.69);
}
for(let i=1;i<=2;i++){
 const a=buf(1.8);
 for(let j=0;j<11;j++){
   const t=j*j*.006+.086*rand();
   thud(a,t,147+rand()*81,.15,.028);
   air(a,t,.11,407+j*16,59,.41);
 }
 air(a,0,.883,160,34,.33);echo(a,1);
 save('air-creak-'+i,a,.69);
}


// Far field. Diffuse, staggered reflections with progressive high frequency loss.
// Leave enough headroom after the source for the sound to recede into the woods.
function distant(id,src){
 const a=buf(src.length/hz+2.6);
 for(let j=0;j<96;j++){
   const at=j===0?0:.057+.0019*j+.00021*j*j;
   const delay=round(at*hz),level=j===0?.64:noise()*.52*exp(-at*1.91);
   let lo=0,hi=0;
   for(let k=0;k<src.length;k++){
     lo+=(src[k]-lo)*(.48/(1+at*3.8));
     hi+=(lo-hi)*.064;
     a[k+delay]+=(lo-.84*hi)*level;
   }
 }
 save('air-far-'+id,a,.65);
}
reseed(1685);
{
 // Something hits a sheet of corrugated iron. A slower answer, much further off.
 const a=buf(3.37);
 for(const [at,v] of [[0,1],[.19,.48],[.53,.82],[1.97,.37]]){
   air(a,at,.26,271,250,v,(u,t)=>exp(-42*t));
   for(const [f,b,d] of [[141,8,.88],[239,12,.54],[613,9,1.16],[957,23,.64]])
     air(a,at,d,f,b,v*.78,(u,t)=>exp(-5*u));
 }
 distant(4,a);
}
{
 // A strained call wavers almost out of hearing, then breaks off.
 const a=buf(3.9);
 let p=0,q=0;
 const tract=resonance(810,194);
 mix(a,.04,3.31,(t,u)=>{
   const f=319+99*sin(PI*pow(u,.58))-111*u+7*sin(t*24+sin(t*8))+13*sin(4.3*t);
   p+=T*(f+noise()*16)/hz;
   q+=T*(f*1.023+2*sin(3*t))/hz;
   const pressure=pow(sin(PI*pow(u,.6)),1.4)*(.85+.15*sin(7*t))*(1-.92*exp(-125*(t-1.93)**2));
   return (.26*sin(p)+.15*sin(q)+.49*tract(tanh(2*sin(p))+.68*noise())+.1*sin(p*2))*pressure;
 });
 air(a,.03,2.47,795,63,.54);
 distant(5,a);
}
{
 // Slow metal dragged over rough ground, scraping to a halt.
 const a=buf(3.89);
 for(let k=0;k<107;k++){
   const t=k*.011+k*k*.00019;
   const v=.18+.8*rand();
   air(a,t,.14,180+rand()*167,98,v);
   air(a,t,.1,790+k*2.4,40,.72*v);
 }
 air(a,.12,3.06,160,9,.83);
 thud(a,3.32,88,.26,.104);
 distant(6,a);
}
{
 // Ragged almost-speech in a storm drain, broken into breaths.
 const a=buf(3.3);
 for(const [at,d,f] of [[.02,.42,831],[.38,.18,1250],[.57,.6,570],[1.43,.38,931],[1.75,1.05,452]]){
   air(a,at,d,f,120,.78);
   air(a,at,d,f*2.11,480,.65);
   call(a,at,d,98,62,-8,1.31,[257,f,2120],.17);
 }
 distant(7,a);
}
{
 // Several voices answering each other across the water.
 const a=buf(4.93);
 for(const [s,d,f] of [[0,2.84,172],[.69,2.48,231],[2.62,2.16,136]]){
   let p=0;
   mix(a,s,d,(t,u)=>{
     p+=T*(f*(.93+.37*sin(PI*u)-.13*u)+sin(t*17)*2+noise()*8)/hz;
     return (sin(p)+.35*sin(p*2.02)+.17*sin(p*3))*sin(PI*u)**2*.17;
   });
   air(a,s,d,f*1.21,17,.81);
 }
 distant(8,a);
}
