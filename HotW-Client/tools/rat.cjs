// node HotW-Client/tools/rat.cjs from the repository root. One mirrored profile at 64 px/tile.
const {project,png,H,root,tau,mix}=require('./creature-render.cjs');
const {PI,cos,sin,hypot,max,min,abs,exp}=Math;
// --size-only keeps the earlier face and coat at the enlarged render size.
const sinister=!process.argv.includes('--size-only');
const W=144; // Allow room behind the hips without changing the foot pivot.
const grey=[110,100,96],rootFur=[71,64,66],flesh=[134,76,71],ivory=[214,185,139];
const shade=(c,k)=>c.map(x=>x*k);
const line=(a,b,t)=>a.map((x,i)=>mix(x,b[i],t));
function rat(frame){
 const i=frame%6, run=frame>=6&&frame<12, hit=frame>=12, t=i*tau/6;
 const f=a=>a[i], spring=hit?f([-1,-3,2,6,5,2]):run?-1.2*cos(2*t):0;
 const rise=hit?f([1,5,4,-1,-2,-1]):run?.88*cos(2*t):.38*sin(t);
 const pant=hit?f([.4,1,.95,.68,.4,.2]):.18+.08*cos(t);
 return project(1.1,mesh=>{
   const plain=(x,y,z)=>[x,y,z];
   // Brindled guard hairs and patchy umber undercoat. Stable surface-space colour.
   function coat(u,a,col){
     const tufts=sin(a*21+5*u+sin(a*8+u*8))+sin(a*33+u*11)+sin(14*a-6*u);
     const k=.92+.135*tufts+.115*sin(11*u+3*a)+.081*cos(28*u+4*a);
     // Dark, clumped fur interrupted by sparse patches of exposed undercoat.
     const patch=sin(19*u+sin(5*a))+sin(6*a+5*u)+.45*tufts;
     return shade(col,sinister?k*(.925+.17*max(0,patch)-.1*max(0,-patch)):k);
   }
   function pod(pos,size,color,space=plain,wet=.04,fur=false){
     mesh(fur?42:12,fur?72:16,(u,a)=>{
       let h=cos(PI*u),b=sin(PI*u);
       const p=space(pos[0]+h*size[0],pos[1]+b*cos(a)*size[1],pos[2]+b*sin(a)*size[2]);
       return [...p,...(fur?coat(u,a,color):color)];
     },wet);
   }
   function tube(path,width,color,space=plain,n=18,wet=.12){
     mesh(n,10,(u,a)=>{
       const p=path(u),q=path(u+.001),[x,y,z]=q.map((k,j)=>k-p[j]);
       const ax=hypot(x,y)||.00001,len=hypot(x,y,z)||.00001;
       const r=width(u),c=cos(a)*r,s=sin(a)*r;
       return [...space(p[0]-c*y/ax-s*x*z/(ax*len),p[1]+c*x/ax-s*y*z/(ax*len),p[2]+s*ax/len),...color(u)];
     },wet);
   }
   const limb=(a,b,r,s,col,space)=>tube(u=>line(a,b,u),u=>mix(r,s,u),()=>col,space,9);
   // The highest point is the loin. The back runs down into the skull,
   // with a tucked waist between the planted haunch and the narrow chest.
   const hip=-10+spring*.23, shoulder=6+spring, stride=run?sin(t):0;
   const flick=hit?f([0,2,4,1,-2,-1]):0;
   tube(u=>[hip-7-39*u+1.55*u*sin(t-4*u),
     10-7*sin(PI*u)+10*u*u+u*(run?4:2.4)*sin(t-5*u)+flick*u,
     -2-5*sin(u*PI*1.4)+u*(run?7:4)*sin(t-6*u)],
     u=>2.06-1.33*u,u=>shade([143,94,86],.87+.19*sin(u*110)),plain,108);
   mesh(76,92,(u,a)=>{
     const v=sin(u*PI)**.48,loin=exp(-((u-.28)**2)*14);
     const x=mix(hip-10,shoulder+8,u);
     const top=10+2.7*loin+rise*u+.6*stride*(1-u);
     const r=v*(1+.022*sin(a*31+u*13)+.016*sin(21*a-u*9));
     const ridge=max(0,cos(a))**6;
     return [x,top+r*(cos(a)*(8.2+1.25*loin)+ridge*(1.15+.45*cos(39*u))),
       -2+3*u+r*sin(a)*(7+1.6*loin+.7*cos(8*u)),
       ...shade(coat(u,a,line(rootFur,grey,.63+.23*cos(a))),
         1-.31*exp(-((u-.62)**2)*65)*sin(44*u+2.8*cos(a))**4)];
   },.065);
   for(const side of [-1,1]){
     const gait=side*stride, lift=run?max(0,cos(t)*side)*4:0;
     const rear=[hip-2+5*gait,2+lift,side*6.6-1];
     pod([hip+1+gait,10+rise*.35,side*4-1],[7.7,8.3,4.7],shade(grey,.91),plain,.06,true);
     limb([hip+4+gait,10,side*6-1],rear,3.3,1.1,rootFur);
     pod(rear,[3.6,1.2,1.55],flesh);
     const swat=hit&&side===1;
     const paw=swat?[f([9,11,18,27,24,15]),f([7,16,18,11,6,3]),f([10,12,14,13,10,8])]:
        [shoulder+4-5*gait,2+(run?max(0,-side*cos(t))*4:0),1+side*6.8];
     const elbow=[shoulder-2,7+rise+(swat?4:0),side*6.8];
     limb([shoulder+1,14+rise,side*4],elbow,3.8,2.2,grey);
     limb(elbow,paw,2.25,1.06,grey);
     pod(paw,[2.7,1.1,1.6],flesh);
     for(let j=-1;j<=1;j++){
       const base=[paw[0]+1,paw[1],paw[2]+j];
       const tip=[paw[0]+(swat?6:4)-abs(j),paw[1]-1.3,paw[2]+j*1.5];
       limb(base,tip,.74,.13,[191,150,125]);
       limb([rear[0]+2,rear[1],rear[2]+j],[rear[0]+5,rear[1]-1,rear[2]+j*1.45],.72,.14,[159,106,96]);
     }
   }
   // Tilt the skull towards the viewer, especially when the animal draws back.
   const yaw=.35+(hit?f([.16,.61,.47,-.1,-.11,-.03]):.05*sin(t));
   const skull=(x,y,z)=>[12+spring+x*.76*cos(yaw)-z*.56*sin(yaw),12.7+rise+y*.55-.16*x,
     2+x*.76*sin(yaw)+z*.56*cos(yaw)];
   pod([0,1,0],[12,11.6,10.6],grey,skull,.08,true);
   for(const s of [-1,1]){
     // Scalloped ears with pale ridges and almost black interiors.
     mesh(32,52,(u,a)=>{
       const r=(1-u)**.63*(1+.23*sin(PI*u))*(1-.19*exp(-((u-.62)**2)*300));
       const color=cos(a)>.42?line([56,26,30],[142,74,72],u*.82+.15*cos(a*9)):grey;
       return [...skull(-3-6*u+r*3*cos(a),5+11*u+r*1.1*sin(a),s*(7+6*u+5*r*sin(a))),...color];
     },.08);
     tube(u=>[-2-7*u,6+10*u,s*(7+6*u+4.3*(1-u)**.62)],u=>.84-.55*u,()=>[153,121,108],skull);
     pod([4,-1,s*6.7],[6.5,6.7,4.1],sinister?[101,74,65]:shade(grey,1.05),skull,.05,true);
   }
   // The lips split all the way back to the cheek. A dark wedge separates
   // the two rows of teeth, even in silhouette.
   const chin= -8-4.9*pant-(sinister?1.2:0);
   pod([10,chin+.6,0],[8.8,2.2,5.2],grey,skull,.05,true);
   pod([11,(chin-1)*.5,0],[7.8,(-chin+1)*.55,6.3],[31,7,13],skull,.04);
   pod([12,chin+2,1],[5.9,1.2,3.1],flesh,skull,.17);
   for(const s of [-1,1]){
     const upper=u=>[5+13*u,-2.3+2.1*(1-u)**2,s*(10.4-5.9*u)];
     const lower=u=>[5+12*u,1+(chin-.35)*u**.63,s*(10.7-6.1*u)];
     tube(upper,u=>1.65-u*.66,()=>sinister?[87,19,19]:[99,44,42],skull);
     tube(lower,u=>1.86-u*.82,()=>sinister?[108,36,31]:[121,72,61],skull);
     for(let j=0;j<6;j++){
       const p=upper(.17+.133*j),q=lower(.19+.135*j);
       const fang=sinister && (j===1 || j===4);
       limb(p,[p[0]+.5,p[1]-2.8-.73*(j%2)-(fang?1.35:0),p[2]],fang?1.28:1.03,.46,shade(ivory,1.15+.26*(j%2)),skull);
       limb(q,[q[0]-.25,q[1]+2.1,q[2]],.8,.22,ivory,skull);
     }
     limb([18,-1.5,s*1.35],[18.6,-7.7+1.5*s,s*.98],1.61,1.22,shade(ivory,1.18),skull);
   }
   pod([11.6,1,0],[8.6,4.65,5.9],sinister?[147,126,107]:[132,111,97],skull,.11,true);
   pod([19.4,1.2,0],[2.6,2.25,3.6],[49,35,36],skull,.32);
   for(const s of [-1,1]){
     if(sinister){
       // A deeply shadowed orbit beneath a bony brow. A single pinpoint
       // stays cold against the warm stains along the cheek and gum line.
       pod([6.8,4.35,s*7.96],[5.1,4.95,3.76],[35,17,18],skull,.02,true);
       pod([8,4.45,s*8.42],[3.32,3.14,3.28],[4,3,5],skull,.05);
       pod([9.4,5.25,s*11.23],[1.15,1.27,1.05],[237,246,215],skull,.39);
       tube(u=>[2+10*u,8.2+1.5*sin(u*PI)-3.65*u,s*(9.5-2.6*u)],u=>1.8-.85*u,()=>[144,124,107],skull);
       tube(u=>[6-3*u,2-5.6*u,s*(10.7-.65*u)],u=>1.04-.63*u,()=>[77,23,19],skull);
     }else{
       pod([7,4.7,s*7.75],[3.76,4.2,3.3],[53,31,32],skull,.025,true);
       pod([8,4.45,s*8.15],[2.7,2.77,2.98],[6,4,6],skull,.12);
       pod([9.8,5.4,s*10.93],[.96,1.06,.84],[243,228,196],skull,.44);
       tube(u=>[5+6.3*u,7.3+1.4*sin(u*PI)-1.9*u,s*(8.74-2.45*u)],u=>1.34-.42*u,()=>[117,91,80],skull);
     }
     for(let j=0;j<3;j++)tube(u=>[14+5*u,-.18-j*.57+u*(2-j*3),s*(5.1+10*u)],u=>.48-.31*u,()=>[142,126,110],skull);
   }
 },W);
}
const atlas=Array.from({length:18},(_,i)=>rat(i));
png(root+'Resources/HotW/Motion/rat.bytes',6,3,atlas,W,H);
const sheet=[0,3,6,9,null,null,13,15,null,null,null,null,null,null].map(i=>atlas[i]);
png(root+'Art/Sheets/rat.png',2,7,sheet,W,H);
png('HotW-Server/tools/HotW.Designer/wwwroot/sprites/rat.png',2,7,sheet,W,H);
