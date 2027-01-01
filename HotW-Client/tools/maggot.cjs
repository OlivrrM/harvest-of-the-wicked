// Run node HotW-Client/tools/maggot.cjs at the repository root.
// Orthographic pre-render. Low, folded cuticle, folded hood and recessed sucking mouth. Dimensions in sprite pixels before supersampling.
const {PI,sin,cos,abs,pow,exp,max,min,floor,sqrt,hypot}=Math;
const {project,png,W,H,root,tau,mix,clamp}=require('./creature-render.cjs');
function render(pose){
 return project(.91,mesh=>{
 const i=pose%6,t=i*tau/6,walk=pose>=6&&pose<12,bite=pose>=12&&pose<18,spit=pose>=18;
 const gape=bite?[.35,.73,1,.13,.19,.33][i]:spit?[.25,.45,.68,.92,.65,.26][i]:.48+.16*cos(t+.28);
 const heave=spit?[0,.3,.65,1,.1,0][i]:0;
 const thrust=bite?[-2,-4,-5,10,5,1][i]:spit?[-1,-2,-4,-4,8,3][i]:walk?3*cos(t):.45*sin(t);
 const lift=bite?[1,3,6,1,-1,0][i]:spit?[1,3,4,6,3,0][i]:walk?1.4*sin(t):.7*cos(t);
 // A wave travels from the narrow tail forward. Let the collar turn to show the mouth.
 const girth=u=>1.6+19*pow(sin(u*2.41),.84);
 // Flatten the dorsal arch without narrowing the flanks or moving the belly off the ground.
 const height=u=>1-.19*sin(PI*u);
 const center=u=>[-40+62*u+thrust*u*u+(walk?4*sin(t-5*u)*(1-u):0),
   girth(u)*height(u)+.7+lift*u**3+(walk?1.9*sin(PI*u)*sin(t-u*5):0),-9+15*u+4*u**5+1.4*sin(5*u+t)*(1-u)];
 const radius=u=>girth(u)+heave*1.9*u**3;
 mesh(220,80,(u,a)=>{
   const [x,y,z]=center(u),wave=walk?sin(t-6*u):0, fold=tau*(8.15*pow(u,.86)+.08*wave+.07*sin(3*a+u*14)+.15*cos(a));
   const seam=pow(.5+.5*cos(fold),5),wrinkle=sin(13*a+u*11+sin(fold))+.3*sin(30*a+u*17);
   const r=radius(u)*(1-.086*seam+.035*wave)+.46*wrinkle;
   const fleck=sin(53*a+u*163)*sin(117*a-u*258),spot=exp(-pow((a-1.75+.13*sin(u*19))/.115,2))*pow((1-cos(fold))*.5,4);
   // Pallid, stretched skin over deep wine-red seams. Texture the spiracles
   // in fold space so they close and travel with the peristaltic wave.
   const shade=.42+.58*clamp(.73+cos(a));
   const bruise=clamp(.38+.29*sin(7*a+17*u)+.39*cos(5*a-36*u));
   const ridge=pow(.5+.5*cos(fold-1.6),6)*clamp(cos(a)+.38);
   const vein=pow(.5+.5*cos(16*a-27*u+2*sin(5*a+47*u)),16)*bruise;
   const slit=(a-1.22+.11*sin(17*u)+.04*cos(37*u))/.158;
   const pit=slit*slit+2.1*(1+cos(fold+.3));
   const rot=exp(-pit*.48)*clamp((u-.19)*6);
   const edge=exp(-((pit-1.15)**2)*3)*clamp(1.55-slit)*rot;
   const scab=clamp(.55*bruise+.6*seam+.5*vein+.28*fleck);
   const value=(.95+.05*wrinkle-.48*seam-.6*spot+.21*fleck-.36*vein+.04*sin(a*9-u*44))*
     (.55+.45*min(1,2*u))*shade*max(.055,1-1.47*rot);
   const glint=37*ridge+68*edge;
   return [x-.75*r*sin(a)*u**3,y+r*cos(a)*height(u),z+r*sin(a)*(1-.31*u**3),
     (151-8*bruise)*value+glint+10+13*scab,
     (126-54*scab)*value+glint-16*seam,
     (106-27*scab)*value+glint*.95+6*bruise-7*seam];
 },.24);
 const [cx,cy,cz]=center(1),mouth=3.25+5.8*gape;
 function local(dt,v,h,color){return [cx+.6*dt-.8*h,cy+v+.12*dt,cz+.8*dt+.6*h,...color]}
 // The dry hood pinches in around a wet, nearly black, puckered throat.
 const rings=[[0,radius(1),116,81,70],[2,13.6+heave,63,31,33],[4,13.6+heave,141,104,88],
 [7,12.6+gape,149,115,94],[9,10+2*gape,106,67,60],[9.8,mouth+1.7,62,27,33],
 [8,mouth+1,72,20,24],[8,mouth,206,103,95],[7,mouth*.83,134,37,48],
 [5,mouth*.69,47,8,20],[3,mouth*.54,24,5,13],[1,0,6,1,6]];
 mesh(rings.length-1,88,(u,a)=>{
   const [d,r,...color]=rings[Math.round(u*(rings.length-1))],w=sin(8*a+u*3)+.6*sin(17*a-u*7);
   const folds=sin(a)**2*exp(-((u-.43)**2)/.037),rim=1+w*.026;
   const tone=(.97+w*.1-.18*max(0,-cos(a)))*(1-.45*pow(abs(cos(a)),26)*sin(PI*u));
   return local(d+1.8*folds+w*u*.64,r*cos(a)*rim-(u>.35?1:0),r*sin(a)*rim,
     color.map((v,k)=>v*tone*(1-.38*pow(.5+.5*cos(11*a+sin(u*8+a*3)),9))+(k===0?9:0)));
 },.24);
 function pod(d,v,h,len,tall,wide,color,wet){
   mesh(12,20,(u,a)=>local(d+len*cos(PI*u),v+tall*sin(PI*u)*cos(a),h+wide*sin(PI*u)*sin(a),color),wet);
 }
 // Short uneven, inward-curled hooks. Put the lit tips in front of the rim.
 for(let j=0;j<9;j++){
   const a=(j+.37)/9*tau+.074*sin(j*3.4);
   mesh(8,8,(u,b)=>{
     const rad=mouth+.46-u*(3.95+1.24*sin(j*11))*(.56+.72*gape);
     const width=1.39*pow(1-u,.69),v=a+.21*u*u;
     const d=9.6+sin(2.54*u)*3.4+width*sin(b);
     const f=.42+.83*sqrt(u);
     return local(d,rad*cos(v)-1+width*cos(b)*sin(v),rad*sin(v)-width*cos(b)*cos(v),[244*f,212*f,168*f]);
   },.28);
 }
 if(heave)pod(6+heave*3,-1,0,heave*5,heave*6.2,heave*6.7,[84,118,32],.36);
 for(let j=0;j<2;j++){
   const h=(j-.5)*mouth*.76,v=-1-sqrt(mouth*mouth-h*h),len=3.1+1.8*sin(j*11+t);
   const color=j===1?[132,40,41]:[127,121,68];
   pod(9,v-len*.5,h,.55,len*.71,.55,color,.55);pod(9,v-len,h,.8,1,.7,color,.62);
 }
 });
}
const atlas=Array.from({length:24},(_,i)=>render(i));
png(root+'Resources/HotW/Motion/maggot.bytes',6,4,atlas,W,H);
const sheet=[0,3,6,9,null,null,14,15,null,null,null,null,null,null].map(i=>atlas[i]);
png(root+'Art/Sheets/maggot.png',2,7,sheet,W,H);
png('HotW-Server/tools/HotW.Designer/wwwroot/sprites/maggot.png',2,7,sheet,W,H);


// Point-sampled bile. Each frame has a dark, folded edge and a tiny wet highlight.
function glob(index){
 const cells=16, out=Buffer.alloc(cells*cells*4), phase=index*PI/2, row=floor(index/4);
 for(let j=0;j<cells;j++)for(let i=0;i<cells;i++){
   const x=(i-7.5)*(1+.23*row),y=j-7.5,angle=Math.atan2(y,x);
   const grain=sin(17*i+45*j+phase)*cos(7*i-9*j);
   if(row===2){
     // A torn, tapering thread of slime, read from tail to head.
     const t=i/15,dist=abs(y+sin(t*7+phase)*.7);
     const a=clamp(.52+3.7*t*t-dist+grain*.75);
     if(a>0)out.set([67+51*t+20*grain,96+53*t+24*grain,27+18*t,250*a*sqrt(t)],4*(i+j*cells));
     continue;
   }
   const d=hypot(x,y)-.65*sin(3*angle+phase)-.32*cos(5*angle-phase);
   if(d>5.75)continue;

   const edge=clamp((5.85-d)*.68),wet=exp(-((x+2)**2+(y+2.5)**2)*.52);
   const l=(.72-.038*(x+y)+.21*grain)*edge;
   out.set([20+72*l+75*wet,24+101*l+78*wet,8+25*l+38*wet,255],4*(i+j*cells));
 }
 return out;
}
// The ground footprint is three times as wide as the airborne glob. Keep the
// same world pixel size while preserving the 16 px profile on the flying cells.
function oozeTile(index){
 const cells=48,out=Buffer.alloc(cells*cells*4), phase=index*PI/2;
 if(index<12){
   const tile=glob(index);
   for(let j=0;j<cells;j++)for(let i=0;i<cells;i++){
     const at=(floor(i/3)+floor(j/3)*16)*4;
     tile.copy(out,(i+j*cells)*4,at,at+4);
   }
   return out;
 }
 // A thin slick with uneven lobes and stray beads. Only the upper edges
 // catch the light. Leave gaps through which the ground still shows.
 const lobes=[[0,0,9],[6,2,6],[-5,-6,5],[-8,4,5]];
 for(let k=0;k<20;k++){
   const a=2.4*k+.31*cos(17*k+phase),d=11+8*(.5+.5*sin(k*16+phase));
   lobes.push([d*cos(a),d*sin(a),1.1+2.4*pow(.5+.5*cos(8*k+phase),2)]);
 }
 function film(x,y){
   const u=x*cos(phase)+y*sin(phase),v=y*cos(phase)-x*sin(phase);
   let sum=0;
   for(const [cx,cy,r] of lobes)sum+=pow(r*r/(.35+(cx-u)**2+(cy-v)**2),2);
   return sum+.22*sin(u*1.32+v)*cos(v*2.1);
 }
 for(let j=0;j<cells;j++)for(let i=0;i<cells;i++){
   const x=i-23.5,y=j-23.5,d=film(x,y);
   if(d<1 || hypot(x,y)>23.5)continue;
   const grain=sin(17*i+45*j+phase)*cos(7*i-9*j);
   const lit=clamp(.31+.14*grain+.13*cos(x+.4*y)+.09*sin(y*2.3));
   const rim=film(x-.45,y-1.1)<1 && d>1.13;
   const glint=pow(clamp(.5+.5*cos(y*1.8+sin(.72*x)+.44*grain)),10);
   const wet=(rim ? .72 : .36*glint*clamp(grain+.16))*(.78+.21*grain);
   out.set([17+73*lit+125*wet,24+91*lit+136*wet,8+21*lit+56*wet,183+48*lit],(i+j*cells)*4);
 }
 return out;
}
png(root+'Resources/HotW/Effects/ooze.png',4,4,Array.from({length:16},(_,i)=>oozeTile(i)),48,48);
