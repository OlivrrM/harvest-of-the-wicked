// node HotW-Client/tools/hud.cjs. Cast iron, old brass and oxblood glass for the Wicked.
// All dimensions are in UI units. Double the samples on the larger engraved pieces.
const {png,root,clamp}=require('./creature-render.cjs');
const {abs,min,max,sin,cos,pow,exp,floor,hypot}=Math;
const dir=root+'Resources/HotW/Hud/';
let seed=122;
const random=()=>((seed=(Math.imul(1664525,seed)+1013904223)>>>0)/4294967296);
function draw(name,w,h,f,s=2){
 const b=Buffer.alloc(w*h*4*s*s);
 for(let y=0;y<h*s;y++)for(let x=0;x<w*s;x++){
   const c=f((x+.5)/s,(y+.5)/s);
   for(let k=0;k<4;k++)b[4*(y*w*s+x)+k]=Math.round(255*clamp((c[k]??255)/255));
 }
 png(dir+name+'.png',1,1,[b],w*s,h*s);
}
const grain=()=>random()+random()-1;
function iron(v,warm=.14){
 let a=v*(1+.32*grain());
 return [a+warm*v*.36,a*.956,a*(1.05-warm*.49)];
}
function stud(x,y,r){
 const d=hypot(x,y)/r;
 if(d>1.35)return null;
 if(d>1)return iron(y>0?90:6,.8);
 if(y>.55*r)return iron(31,.9);
 return iron(113-45*d-(x+y)*56/r,.87);
}
// Tarnished bottom moulding behind the raised portrait surround.
const foot=[8,103,72,52,34,18,7];
draw("Iron",256,140,(x,y)=>{
 let v=min(y,140-y),p=x%64;
 if(v<7){
   const rail=y>70?foot:[8,142,86,60,37,17,6];
   return stud(p-32,v-3,1.55)||iron(rail[floor(v)],.67);
 }
 let n=sin(x*1.08+sin(y*.28))*cos(y*.59+x*.31)+.9*cos(x*.26+sin(y*.55))*sin(y*.3);
 return iron((25+n*2.25+grain()*6+3*cos(x*.061+y*.03))*clamp((v-2)/16),.21);
});
draw("Post",12,140,(x,y)=>{
 const h=min(y,140-y),d=abs(x-6);
 if(h<21&&d+.33*h<7){
   const s=stud(x-6,h-6,2.3);
   if(s)return s;
   const a=d+.33*h;
   return iron(a>5.9?10:a>5?105:x<6?65:43,.78);
 }
 if(d>5)return [0,0,0,0];
 return iron([6,13,76,39,28,48,30,15,4,8][floor(x-1)],.54);
});
function socket(w,equip){
 return (x,y)=>{
   const u=min(x,w-x),v=min(y,w-y),a=min(u,v,(u+v-2.8)*.71),top=x+y<w;
   const bevel=top?[6,135,66,23,5]:[5,64,41,86,20];
   if(a<0)return [0,0,0,0];
   if(a<5)return iron(bevel[floor(a)]*(equip?1:.75),equip?.78:.24);
   const n=sin(x*.68+sin(.52*y))*cos(y*.74-x*.36);
   return iron((11+(equip?12:6)*y/w+2*n+grain()*3)*clamp((a-1)/8),.37);
 };
}
draw('Socket',48,48,socket(48,false));
draw('Setting',48,48,socket(48,true));
// Facets follow a diamond cut. Set the only bright stones on the portrait.
function stone(x,y,r){
 const d=(abs(x)+abs(y)*.76)/r;
 if(d>1.66)return null;
 if(d>1.4)return iron(y>0?85:8,.63);
 if(d>1.1)return iron(y<0?152:73,.83);
 if(d>1)return iron(7);
 const v=(x+y<0?1:.67)*(d<.53?1.2:1)*(1-.35*d), glint=exp(-pow(hypot(x+r*.22,y+r*.39)/1.4,2));
 return [178*v+182*glint,15*v+143*glint,19*v+108*glint];
}
draw('Bezel',140,140,(x,y)=>{
 let u=min(x,140-x),v=min(y,140-y),d=min(u,v);
 const corner=u+v, t=abs(x-70);
 if(d<2)return iron(d<1?7:115,.69);
 if(corner<29){
   let rivet=stud(u-9,v-9,3.05);
   if(rivet)return rivet;
   if(corner>24)return iron(corner<25?8:corner<26?122:52,.75);
   if(abs(u-v)<1.5&&d>11)return iron(abs(u-v)<.61?129:21,.8);
 }
 let gem=stone(t,v-8.5,4.6);
 if(gem)return gem;
 if(t<34&&v<14){
   let s=abs(v-8)-5.4*pow(1-t/34,2);
   if(abs(s)<1.4)return iron(s<-.4?4:s<.48?133:44,.81);
 }
 if(d>15)return [2,1,3];
 let e=[6,6,75,39,16,50,37,33,30,33,44,10,145,79,30,4];
 return iron(e[floor(d)],d>10?.71:.33);
});
draw("Gauge",240,20,(x,y)=>{
 let glint=exp(-pow((y-3)/1.45,2))*.31;
 const n=cos(.09*x+sin(y*.61))*.043+grain()*.058;
 const value=clamp(.79+n+glint-.26*y/20+.10*cos(.43*y))*clamp(min(y+.55,21-y)/2);
 return [value*255,value*255,value*255];
});

// Fixed six-colour ramps in 5-bit RGB. Rows correspond to health, then
// WeaponType values 1–3. Dither only where neighbouring tones meet.
const palettes=[
 [0x420810,0x730810,0x9c1018,0xc61818,0xde2921,0xff6352],
 [0x422110,0x6b3110,0x945210,0xb57318,0xd69c31,0xffce63],
 [0x101842,0x18316b,0x214a94,0x296bb5,0x4294d6,0x84ceff],
 [0x291042,0x422163,0x5a298c,0x7b39b5,0x9c5ade,0xce94ff]
];
const steps=[1,4,5,4,4,3,3,3,3,3,3,3,2,2,2,2,2,1,1,0];
draw("Vitals",192,80,(x,y)=>{
 const row=floor(y/20),i=floor(x),j=floor(y)%20;
 const phase=sin(i*.078)+.64*sin(i*.18+.6*j);
 let tone=steps[j];
 if(j===2&&phase<-.27)tone--;
 if((j===4||j===11||j===16)&&((i+j)&1)&&phase<.4)tone--;
 if((j===5||j===12||j===17)&&!((i+j)&1)&&phase>.45)tone++;
 if(i===0)tone=min(5,tone+1);
 const color=palettes[row][tone];
 return [color>>16,(color>>8)&255,color&255];
},1);

// The untouched iron is also the fallback for factions that are still in development.
require('./west-wood-hud.cjs').render();
