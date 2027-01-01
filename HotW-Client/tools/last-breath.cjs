// node HotW-Client/tools/last-breath.cjs [proof.png]
// Ray march the portrait sculpt with an articulated jaw and a camera
// diving through the arcade of teeth. Front +Z, Y down, units in cm.
const {cranium,mandible}=require('./portrait-skull.cjs');
const {png,root,clamp}=require('./creature-render.cjs');
const {sin,cos,exp,hypot,abs,min,max,floor}=Math;
const W=320,H=192;
function smooth(t){t=clamp(t);return t*t*(3-2*t);}
function render(frame){
 const t=frame/23, fall=smooth((t-.22)/.56), open=smooth((t-.18)/.47);
 const turn=.22*(1-fall)-.032,roll=-.161+.239*open-.062*fall;
 const tilt=.07-.09*open, pivot=-.36+.54*open;
 const ct=cos(turn),st=sin(turn),cp=cos(tilt),sp=sin(tilt),cj=cos(pivot),sj=sin(pivot);
 const cam=102-18*smooth(t/.39)-74.9*t**3, target=1.5+14.1*fall;
 function field(x,y,z){
   const u=y-5,v=z+1;
   const bottom=mandible(x,5+u*cj-v*sj,-1+u*sj+v*cj);
   return min(cranium(x,y,z),bottom);
 }
 const out=Buffer.alloc(W*H*4);
 for(let j=0;j<H;j++)for(let i=0;i<W;i++){
   const px=i+.5-W/2,py=j+.5-H/2;
   const dx=(px*cos(roll)+py*sin(roll))/294,dy=(py*cos(roll)-px*sin(roll))/294;
   const k=4*(j*W+i);
   let depth=min(16,cam),x,y,z,d;
   for(let n=0;n<78;n++){
     const a=dx*(cam-depth), b=dy*(cam-depth)+target;
     x=ct*a-depth*st;
     const q=ct*depth+a*st;
     y=b*cp+sp*q; z=q*cp-b*sp;
     d=field(x,y,z);
     if(d<.033)break;
     depth-=max(.04,.73*d);
     if(depth< -12)break;
   }
   if(depth< -12 || d>.08){
     // The world recedes behind the skull in the client. Keep the silhouette transparent.
     continue;
   }
   const diff=(u,v,w)=>field(x+u,y+v,z+w)-field(x-u,y-v,z-w);
   let a=diff(.072,0,0),b=diff(0,.072,0),c=diff(0,0,.072);
   const l=hypot(a,b,c)||1; a/=l;b/=l;c/=l;
   let ao=0;
   for(const r of [.4,1.15,2.4])ao+=clamp(field(x+a*r,y+b*r,z+c*r)/r)/3;
   const grain=sin(x*30+y*9)*cos(y*28-z*19)+.6*sin(x*11+z*9)*sin(y*15+x*26);
   const marble=sin(x*2.6+y*1.1)*sin(y*3-z*.99)+.65*cos(z*4.5+x*.71+y*2);
   const crack=x+3.65-.49*(y+10)+.58*sin(1.69*y)+.12*sin(3*x);
   const split=abs(crack+.16*sin(y*5.7)+.08*sin(y*12));
   const seam=smooth((-4.1-y)/3)*clamp(1.25-min(split*6,abs(crack-3-.59*y+sin(y*1.8)*.34)*12)+.27*grain);
   // Blend into the cavities without a hard boundary under the cheek.
   const socket=smooth((8.7-y)/2.8)*smooth((y+5.2)/2)*smooth((11.9-abs(x))/2.3);
   const jawshade=smooth((y-6.8)/4.3);
   const hollow=(.94-.88*socket*(1-smooth((z-4.9)/3.1)))*(1-.75*jawshade*(1-smooth((z+2)/8)));
   const gore=.35*marble+.24*grain+.51*sin(x*4.3+y*.32);
   const smear=max(smooth((-5.2-x)*1.1)*smooth(y-1)*smooth(9-y+gore*1.5),
     smooth((y-7.6+gore)*.7)*smooth(11.65-y+gore),smooth(y-18.6+gore));
   const stain=clamp(.46+.45*gore+.22*sin(7.6*x+y*.3))*(.04+.96*smear);
   const lamp=clamp(-.61*a-.56*b+.51*c);
   const enamel=smooth((y-9.5)*2)*smooth((z-6)*1.5)*smooth((21-y)*1.5);
   const rim=clamp(a*.86+.42*b-.19*c)**2*(.58+.42*hollow);
   const val=clamp(.123+lamp*.79+.048*grain+.063*marble+(.23*enamel))*
      ao*hollow*(1-.77*seam)*(1-.8*stain);
   const wet=clamp(.8*c-.42*a-.49*b)**24*stain;
   const cold=1-.43*smooth((t-.64)/.31);
   const light=val*cold*(.60+.4*smooth(t/.31));
   out[k]=min(255,7+213*light+rim*111+stain*49*hollow+wet*132);
   out[k+1]=min(255,3+195*light+rim*16+wet*70);
   out[k+2]=min(255,6+164*light+rim*13+wet*50);
   out[k+3]=255;
 }
 return out;
}
const frames=Array.from({length:24},(_,i)=>render(i));
png(root+'Resources/HotW/Hud/LastBreath.bytes',4,6,frames,W,H);
if(process.argv[2])png(process.argv[2],3,3,[0,4,7,10,13,16,19,21,23].map(i=>frames[i]),W,H);
