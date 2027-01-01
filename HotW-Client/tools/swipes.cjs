// Run at repo root with Node. Render additional poses with the original Wicked mesh, camera and lighting.
const fs=require('fs'),path=require('path');
const dest=path.resolve('HotW-Client/Assets/HotW/Resources/HotW/Motion');
const work=path.resolve(process.argv[2]||'HotW-Client/Builds/SwipeStudy');
fs.mkdirSync(work,{recursive:true});
const source=fs.readFileSync('HotW_ArtDirection/HotW/Models/The Wicked/Player/render.cjs','utf8');
const rig=source.split("if(process.argv.includes('--residents'))")[0];
const start=rig.indexOf("   if(row===5){",rig.indexOf('let edge,gun;'));
const end=rig.indexOf(' // Individual residents',start);
if(start<0||end<0)throw Error('Wicked rig changed');
// All coordinates are in the actor's facing space. Keep the grip in the right hand.
// Backhand winds across the chest and cuts upward. Dash plants low and carries
// the blade well past the other shoulder, with the trailing sleeve clearing the hip.
function strike(){
 if(key.chop){
   // The poll trails the sweep. Project the tangent onto the plane normal
   // to the handle so both grips always turn the cutting edge into the wood.
   const side=key.chop;
   const h=[side*[14,10,4,4,8,14][i],[34,31,25,25,28,34][i],[6,12,17,17,13,6][i]];
   const yaw=side*[1.23,.89,.38,.38,.64,1.23][i],pitch=[.44,.25,-.14,-.14,.03,.44][i];
   const v=ry([0,sin(pitch),cos(pitch)],yaw);
   m.turn=side*[.42,.33,.04,.04,.22,.42][i];
   m.lean=[.06,.16,.35,.35,.22,.06][i];
   m.roll=side*[.1,.06,-.09,-.09,0,.1][i];
   m.look=[-m.lean*.6,-m.turn*.73,-m.roll*.6];
   edge=intoTorso(v);
   set(right,mix([-15,26,0],h,.44),h);
   set(left,mix([15,24,0],h,.49),add(h,mul(v,5.5)));
   return;
 }
 const dash=row===5;
 const h=(dash?[[-18,31,-6],[-21,34,4],[-12,32,17],[5,27,20],[14,24,12],[12,22,8]]:
     [[4,22,14],[12,26,11],[6,30,19],[-10,33,18],[-20,34,4],[-17,29,8]])[i];
 const yaw=(dash?[-1.95,-1.32,-.52,.46,1.22,1.62]:[1.10,1.46,.66,-.29,-1.17,-1.01])[i];
 const pitch=(dash?[.38,.31,.14,-.06,-.27,-.32]:[-.53,-.25,-.17,.18,.53,.55])[i];
 const v=ry([0,sin(pitch),cos(pitch)],yaw);
 m.turn=(dash?[-.31,-.27,-.08,.33,.58,.43]:[.24,.51,.38,-.06,-.30,.06])[i];
 m.lean=(dash?[.24,.38,.46,.48,.39,.24]:[.12,.21,.25,.17,.035,.04])[i];
 m.roll=(dash?[-.1,-.16,-.04,.1,.16,.08]:[.05,.15,.07,-.13,-.16,-.06])[i];
 m.sway=(dash?[-1,-2,-1,1,2,1]:[1,2,1,-1,-2,-1])[i];
 m.lift=(dash?[-3,-5,-6,-6,-4,-2]:[-1,-3,-3,-1,0,-1])[i];
 m.wind=(dash?[2,5,7,8,7,4]:[1,1.6,2.8,3.2,1.4,0])[i];
 m.look=[-m.lean*.66,-m.turn*.74,-m.roll*.8];
 edge=intoTorso(v);
 set(right,mix([-15,26,0],h,.4),h);
 if(k==='overhead')set(left,[11,26,8],add(h,mul(v,5.5)));
 else if(!dash&&dir===1&&i===5)set(left,[10,26,2],[10.8,19,6]);
 else set(left,[13,25,1],[14,21,dash?-7-8*sin(PI*i/5):6-m.turn*21]);
}
const script=path.join(work,'strike-rig.cjs');
const crc="require('zlib').crc32 ??= b=>{let c=-1;for(const x of b){c^=x;for(let i=0;i<8;i++)c=(c>>>1)^((c&1)?0xedb88320:0)}return (c^-1)>>>0};\n";
fs.writeFileSync(script,crc+rig.slice(0,start)+strike.toString()+'\n strike();\n }\n'+rig.slice(end).replace('u=norm(cross(intoTorso([1,0,0]),v));','u=norm(cross(intoTorso(key.chop?[0,-key.chop,0]:[1,0,0]),v));')+'\nmodule.exports={render,actor,png};');
process.argv[2]=work;
const {render,actor,png}=require(script);
// Two backhand clips with idle + four travel phases, then a single dash.
const w=84*24,h=96*21,atlas=Buffer.alloc(w*h*4),roots=[];
for(let r=0;r<21;r++)for(let d=0;d<4;d++)for(let i=0;i<6;i++){
 const dash=r===10, gait=r>10?(r-11)>>1:r>>1;
 const key={kind:dash?'dash':r%2?'overhead':'blade',i};
 if(r>10){key.kind='overhead';key.chop=r%2?1:-1;}
 if(!dash&&gait)key.stride=gait-1;
 const id=(r%2)*24+d*6+i;
 const f=render(actor(dash?5:3,i>=2,d,key),d,4,16,gait&&!dash?roots[id]:null);
 if(!gait)roots[id]=f.bottom;
 const [a,b,c,e]=f.extent;
 if(a<6||b<0||c>90||e>96)throw Error([r,d,i,...f.extent]);
 for(let y=0;y<96;y++)f.pixels.copy(atlas,4*((96*r+y)*w+84*(d*6+i)),4*(y*96+6),4*(y*96+90));
}
fs.writeFileSync(path.join(dest,'swipes.bytes'),png(w,h,atlas));
const sheet=Buffer.alloc(504*96*12*4);
for(let row=0;row<12;row++)for(let y=0;y<96;y++)for(let x=0;x<504;x++){
 const src=4*((96*[0,1,10][row>>2]+y)*w+504*(row%4)+x),dst=4*((96*row+y)*504+x);
 if(atlas[src+3])atlas.copy(sheet,dst,src,src+4);else sheet.writeUInt32BE(0x645856ff,dst);
}
fs.writeFileSync(path.join(work,'swipes.png'),png(504,1152,sheet));
