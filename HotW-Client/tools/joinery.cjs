// West Wood sawmill kit. Run from the repository root. Coordinates in tiles, Y up.
const fs=require('fs'),{png,root,clamp}=require('./creature-render.cjs');
const {PI,cos,sin,floor,hypot,abs,max,min}=Math;
const dir=root+'Art/World/WestWood/Joinery/';
fs.mkdirSync(dir,{recursive:true});
let seed=147;
function rand(){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296;}
function raster(path,w,h,sample){
 let data=Buffer.alloc(w*h*4);
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){
   const p=sample(x,y);
   if(p)for(let i=0;i<4;i++)data[(y*w+x)*4+i]=Math.round(255*clamp((p[i]??255)/255));
 }
 png(path,1,1,[data],w,h);
}
const tone=(base,v)=>base.map(c=>c*v);
// Eight strips. Nails, knots, flaking paint and blade teeth live in the texture.
function grain(x,y,i){
 let r=rand()-.5;
 if(i===7){
    let a=Math.atan2(y-15.5,x-15.5),d=hypot(x-15.5,y-15.5);
    if(d>14.5+1.2*sin(24*a))return;
    return tone(d<2?[49,38,32]:[222,211,186],.87+.14*r+.14*sin(d*3)+.18*cos(a*4)+(d>13?.39:0));
 }
 if(i===6){
    let d=hypot(x-14,y-16);
    return tone([134,100,71],.89+.2*r+.24*cos(d*1.85+sin(y*.54))-(d>13?.42:0));
 }
 const knot=hypot((x-19-i*5)*.42,(y-8-i*2)*1.15);
 const v=y+1.2*sin(x*.09+i)+.3*sin(x*.39)+2.4*cos(knot*.42)*max(0,1-knot*.08);
 const scratch=sin(v*3.4+x*.018)+.4*sin(v*7.13);
 const nail=(x===6||x===57)&&(y===6||y===24);
 let base=[[74,60,51],[91,77,64],[69,55,48],[84,75,68],[70,60,53],[68,49,39]][i];
 if(i===4)base=sin(.33*x+v*.16)+r>.8?[130,61,35]:[91,83,78];
 if(nail)return [34,25,22];
 if(i===3&&r+sin(x*.22+v*.85)>.7)base=[77,56,46];
 return tone(base,(.93+r*.26+sin(x*.17+i)*.055+scratch*.11-(knot<2?.4:0))*(y===0?1.3:y>29?.68:1)*(scratch< -1.15?.57:1));
}
// Packed 64 px/tile siding. An uneven arris throws a cast shadow down the
// next board. The lower boards wick up damp, with a continuous timber sill.
const fract=x=>x-floor(x), hash=n=>fract(sin(n*139.74+4.193)*14135.1);
function siding(x,y,key,wide=false){
 const X=x+(key*37), w=wide?14:10.7;
 const seam=k=>k*w+2*hash(k+51)+.7*sin(.073*y+k)+.32*sin(y*.22+k);
 let id=floor(X/w);if(X<seam(id))id--;else if(X>=seam(id+1))id++;
 const dx=X-seam(id),width=seam(id+1)-seam(id), a=hash(id+2), b=hash(id+79), n=rand()-.5;
 const dy=y-10-41*b, dd=hypot(dx-width*.52,dy*.48);
 const f=dx+.59*sin(y*.087+id)+.15*sin(y*.6)+1.3*cos(dd)*max(0,1-dd*.15);
 const wash=sin(.73*f+id)+.4*sin(.48*f+y*.094)+.21*n;
 let wood=tone(a<.39?[69,59,54]:a<.79?[87,77,69]:[100,93,85],.86+.18*b);
 if(wash>.72)wood=[100,94,89];
 let v=.98+.14*sin(f*3.5)+.09*cos(f*7.9)+.28*n;
 if(dd<2&&a>.38)v*=dd<1?.38:1.27;
 if(abs(f-3)<.49&&y>14+34*b)v*=.45;
 if(dx<1)v*=.25;else if(dx<1.95)v*=1.41;else if(dx>width-1.65)v*=.61;
 for(let row of [6,49]){
   if(abs(dx-width*.42)<.64&&y>=row&&y<row+1+7*a){
     if(y===row)return [22,17,18];
     v*=.84;wood=[79,51,40];
   }
 }
 if(y<4||y>=56){
    const q=y<4?y:y-56;
    return tone([64,48,41],(q===0?1.48:q===1?.79:q===3?.49:.88)+n*.38+.12*sin(X*.19+q*31));
 }
 return tone(wood,v*min(1,.51+.12*(y-4))*(1-.42*clamp((y-37+n*7+wash*4)/18)));
}
function stack(x,y){
 let row=floor(y/10.67),t=y-row*10.67;
 return tone([73,57,46],(t<1?.36:t<2.3?1.51:t>9?.55:1)*(.86+.3*hash(row)+.13*sin(t*2+x*.11)+.38*(rand()-.5)));
}
// Painted straps and latch keep the door readable at the same density as the
// wall. The narrow band on the top and front retains the builder's faction.
function gate(x,y){
 let d=min(x,63-x), grain=d<6||y<7;
 let base=siding(x,y,17);
 if(grain)base=tone([57,45,39],.89+.14*sin((y<7?y:x)*2.85)+.2*rand());
 if(d==6||y==7)return [20,15,15];
 if(y<7)return tone([132,117,103],y==0?1.35:y>4?.49:.92+.18*rand());
 if(d>6&&(abs(y-16)<3||abs(y-49)<3)){
   if(x%14==10)return [26,20,18];
   return tone([82,64,54],.78+.26*rand()+(y==14||y==47?.69:0));
 }
 if(hypot(x-49,y-33)<3.7)return tone([170,133,88],y<32?1.31:y<35?.89:.29);
 if(abs(x-49)<3&&abs(y-33)<6)return [26,20,21];
 return base;
}
function shelf(x,y){
 // Cutout bone shapes on a rubbed pine ledge. Leave the actual wallpaper visible.
 if(y>=22){
   if(y>=30)return [29,17,15];
   if(y===22||y===24)return tone([171,121,72],.91+.12*sin(x*.35));
   if((x===4||x===58)&&y===26)return [39,25,21];
   return tone([106,68,43],1+.21*sin(x*.31+y*5)+.11*cos(x*1.4+y*2));
 }
 for(const left of [5,35]){
   let u=x-left,v=y;
   if(left===35){u=24-u;v-=2;}
   if(u<0||u>24)continue;
   let edge=v-(15+.014*(u-12)**2), noise=.96+.07*sin(49*x+17*y);
   // Sloped ramus, shallow marrow pit and a long uneven row of molars.
   if(u<8 && v>=3+u*.94 && edge<1 && u>=abs(v-11)*.26)
     return tone([235,207,160],noise*(v<5+u*.94?1.23:u>4&&v<13?.54:.92));
   if(u>=8 && u<24 && u%3!==1 && edge<0 && edge>-(u===21||u===20?8:4+u%4))
     return edge< -3?[255,247,222]:[197,159,114];
   if(edge>=-1.5&&edge<3.6)return tone([233,205,164],noise*(edge<.4?1.17:edge<2?.86:.58));
   if(edge>=3.6&&edge<=4.7)return [60,36,24];
 }
 return null;
}
function yard(x,y){
 if(x>=192&&y>=64&&y<96)return shelf(x-192,y-64);
 if(x>=128&&x<192&&y>=64&&y<128)return gate(x-128,y-64);
 // Quiet lengthwise grain on thin caps. Never squeeze a whole face onto an edge.
 if(y>=96&&y<108&&x>=32&&x<64)
   return tone([58,47,42],.93+.09*sin(y*2.4+x*.08)+.19*(rand()-.5));
 if(y<128&&x<128)return grain(x%64,y%32,floor(y/32)*2+floor(x/64));
 if(y<128)return siding(x%32,y%64,floor((x-128)/32)+4*floor(y/64));
 if(x<128)return y<192?stack(x,y-128):siding(x, y-192,13,true);
 let u=x-128,v=y-128;
 let rgb=siding(u,floor(v/2),12,true);
 // Faded fascia, its steel saw and the shadows of the old cross timbers
 // are a single painted surface, including the gaps between the teeth.
 if(abs(v-23)<5||abs(v-88+.16*u)<5)rgb=stack(u,(v+floor(v>50?.16*u:0)+3)%10);
 let a=Math.atan2(v-45,u-64),d=hypot(v-45,u-64);
 if(d<26+1.7*sin(a*24)){
    if(d<4)return [37,28,25];
    return tone([173,160,138],.79+.16*sin(a*4)+.09*sin(d*3)+.21*rand()+(d>23?.35:0));
 }
 if(hypot(v-48,u-66)<28)rgb=tone(rgb,.44);
 return rgb;
}
raster(dir+'yard.png',256,256,yard);
if(process.argv.includes('--shelf-only'))process.exit(0);
raster(dir+'yard_mask.png',256,256,(x,y)=>[x>=128&&x<192&&y>=64&&y<70?168:0,0,0,255]);
let obj,n;
function begin(key){obj='o yard_'+key+'\n';n=0}
function end(key){fs.writeFileSync(dir+'yard_'+key+'.obj',obj)}
function face(points,i,rect){
 const [x0,y0,w,h]=rect||[i%2*64,floor(i/2)*32,i>=6?32:64,32];
 let uv=[[0,0],[1,0],[1,1],[0,1]];
 points.forEach(([x,y,z],k)=>{
   let [u,v]=uv[k];
   obj+='v '+[-x,y,z].map(a=>a.toFixed(5)).join(' ')+'\nvt '+[(x0+.5+u*(w-1))/256,1-(y0+.5+v*(h-1))/256].join(' ')+'\n';
 });
 // Mirror X into Wavefront coordinates.
 for(let k=2;k<points.length;k++)obj+='f '+[1,k+1,k].map(j=>(n+j)+'/'+(n+j)).join(' ')+'\n';
 n+=points.length;
}
function board(x,y,z,w,h,d,i,lean=0,yaw=0){
 const pts=[];
 for(let j=0;j<8;j++){
   let a=(j&1?.5:-.5)*w,b=(j&2?.5:-.5)*h,c=(j&4?.5:-.5)*d;
   let u=a*cos(lean)-b*sin(lean);
   pts.push([x+u*cos(yaw)+c*sin(yaw),y+b*cos(lean)+a*sin(lean),z+c*cos(yaw)-u*sin(yaw)]);
 }
 [[0,2,3,1],[4,5,7,6],[0,1,5,4],[2,6,7,3],[0,4,6,2],[1,3,7,5]].forEach((seq,k)=>{
   let p=seq.map(j=>pts[j]);if((k===0)!=(h>w)&&k<2)p.push(p.shift());
   face(p,k>3&&w>h&&i!==4?6:i)
 });
}
function log(x,y,z,w,r,angle){
 function p(j,k){
   let a=j*w*.5,b=cos(k*PI/3)*r;
   return [x+a*cos(angle)+b*sin(angle),y+sin(k*PI/3)*r,z+b*cos(angle)-a*sin(angle)];
 }
 for(let k=0;k<6;k++)face([p(-1,k),p(1,k),p(1,k+1),p(-1,k+1)],5);
 for(let j of [-1,1])for(let k of [0,3])face([0,1,2,3].map(l=>p(j,k-j*l)),6);
}
// Only model changes to the outer contour. Paint all joinery onto the panels.
// Each box has 12 triangles regardless of the number of boards.
function panel(x,y,z,w,h,d,front,back=front,cap=[32,96,32,10],lean=0){
 let p=Array.from({length:8},(_,j)=>{
   const a=w*(j&1?.5:-.5),b=h*(j&2?.5:-.5);
   return [x+a*cos(lean)-b*sin(lean),y+a*sin(lean)+b*cos(lean),z+(j&4?.5:-.5)*d];
 });
 for(let [seq,uv] of [[[2,3,1,0],front],[[7,6,4,5],back],[[0,1,5,4],cap],[[6,7,3,2],cap],[[6,2,0,4],front],[[3,7,5,1],back]]){
   face(seq.map(i=>p[i]),0,uv);
 }
}
const stackUV=[0,128,128,64],sides=i=>[128+i%4*32,floor(i/4)*64,32,64];
begin('drop');
log(.02,.115,.15,.88,.135,-.28);log(-.02,.12,-.12,.73,.14,-.14);
log(.13,.311,.02,.75,.115,.22);
end('drop');
begin('jaws');
panel(0,0,0,1.1,.074,.22,[192,86,64,10]);
face([[-.55,.29,-.03],[.55,.29,-.03],[.55,.02,-.03],[-.55,.02,-.03]],0,[192,64,64,22]);
end('jaws');
begin('gate');
panel(0,.52,0,1,1.04,.16,[128,64,64,64],[128,64,64,64],[128,64,64,6]);
end('gate');
begin('post');
panel(0,.524,0,.122,1.048,.165,[128,0,11,64],[160,0,11,64]);
end('post');
for(let j=0;j<2;j++){
 const key=j?'patch':'rail';begin(key);
 panel(.277,.515,0,.446,1.03,.118,sides(j),sides(j+2));
 end(key);
}
begin('stock');
panel(0,.445,0,.91,.89,.64,stackUV);
for(let i=0;i<3;i++)log(.03,.97,-.21+.22*i,.81,.113,.03);
end('stock');
begin('wood');
panel(0,.32,0,1.55,.64,.57,stackUV);
panel(-.09,1.08,.125,.71,1.55,.105,[0,192,60,64],[60,192,60,64],undefined,-.18);
board(.33,.93,.04,.16,1.64,.09,2,-.29);
end('wood');
begin('sign');
panel(0,1.02,0,2.08,2.04,.098,[128,128,128,128],[0,192,128,64]);
panel(-.18,.27,-.213,1.23,.54,.37,stackUV);
end('sign');
begin('offcuts');
panel(0,.16,.08,.85,.32,.51,[0,128,106,32]);
end('offcuts');
begin('mill');
for(let i of [-1,1])for(let j of [-1,1])board(.41*i,.32,j*.231,.108,.64,.135,2,.036*i);
board(0,.32,0,.89,.32,.425,4);
board(0,.636,0,1.24,.20,.76,4);
board(-.36,.79,-.071,.63,.097,.19,1,0,.055);
for(let j of [-1,1]){
 let p=[[.5,1.28],[.5,.47],[-.31,.47],[-.31,1.28]].map(([x,y])=>[x,y,j*.016]);
 face(j<0?p:p.reverse(),7);
}
end('mill');

// End grain and split planks for the two inventory sizes and the harvest medallion.
function timber(x,y,boards){
 const a=(x-16)*.82-(y-16)*.57,b=(x-16)*.57+(y-16)*.82;
 let pixel=tone([36,25,25],1.18-.035*hypot(a,b)+rand()*.2);
 for(let [u,v] of [[2,-5],[-1,5],[-3,0]]){
   let l=a-u+9,t=b-v,r=hypot(l*1.34,t);
   if(boards){
     if(l< -2||l>22||t< -3.35||t>3.5)continue;
     let side=t>1.4;
     pixel=l<0?tone([178,137,95],.84+rand()*.3):tone([111,86,65],(side?.49:1)+sin(t*5+.4*sin(l*.8))*.19+rand()*.19);
     if(t< -2.48)pixel=[197,159,114];
     if(t>2.44||l>21||l< -1.4)pixel=[32,17,14];
     if(abs(t+.3)<.68&&abs(l-3)<.63)pixel=[50,32,20];
   }else{
     if(r>4.3&&(l<0||abs(t)>4||l>20))continue;
     pixel=r<3.6?tone([210,150,94],1.09+.15*cos(r*5)+rand()*.12-t*.1):tone([112,73,48],(r<4.65?.45:1.03)+.28*cos(t*2.8+.7*sin(l*.5))+rand()*.29-t*.12);
     if(t< -3.12)pixel=[210,162,110];
     if(t>3.34||l>19.5)pixel=[31,17,14];
   }
 }
 return pixel;
}
// Plank (41) is painted by shop-icons.cjs.
for(let b=0;b<1;b++)raster(root+'Resources/HotW/ItemIcons/'+(40+b)+'.png',32,32,(x,y)=>timber(x,y,b));
const hud=root+'Resources/HotW/Hud/';
raster(hud+'WoodSeal.png',64,64,(x,y)=>{
 let r=hypot(x-31.5,y-31.5),k=(64-x-y)*.011;
 if(r>31.5)return;
 if(r>29.8||r>25.3&&r<27.5)return [20,12,12];
 if(r>25.3)return tone([171,126,79],.86+.27*sin(r*2.7)+k+rand()*.22);
 return timber(x*.5,y*.5,false);
});
// Two cuts with a broken bark lip and a warm edge of exposed wood.
raster(hud+'Knot.png',32,32,(x,y)=>{
 const u=x-15.5,v=y-15.5,r=hypot(u,v);
 const d=min(abs(v+.94*u+.5*sin(u*.55)),abs(v-1.07*u+.7*cos(v)));
 const noise=sin(x*7+y*43)*cos(y*81), tips=r+1.2*noise;
 const taper=1-(r/16)**2;
 if(tips>16)return;
 if(d<2.65*taper+.74){
   let lit=d<.92*taper+.38 || abs(v+.94*u)<.86;
   return tone(lit?[246,210,142]:[188,123,59],(.89+.1*noise+.1*taper));
 }
 if(d<4.5*taper+1.25 && r<15)return [40,19,12,218];
 if(abs(r-10.5)<.77 && abs(u*v)<35)return [189,133,66,69];
 return [39,21,15,max(0,(13-r)*9)];
});

// Periodic noise for drifting ground mist. Two independent densities in RG.
function clouds(){
 const samples=new Float32Array(256*256);
 for(let n=4;n<=64;n*=2){
   const grid=Array.from({length:n*n},rand),at=(x,y)=>grid[(y%n)*n+x%n],fade=t=>t*t*(3-2*t);
   for(let j=0;j<256;j++)for(let i=0;i<256;i++){
     const x=i*n/256,y=j*n/256,u=floor(x),v=floor(y),k=fade(x-u),l=fade(y-v);
     const line=t=>at(u,t)*(1-k)+at(u+1,t)*k;
     samples[j*256+i]+=(line(v)*(1-l)+line(v+1)*l-.5)*Math.pow(4/n,.78);
   }
 }
 return samples;
}
const bank=clouds(),haze=clouds();
raster(root+'Resources/HotW/Mist.bytes',256,256,(x,y)=>[128+bank[y*256+x]*184,128+haze[y*256+x]*184,0]);
