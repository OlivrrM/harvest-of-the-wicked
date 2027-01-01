// Bake the three 64px loot medallions in LootSource order. No runtime mesh or colour filter.
'use strict';
const {cranium}=require('./portrait-skull.cjs');
const {sin,cos,abs,exp,min,max,sqrt,hypot,floor,round,atan2,PI}=Math;
const sat=t=>max(0,min(1,t)),sq=x=>x*x;
const mix=(a,b,t)=>a+(b-a)*t;
const shade=(c,k)=>c.map(v=>v*k);
const blend=(a,b,t)=>a.map((v,i)=>mix(v,b[i],sat(t)));
const add=(a,b,k=1)=>a.map((v,i)=>v+k*b[i]);
const dark=[5,3,5],rust=[126,35,12],gold=[243,177,85];
function hash(x,y){
 let n=Math.imul(x,891137)+Math.imul(y,205717);
 n=Math.imul(n^(n>>>16),0x45d9f3b);
 return ((n^(n>>>16))>>>0)/4294967296;
}
function grain(x,y){
 const i=floor(x),j=floor(y),u=x-i,v=y-j;
 return mix(mix(hash(i,j),hash(i+1,j),u),mix(hash(i,j+1),hash(i+1,j+1),u),v)-.5;
}
// Tube following a piecewise linear path. Used for string and broken bone.
function line(x,y,pts){
 let d=1e4;
 for(let i=2;i<pts.length;i+=2){
   const a=x-pts[i-2],b=y-pts[i-1],dx=pts[i]-pts[i-2],dy=pts[i+1]-pts[i-1];
   const t=sat((a*dx+b*dy)/(dx*dx+dy*dy));
   d=min(d,hypot(a-t*dx,b-t*dy));
 }
 return d;
}
function relief(f,x,y){
 const dx=f(x-.17,y)-f(x+.17,y),dy=f(x,y-.17)-f(x,y+.17);
 const h=hypot(dx,dy,.34);
 return [dx/h,dy/h,.34/h];
}
function trace(f,x,y){
 let z=34,d;
 for(let i=0;i<90;i++){
   d=f(x,y,z);
   if(d<.023)break;
   z-=max(.027,d*.80);
   if(z< -30)return;
 }
 if(d>.045)return;
 const dx=f(x+.07,y,z)-f(x-.07,y,z);
 const dy=f(x,y+.07,z)-f(x,y-.07,z);
 const dz=f(x,y,z+.07)-f(x,y,z-.07);
 const l=hypot(dx,dy,dz)||1;
 return [z,[dx/l,dy/l,dz/l]];
}
// High side light, very little frontal fill, a red reflection on silhouettes.
function light(col,[a,b,c],ao=1,metal=0){
 const key=sat(-a*.65-b*.68+c*.43);
 const edge=sat(a*.84-b*.26-c*.22);
 const gloss=sat(-a*.39-b*.48+c*.79)**12;
 const base=shade(col,ao*(.13+.91*key));
 return add(add(base,[255,199,123],metal*gloss*ao),[156,35,14],edge*edge*(.25+.64*ao));
}
function rotate(x,y,z,yaw,pitch,roll){
 const a=cos(roll)*x+sin(roll)*y,b=cos(roll)*y-sin(roll)*x;
 const h=b*cos(pitch)-z*sin(pitch),d=z*cos(pitch)+b*sin(pitch);
 return [a*cos(yaw)-d*sin(yaw),h,d*cos(yaw)+a*sin(yaw)];
}
// Broken cranium in three-quarter view. Rear fragments lie on different diagonals.
const boneSpace=(x,y,z)=>rotate(x/1.32,(y-2.9)/1.32,z/1.32,-.43,-.066,-.19);
function skull(x,y,z){return 1.32*cranium(...boneSpace(x,y,z))}
function remains(x,y,bg){
 const hit=trace(skull,x,y);
 if(!hit){
   for(const s of [1,-1]){
     const path=s>0?[-22,-12,-14,-8,6,6,21,15]:[-20,16,-12,12,8,-5,23,-11];
     const height=(u,v)=>{
       const t=line(u,v,path);
       return max(0,2.2-t+.4*sin(u*.6),3.8-hypot(u+20,v+13*s),3.8-hypot(u-21,v-13*s),3.3-hypot(u+22,v+10*s),3.3-hypot(u-22,v-10*s));
     };
     if(height(x,y)>.1)return light([196,160,114],relief(height,x,y),.92+grain(x,y)*.27);
   }
   return bg;
 }
 const [z,n]=hit,[u,v,w]=boneSpace(x,y,z);
 const pores=grain(u*1.2,v*1.4)+grain(u*4,w*4)*.5;
 const cracks=abs(u-1.7-.46*(v+9)-.53*sin(v*1.95)-.6*grain(u,v));
 const seam=v< -5&&cracks<.19;
 const spot=grain(u*.46,v*.5)+.4*grain(w,u);
 const exposed=v< -4?sat(.77+w*.07):sat((w-4.1)/5.9);
 const clot=v>3&&v<10&&spot>.07&&abs(u)>3;
 const enamel=v>9.5;
 const base=clot?[110,32,15]:enamel?[213,177,111]:[225,199,145];
 const k=(.07+.93*exposed)*(.92+.23*pores+.26*spot)*(seam?.38:1);
 const lit=light(base,n,k,.08);if(enamel)return add(lit,[93,71,40],sat(w-8)*sat(n[2]));
 return add(lit,[74,17,7],sat(-n[1])*.25+sat((1-n[2])*n[0])*.6);
}
// Cross sections of a listing, heavy feed sack. Folds meet at the cinched neck.
const profiles=[[-23,8,3.5,3],[-20,9,5,3],[-14,5,4,3],[-11,6,5,3],[-7,12,8,2],[1,17,12,0],[12,19,13,-1],[18,17,12,-1],[22,11,8,0],[24,0,0,-1]];
function cloth(x,y){
 const h=y+.12*x+(.58+1.25*sat((-y-18)/5))*sin(x*.64)+.23*sin(x*1.9);
 if(h< -23||h>24)return -10;
 let i=1;
 while(profiles[i][0]<h)i++;
 const a=profiles[i-1],b=profiles[i],t=(h-a[0])/(b[0]-a[0]);
 const w=mix(a[1],b[1],t),d=mix(a[2],b[2],t),u=(x-mix(a[3],b[3],t))/w;
 if(abs(u)>1)return -10;
 const phase=u*12+sin(5*u+.19*h)+.07*h+.3*sin(.51*h+u);
 const v=sqrt(1-u*u),f=sat((20-h)/24);
 const fold=(sin(phase)*1.2-.6*sin(phase*2+.68)+.25*sin(3*phase+4))*(.33+.8*f);
 const sag=h>1?.52*cos(h*.93+3.5*u+2*sin(2.5*u)+.5*sin(h*.4)):0;
 return v*(d+fold+sag)+.14*grain(x,y);
}
const cord=[-3,-14,-7,-14,-11,-11,-12,-7,-10,-6,-6,-8,-3,-13,-6,-10,-8,-3,-8,5,-11,9];
const fray=[-3,-12,1,-7,-.5,-1,1,4];
function sack(x,y,bg){
 const z=cloth(x,y);
 const neck=[-4,-14,2,-13,9,-15,9,-12,4,-11,-3,-12];
 const string=(u,v)=>min(line(u,v,cord),line(u,v,fray)+.22,line(u,v,neck)-.2,hypot(u+3,v+12.8)-1.7);
 const d=string(x,y);
 if(z>0&&y< -18+.98*sin(.88*x)-.1*x){
   const rim=y+20+.85*sin(.65*x)+.1*x;
   if(rim<0)return shade([53,24,12],1+.5*sin(x*1.43));
   if(rim<1.25)return shade([229,169,101],.82+.18*cos(x));
 }
 if(y< -10&&d<1.17){
    const k=.82+.2*cos(3*x+y*2.1)-.22*sin(y*3.4);
    return shade([203,154,82],k*(.32+.68*sat(1.1-d))*(.68+.32*sat((8-x)/4)));
 }
 if(d<1.05){
   const n=relief((u,v)=>sqrt(max(0,1.4-sq(max(0,string(u,v))))),x,y);
   return light([233,177,103],n,.86+.18*sin(x*4+y*2));
 }
 if(z<0)return bg;
 const n=relief(cloth,x,y);
 if(y> -11&&y< -9&&x> -3&&x<8&&abs(y+10+.15*x)<.7)return shade(gold,.56+.18*cos(x*3.15));
 const weave=sin(x*4.8+z)*cos(y*5.5+x*.35);
 const dirt=grain(x*.35,y*.39)+.44*grain(x*2,y*2);
 const stain=sat((y-10+.33*x+sin(x*.9)+dirt*11)*.29);
 let base=blend([177,129,84],[105,17,9],stain);
 const seam=x-7.7-.12*y-1.8*sin(.18*y)-.26*z;
 if(y> -9&&abs(seam)<.62)base=[52,22,14];
 if(y> -9&&abs(seam)<1.9&&sin(y*2.1-seam*.6)>.62)base=[239,179,107];
 const occlusion=(.52+.48*sat(z/5))*(.48+.52*sat((d-1)/2.5))*(.5+.5*sat((24-y)/8));
 const lit=light(base,n,occlusion*(1+.22*weave+.48*dirt));
 return add(lit,[95,33,9],.5*sat((13-z)/11)*sat(x*.1));
}

// Hinged oak coffer with three curved iron straps. Positive z is the front face.
const boxSpace=(x,y,z)=>rotate(x,y-.7,z,-.48,.43,-.031);
function coffer(u,v,w){
 const [x,y,z]=boxSpace(u,v,w);
 const a=abs(x),b=abs(z);
 const strap=min(abs(a-14.6),a+1);
 const band=strap<2.05?1.17:0;
 const foot=y>10&&y<12.6?.73:0;
 const corner=a>16.4&&b>9.8?.69:0;
 const body=max(a-18.7-foot,b-12.4-max(band,foot,corner),abs(y-5.1)-7.7);
 const lid=max(a-18.8, hypot(y+2.95,z)-12.5-band,y+2.95);
 const clasp=max(a-3.1,abs(y+.4)-5.45,abs(z-13.9)-.85);
 return min(body,lid,clasp);
}
function reward(x,y,bg){
 const hit=trace(coffer,x,y);
 if(!hit)return bg;
 const [d,n]=hit,[u,v,w]=boxSpace(x,y,d);
 const a=abs(u),b=abs(w),front=w>11.8,lid=v< -2.95,end=a>=18.64;
 const h=lid?atan2(v+2.95,w)*12.5-2.95:v;
 const band=abs(a-14.6),clasp=front&&a<3.2&&v> -5.9&&v<5.09;
 const axis=end?w:u;
 const stain=grain(u*.4+w*.3,v*.45)+grain(x*1.1,y*1.2)*.38;
 const rim=abs(v+2.8);
 const metal=clasp||(!end&&(band<2.1||a<1.12))||rim<1.25||(!lid&&v>10)||(end&&b>9.6)||(lid&&end&&hypot(v+2.95,w)>10.8);
 if(clasp&&(hypot(u,v+.42)<1.29||abs(u)<.7+.18*v&&v>0&&v<2.86))return dark;
 const board=abs(sin(h*.75+.35+sin(axis*.29)*.11));
 const grainY=h*2.88+sin(axis*.47+h*.64)*.62;
 const wood=[112,45,17],iron=[103,100,96],brass=[202,139,57];
 const fleck=grain(x*3,y*3);
 let albedo,ao=1.02+.37*stain+.29*fleck;
 if(metal){
   albedo=blend(clasp?brass:iron,rust,sat(stain*2-.06));
   if(rim<.33)ao*=.17;
   if(clasp&&a>2.45)ao*=1.45;
   const nail=band<1.92&&!end?hypot(a-14.6,min(abs(h-7.6),abs(h-1),abs(h+7),abs(h+18))):99;
   if(nail<1.2)albedo=nail<.84?[234,174,90]:[24,15,10];
   if((band>1.46&&band<2.1&&!end)||abs(rim-1.1)<.36||abs(v-11)<.37)albedo=brass;
 }else{
   albedo=shade(wood,.88+.21*sin(grainY*3)+.28*grain(axis*.18,grainY));
   ao*=.22+.78*sat(board*3);
   ao*=.50+.50*sat(band-2);
 }
 // Patchy tarnish keeps the metal from reading as a polished gold outline.
 if(metal&&!clasp)ao*=.78+.15*sin(h*1.15+u*.4)+.18*fleck;
 if(!metal)ao*=.65+.28*sat(band-3);
 const lit=light(albedo,n,ao,metal?.24:.025);
 if(metal){
   const sky=sat(n[2]+.33*n[0]-.65*n[1]);
   for(let j=0;j<3;j++)lit[j]+=albedo[j]*[.26,.32,.42][j]*sky*ao;
 }
 const gap=exp(-rim*1.4)*sat(band-1.9)*sat(a-3)*sat(w-6);
 if(end)for(let j=0;j<3;j++)lit[j]+=albedo[j]*.25*ao;
 return add(lit,[225,92,14],gap);
}
function seal(id){
 const draw=[remains,sack,reward][id],out=Buffer.alloc(64*64*4);
 const S=3;
 for(let j=0;j<64;j++)for(let i=0;i<64;i++){
   const k=(j*64+i)*4,sum=[0,0,0];
   let count=0;
   for(let p=0;p<S;p++)for(let q=0;q<S;q++){
     const x=i+(p+.5)/S-32,y=j+(q+.5)/S-32,r=hypot(x,y);
     if(r>31.9)continue;
     const a=atan2(y,x),speck=grain(x*1.6,y*1.6),patina=grain(.7*x,.7*y);
     let col;
     if(r>28){
       // Narrow raised ring of worn bronze, tarnished into the existing HUD rail.
       const l=.54-.36*cos(a-1)+.16*sin(6*a)+.15*patina;
       const bevel=r<28.5?.14:r<29?.87:r<30?.23:r<31?1.06:.13;
       col=add([8,5,5],gold,l*bevel*(.82+.38*speck+.3*patina));
     }else{
       const bg=add(dark,[69,12,6],(.72+.4*patina-.2*y/28)*exp(-sq((r-16)/10)));
       col=draw(x,y,bg);
       col=shade(col,(.96+.14*speck)*(.22+.78*sat((28-r)/4)));
     }
     for(let t=0;t<3;t++)sum[t]+=col[t];
     count++;
   }
   if(count){
     for(let t=0;t<3;t++)out[k+t]=min(255,max(0,round(sum[t]/count)));
     out[k+3]=round(255*count/(S*S));
   }
 }
 return out;
}
module.exports=paint=>[0,1,2].map(id=>require('./loot-paint.cjs')(paint,id,seal(id)));
