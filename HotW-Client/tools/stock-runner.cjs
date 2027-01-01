// Six pawn-shop gestures and matching carries on the existing runner rig. Keep the walk's parcel grip
// at either end. The tiny jar is moss glass with a tarnished lid.
const fs=require('fs'),path=require('path'),{png,root}=require('./creature-render.cjs');
const out=path.resolve(process.argv[2]||'HotW-Client/Builds/Stock');
fs.mkdirSync(out,{recursive:true});
const rig=fs.readFileSync('HotW_ArtDirection/HotW/Models/The Wicked/Player/render.cjs','utf8')
 .split("if(process.argv.includes('--residents'))")[0]
 .replace(' // A quiet glance',`
 if(resident===4 && row===0){
   const i=key.i, job=key.job, f=[0,.49,.97,1,.67,.12][i];
   const up=job===5?12*f:job===4?[0,7,5,9,5,0][i]:job===0?9*f:job===3?[0,4,10,7,4,0][i]:job===1?[0,1,4,1,5,0][i]:1;
   m.lean+=job===4?[0,-.08,.18,-.28,.17,0][i]:job===3?[-.04,-.11,-.27,.03,.15,0][i]:job===0?-.13*f:.19*f;
   m.look[1]=[0,-.29,.08,.21,-.32,.04][i]*(job===3?1.65:1);
   m.look[2]+=(job===3?-.41:.22)*f;
   m.turn+=[0,.08,.15,-.15,-.09,0][i];
   for(const arm of [left,right]){
     const sign=arm.sx, lift=job===1&&sign<0?f*6:0;
     arm.wr=[sign*(9-(job===3?4:1)*f),22+up+lift,14+f*(job===2?12:job===5?10:5)];
     arm.el=[sign*(13+f*1.5),25+up*.49,6+f*4];
   }
 }
 // A quiet glance`)
 .replace("case 'walnut':return", "case 'jar':return mul([84,126,117],k*(.49+.59*lit));case 'walnut':return")
 .replace("box(p,axes,[8,5,5],'walnut',.73);",`
   if(key.job===1){
     box(p,axes,[8.3,2.2,5.6],'grip',1.25);
     box(add(p,[0,2,0]),axes,[7.4,1.6,5.2],'steel',1.19);
     box(add(p,[0,4,0]),axes,[8.5,.7,5.9],'walnut');
   }else if(key.job===2){
     box(p,axes,[10,3.9,4.2],'walnut');
     box(add(p,[0,3.8,0]),axes,[11,.6,4.8],'grip');
     for(let x of [-7,7])box(add(p,[x,0,0]),axes,[1,4.3,4.5],'steel',.88);
   }else if(key.job===4){
     const tilt=row===0?[0,.31,-.45,.2,-.1,0][key.i]:0;
     const a=[[cos(tilt),sin(tilt),0],[-sin(tilt),cos(tilt),0],[0,0,1]];
     box(p,a,[8,5.6,4.6],'grip');
     box(add(p,[0,0,4.71]),a,[6,3.5,.21],'steel',.76);
     for(let x of [-4,-2,0,2])box(add(add(p,mul(a[0],x)),[0,0,5]),a,[.5,3,.28],'grip');
     box(add(p,[0,7,0]),a,[4,.86,1],'steel',.74);
   }else if(key.job===5){
     box(p,axes,[6,6,3],'walnut');
     box(add(p,[0,0,3.2]),axes,[5,4,.29],'steel',1.22);
     box(add(p,[0,1,3.6]),axes,[.6,2,.25],'grip');
     box(add(p,[2,0,3.6]),axes,[2,.6,.25],'grip');
   }else if(key.job===3){
     const rot=row===1?0:[.18,-.76,.46,-.27,.11,0][key.i],c=cos(rot),s=sin(rot);
     const spin=[[c,s,0],[-s,c,0],[0,0,1]];
     const q=[0,left.wr[1]+3,18];
     box(q,spin,[4.8,5.4,4.6],'jar');
     box(add(q,mul(spin[1],6.6)),spin,[3.8,1.25,4],'steel',.89);
     box(add(q,[2*c,2*s,4.7]),spin,[.87,3,.18],'steel',1.61);
   }else{
   box(p,axes,[8,5,5],'walnut',.73);`)
 .replace("box(p,axes,[8.2,5.3,.8],'grip',1.4);","box(p,axes,[8.2,5.3,.8],'grip',1.4);}");
const temp=path.join(out,'stock-rig.cjs');
fs.writeFileSync(temp,rig+'\nmodule.exports={render,actor};');
process.argv[2]=out;
const {actor,render}=require(temp),frames=[];
const d=3; // DirRight, mirrored at runtime like every resident.
for(let r=0;r<12;r++)for(let i=0;i<6;i++){
 const f=render(actor(r>=6?1:0,false,d,{kind:r>=6?'walk':'stand',i,resident:4,job:r%6}),d,4,10);
 if(f.extent.some((x,k)=>k<2?x<0:x>84))throw Error(f.extent);
 frames.push(f.pixels);
}
png(root+'Resources/HotW/Motion/stock.bytes',6,12,frames,84,84);
png(path.join(out,'Errands.png'),6,12,frames,84,84);
