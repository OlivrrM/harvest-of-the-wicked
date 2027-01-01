// node HotW-Client/tools/particles.cjs. Four by four, top left first. No imported art.
// Match the clotted centres, wet ridges and dragged margins of West Wood/Interiors/wild.cjs.
const fs=require('fs'),z=require('zlib');
const {sin,cos,abs,min,max,hypot,floor,exp,atan2,PI}=Math;
const res=64, size=res*4, stride=size*4+1, bytes=Buffer.alloc(stride*size);
const clamp=a=>min(1,max(0,a)), glow=(d,w)=>exp(-d*d/(w*w)),smooth=t=>t*t*(3-2*t);
function hash(i,j){
 let n=Math.imul(i,374761393)+Math.imul(j,668265263);
 n=Math.imul(n^(n>>>13),1274126177);
 return ((n^(n>>>16))>>>0)/4294967296;
}
function noise(x,y){
 let i=floor(x),j=floor(y),u=smooth(x-i),v=smooth(y-j);
 return ((1-u)*hash(i,j)+u*hash(i+1,j))*(1-v)+((1-u)*hash(i,j+1)+u*hash(i+1,j+1))*v;
}
// Budget pixels by the sprite's size in tiles. Bake the larger pixel blocks into
// the sheet itself so rotation and zoom never change the sprite's pixel grid.
const pixels=[0,0,0,8,  8,8,8,32,  32,8,8,8,  16,16,32,32];
function tile(id,paint,sheet=bytes,grid=pixels[id]){
 const block=res/grid,samples=128/grid;
 for(let i=0;i<grid;i++)for(let j=0;j<grid;j++){
  // Integrate in premultiplied colour so transparent neighbours don't blacken thin jets.
  let sum=[0,0,0],alpha=0,peak=0;
  for(let u=0;u<samples;u++)for(let v=0;v<samples;v++){
   const ix=i*samples+u,iy=j*samples+v,x=(ix+.5)/64-1,y=(iy+.5)/64-1;
   if(max(abs(x),abs(y))>.965)continue;
   const c=paint(x,y,hash(ix+id*211,iy));
   if(!c)continue;
   const a=clamp(c[3]/255);
   alpha+=a;
   for(let k=0;k<3;k++)sum[k]+=a*min(255,c[k]);
   peak=max(peak,c[0]*a);
  }
  const coverage=alpha/(samples*samples);
  if(coverage<.045)continue;
  const rgba=sum.map(s=>s/alpha);
  if(sheet!==bytes||id<7){
   // Keep isolated wet highlights and hard, torn edges on the physical debris.
   rgba[0]+=(peak-rgba[0])*.29;
   for(let k=0;k<3;k++)rgba[k]=min(255,8*Math.round(rgba[k]/8));
   rgba.push(coverage>.42?250:coverage>.16?165:86);
  }else{
   const levels=8;
   rgba.push(255*Math.round(coverage*levels)/levels);
  }
  const ox=(id%4)*res+i*block,oy=floor(id/4)*res+j*block;
  for(let y=oy;y<oy+block;y++)for(let x=ox;x<ox+block;x++)
   for(let k=0;k<4;k++)sheet[stride*y+1+4*x+k]=Math.round(rgba[k]);
 }
}
// Ground-only 4x4 sheet. Three rows of death splatters and one row of
// small landing marks. Directions are in turns, with a separate spread for
// each fan. Use clustered jets and gaps instead of a filled radial silhouette.
const stains=Buffer.alloc(stride*size);
const fans=[
 [[0,.13,10],[.5,.07,4]],                          // two opposed sprays
 [[.02,.39,13]],                                   // broad fan
 [[.05,.09,6],[.38,.13,6],[.79,.07,4]],           // broken star
 [[0,1,17]],                                       // compact radial burst
 [[.13,.043,7],[.33,.061,5],[.66,.15,3]],         // fork
 [[0,.055,10],[.53,.24,5]],                       // long streak and backsplash
 [[0,.23,7],[.47,.24,8]],                         // two open wings
 [[.22,.12,4],[.49,.08,5],[.74,.074,4],[.96,.12,5]],
 [[.03,.05,4],[.2,.05,3],[.35,.055,4],[.64,.045,4]],
 [[.37,.54,12],[.89,.017,2]],                     // crescent
 [[0,.11,6],[.63,.14,6]],                         // bent spray
 [[.12,.68,18]]
];
for(let id=0;id<16;id++){
 const small=id>=12,seed=137*id+79;
 let seq=0;
 const roll=()=>hash(++seq,seed),shapes=[];
 function spot(x,y,rx,ry,a){
  shapes.push({x,y,rx,ry,c:cos(a),s:sin(a)});
 }
 // The impact point stays dense even when the rest of the spray is one-sided.
 if(small){
  // An individual drop leaves a small bead or a pair of beads with pinprick spray.
  spot(0,0,[.18,.31,.15,.22][id-12],.13,roll()*PI);
  if(id%2===0)spot(.34,-.17,.11,.09,0);
  for(let k=0;k<12;k++){
   const a=roll()*PI*2,d=.29+roll()*.56,r=.014+roll()*.043;
   spot(cos(a)*d,sin(a)*d,r*1.26,r,a);
  }
 }else spot(0,0,.168,.125,roll()*PI);
 for(let k=0;!small && k<6;k++){
  const a=roll()*2*PI,r=.08+.19*roll();
  spot(r*cos(a),r*sin(a),.068+roll()*.132,.046+roll()*.094,a+.65*roll());
 }
 for(const [dir,arc,count] of (fans[id]||[])){
  for(let k=0;k<count;k++){
   const a=(dir+arc*((k+roll())/count-.5))*PI*2;
   const dx=cos(a),dy=sin(a),len=.32+.52*roll(),offset=(roll()-.5)*.23;
   const width=.023+.061*roll(),start=.035+.19*roll();
   // Taper a broken trail towards a larger bead and smaller satellites.
   for(let j=0;j<5;j++){
    const t=j/5;
    if(j>1 && roll()<.33)continue;
    const d=start+(len-start)*t;
    const side=offset*(1-t)+.034*(roll()-.5);
    spot(dx*d-dy*side,dy*d+dx*side,.19*len,width*(1-.86*t),a);
   }
   const bead=.017+roll()*.046;
   spot(dx*len,dy*len,bead*(1+roll()),bead,a);
   for(let j=0;j<5;j++){
    const d=.23+roll()*.68,side=(roll()-.5)*.31;
    const r=.009+.038*roll()**3;
    spot(dx*d-dy*side,dy*d+dx*side,r*(1+roll()),r,a);
   }
  }
 }
 if(!small)for(let k=0;k<34;k++){
  const a=roll()*PI*2,d=.24+roll()*.68,r=.012+.021*roll()**2;
  spot(cos(a)*d,sin(a)*d,r*1.32,r,a);
 }
 // Rasterise only the bounds of each stroke at 2x before the pixel-art bake.
 const mask=new Float32Array(128*128).fill(2);
 for(const {x,y,rx,ry,c,s} of shapes){
  const h=max(rx,ry)*1.35;
  for(let j=max(0,floor((1+y-h)*64));j<min(128,(1+y+h)*64);j++)
   for(let i=max(0,floor((1+x-h)*64));i<min(128,(1+x+h)*64);i++){
    const dx=(i+.5)/64-1-x,dy=(j+.5)/64-1-y;
    mask[j*128+i]=min(mask[j*128+i],hypot((dx*c+dy*s)/rx,(dy*c-dx*s)/ry));
   }
 }
 tile(id,(x,y,r)=>{
  const u=x+id*3.2,v=y+id*5,flow=noise(u*9,v*9)-.5,grit=noise(u*27,v*31)-.5;
  const d=mask[floor((y+1)*64)*128+floor((x+1)*64)]+flow*.53+grit*.46+(r-.5)*.21;
  if(d>1)return;
  const ridge=noise(8*u+flow,55*v+grit*2),threads=noise(u*11,v*23);
  const wet=clamp((ridge-.73)*7)*clamp((d-.35)*3);
  const bright=(d>.5&&d<.93?1:.17)+flow*.45;
  return [32+bright*74+21*threads+158*wet+8*r,3+threads*5+97*wet,9+10*threads+74*wet,252-14*r];
 },stains,small?16:64);
}
// Long glistening drops, two types of exposed tissue and a ragged muscle strip.
tile(3,(x,y,n)=>{
 const flow=noise(x*8,y*12)-.5, grit=noise(22*x,25*y)-.5;
 const d=hypot((x-.11)/.69,(y+.055*sin(x*5)+.09*flow)/(.11+.081*x))+.29*flow+.27*grit;
 if(d<1){
  const glint=glow(y+.082+.052*flow,.035)*clamp(.52+flow+grit);
  return [50+113*(1-d)+131*glint+15*n,2+101*glint,11+17*n+76*glint,255];
 }
 if(hypot(x+.76,y-.19)<.076||hypot(x+.43,y+.25)<.047||hypot(x-.02,y-.28)<.029)return [126,6,16,234];
});
// Distinct torn lobes with a few wet patches. Each fold occludes the previous one.
function lobe(x,y,rx,ry,angle,tone){
 return [x,y,rx,ry,cos(angle),sin(angle),tone];
}
const cuts=[
 [lobe(-.46,.15,.41,.22,-.47,.48),lobe(.38,-.1,.41,.24,-.72,.6),lobe(.14,.18,.49,.32,-.48,.64),
  lobe(-.19,-.19,.42,.32,-.26,1),lobe(-.42,-.4,.2,.11,-.32,1.15)],
 [],
 [lobe(.51,.21,.34,.09,.51,.84),lobe(.22,-.03,.56,.21,.44,.67),lobe(-.35,-.07,.58,.14,-.39,.71),
  lobe(-.08,-.18,.34,.14,-.23,.98),lobe(-.5,.2,.29,.055,-.95,1.2)]
];
for(let i=0;i<=92;i++){
 const t=i/92, a=t*PI*3.4, dist=.62-.45*t;
 cuts[1].push(lobe(dist*cos(a),.83*dist*sin(a)+.08*sin(a*2),.12+.033*sin(3*a),.13,0,.83+.16*cos(a)));
}
for(let id=4;id<=6;id++)tile(id,(x,y,n)=>{
 const u=noise(x*5+id,y*7)-.5,v=noise(23*x,27*y)-.5;
 x+=.17*u+.067*v;y+=.23*(noise(x*7,y*5)-.5)+.074*v;
 let best=2,tint=0,ny=0;
 for(const [cx,cy,rx,ry,c,s,tone] of cuts[id-4]){
  const dx=x-cx,dy=y-cy;
  const d=hypot((dx*c+dy*s)/rx,(dy*c-dx*s)/ry);
  if(d<best){best=d;tint=tone;ny=dy/ry;}
 }
 if(best+.19*v>1)return;
 const light=clamp(.8-best*best*.74-.39*ny+.54*v+.39*u)*tint;
 const gloss=glow(ny+.45,.2)*clamp((v+u+.14)*3)*clamp((1-best)*4);
 return [32+light*163+12*n+132*gloss,2+light*32+127*gloss,10+14*n+light*18+95*gloss,255];
});
function billow(x,y){
 return (noise(4*x,4*y)+.54*noise(9*x,9*y)+.32*noise(18*x,18*y)+.17*noise(45*x,45*y))/2.03;
}
tile(7,(x,y,n)=>{
 const d=hypot(x,y),v=billow(x,y),a=atan2(y,x);
 const lash=glow(sin(a*10+d*.78),.13)*.39;
 return [121+87*v,4+10*n,13+21*v,211*clamp(.93-d+(v-.5)*1.5+lash)*clamp((.95-d)*5)];
});
tile(8,(x,y,n)=>{
 let r=hypot(x,y),a=billow(x,y),v=billow(x+a*.38,y+.14*a);
 return [192+68*v,175+72*v,164+78*v,255*clamp(.82-r*.9+(v-.5)*1.95)*clamp((.96-r)*4)];
});
tile(9,(x,y,n)=>{
 const d=abs(x+.34*y)*.99+abs(y-.32*x)*1.71+.23*(noise(x*8,y*8)-.5);
 const k=(y<-.14?213:y>.09?68:134)+35*n;
 if(d<.82)return [k,k*.86,k*.75,255];
});
tile(10,(x,y,n)=>{
 const d=abs(y+.04*sin(x*4));
 const k=clamp(1.1-abs(x)*1.25);
 return [255,226+29*k,162+86*k,(glow(d,.07*k+.01)*255+86*glow(d,.18)+31*glow(d,.32))*k];
});
tile(11,(x,y,n)=>{
 let d=abs(y+.24*sin(4*x)+.042*(n-.5)),k=clamp(1-abs(x)*1.14);
 return [255,239,223,(255*glow(d,.09)+131*glow(d-.16,.048)+80*glow(d,.3))*k];
});
tile(12,(x,y,n)=>{
 const r=hypot(x,y),a=atan2(y,x),ray=abs(sin(a*5+.7*r))**13;
 const d=r/(.24+ray*.54+.2*noise(13*x,13*y));
 return [255,180+75*glow(r,.25),95+145*glow(r,.19),255*clamp(1-d*d)+65*glow(r,.4)];
});
tile(13,(x,y,n)=>{
 const r=hypot(x,y),v=billow(x,y),d=r-.4-.15*(v-.5);
 return [255,248,223,247*glow(d,.065)+215*glow(r,.24)+119*glow(r,.61)*v+100*glow(d-.21,.025)*v];
});
tile(14,(x,y,n)=>{
 const r=hypot(x,y),k=noise(x*7,y*6),d=r-.78+.034*(k-.5);
 return [211,227,255,(230*glow(d,.019)+117*glow(d+.13,.015)+94*glow(d-.048,.032))*(.16+.97*k)];
});
tile(15,(x,y,n)=>{
 const v=billow(x,y),bend=x+.22*sin(6*y+3*v);
 const d=hypot(bend/(.44+.19*y),y/.94)+(v-.5)*1.13;
 return [255,110+141*clamp(1-d),38+144*clamp(1-d),255*clamp((1-d)*2.1)*clamp((.96-abs(y))*6)];
});
// Charged projectiles are about 2.7 times the diameter of bolts. Four 64px
// cores sit above two 128x64 wakes, all point filtered. Monochrome emission
// lets the renderer retain each caster's colour.
const orbWidth=256, orbHeight=128, orbStride=orbWidth*4+1;
const orb=Buffer.alloc(orbHeight*orbStride);
function light(x,y,power,heat){
 const o=orbStride*y+1+4*x;
 orb[o]=255;orb[o+1]=Math.round(178+77*heat);orb[o+2]=Math.round(153+102*heat);
 orb[o+3]=Math.round(clamp(power)*15)*17;
}
for(let f=0;f<4;f++)for(let i=0;i<64;i++)for(let j=0;j<64;j++){
 const x=(i-31.5)/32,y=(j-31.5)/32,r=hypot(x,y),a=atan2(y,x),phase=f*PI*.5;
 const grit=noise(x*22,y*22), drift=noise(6*x+.42*cos(phase),6*y+.42*sin(phase))-.5;
 const d=r+.083*drift+.019*(grit-.5)+.017*sin(a*5+phase);
 // A dense incandescent knot, a darker moat and broken arcs around the rim.
 const core=1.35*glow(d,.217)+.42*glow(d-.22,.061);
 const ring=glow(d-.395,.027)*(.64+.35*sin(3*a-phase));
 let power=core+ring+.15*glow(d-.39,.1);
 for(let k=0;k<3;k++){
  const t=(a+PI*3+k*2*PI/3-phase/3)%(PI*2);
  const arc=.27+.098*t+.045*sin(3*a-phase)+.037*drift;
  power+=glow(d-arc,.042-.012*clamp(t))*(.85+.38*grit)*clamp(2.54-t)*clamp(t*4);
 }
 const ash=(hash(i,j)>.944?1:0)*glow(d-.61,.134)*(.21+grit*.69);
 light(f*64+i,j,(power+ash)*clamp((.96-r)*6),clamp(1.2-r*1.43));
}
for(let f=0;f<2;f++)for(let i=0;i<128;i++)for(let j=0;j<64;j++){
 const t=(i+.5)/128,y=(j-31.5)/32, phase=f*PI;
 const grain=noise(26*t,15*y),turbulence=noise(10*t,5*y)-.5;
 const w=y+.071*turbulence+.019*(grain-.5);
 let power=0;
 for(let k=0;k<3;k++){
  const sign=k===0?-1:1;
  const bend=sin(8.3*t+k*1.56+phase);
  const path=sign*(k===2?.08:.39)+(.25-.13*t)*bend+.054*cos(17*t+k);
  const delta=w-path;
  const width=.011+t*t*.057;
  const spark=.45+.46*grain+.33*sin(t*19+phase+2*k);
  const taper=smooth(clamp((t-.11*k)*1.43))*clamp((1-t)*4);
  power+=taper*(glow(delta,width)*spark+.23*glow(delta,width*2.9)
     +glow(delta+.11*bend,.019)*.49*grain);
 }
 power+=.29*glow(w,.16+.26*t)*t*(.4+grain);
 if(hash(i+f,j)>.974)power+=.53*glow(w,.52)*sin(t*PI);
 light(i+128*f,j+64,power*clamp((1-t)*14)*clamp((.94-abs(y))*6),clamp(t));
}
function word(n){const b=Buffer.alloc(4);b.writeUInt32BE(n>>>0);return b;}
function chunk(key,b){
 const data=Buffer.concat([Buffer.from(key),b]);let crc=-1;
 for(const v of data){crc^=v;for(let j=0;j<8;j++)crc=(crc>>>1)^((crc&1)?0xedb88320:0);}
 return Buffer.concat([word(b.length),data,word(~crc)]);
}
function save(name,width,height,scanlines){
 fs.writeFileSync(__dirname+'/../Assets/HotW/Resources/HotW/Effects/'+name+'.png',Buffer.concat([
  Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',Buffer.concat([word(width),word(height),Buffer.from([8,6,0,0,0])])),
  chunk('IDAT',z.deflateSync(scanlines)),chunk('IEND',Buffer.alloc(0))]));
}
save('particles',size,size,bytes);
save('splatter',size,size,stains);
save('orb',orbWidth,orbHeight,orb);
