// Washed Larvae. Render the joints separately so the silhouette follows the real hit volumes.
// Run with node HotW-Client/tools/washed-larvae.cjs. Camera-space Z points at the viewer.
const {project,png,root,tau,mix,clamp}=require('./creature-render.cjs');
const {PI,sin,cos,pow,max,min,sqrt,hypot,abs,exp,floor}=Math;
const W=128,H=96,P=40,D=9;
function bake(row,dir){
 const yaw=(dir-4)*PI/8,C=cos(yaw),S=sin(yaw);
 const part=row<18?0:row<24?3:row-23;
 const i=row%6,t=tau*i/6,bite=row>=6&&row<12,spit=row>=12&&row<18;
 const raised=bite?[1,4,6,0,-1,0][i]:spit?[1,3,6,8,4,1][i]:.8*sin(t);
 const snap=bite?[-1,-3,-4,8,4,1][i]:spit?[0,-2,-3,-4,5,2][i]:0;
 const open=bite?[.6,.87,1,.03,.12,.48][i]:spit?.8:.53+.06*sin(t);
 let seed=274+part*1801;
 function rnd(){seed=(Math.imul(1664525,seed)+1013904223)>>>0;return seed/4294967296}
 return project(1,mesh=>{
   // Match 45 degree ground foreshortening between links. Keep some of the side of the face visible.
   function at(x,y,z,c){
     const d=S*x+C*z;
     return [1+C*x-S*z,.918*y-.453*d,.453*y+.891*d,...c];
   }
   function oval(x,y,z,rx,ry,rz,col,wet=.1){
     mesh(12,20,(u,a)=>at(x+rx*cos(PI*u),y+ry*sin(PI*u)*cos(a),z+rz*sin(PI*u)*sin(a),col),wet)
   }
   // Cubic tendons, horn, chitin and the four jointed limbs.
   // Pigment is bound to the limb, keeping the horn ridges still as the legs move.
   function horn(tone,kind){
     return (u,a,light)=>{
       const along=a+.09*sin(12*u+sin(a*4)),flute=.5+.5*cos(7*along);
       const fleck=sin(99*u+3*cos(9*a))*cos(37*a+33*u);
       const joint=kind==='claw'?u:sin(PI*u);
       const band=pow(.5+.5*cos(39*u+sin(3*a)),7);
       const rim=pow(.5+.5*cos(39*u+sin(3*a)-1.35),6);
       const wax=pow(flute,6)*pow(max(0,light),3);
       const base=light*(.43+.62*joint)*(.65+.37*flute-.64*band+.39*rim+.23*fleck);
       const shine=(kind==='claw'?36:94)*wax*(.46+joint);
       return [tone[0]*base+shine+12,tone[1]*base+.91*shine+4,tone[2]*base+.87*shine+5];
     };
   }
   function curve(path,r0,r1,col,wet=.13,n=12,finish=null){
     const pt=u=>path[0].map((_,k)=>(1-u)**3*path[0][k]+3*u*(1-u)**2*path[1][k]+3*u*u*(1-u)*path[2][k]+u**3*path[3][k]);
     mesh(n,n<=4?4:9,(u,a)=>{
       const p=pt(u),q=pt(u+.001),[x,y,z]=q.map((v,k)=>v-p[k]),h=hypot(x,z)||1e-7,d=hypot(h,y);
       const r=mix(r0,r1,u)*(1+.07*sin(41*u)),w=r*cos(a),v=r*sin(a);
       return at(p[0]+(w*z-v*x*y/d)/h,p[1]+v*h/d,p[2]-(w*x+v*z*y/d)/h,
           col.map(c=>c*(.8+.19*cos(a+.4)+.14*sin(u*25)+.3*u)));
     },wet,finish?horn(col,finish):undefined);
   }
   if(row===29){
     // Ruptured rear face. Let the surviving shell occlude the far rim.
     mesh(22,48,(u,a)=>{
       const scallop=1+.092*cos(a*8)+.045*sin(a*17);
       const r=13*u*scallop,wet=pow(.5+.5*cos(11*a+u*6),6),lip=exp(-(((u-.86)*10)**2));
       const f=.24+.76*u+.23*wet;
       return at(-2-3*lip+1.7*sin(a*8)*u,15+r*cos(a),r*sin(a),
         [151*f+56*lip,20*f+42*lip,36*f+26*lip]);
     },.55);
     for(let k=0;k<4;k++){
       let z=k*5-7;
       curve([[-2,15,z],[-4,12,z+2],[-5,7,z+2],[-6,2+5*rnd(),z]],2,.33,[149,24,30],.46);
     }
     return;
   }
   const radius=[17,20,22,20,15,10][part],hgt=radius*(part>=4?.81:.92)+1.4+(part===0?raised*.47:0);
   const cross=(u,a)=>{
     const taper=part===5?pow(u,.7)*1.2:part===4?.66+.64*u:1;
     const k=u*2*PI*2+.43*sin(a*3+part)+.22*cos(5*a)-.8;
     const seam=pow(.5+.5*cos(k),6),ledge=pow(.5+.5*cos(k-1.38),4);
     const r=radius*taper*min(1,pow(max(0,sin(u*PI)),.27)*1.13)*(1-.109*seam+.025*sin(9*a+u*5));
     const x=(u-.5)*(part===5?46:39)+(part===5?-4:0)+(part===0?u*snap*.42:0);
     const y=hgt+(part>=4?6*(u-.5):0)+r*cos(a)*.88;
     return [x,y,r*sin(a),seam,ledge];
   };
   mesh(65,60,(u,a)=>{
     const [x,y,z,seam,ridge]=cross(u,a);
     const bruise=clamp(.45+.3*sin(a*6+part*2+u*6)+.24*sin(13*a-8*u));
     const grain=cos(a*53+u*127)*sin(138*a-u*44);
     const veins=pow(.5+.5*sin(12*a+7*u+1.3*cos(6*a+22*u)),14);
     const pits=exp(-((abs(cos(a))-.25)**2)*110)*pow(.5-.5*cos(u*PI*4+.3),10);
     const f=(.69+.31*cos(a))*(.59+.41*sin(PI*u))*(1-.61*seam+.16*ridge-.2*veins+.21*grain-.74*pits);
     // Warm red-brown bounce under the folds. Leave some pale skin along the spine.
     const skin=f*(.78+.22*max(0,cos(a)));
     return at(x,y,z,[141*skin+15*bruise+6,105*skin-18*bruise+2,91*skin-8*bruise+3]);
   },.115);
   // Patchy wiry guard hairs, sparse enough to preserve quiet areas of skin.
   for(let j=0;j<78;j++){
     let a=(rnd()-.5)*4.3,u=.13+rnd()*.76;
     const [x,y,z]=cross(u,a),l=2+pow(rnd(),3)*10;
     curve([[x,y,z],[x-1,y+cos(a)*l*.5,z+sin(a)*l*.5],[x-l*.32,y+cos(a)*l,z+sin(a)*l],[x-l*.76,y+cos(a)*l,z+sin(a)*l]],.87,.14,j%6?[34,20,24]:[143,107,82],0,4);
   }
   for(const side of [-1,1]){
     if(part===3||part===0){
       const rear=part===3,gait=(rear?-1:1)*side,step=gait*sin(t),up=max(0,cos(t)*gait);
       const base=[0,hgt-4,side*11],knee=[(rear?-5:5)+step*5,rear?27+up*3:12+up*4,side*(rear?36:29)];
       const foot=[step*(rear?14:9)+(rear?-14:12),2+up*7,side*((rear?43:36)+step*3)];
       curve([base,base,knee,knee],rear?8:5.6,4,[154,117,95],0,12,'leg');
       oval(...knee,4.6,4.3,4.4,[76,41,33],.44);
       curve([knee,knee,foot,foot],4.9,2.2,[176,139,112],0,12,'leg');
       for(let m=-1;m<=1;m++){
         let [x,y,z]=foot;
         const spread=rear?5:7,reach=rear?8:10;
         curve([foot,[x+3,y+1,z+m*2],[x+reach-2,y+1,z+m*spread],[x+reach-abs(m)*2,y-2,z+m*spread+side*2]],2.3,.26,[201,162,115],0,9,'claw');
       }
       for(let k=0;k<7;k++){
         let [x,y,z]=foot.map((v,r)=>mix(v,knee[r],.25+.1*k));
         curve([[x,y,z],[x-2,y,z],[x-3,y-1,z+side*3],[x-5,y-3,z+side*6]],1.08,.15,[32,16,14],0,4);
       }
     }
   }
   if(part!==0)return;
   const x=17+snap,y=16+raised;
   oval(x-5,y,0,15,15,16,[101,72,60]);
   // Skin shrinks back from a dark split face plate. Uneven vertical ridges catch the light.
   mesh(18,32,(u,a)=>{
     const w=sin(PI*u),s=sin(a),b=cos(a),r=w*(1+.08*cos(9*a+u*4));
     const f=(.68+.32*b)*(.76+.32*cos(12*a-u*2))*(.35+.65*min(1,abs(s)*9));
     return at(x+4+14*cos(PI*u),y+12*b*r,14*s*r,[118*f,81*f,60*f]);
   },.21);
   for(let b=-1;b<=1;b++){
     curve([[x-5,y+11,b*5],[x+2,y+14,b*5],[x+11,y+11,b*3],[x+16,y+6,b*2]],1.5,.65,[103,72,57],.15);
   }
   oval(x+14,y-2,0,6,9,8,[24,3,8],.18);
   oval(x+17,y-2,0,4,7,5,[8,1,3],.06);
   for(const side of [-1,1]){
      const z=side*10;
      oval(x+6,y+4,z,9.2,6.7,6.4,[26,8,12],.06);
      oval(x+8,y+4,z,7.2,4.8,5.6,[6,2,5],.17);
      // Needle reflections under the forward-sloping brow.
      oval(x+8.7,y+5.9,side*15.1,1.65,1.5,1.4,[252,221,185],.75);
      curve([[x-3,y+7,z*1.3],[x+3,y+14,z*1.55],[x+14,y+10,z],[x+17,y+3,z*.48]],3.25,1,[139,94,71],.28);
      curve([[x-4,y+1,z*1.4],[x+1,y+3,z*1.84],[x+9,y-3,z*1.79],[x+15,y-2,z]],1.55,.45,[120,74,56],.29);
      const root=[x+7,y-3,z],tip=[x+34-open*3,y-7,side*(1+open*7)];
      const mid=[x+23,y+3,z*(1.2+1.55*open)];
      curve([root,[x+12,y+4,z*1.8],mid,tip],5.65,.36,[214,181,134],0,24,'claw');
      curve([[x+17,y,z*(1.22+open*.65)],[x+19,y,z*1.45],[x+20,y,z*1.36],[x+22,y-2,z*(.7+open*.58)]],2,.09,[161,124,90]);
      curve([[x+7,y-5,z*.6],[x+12,y-11,z*.68],[x+22,y-10,z*.54],[x+20,y-4,z*.16]],3.4,.1,[174,124,89]);
      curve([[x+6,y+1,z*.4],[x+17,y+9,z*.5],[x+28,y+11,z*.95],[x+31,y-1,z*1.12]],1,.26,[44,27,23]);
      for(let k=0;k<4;k++){
        const h=y+3.5-k*2.9+side*.44,b=z*(.45-.08*(k%2));
        curve([[x+17,h,b],[x+20,h,b],[x+21.5,h,b*.6],[x+21+k%2,h-1,b*.28]],1.4,.15,[203,166,112],.12,5);
      }
   }
 },W,H,P);
}
const rows=30, frames=[];
for(let r=0;r<rows;r++)for(let a=0;a<D;a++)frames.push(bake(r,a));
png(root+'Resources/HotW/Motion/washed_larvae.bytes',15,18,frames,W,H);
function pose(i,dir=5){
 const w=256,h=128,buf=Buffer.alloc(w*h*4);
 for(let k=5;k>=0;k--){
   const f=frames[[i,24,25,18+i%6,27,28][k]*D+dir];
   for(let y=0;y<H;y++)for(let x=0;x<W;x++){
      const px=4*(y*W+x),a=x+124-Math.round(25.4*k),b=y+31-Math.round(7.4*k);
      if(a>=0&&a<w&&b>=0&&b<h&&f[px+3])f.copy(buf,(b*w+a)*4,px,px+4);
   }
 }
 return buf;
}
// Isolate the open mandibles for the 32px designer attack tile.
const attack=frames[8*D+6],icon=Buffer.alloc(32*32*4);
for(let y=0;y<32;y++)for(let x=0;x<32;x++){
 const k=(y*32+x)*4,src=((y*2+14)*W+x*2+63)*4;
 const tint=max(0,1-hypot(x-17,y-16)/21);
 for(let i=0;i<3;i++)icon[k+i]=attack[src+3]?min(255,attack[src+i]*1.48+5):[75,19,14][i]*tint;
 icon[k+3]=255;
}
png(root+'Resources/HotW/ItemIcons/119.png',1,1,[icon],32,32);
const sheet=[0,3,1,4,null,null,8,9,null,null,14,16,null,null].map(i=>i==null?null:pose(i));
for(const file of [root+'Art/Sheets/washed_larvae.png','HotW-Server/tools/HotW.Designer/wwwroot/sprites/washed_larvae.png'])png(file,2,7,sheet,256,128);
