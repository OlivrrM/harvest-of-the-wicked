// Washed Larvae. Four claws catching and dragging, serrated plates rubbing
// and a leaky throat. All cues are made at native rate. Run from the project root.
const {hz,rand,noise,resonance,save,reseed}=require('./west-wood-audio.cjs');
const {PI,sin,cos,exp,round,min,max,pow,tanh}=Math, tau=2*PI;
let out;
function start(seconds,seed){
  reseed(seed);
  out=new Float64Array(round(seconds*hz));
}
function layer(at,dur,fn){
  const n=round(hz*dur),base=round(hz*at);
  for(let i=0;i<n&&base+i<out.length;i++)
    out[base+i]+=fn(i/hz,i/n)*min(1,i/4,(n-i)/32);
}
function finish(name,level){
  let low=0;
  for(let i=0;i<out.length;i++){
    low+=.033*(out[i]-low);
    out[i]=tanh((out[i]-low)*1.28);
  }
  save(name,out,level);
}
// An imperfect shell strike with a hard edge, a hollow resonance and a soft pad.
function tick(at,amp,pitch=1,soft=0){
  const ring=resonance(1840*pitch,350),shell=resonance(625*pitch,230);
  let p=0;
  layer(at,.076,(t,u)=>{
    const r=noise();
    p+=tau*pitch*(195+460*exp(-t*128))/hz;
    return amp*((.34*ring(r)+.24*r+.54*sin(p*3.1))*exp(-t*335)*(1-soft)+
      .55*shell(r)*exp(-t*136)+.45*sin(p)*exp(-t*109));
  });
}
// A comb of uneven catches over a continuous, papery scrape.
function rasp(at,dur,amp,rate,drift=0){
  const edge=resonance(2790,1200),body=resonance(1170,560);
  let phase=0,jitter=0;
  layer(at,dur,(t,u)=>{
    jitter=.91*jitter+.09*noise();
    phase+=tau*rate*(1+drift*u+jitter*.89+.11*sin(24*u))/hz;
    const r=noise(),rough=.04+.96*pow(.5+.5*sin(phase),8);
    return amp*sin(PI*u)**.68*rough*(.51*edge(r)+.59*body(r));
  });
}
// Air escapes through a pinched slit. The register breaks as the aperture closes.
function breath(at,dur,amp,freq,slope,pulse){
  const chest=resonance(362,190),wind=resonance(1760,780),throat=resonance(810,245);
  let p=0,q=0,jitter=0;
  layer(at,dur,(t,u)=>{
    jitter=.93*jitter+.07*noise();
    const r=noise(),w=sin(PI*u)**.72;
    p+=tau*freq*(1+slope*u+.055*sin(22*u)+jitter*.28)/hz;
    q+=tau*pulse*(1-.48*u+.23*sin(12*u)+jitter)/hz;
    const tremor=.06+.94*pow(.5+.5*sin(q),3);
    const hiss=.24*wind(r)+.52*throat(r)+.5*chest(r);
    const cry=.19*sin(p+1.31*sin(p*.54)+r*.29)+.081*sin(p*2.13);
    return amp*w*(tremor*hiss+(.17+.83*tremor)*cry);
  });
}
// Thin squeal of two plates sliding across one another. Slip instead of
// vibrato, with a second close resonance that breaks away under pressure.
function shrill(at,dur,amp,freq,fall){
  let p=0,q=0,slip=0;
  layer(at,dur,(t,u)=>{
    slip=slip*.963+.037*noise();
    const hz1=freq*(1-fall*u+.17*sin(5*u)+.24*slip);
    p+=tau*hz1/hz;
    q+=tau*(hz1*(1.09-.15*u)+78*slip)/hz;
    const jerk=.52+.48*cos(104*t+3*sin(41*t)+15*slip);
    return amp*sin(PI*u)**.6*(.29+.71*jerk)*(sin(p+sin(2.28*p)*.3)+.54*sin(q));
  });
}
function tear(at,dur,amp,count){
  for(let i=0;i<count;i++){
    const f=310+rand()*830,span=.013+rand()*.029;
    const gain=amp*(.09+.32*rand()),start=at+dur*(i+rand())/count;
    let p=0;
    layer(start,span,(t,u)=>{
      p+=tau*f*(1.23-u*.71+noise()*.21)/hz;
      return gain*(sin(p)+.48*noise())*exp(-5*u);
    });
  }
}
function feet(at,dur,amp){
  const scale=1.06+rand()*.32;
  for(const t of [.01,.19,.56,.86]){
    const hit=at+dur*(t+rand()*.092);
    tick(hit,amp*(.42+rand()*.53),scale*(.72+rand()*.65),.25);
    tick(hit+.007+rand()*.009,amp*.41,scale*1.26);
  }
  rasp(at+.018,dur*.89,amp*.32,95+rand()*51,-.54);
}
for(let i=1;i<=4;i++){
  start(.34,1200+i);
  feet(0,[0,.24,.278,.201,.281][i],.84);
  if(i===3) tick(.248,.49,1.38);
  if(i===4) rasp(.017,.195,.53,69,.51);
  finish('step-larva-'+i,.65);
}
for(let i=1;i<=2;i++){
  start(.98,1300+i);
  feet(.002,.16,.9);
  rasp(.055,.32,.68,23+i*6,1.34);
  breath(.038,.35,.8,219+i*23,1.13,32);
  breath(.275,.59,1.13,756-i*74,-.77,33+i*5);
  rasp(.24,.52,.59,52,-.76);
  for(const t of [.26,.291,.327,.41,.475,.577,.735,.866])
    tick(t+rand()*.013,.47+rand()*.41,.78+rand()*.64);
  shrill(.164,.43+i*.062,.152,i===1?1110:893,i===1?.44:.26);
  finish('alert-larva-'+i,.74);

  start(.395,1400+i);
  rasp(0,.098,.84,97,-.42);
  tick(.038,.85,1.37);
  tick(.071,1.65,.77);
  tick(.083,1.22,1.29);
  tear(.079,.109,1.09,22);
  breath(.061,.204,.94,295+i*44,-.64,54);
  feet(.154,.195,.51);
  finish('pincer-'+i,.88);
}
start(.36,1500);
tick(.001,1.12,.71);
tear(.008,.116,.88,17);
breath(.009,.228,1.05,689,-.69,78);
rasp(.024,.26,.92,80,-.8);
tick(.131,.67,1.3);
tick(.204,.42,1.17);
shrill(.022,.144,.122,1030,.43);
finish('larva-hit',.82);

start(1.26,1600);
tick(.002,1.54,.66);
tick(.028,.95,1.18);
tear(.012,.23,1.2,38);
breath(.026,.51,1.08,714,-.81,61);
rasp(.061,.38,.98,115,-.71);
breath(.265,.64,1.12,227,-.54,29);
tear(.32,.27,.76,28);
feet(.34,.25,1.05);
feet(.59,.316,.72);
tick(.972,.42,1.08);
tick(1.128,.26,.77);
shrill(.077,.689,.212,1167,.58);
finish('larva-death',.9);

start(.42,1700);
tick(.001,.91,1.16);
tear(.005,.13,.92,22);
breath(.008,.259,1.2,378,-.5,65);
rasp(.018,.336,.88,73,-.77);
tick(.08,.71,1.32);
tick(.103,.58,.83);
finish('larva-spit',.78);

start(.576,1800);
tick(.003,.95,.62,.69);
tear(.001,.138,1.04,33);
rasp(.001,.193,.84,91,.63);
rasp(.035,.502,.32,127,-.82);
tear(.095,.241,.22,25);
finish('larva-spit-land',.75);
