// node HotW-Client/tools/item-icons.cjs [review-directory]
// Draw original inventory art in 64 design units. Render at 6x the final
// size and resolve the paint into 32px tiles. No reference images at runtime.
'use strict';
const {png,root,clamp,mix}=require('./creature-render.cjs');
const {sin,cos,PI,hypot,abs,min,max,floor,sqrt,exp}=Math;
const side=32,S=6;
const colour=v=>[v>>16,(v>>8)&255,v&255];
const lerp=(a,b,t)=>a.map((v,c)=>mix(v,b[c],t));
function ramp(keys){
 const stops=keys.map(([at,c])=>[at,colour(c)]);
 return t=>{
   for(let i=1;i<stops.length;i++){
     let [l,a]=stops[i-1],[h,b]=stops[i];
     if(t<=h)return lerp(a,b,clamp((t-l)/(h-l)));
   }
   return stops[stops.length-1][1];
 };
}
function grad(x,y,X,Y,keys){
 const paint=ramp(keys),dx=X-x,dy=Y-y,d=dx*dx+dy*dy;
 return (a,b)=>paint(((a-x)*dx+(b-y)*dy)/d);
}
function studio(seed,side=32){
 const N=side*S,scale=N/64;
 const rgb=new Float32Array(N*N*3);
 const rand=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);
 function fill(x0,y0,x1,y1,test,paint,opacity=1){
   const constant=typeof paint==='number'?colour(paint):null;
   for(let j=max(0,floor(y0*scale));j<min(N,y1*scale);j++)
    for(let i=max(0,floor(x0*scale));i<min(N,x1*scale);i++){
      const x=(i+.5)/scale,y=(j+.5)/scale;
      if(!test(x,y))continue;
      const k=(j*N+i)*3,v=constant||paint(x,y);
      for(let c=0;c<3;c++)rgb[k+c]=mix(rgb[k+c],v[c],opacity);
    }
 }
 function poly(points,paint,a=1){
   const xs=[],ys=[];
   for(let i=0;i<points.length;i+=2){xs.push(points[i]);ys.push(points[i+1]);}
   fill(min(...xs),min(...ys),max(...xs),max(...ys),(x,y)=>{
     let on=false;
     for(let i=0,j=xs.length-1;i<xs.length;j=i++){
       if((ys[i]>y)!==(ys[j]>y)&&x<(xs[j]-xs[i])*(y-ys[i])/(ys[j]-ys[i])+xs[i])on=!on;
     }
     return on;
   },paint,a);
 }
 function stroke(points,width,paint,a=1){
   for(let i=0;i+3<points.length;i+=2){
     let [x,y,X,Y]=points.slice(i,i+4),dx=X-x,dy=Y-y,d=dx*dx+dy*dy||1,r=width/2;
     fill(min(x,X)-r,min(y,Y)-r,max(x,X)+r,max(y,Y)+r,(u,v)=>{
       let t=clamp(((u-x)*dx+(v-y)*dy)/d);
       return (u-x-t*dx)**2+(v-y-t*dy)**2<=r*r;
     },paint,a);
   }
 }
 function oval(x,y,w,h,paint,a=1){
   fill(x-w,y-h,x+w,y+h,(u,v)=>((u-x)/w)**2+((v-y)/h)**2<1,paint,a);
 }
 function wash(x,y,r,col){
   const pigment=colour(col);
   fill(0,0,64,64,()=>true,(u,v)=>{
     let f=exp(-((u-x)**2+(v-y)**2)/r**2);
     return pigment.map(k=>2+(k-2)*f);
   });
 }
 function finish(){
   const tile=Buffer.alloc(side*side*4);
   for(let y=0;y<side;y++)for(let x=0;x<side;x++){
     const p=(y*side+x)*4;
     let sum=[0,0,0],weights=0;
     for(let i=0;i<S;i++)for(let j=0;j<S;j++){
       const k=((y*S+j)*N+x*S+i)*3;
       const weight=1.35-((i+.5-S/2)**2+(j+.5-S/2)**2)*.06;
       for(let c=0;c<3;c++)sum[c]+=weight*rgb[k+c];
       weights+=weight;
     }
     const grain=1+.085*(rand()+rand()-1)+.024*sin(x*11+y*8);
     for(let c=0;c<3;c++)tile[p+c]=Math.round(255*clamp(sum[c]/weights*grain/255));
     tile[p+3]=255;
   }
   // Reassert the narrowest painted ridges after resolving to a 32px grid.
   const detail=Buffer.from(tile);
   for(let y=0;y<side;y++)for(let x=0;x<side;x++){
     const p=(y*side+x)*4;
     for(let c=0;c<3;c++){
       const at=(i,j)=>tile[4*(min(side-1,max(0,j))*side+min(side-1,max(0,i)))+c];
       const avg=.25*(at(x-1,y)+at(x+1,y)+at(x,y-1)+at(x,y+1));
       const v=tile[p+c];
       detail[p+c]=Math.round(255*clamp((v+.5*(v-avg))/255));
     }
   }
   return detail;
 }
 return {poly,stroke,oval,wash,rand,finish};
}

// Small, creased greenbacks. Ivory paper, olive intaglio and a stretched rubber band.
function cash(){
 const {poly:P,stroke:L,oval:O,wash,finish}=studio(44);
 wash(28,30,30,0x192118);
 const face=[2,25,39,6,46,6,62,27,57,34,21,53,15,49];
 for(let i=10;i>=0;i--){
   let off=i*.8;
   P(face.map((v,j)=>j%2?v+off:v+sin(i*13)*1.26),i%2?0x4d4937:0xb5ae81);
 }
 P(face,grad(8,14,49,42,[[0,0xb6b98d],[.19,0xffebbb],[.54,0xb6b28b],[.68,0xd8ce9d],[1,0x847c5d]]));
 P([5,26,42,8,59,28,20,49],0x3c4b35);
 P([8,27,42,10,56,28,21,46],0xc6c69c);
 L([10,28,41,12,54,27,21,44,10,28],1.3,0x536046);
 for(const [x,y] of [[13,28],[41,15],[49,27],[22,40]]){
   O(x,y,3.5,3.2,0x414733); L([x-1,y-1,x,y+1],1.4,0xdad5a5);
 }
 O(31,28,8.2,9,0x373d30);
 O(31,26,4.3,5.6,0xb6b28b);
 P([31,24,35,27,33,27,33,31,30,29],0x5a5743);
 O(41,25,3,3,0x486239);
 L([15,19,24,28,34,45,34,53],6,0x382215);
 L([15,18,25,30,34,44,34,52],4.2,0x936134);
 L([14,18,24,30,33,44],2,0xf2c27a);
 L([4,26,11,22,13,22],1.4,0xfff4c8);
 return finish();
}
function jawbone(){
 const {poly:P,stroke:L,oval:O,wash,finish}=studio(45);
 wash(31,34,28,0x351813);
 const bone=grad(12,18,29,52,[[0,0xe3d7ad],[.42,0x8b674e],[.6,0xc7ad87],[.78,0xf6deaa],[1,0x774331]]);
 P([4,27,13,24,21,38,40,34,52,40,33,48,18,47,9,42],0x512a20);
 L([8,27,14,37,22,41,39,39],4,0xac8d65);
 P([5,16,12,12,14,24,19,24,23,13,25,26,29,35,40,38,55,36,61,43,53,49,32,55,22,54,13,48,12,32],bone);
 P([18,27,22,21,22,33,28,40,20,41,13,31],0x614032);
 L([6,16,10,15,13,26,18,27],2,0xffedc4);
 L([14,39,17,47,25,51,46,47,56,44],2.7,0xffdfac);
 L([25,36,39,40,56,37],5.3,0x742e24);
 for(let [x,y,len] of [[27,37,6],[32,38,7],[37,39,9],[42,39,7],[47,38,6],[52,38,15],[57,40,7]]){
  P([x-3,y,x-2,y-len*.6,x+1,y-len,x+2,y-2,x+1,y+3],0x412216);
  P([x-2,y,x-1,y-len*.6,x+1,y-len,x+1,y+1],0xf5edc6);
 }
 O(21,44,2.6,2,0x4c2d1b);L([35,49,36,46,40,45],1.2,0x734735);
 return finish();
}
if(process.argv.includes('--jaw-collection')){
 for(const [id,pixels] of [[44,cash()],[45,jawbone()]])png(root+'Resources/HotW/ItemIcons/'+id+'.png',1,1,[pixels],32,32);
 process.exit(0);
}
// Wide, unguarded cook's blade. A reflected window cuts across the satin face.
// Keep the bright edge intact at 1x, and put the chips in the flats above it.
function kitchenKnife(){
 const {poly:P,stroke:L,oval:O,wash,rand,finish}=studio(1001);
 wash(38,27,20,0x10121b);
 const wood=grad(6,47,17,59,[[0,0xbb6941],[.18,0x804023],[.45,0x502119],[.56,0x351415],[.8,0x200d11],[1,0xa8552f]]);
 P([-4,54,15,36,22,35,29,42,28,50,10,68,-4,68],0x040203);
 P([-2,56,16,37,23,36,29,44,21,49,6,66,-2,66],0x949288);
 P([-2,58,17,39,22,38,27,44,12,59,8,65,-2,65],wood);
 L([0,57,14,44,20,39],1.5,0xf2b167);
 P([0,61,14,48,20,45,9,54],0xb5542a);
 L([9,62,15,55,23,48],1.5,0x140d13);
 for(const [x,y] of [[6,58],[16,48]]){
   O(x,y,3,3,0x1b0e0c);O(x,y,2.2,2.1,0x7b6754);
   O(x-.45,y-.65,1.65,1.47,0xfff4cf);
 }
 P([14,38,19,34,31,43,26,49,22,47],0x190e0c);
 P([16,38,19,35,28,44,25,47],grad(17,36,27,45,[[0,0xffffee],[.31,0x98afb2],[.58,0x3c414b],[.85,0x131824],[1,0xe5d2a5]]));
 const steel=grad(25,43,58,7,[[0,0x483735],[.08,0x756658],[.19,0x444853],[.38,0x88959b],[.52,0xe0f0ec],[.61,0xb1c2c7],[.71,0x757e91],[.83,0x43495a],[1,0xa3adb8]]);
 P([16,36,33,21,48,9,63,1,61,14,55,27,46,40,30,55,22,43],0x070507);
 P([17,36,33,22,47,11,62,2,57,17,47,32,31,49,22,41],steel);
 P([17,36,45,12,62,2,46,15,21,37],0x2b2c34);
 L([17,36,36,20,48,11,61,3],1.65,0xf7efda);
 P([28,31,39,21,44,18,39,26,31,37],0xf5ffff,.48);
 P([37,36,47,13,50,11,45,27],0x263342,.32);
 P([20,37,29,32,24,40,31,46,30,50],0x322b2d,.68);
 P([25,43,40,32,51,21,58,10,62,2,58,21,48,35,31,52],0x30313e);
 P([27,45,34,40,44,31,54,20,62,2,60,15,54,27,43,41,31,52],
   grad(31,51,60,8,[[0,0xa1a3a7],[.19,0x505460],[.31,0x889498],[.59,0xf5ffff],[.7,0x8397ad],[1,0xe0ecec]]));
 L([31,52,44,39,53,28,59,16,62,3],1.96,0xfffff2);
 P([44,38,54,23,59,17,53,29],0xffffff);
 for(let i=0;i<22;i++){
   const x=22+rand()*25,y=55-x+rand()*8;
   L([x,y,x+rand()*2,y-1.6*rand()],.35+rand()*.9,i%4===0?0xfff5c6:0x3d2824,.36);
 }
 P([24,34,27,32,29,36,26,38],0x844224,.86);
 L([19,39,23,44,27,46],1.05,0xeec892);
 P([46,35,48,34,47,37],0x1a181e);
 return finish();
}

// This is a garment on its own, viewed a little from above. One shoulder
// catches the light. The big off-colour repair is visible on the sleeve.
function patchedGown(){
 const {poly:P,stroke:L,oval:O,wash,rand,finish}=studio(1008);
 wash(31,45,34,0x08080c);
 const cloth=grad(8,11,52,46,[[0,0x686d77],[.25,0x2e3037],[.48,0x1a1b1f],[.7,0x121217],[1,0x08080c]]);
 // Far sleeve and gathered skirt.
 P([17,10,6,16,2,23,-2,51,7,53,13,52,22,35,26,15],0x08080c);
 P([17,11,6,17,2,26,0,48,8,50,18,28],cloth);
 P([18,14,8,22,2,45,4,25,8,18],0x43464e);
 P([13,24,9,42,6,48,5,39],0x0d0e12);
 L([1,43,7,46],2,0x676c76);
 P([14,36,43,37,55,68,4,68],0x07070a);
 P([17,39,43,40,51,66,7,66],grad(7,53,49,58,[[0,0x0e0f13],[.2,0x32343b],[.4,0x121217],[.8,0x1a1b20],[1,0x09090d]]));
 P([21,43,20,65,13,65],0x0b0c10);
 P([25,41,31,49,30,65,24,60],0x09090d);
 P([31,45,42,60,34,55],0x32343a);
 P([17,45,10,62,13,50],0x60646e);
 // Chest folds are painted as wide planes. The brightest marks stay short.
 P([19,9,43,7,56,14,48,29,42,44,16,41,11,30,10,19],0x07080b);
 P([18,10,44,8,52,14,41,40,17,38,12,30,11,19],cloth);
 P([13,21,23,29,20,36,14,31],0x35373e);
 P([14,33,22,35,26,39,18,39],0x101015);
 P([40,19,46,22,28,37,35,28],0x0d0d11);
 P([28,34,43,24,38,31],0x2e3036);
 P([24,38,44,30,41,37],0x0b0b0f);
 // Oversized open cowl, dark lining and a ragged, sun-bleached facing.
 P([11,9,19,3,36,1,45,4,49,11,37,24,23,33,13,21],0x07070a);
 P([12,10,21,4,36,2,45,5,47,11,33,21,23,29,14,18],cloth);
 P([16,11,24,6,36,4,42,7,32,15,23,22],0x06070a);
 P([18,11,24,6,34,5,40,7,29,7],0x101115);
 L([14,10,22,5,34,2.5,41,4],2.2,0x7d828f);
 P([12,10,16,9,20,18,24,25,21,27,13,18],0x4e515a);
 P([23,23,34,13,44,6,47,11,41,14,26,28],0x25272c);
 L([40,8,31,14,23,23,16,10],1.85,0x898f9c);
 L([24,29,32,22,37,20],2.2,0x0a0b0e);
 L([42,6,33,13],1.6,0xa4aab9);
 L([22,20,20,16],1.8,0xa7aebd);
 P([22,25,26,26,27,33,23,36],0x08080c);
 L([20,29,26,27],1.7,0x565962);
 // Near sleeve, sagging under a mismatched patch.
 P([44,10,56,13,61,21,65,48,59,55,46,57,42,40,40,24],0x07070b);
 P([46,11,55,14,60,21,64,47,58,52,48,54,43,40,41,24],
    grad(41,30,63,25,[[0,0x0b0b0f],[.28,0x1d1e24],[.52,0x373940],[.8,0x131418],[1,0x090a0d]]));
 P([43,21,45,12,53,14,56,17,48,16],0x5a5e68);
 L([45,11,55,14,59,19],1.8,0x7c828e);
 P([46,17,45,27,42,37,42,25],0x0b0b0f);
 P([48,41,61,37,49,47],0x0f1014);
 L([47,51,57,48,63,44],2.7,0x090a0d);
 L([48,51,58,48,62,45],1.4,0x585c65);
 P([44,24,56,20,61,35,48,39],0x08080c);
 P([45,24,56,21,60,33,48,37],grad(45,24,60,34,[[0,0x8c7b6f],[.35,0x4f4645],[1,0x302933]]));
 for(const q of [[45,26,48,25],[47,31,49,30],[50,23,49,21],[53,22,52,20],[51,35,52,38],[56,33,57,36],[57,28,60,27]])
   L(q,1.6,0xb9a48d);
 L([47,25,53,23],.9,0x101014);
 // Let the front hang loose. A shallow fold picks up the light above the skirt.
 P([15,35,23,39,40,34,42,41,21,47,14,43],0x101014);
 P([15,37,24,40,36,37,22,43,16,43],0x313036);
 L([15,37,21,39,28,39],1.36,0x56555c);
 P([21,44,26,41,23,54],0x2d2c32);
 L([14,15,14,19,12,25],1.38,0x0c0b09);
 L([39,24,37,31,39,34],.85,0x0b0908);
 return finish();
}

// A tarnished ball chain and hardware-store washer. Keep the glass and its
// internal reflections separate so later variants can reuse the same metal.
function glassChain(stone){
 const {poly:P,stroke:L,oval:O,wash,rand,finish}=studio(1013);
 wash(36,32,25,0x180f20);
 const brass=grad(12,19,50,57,[[0,0xe4cfab],[.34,0x936037],[.56,0x4a2620],[.82,0x22121b],[1,0x7c4328]]);
 function bead(x,y,r){
   O(x+.25,y+.75,r+.85,r+.85,0x06050a);
   const gloss=ramp([[0,0xf2f4ff],[.23,0xead9c5],[.51,0x996d50],[.82,0x301719],[1,0x17101a]]);
   O(x,y,r,r,(a,b)=>gloss(hypot(a-x+.36*r,b-y+.43*r)/(1.35*r)));
   O(x-r*.34,y-r*.4,r*.42,r*.36,0xffffed);
   L([x+.22*r,y+.76*r,x+.78*r,y+.27*r],1.28,0xc08a61);
 }
 // Leave the upper left corner clear for the tier.
 const chain=[[-7.7,10.5],[-1.5,15],[4.7,19],[11.3,22.6],[18.4,25.2],[25.6,26.8],[33,27],[40,24.4],[46,20.2],[50.6,15],[54.8,9.2],[58.4,3],[61.4,-3.3]];
 L(chain.flat(),2.7,0x28130d);L(chain.flat(),1.35,0xe8b987);
 for(const [x,y] of chain)bead(x,y,3.15+rand()*.51);
 for(let i=0;i<6;i++)P([0,0,25,0,25,15+i*1.6,0,15+i*1.6],0x06050a,.18);
 // The rim is uneven in thickness. A patch of rust interrupts the glint.
 const x=32,y=44;
 O(x+.4,y+1,18.35,18.15,0x060407);
 O(x,y+.7,17.5,17.6,0x563223);
 O(x,y,17.4,17.2,brass);
 O(x-.5,y-.8,15.8,15.4,0x170d11);
 O(x,y+.2,15.35,15.3,grad(21,32,44,56,[[0,0xe4ceb5],[.2,0x805344],[.35,0x42271a],[.58,0xac8471],[.77,0x8f4e30],[1,0xe4d2a9]]));
 L([15.6,43,17.3,37,21,31.6,26.5,28.5],2.25,0xfff2d6);
 L([16,46,16.5,41],2,0xf8fbdf);
 L([38,60,45,55,48,50],2.1,0xcb9870);
 P([19,46,21,48,25,52,20,53],0x6d321c);
 for(let i=0;i<50;i++){
   const a=2*PI*rand(),r=12+rand()*4;
   O(x+r*cos(a),y+r*sin(a),rand()*.95,.75,i%3?0x38151a:0xffcf81,.78);
 }
 O(32,31,3.6,3.1,0x150a10);
 L([28.3,25,29.5,30,32.4,32,36.6,27],5.2,0x11090b);
 L([28.3,24,29.6,29.7,32.2,31.5,36.5,26],3,0x955d38);
 L([27.6,23,29.3,29.7,31.3,31],1.45,0xffdc9d);
 L([35.8,25,36.1,28],1.25,0xf5c47b);
 // Broken glue lip and an off-centre piece of cut bottle glass.
 O(32,45,12.3,11.9,0x23111a);
 L([21,43,22,39,26,35],1.5,0x080410);
 L([26,55,35,56.2,42,51],1.7,0xdfc498);
 const gem=(v,t=0)=>colour(stone).reduce((n,c)=>n*256+min(255,floor(c*v+t)),0);
 P([21,44,25,37,33,34.8,41,38,43,45,38,53,31,55,24,52],gem(.39));
 P([21,43,25,37,33,35,28,42],gem(1.42,31));
 P([21,43,28,42,24,51],gem(.78));
 P([28,42,33,35,41,38,35,41],gem(.85));
 P([35,41,41,38,43,45,37,47],gem(.53));
 P([24,51,28,42,37,47,33,52],gem(.19));
 P([24,51,31,48,33,52,38,53,31,55],gem(.99,5));
 P([33,52,43,44,38,53],gem(1.20,31));
 P([28,42,34,40,38,46,31,49],grad(28,42,36,48,[[0,0x130825],[.45,gem(.44)],[1,gem(1.21)]]));
 P([23,40,29,36,31,38,26,42],0xfffaff);
 O(36,51.5,1.5,.86,0xffffed);
 L([27,38,29.3,37],1.55,0xffffff);
 P([39,39,41,42,40,44],stone===0x9a64e6?0xf7baff:gem(1.15,62));
 L([20,29,23,28],1.35,0xfff8e4);
 return finish();
}

// Cheap snap-off cutter. Paint along its axis, then tip it across the tile.
function boxCutter(){
 const {poly,stroke,oval:O,wash,rand,finish}=studio(1000);
 wash(29,35,23,0x231914);
 const map=a=>a.map((_,i)=>i%2?33-.74*a[i-1]+.67*a[i]:31+.67*a[i]+.74*a[i+1]);
 const P=(a,...args)=>poly(map(a),...args),L=(a,...args)=>stroke(map(a),...args);
 const across=(x,y,Y,keys)=>grad(...map([x,y,x,Y]),keys);
 P([-47,-10,7,-10,10,-8,30,-8,43,7,12,7,8,11,-40,11],0x070607);
 // A short, dull blade with old score marks, rust and one live edge.
 P([3,-7,30,-7,41,6,6,6],grad(35,22,51,8,[[0,0x54453b],[.28,0xb2aaa0],[.53,0x737679],[.78,0xb0b5ac],[1,0x676675]]));
 P([7,2,38,2,41,6,5,6],0x40414a);
 L([7,5,41,5.6,30,-7,9,-7],1.45,0xfff6cf);
 for(let x of [10,20]){
   L([x,-6,x+10,5],1.5,0x363032);
   L([x+1,-6,x+10,3],.77,0xfff4d3);
 }
 P([10,-4,20,-3,14,1,11,1],0x6e351a);
 L([25,5.5,32,5.5],2.4,0xffffff);
 // Cracked, faded yellow plastic moulding, a dented steel rail.
 P([-48,-11,4,-11,10,-6,11,6,7,11,-47,11],across(0,-11,11,[[0,0xe8bb63],[.19,0x96541b],[.41,0x533016],[.59,0xcf8120],[.78,0xa15310],[.95,0x4c250f],[1,0xb77225]]));
 L([-47,-10,4,-10,9,-6],1.9,0xffda86);
 P([-48,-6,8,-6,10,4,-47,4],0x271816);
 P([-48,-5,7,-5,9,1,-48,1],0x07080b);
 L([-37,2,8,2],1.3,0xcabda4);
 L([8,-5,8,5,6,8],2.3,0xf2b959);
 for(let i=-36;i<3;i+=4)L([i,-5,i,-3.4],1.3,0x998879);
 // Raised thumb slide.
 P([-27,-8,-12,-8,-10,4,-26,4],0x070609);
 for(let i=-25;i<-10;i+=4){
   L([i,-6,i+1,1],2.8,0x453b37);
   L([i,-6,i+1,-1],1.25,0xb1aaa3);
 }
 L([-10,9,-8,5,-6,6,-5,3],1.4,0x341c10);
 for(let i=0;i<24;i++){
   let x=-38+rand()*44,y=rand()>.6?-9:6+rand()*3;
   L([x,y,x+rand()*3,y-1],1.3,i%3?0x4c210c:0xfce69f,.73);
 }
 P([-41,-11,-32,-11,-29,11,-38,11],0x29232a);
 L([-40,-10,-32,-10,-29,9],1.5,0x9f9090);
 return finish();
}

// Mushroomed poll, dark oxidised iron and a chipped crescent of bare steel.
function lumberAxe(){
 const {poly:P,stroke:L,oval:O,wash,rand,finish}=studio(2);
 wash(38,27,27,0x231914);
 P([-9,62,11,40,25,29,43,2,53,8,39,31,18,51,4,69],0x0c0808);
 P([-6,62,12,41,26,29,43,3,52,8,35,32,17,50,3,68],
   grad(10,43,19,51,[[0,0xe8ac5d],[.26,0xa35527],[.44,0x773419],[.7,0x4b2014],[.92,0x2a1310],[1,0x9f542a]]));
 L([0,58,12,43,24,33],2,0xe49c51);
 L([12,47,17,41,23,37],1.3,0x492216);
 L([4,61,14,48,17,46],1,0xbd6b40);
 for(let i=0;i<3;i++){
   const x=14+i*3,y=39-i*3;
   L([x,y,x+10,y+7],3.9,0x1b100e);
   L([x,y,x+8,y+6],2.5,0x795339);
   L([x,y,x+3,y+2],1.7,0xe0c07b);
 }
 P([14,14,26,0,42,10,60,15,64,21,62,34,55,46,39,54,35,40,29,29],0x080508);
 P([15,13,26,1,43,11,61,17,60,28,49,43,40,50,36,39,31,28],
   grad(30,10,56,40,[[0,0x928071],[.18,0x483730],[.4,0x705049],[.54,0x5b4540],[.71,0x2c2225],[1,0x181821]]));
 P([16,14,29,16,36,20,45,31,37,34,30,26],0x281b1b);
 P([26,1,43,11,60,16,57,20,44,17,22,8],0xb1896c);
 L([17,12,26,2,41,11,58,16],1.95,0xe2d2ae);
 P([14,14,24,3,28,6,18,17],0x535258);
 L([33,7,44,-3,53,3,45,12],2.1,0x10090a);
 P([35,7,44,-2,52,3,45,12],0x763922);
 L([37,7,44,0,51,3],2,0xe2a151);
 L([32,29,26,22,33,13,41,12,45,14],2.3,0x311916);
 L([27,20,34,12,39,11],1.65,0xddac72);
 for(let i=0;i<85;i++){
    const x=31+rand()*23,y=15+rand()*14;
    O(x,y,.45+rand()*1.95,.35+rand(),[0x180f10,0xd17a37,0x84341b,0x180e0c][i%4],.65);
 }
 P([38,43,48,36,55,24,57,16,63,18,62,32,56,44,41,53],
   grad(42,46,63,19,[[0,0x4a4950],[.22,0xa7abb1],[.48,0xd8e0d6],[.62,0x83858c],[.86,0x444251],[1,0xb8aea1]]));
 L([41,52,50,47,56,42,61,32,63,19],1.94,0xfffdeb);
 L([48,36,55,34],1.4,0xfffff1);
 P([58,40,54,38,56,42,59,43],0x100b0c);
 P([41,49,44,45,44,51],0x4d2d25);
 return finish();
}

// Folding knife with cracked imitation bone scales and a nicked belly.
function jackknife(){
 const {poly:P,stroke:L,oval:O,wash,rand,finish}=studio(1002);
 wash(31,31,22,0x191921);
 const nickel=grad(19,26,36,40,[[0,0x383034],[.25,0xbba989],[.36,0xffffde],[.53,0x83715b],[.77,0x3e353b],[.97,0xac9480]]);
 P([23,30,30,13,42,11,63,1,61,14,54,26,34,42],0x08060a);
 P([25,30,32,15,48,11,62,2,58,16,53,24,33,39],
    grad(34,36,58,0,[[0,0x524545],[.25,0x71727a],[.5,0xd3e3e6],[.66,0x89979f],[.79,0x434856],[1,0xeeeeea]]));
 P([33,15,48,11,62,2,49,14,30,23],0x42444c);
 L([32,15,47,11,61,3],1.6,0xe6dccb);
 L([34,20,42,16,47,15],2.6,0x27202b);
 L([34,22,42,18],1,0xf4e3cc);
 P([32,32,50,21,61,5,58,17,54,25,35,39],0x393942);
 L([34,38,48,28,54,23,59,14,62,3],2.4,0xf8f7e9);
 L([45,30,53,23,57,16],1.8,0xffffff);
 P([45,33,44,28,49,30],0x030305);
 P([55,24,53,20,57,21],0x040306);
 P([-1,49,8,39,23,26,32,23,41,34,32,44,18,51,10,63,4,64,-1,60],0x0a0507);
 P([0,50,9,40,24,26,31,25,39,34,30,43,16,51,9,62,3,61,-1,57],nickel);
 L([2,49,16,36,25,29,30,25],1.65,0xffecd0);
 P([4,48,21,30,33,42,17,51,12,58],0x29150f);
 P([6,48,21,32,31,41,17,49,12,56],
   grad(12,39,22,50,[[0,0x9f6f46],[.24,0xd5ba87],[.48,0x996542],[.67,0x6a3922],[.85,0x633217],[1,0x37201d]]));
 L([9,47,22,35],1.6,0xffe7af);
 for(let i=0;i<14;i++){
   let x=10+rand()*12,y=56-x+rand()*6;
   L([x,y,x+3,y-2],.75,0x51270f,.61);
 }
 L([13,41,18,42,16,46,20,48],1.37,0x32180e);
 L([21,31,31,41],2.1,0x180e0d);
 for(const [x,y,r] of [[30,32,4.3],[12,48,2.2],[22,39,1.7]]){
   O(x,y,r,r,0x281714);O(x,y,r*.72,r*.72,0xa58259);O(x-.6,y-.8,r*.55,r*.42,0xffefba);
 }
 L([27,34,33,30],1.3,0x342124);
 L([29,29,32,29],1.55,0xfff3c4);
 L([15,41,18,42,16,46],1.95,0x1f1513);
 L([3,59,8,60],1.35,0xfee7ad);
 return finish();
}

// Starter rags: split mantle, torn shoulder, slits of daylight and a bent pin.
function tatteredRobe(){
 const {poly:P,stroke:L,oval:O,wash,rand,finish}=studio(1006);
 wash(30,32,32,0x64503b);
 const rag=grad(8,20,55,44,[[0,0x635e58],[.2,0x29272b],[.36,0x0d0c11],[.64,0x393439],[.86,0x151319],[1,0x060509]]);
 P([3,20,18,11,40,9,55,16,63,44,59,38,57,51,52,44,48,46,50,59,45,54,42,66,34,59,31,66,25,47,24,66,20,56,15,66,12,54,15,32,10,42,6,38,2,49],0x08070a);
 P([5,20,22,11,40,10,54,17,61,37,56,32,56,46,47,38,44,29,47,54,40,49,41,63,29,45,21,32,15,54,13,45,15,26,9,38,7,32,3,40],rag);
 // The far side hangs from a single seam.
 P([5,21,16,16,10,23,4,34],0x87847a);
 L([4,21,16,15],1.83,0xb6a990);
 P([17,26,22,34,16,43,14,55,20,51,24,39,22,22],0x373239);
 P([15,63,18,46,22,38,20,53],0x635a54);
 P([30,37,41,30,41,43,36,39,43,55],0x151218);
 P([26,30,35,32,31,38,28,54],0x08070b);
 P([38,15,53,18,57,26,46,21,45,28,37,27],0x474246);
 L([44,13,53,17,57,23],1.9,0x92867c);
 P([47,21,54,24,52,30,48,30,44,27],0x09070a);
 L([46,28,50,31,53,30],1.1,0x837969);
 L([56,27,59,34],1.25,0x81766d);
 // A collapsed hood with an uneven rolled edge.
 P([10,15,13,7,25,1,40,3,47,9,40,23,31,29,23,28,15,26],0x09080b);
 P([11,14,15,7,26,2,40,4,45,9,38,21,30,27,18,23],rag);
 P([16,11,26,7,35,6,42,9,34,17,26,25],0x030205);
 L([12,14,15,8,26,3,38,4],1.6,0x9a9387);
 P([12,13,15,10,25,23,22,29,21,23,16,26,17,21],0x54535a);
 L([16,12,21,20,25,22],1.55,0xb9b3a6);
 P([27,26,39,13,45,8,42,16,34,21,35,24],0x545057);
 L([38,14,43,9],1.6,0xaba696);
 P([25,37,31,40,31,55,27,48],0x454042);
 L([16,41,12,55],1.45,0x777167);
 L([35,33,40,32,44,39],1.5,0x706966);
 L([38,49,40,57],1.45,0x8b7663);
 L([56,30,54,37],1.4,0x8d806f);
 // Tarnished safety pin. Keep the opening and the tatters more visible than the hardware.
 L([21,33,32,28],5.2,0x09080b);
 L([21,32,31,27,33,29,23,34,21,32],1.43,0x806e57);
 L([22,32,29,29],1.23,0xc3ad8c);
 O(32,28,1.86,1.7,0x957656);
 L([31,27,33,27],1.3,0xe0cb9d);
 for(const [x,y] of [[14,33],[40,46],[29,56],[6,36],[20,54]]){
   L([x,y,x-1,y+4+rand()*6],.7+rand()*.6,0x817465,.65);
 }
 return finish();
}

// The thin robe has a high round collar, a gathered breast and worn-through elbows.
function threadbareRobe(){
 const {poly:P,stroke:L,oval:O,wash,rand,finish}=studio(1007);
 wash(35,31,31,0x393336);
 const fold=grad(15,12,41,41,[[0,0x757379],[.15,0x444248],[.4,0x201f23],[.7,0x302f36],[1,0x0c0a0e]]);
 P([1,51,6,21,12,14,22,11,46,8,57,15,62,28,64,52,50,58,46,45,48,67,9,66,17,34,13,54],0x07070a);
 P([1,48,7,20,15,14,20,22,12,51],
   grad(4,31,17,34,[[0,0x747275],[.45,0x242429],[.7,0x08080d],[1,0x34343a]]));
 L([3,46,12,49],1.4,0x91857c);
 L([3,38,6,25,10,18,17,14],1.44,0xa8a4a1);
 P([10,65,18,37,42,35,48,66],
   grad(12,50,45,55,[[0,0x1b191c],[.16,0x514f53],[.25,0x24232c],[.39,0x0c0b0e],[.48,0x38373a],[.7,0x100f13],[.8,0x2b292f],[1,0x08070b]]));
 P([17,41,12,17,26,8,44,8,54,15,46,23,40,42],fold);
 P([13,18,19,14,19,29,24,39,18,34],0x5b5a5f);
 P([17,32,24,36,35,33,28,40,17,41],0x16151c);
 L([18,34,25,37,32,35],1.47,0x716c6a);
 P([31,39,42,21,44,28,38,37],0x0d0c11);
 P([24,18,28,19,24,35],0x100f12);
 // Two tarnished closure buttons.
 for(let y of [25,32]){
   O(25,y,2.25,2.35,0x09090d);O(25,y-.7,1.25,1.12,0x968675);
 }
 P([17,6,29,1,44,2,46,10,38,18,28,22,17,17],0x110f13);
 P([18,7,29,2,43,3,44,10,34,17,26,19,18,15],fold);
 O(31,7,12,4.6,0x040407);
 // A stretched, split collar. Break up the clean ring of reflected light.
 L([18,7,24,4,34,2,41,4],1.6,0x8f887f);
 L([18,8,22,12,26,13],1.8,0xaba095);
 P([25,10,31,10,27,17],0x080709);
 L([30,14,32,12,40,9],1.5,0x837b73);
 L([19,15,25,19,33,17],1.35,0x72685f);
 P([42,14,49,10,57,16,60,27,58,32,64,51,51,57,43,40,42,32,40,26],
   grad(42,31,60,26,[[0,0x09090f],[.3,0x27272e],[.55,0x56565d],[.8,0x201e23],[1,0x08070a]]));
 L([44,13,49,11,56,16,59,22],1.74,0x8c8680);
 P([44,20,48,13,54,15,48,18,42,25],0x69666d);
 P([43,32,50,28,58,29,48,31,44,35],0x121014);
 P([44,36,55,33,49,39,56,51,50,47],0x373436);
 P([48,28,55,24,57,32,50,36],0xe5b07b);
 for(let i=0;i<4;i++)L([48+i*2,27-i,51+i*2,36-i],1.08,0x252128);
 for(let i=0;i<3;i++)L([47,29+i*3,58,25+i*3],1.0,0x1b181e);
 // One nick through the worn cuff, leaving the elbow as the main wear mark.
 P([51,57,53,44,57,53,59,51,60,56],0x09080b);
 L([49,51,51,50,52,46],1.45,0x8d8074);
 L([57,51,61,47],1.35,0x766f68);
 // A soft gather at the waist, with no contrasting belt.
 P([17,39,31,41,40,38,38,44,30,43,16,46],0x151417);
 L([17,40,27,42,36,40],1.7,0x48454a);
 P([32,42,36,43,37,54],0x302f34);
 return finish();
}


// Work along the weapon's axis. Keep bevels and the body of the grip wide
// enough to survive the 32px resolve, with wear grouped into a few marks.
function diagonal(id,angle){
 const s=studio(id),c=cos(angle),d=sin(angle);
 const xy=(x,y)=>[32+x*c+y*d,32-x*d+y*c];
 const map=v=>v.flatMap((x,i)=>i%2?[]:xy(x,v[i+1]));
 return {
   P:(v,...a)=>s.poly(map(v),...a),
   L:(v,...a)=>s.stroke(map(v),...a),
   O:(x,y,...a)=>s.oval(...xy(x,y),...a),
   across: (y,b,...col)=>grad(...xy(0,y),...xy(0,b),col.map((v,i)=>[i/(col.length-1),v])),
   along: (x,b,...col)=>grad(...xy(x,0),...xy(b,0),col.map((v,i)=>[i/(col.length-1),v])),
   wash:s.wash,finish:s.finish
 };
}

// Compact spear point carried tip down. A cold ground edge cuts through
// the patches of dark oxide. Short iron stop and compressed leather grip.
function bootKnife(){
 const {P,L,O,wash,along,across,finish}=diagonal(1003,.84);
 wash(27,36,22,0x1a1614);
 P([-43,0,-19,-10,3,-11,12,-7,12,8,2,11,-20,9],0x050509);
 P([-41,0,-18,-9,7,-9,10,7,-16,9],
   along(-40,9,0x9e9a8c,0x6d6e71,0x898078,0x514d49,0x322622));
 P([-41,0,-17,0,7,-1,7,7,-16,8],
   along(-40,7,0x484349,0x272632,0x414047,0x1c1c23,0x22191a));
 P([-40,0,-18,-9,6,-9,4,-6,-16,-5],
   along(-41,5,0x625955,0xc3bebb,0xf8f7dd,0x888989,0x453e39));
 L([-40,0,-17,-9,5,-9],1.7,0xfff4d7);
 P([-41,0,-16,5,2,5,4,8,-15,9],
   along(-40,2,0xbebdb6,0x73737a,0xe1e5da,0x858287,0x2c292d));
 L([-38,.6,-15,8.6,4,8],1.3,0xe4d8bf);
 L([-31,0,-14,-.5,2,-1],1.25,0xb6ab96);
 P([-7,-8,2,-9,4,-1,-3,-3,-4,-1,-11,-4],0x592e1c,.92);
 for(const [x,y,r] of [[-15,-3,1.85],[-10,-5,1],[-7,2,1.45],[-4,-5,2.15],[0,-2,1.25]]){
   O(x,y+1,r,r*.88,0xc08c5a);O(x,y,r,r,0x1a1010);
 }
 P([4,-8,11,-7,11,7,4,8,1,1],across(-8,8,0x9d9486,0x49423e,0x1b1c20,0x514542));
 L([4,-7,1,0,4,7],1.3,0x171316);
 // The handle heel is dull and worn smooth.
 P([11,-7,33,-7,39,-5,39,5,35,8,12,8],0x0c0708);
 P([11,-6,32,-6,37,-4,37,5,31,6,12,6],
   across(-6,6,0xffbc79,0x994421,0x5d2819,0x341315,0x160e10,0x824224));
 for(let x of [17,23,29]){
   L([x,-5,x-1,1,x,5],1.9,0x241215);
   L([x+1.6,-4.6,x+.8,-1.3],1.3,0xc98553);
 }
 const iron=across(-12,12,0xeee6cf,0x80776e,0x443a36,0x24212b,0x776654,0x30201b);
 P([31,-6,35,-7,39,-4,40,4,35,7,31,6],iron);
 L([32,-6,36,-6,39,-3],1.6,0xf4dfb3);
 P([8,-15,14,-13,15,-7,13,8,11,13,6,13,7,6],0x0b0708);
 P([9,-14,13,-12,12,7,10,12,7,12,8,5],iron);
 L([8,11,9,-7,10,-13,13,-12],1.72,0xcbb998);
 L([9,-7,10,-13],2,0xfff3ce);
 L([9,7,11,7],1.5,0xf1cd92);
 return finish();
}

// A noticeably longer, straighter dirk. Ebony-brown scales, a rubbed-down
// brass crosspiece and a broad shadow down the centre of the blade.
function wornDirk(){
 const {P,L,O,wash,along,across,finish}=diagonal(1004,.764);
 wash(37,28,24,0x12151c);
 P([-18,-9,18,-7,44,0,17,7,-18,10],0x050609);
 P([-15,-8,18,-6,42,0,16,6,-14,8],
   along(-16,41,0x473e37,0x737481,0x3e495b,0x8693a2,0x414053,0xb0b1b4));
 P([-13,-7,17,-5.8,42,0,18,-2,-10,-1],
   along(-13,41,0xd2c3a8,0x8a9295,0xffffff,0xc4d6da,0x626979,0xd3d5d4));
 L([-12,-7,17,-6,39,-.75],1.56,0xfffee8);
 P([-11,2,21,1,42,0,16,6,-13,8],
   along(-12,40,0x1d1c27,0x393d50,0x191c28,0x56616f,0x9d9f9f));
 P([-12,6,19,3.5,42,0,16,6,-12,8],
   along(-12,42,0x9b8f80,0x626472,0xd0d3d2,0x747885,0xfcfffc));
 L([5,6.45,16,5.4,41,0],1.45,0xebecdb);
 P([-8,-2,14,-2,25,0,-8,1,-11,0],0x181720);
 L([-7,1.5,10,.9],1.24,0x979083);
 L([6,-5,2,-2],1.07,0x5c626c);
 L([8,-5,6,-3],.92,0x757e8a);
 P([-7,8,-5,5,-3,8],0x09090d);
 // Worn brass is dark green-brown in the recesses.
 const brass=across(-8,8,0xb68746,0xecc891,0xa66d3d,0x71411d,0x3a2521,0x161413,0x70512c);
 P([-43,-5,-38,-7,-28,-6,-17,-6,-15,6,-39,7,-43,5],0x080408);
 P([-42,-5,-35,-6,-34,6,-41,5],brass);
 P([-35,-5,-19,-5,-18,5,-35,5],
    across(-5,5,0xa67959,0x563125,0x24151a,0x100f14,0x523127));
 L([-34,-3,-21,-3],1.46,0x9d6140);
 L([-35,-5,-36,4],1.9,0xe0af66);
 O(-27,-.65,1.84,1.8,0x160e11);O(-27,-1.23,1.18,1.16,0xffcd85);
 P([-24,-17,-17,-15,-14,-9,-10,0,-12,9,-17,16,-24,17,-20,8,-20,-8],0x080609);
 P([-22,-16,-17,-13,-14,-7,-12,1,-14,9,-19,15,-22,15,-18,7,-18,-7],
   across(-15,15,0xffdc96,0xa88b51,0x6c4829,0x2b221d,0x826035,0x3f2d24));
 L([-22,-15,-18,-12,-15,-6,-13,-2],1.8,0xe0c28b);
 L([-14,7,-17,11,-21,15],1.6,0xc8914c);
 P([-21,-7,-12,-7,-10,0,-12,7,-20,6],brass);
 L([-20,-6,-13,-6,-11,-2],1.75,0xf0d2a4);
 L([-18,-1,-12,-1],1.25,0x755638);
 P([-21,4,-16,3,-19,7,-21,6],0x34504a);
 return finish();
}

// Dented aluminium. The broken oxide-red band is old factory paint.
// Keep a heavy rounded end and a taper long enough to read at 32px.
function metalBat(){
 const {P,L,wash,across,along,finish}=diagonal(1005,.787);
 wash(36,24,24,0x1b1214);
 const metal=across(-10,11,0x686268,0xe2d8c8,0xaaaab0,0x777d8b,0x414552,0x262734,0x151522,0x515360,0x92909b);
 P([-33,-3.6,-12,-3.8,11,-9.4,29,-10.5,35,-9,38,-4,38,5,35,9,30,10.5,11,9.4,-12,3.8,-33,3.6],metal);
 P([-16,-2,-3,-5,15,-8,30,-9,33,-6,12,-5,-7,-1],
    along(-16,32,0x75696b,0xdcd6c3,0xffffed,0xbec9d1,0xebe9dd));
 P([-16,2,3,3,26,4,30,9,10,8,-15,4],0x19151b,.44);
 L([-15,3,-8,4,12,9,28,10],1.52,0x9b9291);
 L([-18,-3,-9,-4,13,-9,20,-10],1.35,0xe9e3d3);
 // The barrel is dented near the inside edge.
 P([5,-7,9,-5,13,-8,10,-1,7,-2],0x4a4951);
 L([6,-3,9,-2,12,-5],1.3,0xf7f0de);
 P([18,-10,24,-10,27,-5,27,5,24,10,18,10,21,4,21,-5],
   across(-10,10,0xdb8d66,0x983628,0x651e1b,0x311721,0x170d11,0x752c26));
 L([20,-7,24,-7],1.8,0xf3ba88);
 P([20,-3,24,-4,22,-1],0xb5a799);
 L([25,2,27,1],1.45,0x615651);
 P([29,-10,34,-9,37,-5,37,5,34,10,29,10,31,6,31,-6],
    across(-10,10,0xf5dfbf,0x7a7471,0x393b46,0x111219,0x514749));
 L([28,-10,31,-7,32,-2,31,6,29,10],1.3,0x343338);
 L([27,-10,30,-7,31,-2],1.34,0xe3e2d7);
 L([31,-10,35,-8,37,-5],1.98,0xfff3d2);
 L([-4,2,4,3],1.36,0x1f1c20);
 L([7,6,13,5],1.22,0x8c898a);
 // Dirty grip tape and the flared end stop.
 P([-36,-4,-12,-4.3,-12,4.3,-36,4],across(-4,4,0xc19668,0x73452e,0x362327,0x211517,0x6c5441));
 for(const x of [-30,-24,-18]){
   L([x+2,-3.55,x-2,3.6],1.75,0x190e0d);
   L([x,-3.5,x-2,0],1.18,0xd3ad7c);
 }
 P([-41,-6,-37,-8,-33,-6,-33,6,-37,8,-41,6],across(-8,8,0xf7dec3,0x70717a,0x302832,0x1c181f,0x96745d));
 L([-34,-6,-34,6],1.65,0x131018);
 L([-39,-6,-36,-7,-35,-4],1.69,0xffefdf);
 return finish();
}
const g=(x,y,u,v,...inks)=>grad(x,y,u,v,inks.map((ink,i)=>[i/(inks.length-1),ink]));
const paint={studio,g,colour,glassChain};
require('./hud-actions.cjs')(paint);
require('./shop-icons.cjs')(paint);
if(process.argv.includes('--actions-only'))process.exit(0);
const designs=require('../../Designs/Workshop.json').published;
const byId=new Map(designs.filter(d=>d.kind==='item').map(d=>[d.id,d.fields]));
// Only read the published colour of each chain. Editing names, moving
// rows or retiring an item must not break the other icons.
const stoneFor=id=>{
 const item=byId.get(id);
 if(!item || item.Category!=='Chain')return null;
 if(!/^#[0-9a-f]{6}$/i.test(item.Color))throw Error('Missing stone colour for item '+id);
 return parseInt(item.Color.slice(1),16);
};
const chains=require('./icon-chains.cjs')(paint,stoneFor);
const moreRobes=require('./icon-robes.cjs')(paint);
const abilities=require('./icon-abilities.cjs')(paint);
const attacks=require('./icon-attacks.cjs')(paint);
const storage=require('./icon-storage.cjs')(paint);
const cartridges=require('./icon-cartridges.cjs')(paint);
const tiles=[
 [1000,boxCutter()],
 [1001,kitchenKnife()],
 [1002,jackknife()],
 [1003,bootKnife()],
 [1004,wornDirk()],
 [1005,metalBat()],
 [1006,tatteredRobe()],
 [1007,threadbareRobe()],
 [1008,patchedGown()],
 [44,cash()],[45,jawbone()],
 [2,lumberAxe()],
 ...moreRobes,...chains,...abilities,...attacks,...cartridges,...storage.items,...storage.supplies
];
const {sockets,seals}=require('./icon-hud.cjs')(paint,new Map(tiles));
png(root+'Resources/HotW/Hud/Storage.png',4,2,sockets,side,side);
png(root+'Resources/HotW/Hud/LootSeals.png',3,1,seals,64,64);
for(const [id,pixels] of tiles)
 png(root+'Resources/HotW/ItemIcons/'+id+'.png',1,1,[pixels],side,side);
if(process.argv[2]){
 require('fs').mkdirSync(process.argv[2],{recursive:true});
 const columns=9;
 for(const [file,cols,set] of [['chains',9,chains],['robes',3,[...tiles.slice(6,9),...moreRobes]],['abilities',3,abilities],['attacks',3,attacks],['cartridges',2,cartridges],['storage',2,storage.items],['supplies',4,storage.supplies]]){
   if(set.length)png(process.argv[2]+'/'+file+'.png',cols,Math.ceil(set.length/cols),set.map(t=>t[1]),side,side);
 }
 png(process.argv[2]+'/all.png',columns,Math.ceil(tiles.length/columns),tiles.map(t=>t[1]),side,side);
}
