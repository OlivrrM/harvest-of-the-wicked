// Static death portrait. Ray-march the skull in its final open-jawed pose.
// X right, Y down, Z towards the viewer, with the origin between the orbits.
const {abs,min,max,sin,cos,hypot,sqrt,exp,floor}=Math;
const sat=x=>max(0,min(1,x));
const join=(a,b,r)=>min(a,b)-.25*r*sat(1-abs(a-b)/r)**2;
function bone(x,y,z,craniumOnly=false){
 const a=abs(x);
 function ell(X,Y,Z,w,h,d){
   return (sqrt(((a-X)/w)**2+((y-Y)/h)**2+((z-Z)/d)**2)-1)*min(w,h,d);
 }
 // Vault, temples, brow, cheek arches and the smaller wedge of the upper jaw.
 let skull=ell(0,-5.15,-1,13.7,12.7,12.85);
 skull=join(skull,ell(5.5,-3.75,8.85,6.12,2.44,2.86),1.6);
 skull=join(skull,ell(10,2.72,6.9,3.35,2.85,3.45),1.2);
 skull=join(skull,ell(0,5.26,7,8,4.8,4.7),1.4);
 skull=join(skull,ell(0,8.72,8.6,7.36,1.46,3.14),1.3);
 skull=join(skull,ell(0,.46,10.1,1.96,5.7,2.23),1.5);
 // Recess the sockets to leave just the thin bony rims. Separate the nasal fossae.
 const orbit=ell(5.86,-.12-.16*(a-5.8),11.42,4.6,4.32,7.96);
 skull=max(skull,-orbit);
 if(y>.37)skull=max(skull,-ell(.53,4.89,11.8,1.41+.23*(y-3.1),3.9,5.6));
 if(craniumOnly)return skull;
 return min(skull,mandible(x,y,z));
}
function mandible(x,y,z){
 function ell(X,Y,Z,w,h,d){
   return (sqrt(((abs(x)-X)/w)**2+((y-Y)/h)**2+((z-Z)/d)**2)-1)*min(w,h,d);
 }
 // The condyles remain behind the cheekbones. The chin hangs back under the
 // temples, leaving a large uninterrupted black opening between the arcades.
 const h=y-.068*x;
 let jaw=ell(0,22.35+.068*x,4.45,7.51,2.38,3.32);
 jaw=join(jaw,ell(0,21.18+.068*x,5.3,6.28,1.92,3.4),1.2);
 const arch=10.5-.196*(h-5)-.085*max(0,h-15);
 jaw=join(jaw,ell(arch,12.55+.068*x,1.2+.18*(h-10),1.42,10.36,2.11),1.3);
 return jaw;
}
function tooth(x,y,z){
 const lower=y>15, a=abs(x), i=floor(a/1.92);
 if(i>3||(x<0&&i===2&&!lower)||(x>0&&i===1&&lower))return 25;
 const len=1.38+.28*sin(i*9+x*.49)+(!lower&&i===0?.36:0);
 const u=a-1.92*(i+.5);
 const v=y-(lower?19.48+.068*x+.016*a*a:10.52-.019*a*a);
 const w=z-(lower?7.87:11.1)+.077*a*a;
 return (((u/.8)**4+(v/len)**4+(w/1.14)**4)**.25-1)*.78;
}
function field(x,y,z){return min(bone(x,y,z),tooth(x,y,z));}
function skull(buffer,depths,size){
 const angle=-.091,turn=.17,pitch=-.12,zoom=1.31;
 const c=cos(angle),s=sin(angle),v=cos(turn),u=sin(turn),p=cos(pitch),q=sin(pitch);
 // Draw into the hood's supersampled colour and depth buffers, before
 // the forest light, vignette and final reduction to 64 pixels.
 const stepSize=64/size;
 for(let j=0;j<size;j++)for(let i=0;i<size;i++){
   const pixel=j*size+i,k=pixel*3;
   const dx=((i+.5)*stepSize-31)/zoom,dy=((j+.5)*stepSize-27.65)/zoom;
   const a=dx*c+dy*s,b=dy*c-dx*s;
   if(abs(a)>15||b< -19||b>26)continue;
   let depth=17,x,y,z;
   for(let f=0;f<72;f++){
     x=a*v-depth*u;
     const d=depth*v+a*u;
     y=p*b+q*d; z=d*p-b*q;
     const step=field(x,y,z);
     if(step<.032)break;
     depth-=max(.04,step*.73);
     if(depth< -12)break;
   }
   if(depth< -12||field(x,y,z)>.09){
     // The inside of the mouth falls into shadow, even over the lit forest.
     if(b>6&&b<22&&abs(a-.4)<9.4-.14*(b-6)){
       depths[pixel]=1;
       buffer[k]=5;buffer[k+1]=1;buffer[k+2]=4;
     }
     continue;
   }
   const distance=21+depth*zoom;
   if(depths[pixel]>distance)continue;
   depths[pixel]=distance;
   const grad=(X,Y,Z)=>field(x+X,y+Y,z+Z)-field(x-X,y-Y,z-Z);
   let nx=grad(.1,0,0),ny=grad(0,.1,0),nz=grad(0,0,.1);
   const l=hypot(nx,ny,nz)||1;nx/=l;ny/=l;nz/=l;
   const enamel=tooth(x,y,z)<.07;
   const sun=sat(-.54*nx-.71*ny+.48*nz);
   const jaw=y>9&&abs(x)>6.6&&z<6.25;
   const shade=jaw?sat(.39+.087*z):y< -5?sat(.61+z*.054):y>13?sat(.21+.092*z):sat((z-4.63)/5.58);
   const pores=.058*sin(x*6.22+y*3.8)*cos(1.22*z-x*.54)+.062*sin(1.38*x+.28*y)*sin(2.3*y+z);
   const seam=x+3.65-.49*(y+10)+.58*sin(1.69*y)+.12*sin(3*x);
   const fissure=y< -4.3?sat(1.05-abs(seam)*1.37):0;
   const clot=!enamel && ((x< -6.6&&y>2&&y<7.3+1.53*sin(x*2))||
      (x>2&&y>7.96&&y<11)||(y>13&&x<0&&sin(x*4+2*y)>.22));
   // The folded hood intercepts the key light at the crown and temples.
   // Keep the cheekbone near the opening lit, and sink the jaw into the collar.
   const hood=sat((b+18.6-.023*a*a+.11*a)/8.2)*sat((16-abs(a))/5.7);
   const occlusion=(.33+.67*hood)*(1-.42*sat((b-14)/11));
   const light=occlusion*shade*sat(.215+.76*sun+pores+(enamel?.21:0)+ (jaw?.075:0))*(1-.81*fissure)*(clot?.37:1);
   // Cavity shadow and the enamel roots break up the tooth line.
   const wear=enamel?.72+.28*sat(1.5-abs(y-(y<15?10.9:19.33))) : 1;
   const rim=sat(nx*.92-.22*ny-.45*nz)*sat((x-4)*.24);
   buffer[k]=min(255,9+wear*light*194+rim*102+(clot?62:0));
   buffer[k+1]=min(255,4+wear*light*175+rim*16);
   buffer[k+2]=min(255,6+wear*light*169+rim*14);
 }
}
module.exports=skull;
// Reuse the sculpt for the broken, jawless skull on the remains seal.
module.exports.cranium=(x,y,z)=>min(bone(x,y,z,true),y<14?tooth(x,y,z):25);
// Isolated jaw for the death sequence. Keep the portrait at its original pose.
module.exports.mandible=(x,y,z)=>min(mandible(x,y,z),y>15?tooth(x,y,z):25);
