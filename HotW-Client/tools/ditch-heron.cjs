// Carrion Crow (retains the existing asset key). Render from repository root with node HotW-Client/tools/ditch-heron.cjs
const {project,png,H,root,tau,mix}=require('./creature-render.cjs');
const W=144, {sin,cos,atan2,abs,pow,PI}=Math;
const charcoal=[56,53,55];
function pose(frame,portrait=false){
 const walk=frame>=6&&frame<12, step=(frame-6)*tau/6, folded=frame<6;
 const glance=folded?[0,.02,.05,.08,.42,.24][frame]:0;
 const stuck=frame===16||frame>=20,fly=[12,13,18,19,14].includes(frame);
 const lift=[0,0,0,0,0,0,0,0,0,0,0,0,.44,1,.09,.41,.58,.87,-.19,.82,.27,.92,.68,.45][frame];
 const strain=stuck?(lift-.45)*7:0;
 const h=stuck?19+strain:fly?24:walk?18+1.8*cos(2*step):20+glance*3;
 const reach=stuck?31:frame===15?27:frame===17?22:17;
 const crown=stuck?19.7:frame===15?21:frame===17?25:fly?33:h+14+glance*5;
 const tilt=stuck?1.16:frame===15?.75:fly?.36:.31-glance*.58;
 let pixels = project(portrait?1.39:1,mesh=>{
   // Broad faceted masses under alpha-cut plumage. Coordinates on each painted
   // surface follow the underlying joint, so the marks travel with the pose.
   const {hypot,max,min}=Math;
   const dust=(x,y)=>.4*sin(x*.73+y*.48)+.32*cos(y*1.17-x*.31);
   const shade=(rgb,k)=>rgb.map(v=>v*k);
   function hide(x,y,z,l,r,b,angle,rgb){
     mesh(4,5,(u,a)=>{
       const q=sin(PI*u),s=l*(2*u-1),t=q*r*cos(a);
       return [x+s*cos(angle)-t*sin(angle),y+s*sin(angle)+t*cos(angle),z+q*b*sin(a),...rgb];
     },.02);
   }
   function paint(at,left,right,bottom,top,tex){
     mesh(1,1,(u,a)=>[...at(mix(left,right,u),mix(bottom,top,a/tau)),0,0,0],0,
      (u,v)=>tex(mix(left,right,u),mix(bottom,top,v)));
   }
   function joint(x,y,z,angle){
      return (u,v)=>[x+u*cos(angle)-v*sin(angle),y+u*sin(angle)+v*cos(angle),z];
   }
   // Brush a row of barbed, split quills into a texture. A dark notch or a
   // snapped tip is just missing ink, even on the largest flight feathers.
   function vanes(x,y,lines){
      for(let i=lines.length-1;i>=0;i--){
         const [a,b,c,d,width,gain]=lines[i],dx=c-a,dy=d-b;
         let t=((x-a)*dx+(y-b)*dy)/(dx*dx+dy*dy);
         if(t<0||t>1)continue;
         let f=((x-a)*dy-(y-b)*dx)/hypot(dx,dy)+sin(t*PI)*sin(i*12.6+.8);
         const barb=sin(t*62-abs(f)*1.55+i);
         let w=width*(.48+.61*sin(PI*t))*(1-t*t*t)*(.98+.06*barb);
         if(abs(f)>w || (t>.68&&barb<-.90&&abs(f)>.57*w))continue;
         // Broad values run down the quill. Reserve the fine barbs for the silhouette.
         let v=1-.36*abs(f)/w+.045*barb+.055*dust(x,y);
         if(abs(f)<.26)v+=.32;
         if(f<-w*.7)v*=.67;
         return shade([63,60,71],gain*v*(1.15-.37*t));
      }
   }
   for(let side of [-1,1]){
     const z=side*3,shift=walk?side*cos(step):0;
     const foot=[side*6+shift*8,fly?9:stuck&&side<0?6+strain:max(0,side*5*sin(step)*(walk?1:0)),z];
     const knee=[-5+shift*6,h*.5,z];
     paint(joint(0,0,z,0),-18,21,-1,h,(x,y)=>{
       if(y<foot[1]-1)return;
       const shin=y<knee[1],q=shin?foot:knee,p=shin?knee:[0,h,z];
       const u=(y-q[1])/(p[1]-q[1]||1),dx=x-mix(q[0],p[0],u);
       if(abs(dx)<(shin?1:1+2*u))return shade(shin?[103,76,63]:charcoal,.61+.35*dx+.2*sin(y*3));
       if(abs(y-foot[1]-.48*sin(x))<.66&&x>foot[0]-3&&x<foot[0]+6)return [84,68,58];
     });
   }
   hide(0,h,0,15,10,8,stuck?-.33:.37,[48,39,47]);
   const tail=[[-6,1,-34,-6,3,.8],[-4,1,-43,-2,3,1],[-3,4,-32,2,4,1.06],[-4,3,-36,5,2,.72]];
   paint(joint(0,h,1,stuck?-.42:.25),-44,0,-9,10,(x,y)=>vanes(x,y,tail));
   for(const side of [-1,1]){
     const angle=.48-1.39*min(.89,lift),z=side*9;
     let primary=Array.from({length:8},(_,i)=>[4,6-i,[-27,-30,-17,-26,-22,-14,-24,-20][i]-6*abs(lift),10-i*3.52,3.05,.88-.047*i]);
     for(let i=0;i<6;i++)primary.push([7,6-i*1.9,-11+5*cos(3*i),6-i*3.1,3.6,1.12-.12*i]);
     paint(joint(-3,h+5,z,angle),-40,9,-22,15,(x,y)=>{
        const bald=hypot((x+1)*.82,(y-2+.22*x)*1.55)+dust(x,y)*1.9+.52*sin(x*2.2+y);
        if(bald<3.6)return shade(bald<2?[59,15,18]:[139,76,54],.8+.43*dust(x,y));
        return vanes(x,y,primary);
     });
   }
   const len=hypot(reach-5,crown-h);
   hide((reach+5)/2,(crown+h)/2,0,len*.6,5.8,5.8,atan2(crown-h,reach-5),[98,68,60]);
   const hackles=[[-2,0,-20,-3,3,.82],[-1,1,-13,3,3,1.11],[0,2,-17,-10,4,.88],
      [-2,-1,-16,-15,4,.65],[-1,-2,-7,-16,3,.81],[-1,-2,-4,-19,3,.94],[-5,-3,-7,-22,2.2,.9],[-1,-5,-3,-24,2.2,.73]];
   paint(joint(reach-4,crown-3,7,-tilt),-21,2,-24,6,(x,y)=>vanes(x,y,hackles));
   const tufts=[[-1,0,-16,7,3,.98],[0,0,-18,3,4,.86],[1,2,-14,1,4,.99],[-1,1,-14,-2,3,.66],
     [-3,-2,-13,-4,4,.9],[0,0,-10,-16,4,.8],[0,0,-7,-21,3,.62],[0,1,-2,-18,3,.91],[0,-1,1,-14,3,.68],[1,0,5,-12,2,.9]];
   const jaw=fly||frame===15||stuck?4.9:2.1+.36*sin(frame);
   const head=joint(reach,crown,10,-tilt);
   paint(head,-20,21,-23,15,(x,y)=>{
     const noise=dust(x,y),fuzz=sin(1.62*y-.42*x+sin(.54*x));
     const socket=hypot(x-1.7,(y-.1+.23*(x-1.7))*1.25);
     // Ivory eye in a deep black orbit. The upper eyelid cuts across it.
     if(socket<1.58&&y<1.18-.32*(x-1.7))return socket<1.18?[255,255,242]:[184,185,182];
     if(socket<3.45)return [10,5,10];
     if(x>5){
       const t=(x-5)/13;
       const roof=3.26+1.38*sin(t*PI)-6.9*pow(t,5);
       const edge=-.44+.58*sin(t*PI)-5.5*pow(t,5);
       if(t<1&&y<roof&&y>edge){
         if(hypot(x-8,(y-1.5)*2)<1.32)return [9,6,10];
         return shade(y>roof-.86?[156,141,119]:y<edge+.76?[32,23,27]:[83,76,78],.93+.085*noise+.095*fuzz);
       }
       const low=-1.55-jaw*t;
       if(t<.79&&y<low&&y>low-2.6*(1-t))return shade([111,84,67],.83+.29*noise);
       if(t<.41&&y>low&&y<edge)return shade([99,26,24],1-.9*t+.5*noise);
       if(t>.28)return;
     }
     // Matted nape, torn skin beneath the eye, wet dark recesses in the throat.
     const skull=hypot((x+1)*.75,y);
     if(skull<7.2+.44*noise){
       if(y< -2.2&&x> -3)return shade([109,44,38],.78+.22*noise+.11*fuzz);
       if(y>1.45-.33*(x-2)&&y<3.16-.3*(x-2))return shade([112,102,94],.96+.25*noise);
       return shade([63,56,62],.89+.063*y+.105*fuzz+.09*noise);
     }
     return vanes(x,y,tufts);
   });
   if(stuck&&!portrait)paint(joint(34,2.85,11,0),-8,8,-2,3,(x,y)=>{
     if(y<2.6-abs(x)*.39+dust(x,y))return shade([85,52,33],1+.46*dust(x,y));
   });
 },W)
 return pixels;
}
let atlas=Array.from({length:24},(_,i)=>pose(i)),key='ditch_heron';
png(root+'Resources/HotW/Motion/'+key+'.bytes',6,4,atlas,W,H);
const sheet=[0,3,6,9,null,null,13,15,null,null,null,null,null,null].map(i=>atlas[i]);
png(root+'Art/Sheets/'+key+'.png',2,7,sheet,W,H);
png('HotW-Server/tools/HotW.Designer/wwwroot/sprites/'+key+'.png',2,7,sheet,W,H);
const icon=Buffer.alloc(4096),face=pose(0,true);
for(let y=0;y<32;y++)for(let x=0;x<32;x++){
 const p=4*(x+32*y),j=4*((W/2+12+x)+W*(8+y));
 const glow=Math.max(0,1-Math.hypot(x-17,y-15)/19);
 for(let k=0;k<3;k++)icon[p+k]=face[j+3]?Math.min(255,face[j+k]*1.22):[13,11,17][k]+[68,33,21][k]*glow;
 icon[p+3]=255;
}
png(root+'Resources/HotW/ItemIcons/118.png',1,1,[icon],32,32);
