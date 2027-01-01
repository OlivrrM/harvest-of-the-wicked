// The Hoarder keeps a second-hand mailbag strapped across his robe.
// Use the same resident camera, pose times and forward/back motion.
const fs=require('fs'),path=require('path'),{png,root}=require('./creature-render.cjs');
const work=path.resolve(process.argv[2]||'HotW-Client/Builds/Hoarder');
fs.mkdirSync(work,{recursive:true});
let rig=fs.readFileSync('HotW_ArtDirection/HotW/Models/The Wicked/Player/render.cjs','utf8')
 .split("if(process.argv.includes('--residents'))")[0];
const gear=`
 space=p=>torso([-p[0],p[1],p[2]]);
 // A cross-body strap passes under the folded arms, disappearing into a
 // slouched satchel. Fasteners and nicks come from the material pass.
 for(const side of [-1,1]){
   let a=[-9,36,side*7],b=[-1,27,side*10],c=[10,18,side*7.5];
   const r=p=>[p[0]+2.6,p[1]+1.2,p[2]];
   quad(a,r(a),r(b),b,'webbing');quad(b,r(b),r(c),c,'webbing');
 }
 const parcel=(y,w,d,off)=>[[11-w,y,off-d],[12+w,y,off-d],[12+w,y,off+d],[11-w,y,off+d]];
 const bottom=parcel(10,2,5,0),middle=parcel(16,5.2,7,0),lip=parcel(22,4.7,6,1);
 join(bottom,middle,'sack');join(middle,lip,'flap');
 cap(lip,[12,24,1],'sack');
 space=p=>p;
`;
if(!rig.includes(' // Shoulder fabric'))throw Error('Resident rig changed');
rig=rig.replace(' // Shoulder fabric',gear+' // Shoulder fabric')
 .replace('[.03,-.038,.084','[.158,-.038,.084')
 .replace('[1.08,.88,1.01','[1.17,.88,1.01')
 .replace('[.94,1.04,.91','[.913,1.04,.91')
 .replace('p[0]*=skew;p[2]*=skew;', 'p[0]*=-skew;p[2]*=skew;p[0]-=(p[1]-58)*.49;')
 .replace("case 'hood':return", "case 'webbing':return mul([104,82,62],.38+.71*lit);case 'flap':return mul([110,71,44],.43+.58*lit);case 'sack':return mul([77,54,42],.52+.62*lit);case 'hood':return")
 .replace("if(clothMask.has(t.mat)){", `
     if(t.mat==='flap'||t.mat==='sack'||t.mat==='webbing'){
       let dry=.91+.12*sin(px*14+py*43)*sin(py*81);
       if(t.mat==='flap'&&sin(py*7+px*11)>.95)dry+=.39;
       rr*=dry;gg*=dry;bb*=dry;
     }
     if(clothMask.has(t.mat)){`);
const script=path.join(work,'hoarder-rig.cjs');
fs.writeFileSync(script,rig+'\nmodule.exports={render,actor};');
process.argv[2]=work;
const {actor,render}=require(script),frames=[];
for(let row=0;row<5;row++)for(let d=0;d<4;d++)for(let i=0;i<6;i++){
 const kind=['stand','walk','blade','task','pistol'][row],ix=row===2?5-i:i;
 const m=actor([0,1,3,0,2][row],(row===2||row===4)&&ix>=2,d,{kind,i:ix,resident:0});
 const f=render(m,d,4,10);
 if(f.extent.some((x,k)=>k<2?x<0:x>84))throw Error(f.extent);
 frames.push(f.pixels);
}
png(root+'Resources/HotW/Motion/hoarder.bytes',24,5,frames,84,84);
png('HotW-Server/tools/HotW.Designer/wwwroot/sprites/resident_26.png',1,1,[frames[18]],84,84);
png(work+'/hoarder.png',4,1,[frames[0],frames[18],frames[19+24],frames[72+2]],84,84);
