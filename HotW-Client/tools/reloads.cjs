// node HotW-Client/tools/reloads.cjs from the repository root. Read the original rig without changing the art workspace.
const fs=require('fs'),path=require('path');
const job=path.resolve('HotW-Client/Builds/CombatQA85');
fs.mkdirSync(job,{recursive:true});
let rig=fs.readFileSync('HotW_ArtDirection/HotW/Models/The Wicked/Player/render.cjs','utf8').split("if(process.argv.includes('--residents'))")[0];
function change(a,b){if(!rig.includes(a))throw Error(a);rig=rig.replace(a,b)}
change('gun={axes:axes.map(intoTorso),long,pistol};', reload.toString()+'\n     reload();');
function reload(){
  const fold=[.34,.88,1,1,.8,.26][i];
  // In the west profile the near cuff projects below the magazine. Work across the
  // chest with a shorter draw, keeping both the magazine and supporting hand together.
  const west=dir===2, draw=(west?[0,1,4.7,1.6,0,0]:[0,1.7,8.6,2.4,0,0])[i];
  const lift=long?.25:pistol?.58:.38;
  const wrist=mix(h,west?[-4,long?31:31.5,long?16:20]:[long?-11:-7,long?25:28,long?11:15],fold);
  m.lean=.11+.09*fold;m.forward=0;m.lift=-1;m.sway=0;
  m.look=[.25*fold,-.32+.24*fold,-.08-.1*fold];
  m.turn=.32-.52*fold;
  const tilted=[[1,0,0],[0,1,0],[0,0,1]].map(v=>
    ry(rx(rz(v,mix1(long?0:-PI/4,long?.22:.38,fold)),-(fold*lift+(i===4?.15:0))),.06+fold*(west?(long?.56:.28):(long?.74:.52))));
  const grasp=add(wrist,add(mul(tilted[2],long?8+(west?draw*.45:0):0),mul(tilted[1],-(pistol?5:9)-draw)));
  const rack=add(wrist,add(mul(tilted[2],long?6:1),mul(tilted[1],6)));
  let support=i===4?rack:grasp;
  if(i===0||i===5) support=long?add(wrist,mul(tilted[2],14)):[7,22,11];
  set(right,[-16,25,4],wrist);
  if(west){
    if((i===0||i===5)&&!long) support=[5,26,10];
    if(i>=1&&i<=3) support=add(grasp,mul(tilted[1],long?1:pistol?2.5:3));
    set(left,[10,Math.max(23,Math.min(27,support[1]-3)),6],support);
  }else set(left,[14,Math.max(14,support[1]-7),7],support);
  gun={axes:tilted.map(intoTorso),long,pistol,draw};
}
change('map(p=>xform(...p))','map(p=>xform(p[0],p[1]-gun.draw,p[2]+gun.draw*.45))');
change('part(0,-8.4,0','part(0,-8.4-gun.draw,0');
change('part(0,-13,0','part(0,-13-gun.draw,0');
change('if(key?key.i===1:phase){',"if(gun.pistol)part(0,-3.3-gun.draw,1,3.2,6,3,'steel',.85); if(false){");
const script=path.join(job,'reload-rig.cjs');
fs.writeFileSync(script,"require('zlib').crc32 ??= b=>{let c=-1;for(const x of b){c^=x;for(let i=0;i<8;i++)c=(c>>>1)^((c&1)?0xedb88320:0)}return (c^-1)>>>0};\n"+rig+'\nmodule.exports={render,actor,png};');
process.argv[2]=job;
const {render,actor,png}=require(script);
const w=84*24,h=96*15,atlas=Buffer.alloc(4*w*h),roots=[];
for(let phase=0;phase<5;phase++)for(let r=0;r<3;r++)for(let dir=0;dir<4;dir++)for(let i=0;i<6;i++){
 const key={kind:['pistol','smg','rifle'][r],i};
 if(phase)key.stride=phase-1;
 const id=r*24+dir*6+i;
 const f=render(actor(2,false,dir,key),dir,4,16,phase?roots[id]:null);
 if(!phase)roots[id]=f.bottom;
 const [a,b,c,d]=f.extent;
 if(a<6||b<0||c>90||d>96)throw Error([id,phase,...f.extent]);
 for(let j=0;j<96;j++)f.pixels.copy(atlas,4*(((phase*3+r)*96+j)*w+(6*dir+i)*84),(j*96+6)*4,(j*96+90)*4);
}
fs.writeFileSync('HotW-Client/Assets/HotW/Resources/HotW/Motion/reload.bytes',png(w,h,atlas));
const study=Buffer.alloc(4*504*288*4);
for(let y=0;y<288;y++)for(let x=0;x<504;x++){
 const off=4*(w*y+x+0);
 for(let dy=0;dy<2;dy++)for(let dx=0;dx<2;dx++){
  const dst=4*((y*2+dy)*1008+x*2+dx);
  if(atlas[off+3]) atlas.copy(study,dst,off,off+4);
  else study.writeUInt32BE(0x615758ff,dst);
 }
}
fs.writeFileSync(path.join(job,'reload.png'),png(1008,576,study));
