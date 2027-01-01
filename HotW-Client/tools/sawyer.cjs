// Run with Node at the repository root. Keep the approved camera and rig.
const fs=require('fs'), path=require('path'), {png,root}=require('./creature-render.cjs');
const source=fs.readFileSync('HotW_ArtDirection/HotW/Models/The Wicked/Player/render.cjs','utf8');
const rig=source.split("if(process.argv.includes('--residents'))")[0];
const work=path.resolve(process.argv[2]||'HotW-Client/Builds/Sawyer');
fs.mkdirSync(work,{recursive:true});
const script=path.join(work,'sawyer-rig.cjs');
// Broad, hunched shoulders, a forward-canted hood, split oiled apron,
// old leather yoke. Paint the brass studs, stains and topstitch in the raster pass.
const apron=String.raw`
 group='Bib';
 space=torso;

 for(let s of [-1,1]){
   quad([s*11,36,6.9],[s*8,37,7.3],[s*4,27,9.4],[s*7,26,9.5],'strap');
 }
 space=p=>p;
 const belt=body[2].map(([x,y,z])=>[1.085*x,y+2.1,z*1.22]);
 join(belt,belt.map(([x,y,z])=>[x,y-3.1,z]),'strap',.89);
 const bib=body.map((row,j)=>[-3,-2,-1,0,1,2,3].map(i=>{
   const p=row[(i+24)%24].slice();p[2]+=2.05;
   p[0]*=j===3?.89:1.17;
   if(j===0)p[1]+=6+Math.abs(i)*.42;
   return p;
 }));
 for(let j=0;j<3;j++)for(let i=0;i<6;i++)
   quad(bib[j][i],bib[j][i+1],bib[j+1][i+1],bib[j+1][i],j===2?'bib':'hide',.74+.11*cos(i*2.2));
`;
if(!rig.includes(' // Shoulder fabric'))throw Error('Check rig');
let src=rig.replace(' // Shoulder fabric',apron+'\n // Shoulder fabric')
 .replace('[1.08,.88,1.01','[1.08,1.18,1.01')
 .replace('[.94,1.04,.91','[.94,.915,.91')
 .replace('1.13,1.18,1.09','1.13,.79,1.09')
 .replace('p[0]*=skew;', 'p[0]*=-skew;p[0]+=(p[1]-59)*.81;')
 .replace('-.038,.084','.115,.084')
 .replace("join(brow,crown,'hood',1.04)", "join(brow,crown,i=>i===2||i===3?'patch':'hood',1.04)")
 .replace("case 'grip':", "case 'patch':return mul([83,48,34],.22+.86*lit);case 'grip':")
 .replace("case 'hood':return","case 'strap':return mul([117,78,47],.31+.73*lit);case 'bib':case 'hide':return mul([92,54,36],(.39+.79*lit+.08*abs(x))*k);case 'hood':return")
 .replace('if(clothMask.has(t.mat)){',String.raw`
     if(t.group==='Bib'){
       const fleck=sin(px*48+py*13)*cos(py*71-px*3);
       const grain=1+fleck*.31+.12*sin(px*1.85+sin(py*.18));
       rr*=grain;gg*=grain;bb*=grain;
       if(t.mat==='strap'&&fleck>.73){rr+=61;gg+=50;bb+=28;}
     }
     if(clothMask.has(t.mat)){`);
fs.writeFileSync(script,src+'\nmodule.exports={render,actor};');
process.argv[2]=work;
const {actor,render}=require(script);
const frames=[];
for(let row=0;row<5;row++)for(let d=0;d<4;d++)for(let i=0;i<6;i++){
 const kind=['stand','walk','blade','task','pistol'][row];
 const ix=row===2?5-i:i;
 const m=actor([0,1,3,0,2][row],(row===2||row===4)&&ix>=2,d,{kind,i:ix,resident:1});
 const f=render(m,d,4,10);
 if(f.extent.some((x,k)=>k<2?x<0:x>84))throw Error(f.extent);
 frames.push(f.pixels);
}
png(root+'Resources/HotW/Motion/sawyer.bytes',24,5,frames,84,84);
png('HotW-Server/tools/HotW.Designer/wwwroot/sprites/resident_24.png',1,1,[frames[18]],84,84);
png(work+'/sawyer.png',4,1,[frames[0],frames[18],frames[19+24],frames[72+2]],84,84);
