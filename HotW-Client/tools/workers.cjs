// Render both workers on the same rig and at the same pixel density as The Hoarder.
// Run once with broker, once with stoker as the third argument.
const worker=process.argv[3]||'broker', jeweller=worker==='broker';
const fs=require('fs'),path=require('path'),{png,root}=require('./creature-render.cjs');
const work=path.resolve(process.argv[2]||'HotW-Client/Builds/Hoarder');
fs.mkdirSync(work,{recursive:true});
let rig=fs.readFileSync('HotW_ArtDirection/HotW/Models/The Wicked/Player/render.cjs','utf8')
 .split("if(process.argv.includes('--residents'))")[0];
const gear=`
 space=p=>torso([-p[0],p[1],p[2]]);
 if(${jeweller}){
   quad([-2,22,12],[2,22,12],[2,17,12],[-2,17,12],'brass');
   quad([-1,21,12.3],[1,21,12.3],[1,18,12.3],[-1,18,12.3],'walnut');
   // Two tarnished brass loops over a high black collar.
   for(let i=0;i<8;i++){
     const p=(i,h)=>[i*2.5-10,21+Math.abs(i-4)*2.25+h,11.25-Math.pow((i-4)*.46,2)];
     quad(p(i,0),p(i+1,0),p(i+1,1.85),p(i,1.85),'brass');
     quad(p(i,3),p(i+1,3),p(i+1,4),p(i,4),'brass');
   }
 }else{
   for(let s of [-1,1]){
     quad([s*10,28,10],[s*5,28,11],[s*6,25,12],[s*10,25,10],'brass');
     quad([s*9,35,7],[s*6,35,9],[s*7,22,11],[s*10,22,9],'webbing');
     quad([s*10,26,9],[0,26,11],[0,4,14],[s*12,4,10],'sack');
   }
 }
`;
rig=rig.replace(' // Shoulder fabric',gear+' // Shoulder fabric')
 .replace("join(yoke[0],yoke[1],'cloth',.66);join(yoke[1],yoke[2],'cloth',.87)", jeweller?
    "join(yoke[0],yoke[1],'brass',.66);join(yoke[1],yoke[2],'flap',.87)":
    "join(yoke[0],yoke[1],'webbing',.66);join(yoke[1],yoke[2],'sack',.87)")
 .replace("case 'hood':return [2+46*l,1+24*l,2+27*l];", jeweller?
    "case 'hood':return [4+58*l,3+31*l,3+25*l];":"case 'hood':return [4+49*l,3+43*l,4+44*l];")
 .replace('[.03,-.038,.084',jeweller?'[.044,-.038,.084':'[.11,-.038,.084')
 .replace('[1.08,.88,1.01','[1.17,.88,1.01')
 .replace('[.94,1.04,.91','[.913,1.04,.91')
 .replace('p[0]*=skew;p[2]*=skew;', 'p[0]*=skew;p[2]*=skew;p[0]+=(p[1]-58)*'+(jeweller?-.28:.31)+';')
 .replace("case 'hood':return", "case 'brass':return mul([191,137,67],.48+.5*lit);case 'webbing':return mul([104,82,62],.38+.71*lit);case 'flap':return mul([110,71,44],.43+.58*lit);case 'sack':return mul([77,54,42],.52+.62*lit);case 'hood':return")
 .replace("if(clothMask.has(t.mat)){", `
     if(t.mat==='flap'||t.mat==='sack'||t.mat==='webbing'){
       let dry=.91+.12*sin(px*14+py*43)*sin(py*81);
       if(t.mat==='flap'&&sin(py*7+px*11)>.95)dry+=.39;
       rr*=dry;gg*=dry;bb*=dry;
     }
     if(clothMask.has(t.mat)){`);
const script=path.join(work,'worker-rig.cjs');
fs.writeFileSync(script,rig+'\nmodule.exports={render,actor};');
process.argv[2]=work;
const {actor,render}=require(script),frames=[];
for(let row=0;row<5;row++)for(let d=0;d<4;d++)for(let i=0;i<6;i++){
 const kind=['stand','walk','blade','task','pistol'][row],ix=row===2?5-i:i;
 const m=actor([0,1,3,0,2][row],(row===2||row===4)&&ix>=2,d,{kind,i:ix,resident:jeweller?0:1});
 const f=render(m,d,4,10);
 if(f.extent.some((x,k)=>k<2?x<0:x>84))throw Error(f.extent);
 frames.push(f.pixels);
}
png(root+'Resources/HotW/Motion/'+worker+'.bytes',24,5,frames,84,84);
png('HotW-Server/tools/HotW.Designer/wwwroot/sprites/resident_'+(jeweller?28:29)+'.png',1,1,[frames[18]],84,84);
png(work+'/'+worker+'.png',4,1,[frames[0],frames[18],frames[19+24],frames[72+2]],84,84);
