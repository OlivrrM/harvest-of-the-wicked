// node HotW-Client/tools/combat.cjs. RGBA atlas for EffectBatch, no external dependencies.
// Combat atlas, 4 x 2 cells. Top: throw, pulse, volley, spit.
// Bottom: lunge/tracer/blade, travelling ring, shove, unused.
const fs = require('fs'), z = require('zlib');
const {abs, exp, min, max, hypot, sin, atan2, floor} = Math;
const N = 512;
let row = 8*N + 1, pixels = Buffer.alloc(row*N);
const sat = x => min(1,max(0,x));
const line = (d,w) => exp(-(d*d)/(w*w));
const fade = t => t*t*(3-2*t);
function hash(x,y) {
  let h = Math.imul(x,374761393)+Math.imul(y,668265263);
  h = Math.imul(h^(h>>>13),1274126177);
  return ((h^(h>>>16))>>>0)/4294967296;
}
function noise(x,y) {
  const i=floor(x), j=floor(y), u=fade(x-i), v=fade(y-j);
  return (hash(i,j)*(1-u)+hash(i+1,j)*u)*(1-v)+(hash(i,j+1)*(1-u)+hash(i+1,j+1)*u)*v;
}
function tile(x0,y0,h,paint) {
  for(let y=0;y<h;y++) for(let x=0;x<256;x++) {
    const rgba=paint((x+.5)/256,(y+.5)/h);
    for(let k=0;k<4;k++) pixels[row*(y+y0)+1+4*(x+x0)+k]=Math.round(255*sat(rgba[k]/255));
  }
}
// Special warnings have a narrow highlight between saturated crimson and a dark keyline.
// Noise is baked in place so no speckle swims as the camera moves.
function rust(d,x,y,along,scale=1) {
  const salt=hash(floor(x),floor(y));
  const cloud=.52*noise(x/19,y/19)+.31*noise(x/5,y/5)+.17*salt;
  const scrape=noise(along*.065,d*81);
  const hot=line(d,.021*scale);
  const seam=line(d,.010*scale);
  const rim=line(d-.012,.054*scale);
  const edge=line(d+.031*scale,.031*scale);
  const chip=line(d-.065*scale,.006*scale)*sat((scrape-.37)*3);
  const fleck=salt>.964 && scrape>.54 ? 1 : 0;
  const wash=exp(-max(0,d)*5.8);
  const grit=sat(.26+1.42*cloud);
  const outside=sat(-d*55);
  const hue=(1-outside*.91);
  // Preserve contrast at distance without washing out the wider red band.
  const light=hot*(.85+.15*scrape)+chip*.64+fleck*.47;
  return [10+hue*(77+cloud*82+rim*135)+light*183,
          1+hue*(2+cloud*4)+light*49+seam*76,
          5+hue*(8+cloud*6)+light*50+seam*57,
          (d>=0 ? (12+72*wash)*grit+fleck*65*wash : 0) +
             185*edge+135*rim+154*hot+chip*114];
}
// Cut the motifs into the inside lip only. They never extend the damage area.
function score(ink,mark,d,x,y) {
  const lit=sat(mark)*sat(d*45)*(.86+.14*noise(x*52,y*52));
  ink[0]+=(255-ink[0])*lit;
  ink[1]+=(95-ink[1])*lit;
  ink[2]+=(86-ink[2])*lit;
  ink[3]+=(255-ink[3])*lit;
  return ink;
}
function carving(kind,a,d) {
  const count={shove:8,pulse:18,spit:7,volley:3,throw:6}[kind];
  const phase=a*count/(2*Math.PI)+.5, i=floor(phase), t=phase-i-.5;
  const rnd=hash((i+count)%count,8);
  if(kind==='shove'){
    // Paired shock fronts, bowed out from the attacker.
    const arc=d-.084-t*t*.64;
    return (line(arc,.019)+.82*line(arc-.068,.013))*sat(4-11*abs(t));
  }
  if(kind==='pulse'){
    // Broken standing wave on the two facing edges of the annulus.
    const wave=.044+.044*(1-abs(t)*2);
    return (line(d-wave,.009)+.52*line(d-wave-.028,.006))*sat(6-14*abs(t));
  }
  if(kind==='spit'){
    // Uneven beads of fluid and fine threads joining them to the rim.
    const reach=.112+.14*rnd, bulb=.055+.034*rnd;
    const drop=hypot(t*.82,d-reach);
    return line(drop-bulb,.025)+.5*line(drop,bulb)+line(t,.038)*sat((reach-d)*27)
      +.86*line(hypot(t-.2,d-.092),.048);
  }
  if(kind==='volley'){
    // Clusters of three splinters repeat on each of the three landing marks.
    const k=Math.round(t/.088);
    if(abs(k)>1)return 0;
    const len=k===0?.235:.154;
    return line(t-k*.088+d*.22,.016)*sat((len-d)*24);
  }
  // A single heavy impact fractures the rim in uneven, branching cracks.
  const crack=t-.09*abs(1-d*11)+.03;
  return line(crack,.017)*sat((.18+.12*rnd-d)*14)
    +.82*line(t+.65*d-.03,.012)*sat((d-.06)*34)*sat((.21-d)*22);
}
for(const [kind,col,bank] of [['throw',0,0],['pulse',1,0],['volley',2,0],['spit',3,0],['shove',2,1]]) {
  tile(col*256,bank*256,256,(u,v)=>{
    const x=(u-.5)*2.24,y=(v-.5)*2.24,r=hypot(x,y),a=atan2(y,x);
    const pulse=kind==='pulse',d=pulse?min(1-r,r-1.55/3.75):1-r;
    const ink=rust(d,u*256,v*256,a*102,pulse?.8:1.24);
    if(pulse && r<1.55/3.75-.032) ink[3]=0;
    if(d>0 && d<.37)score(ink,carving(kind,a,d),d,u,v);
    return ink;
  });
}
tile(256,256,256,(u,v)=>{
  const x=(u-.5)*2.24,y=(v-.5)*2.24,d=1-hypot(x,y),rough=noise(x*15,y*15);
  return [255,211+rough*44,156+rough*96,(176*line(d,.012)+61*line(d-.023,.048)+50*line(d-.076,.009))*(.43+.73*rough)];
});
tile(0,256,128,(u,v)=>{
  // The last eighth forms a tapered cap beyond the centre of the last hit circle.
  // EffectBatch splits the strip at u=.875 to keep that point independent of lane length.
  const across=abs(v-.5)*2.24;
  const d=min(1-across,(u-.02)*12,(.98-u-.105*across)*6);
  const ink=rust(d,u*256,v*51,u*512,2.8);
  // Paired swept streaks along both rails point towards the moving tip.
  if(u>.065 && u<.85 && d>0) {
    const k=(u+.135*d)*4.5, trail=k-floor(k);
    const flare=line(trail-.41,.066)+.92*line(trail-.56,.047);
    score(ink,flare*sat((.52-d)*5)*sat((d-.025)*17),d,u,v);
  }
  ink[3]*=sat(min(u,1-u)*72);
  return ink;
});
tile(0,384,64,(u,v)=>{
  const t=abs(v-.5)*2;
  return [255,153+94*u,87+107*u,235*u*(line(t,.21)+.33*line(t,.58))];
});
tile(0,448,64,(u,v)=>{
  const d=v-.11, streak=noise(u*7,v*74), grit=hash(floor(u*256),floor(v*64));
  const edge=line(d,.046);
  const threads=line(d-.21,.023)+.68*line(d-.47,.018);
  const a=190*edge+125*threads*streak+136*line(d,.36)*(.34+streak*.47+grit*.19);
  return [255,208+edge*47,167+edge*88,a*sat(u*2)*(.3+.7*u)];
});
function int(n) {const b=Buffer.alloc(4); b.writeUInt32BE(n>>>0); return b;}
function chunk(tag,bytes) {
  const data=Buffer.concat([Buffer.from(tag),bytes]);
  let crc=-1;
  for(const v of data){crc^=v; for(let j=0;j<8;j++)crc=(crc>>>1)^((crc&1)?0xedb88320:0);}
  return Buffer.concat([int(bytes.length),data,int(~crc)]);
}
function save(name,w,h,data){
  fs.writeFileSync(__dirname+'/../Assets/HotW/Resources/HotW/Effects/'+name+'.png',Buffer.concat([
    Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',Buffer.concat([int(w),int(h),Buffer.from([8,6,0,0,0])])),
    chunk('IDAT',z.deflateSync(data)),chunk('IEND',Buffer.alloc(0))]));
}
save('combat',2*N,N,pixels);

// Close combat uses a notched orange edge. Special warnings use scarlet.
// Keep the fixed edge continuous even where the teeth or cuts break the inner bevel.
row = 4*N+1;
pixels = Buffer.alloc(row*N);
function steel(d,u,v,cut,scale=1){
  const grain=hash(floor(u*256),floor(v*256)), tarnish=noise(23*u,19*v);
  const streak=noise(u*41+v*12,d*96);
  const bevel=line(d-.012*scale,.026*scale);
  const hair=line(d-.063*scale,.006*scale)*sat((streak-.31)*2);
  const under=line(d+.016*scale,.039*scale);
  const wash=exp(-max(0,d)*4/scale), chip=line(d,.008*scale)*grain;
  const metal=sat(bevel*(.72+tarnish*.29)+chip*.65+cut+hair*.6);
  const light=metal*(.84+.21*grain+.13*streak);
  const a=(d>0?(36+56*wash)*(tarnish*.48+.53+grain*.26):0)+under*180+metal*164;
  // A dark keyline holds the silhouette against the red woodland floor.
  const hue=d>0?1:0, glint=light*light;
  return [22+126*hue+244*light,8+18*hue+109*glint,12-4*hue+27*glint,a];
}
for(let strip=0;strip<2;strip++){
  tile(256*strip,0,256,(u,v)=>{
    const r=1.12-v*1.24,x=(2*u-1)*1.12;
    const side=(1-abs(x))*(strip ? .22 : r*.87);
    const d=min(1-r,side,r);
    // Unequal inward slash marks cut from the rim.
    const edge=strip?side:1-r,along=strip?r:x*.5+.5;
    const k=(along+edge*.24)*(strip?5:9),n=floor(k),span=.065+.123*hash(n,3);
    const cut=sat((1-edge/span-abs(k-n-.5)*5)*3)*sat(d*85)*sat((1-r)*75)*sat(side*90);
    const c=steel(d,u,v,cut);
    c[3]*=strip?sat((1-abs(2*u-1))*24):sat(r*6);
    return c;
  });
}
// Opposing sets of broken enamel teeth, with a wet dark root.
tile(0,256,256,(u,v)=>{
  const x=(2*u-1)*1.12,y=(2*v-1)*1.12,r=hypot(x,y),d=1-r;
  const k=atan2(x,abs(y))*4.1+.5,n=floor(k);
  const length=.19+.15*hash(n,Math.sign(y));
  const f=abs(k-n-.5+d*.39);
  const fang=sat((1-d/length-f*2.58)*6)*sat(d*38)*sat((abs(y)-.22)*6);
  const c=steel(d,u,v,fang,1.68);
  c[0]+=line(d-.14,.09)*sat(.93-fang)*44;
  return c;
});
// A thin serrated glint closes inward as contact approaches.
tile(256,256,256,(u,v)=>{
  const x=2*u-1, h=noise(u*42,v*24);
  const d=1-(1.12-v*1.24),end=sat((1-abs(x)*1.12)*8);
  const s=(line(d,.026)*220+line(d+.03,.08)*82+line(d+.124,.008)*51);
  return [248+7*h,95+72*h,28+32*h,s*(.59+.57*h)*end];
});
save('melee_tell',N,N,pixels);

// Wild melee. One striated claw mark above a curved row of teeth. Mirror the
// teeth vertically at runtime so both halves close on the same contact point.
const wild=Buffer.alloc((256*4+1)*128);
for(let j=0;j<128;j++) for(let i=0;i<256;i++){
  const u=(i+.5)/256, v=(j%64+.5)/64, n=noise(i/11,j/5), grain=hash(i,j);
  let rgba;
  if(j<64){
    const d=v-.48-.038*(n-.5);
    const taper=Math.pow(sin(Math.PI*u),.57);
    const f=d/(.05+.95*taper);
    const glint=line(f,.084), rag=line(f-.14,.025)*n+line(f+.168,.019)*grain;
    const ember=line(f,.19), soot=line(f,.30);
    rgba=[27+203*ember+65*glint+146*rag,10+69*ember+148*glint+92*rag,
          15+26*ember+131*glint+66*rag,(142*soot+149*ember+108*rag)*sat(taper*2.3)*(.83+.17*grain)];
  }else{
    const x=2*u-1, base=.13+.38*x*x, d=v-base;
    const f=abs(x-.095*d), scale=sat((1-abs(x))*5);
    const fang=max(0,1-abs(f-.55)/.154, .49-abs(f-.205)/.22, .32-abs(f-.829)/.21);
    const tooth=d>0?sat(29*(fang*.55-d)):0;
    const shine=line(d,.045)+tooth*(.43+.49*sat(d*3)+.18*n);
    const gum=line(d,.125);
    rgba=[35+gum*177+shine*239,10+gum*51+shine*194,16+gum*15+shine*130,
          scale*(line(d,.159)*199+shine*255)*(.83+.17*grain)];
  }
  for(let k=0;k<4;k++) wild[j*1025+1+4*i+k]=Math.round(255*sat(rgba[k]/255));
}
save('wild_melee',256,128,wild);
