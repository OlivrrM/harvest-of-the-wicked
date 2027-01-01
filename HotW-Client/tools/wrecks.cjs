// Generate two low-poly wrecks from the West Wood vehicle patterns, without modifying the source workspace.
const fs=require('fs'),path=require('path');
const art=path.resolve('HotW_ArtDirection/HotW/Models/West Wood').replaceAll('\\','/');
const job=path.resolve('HotW-Client/Builds/CombatQA85').replaceAll('\\','/');
fs.mkdirSync(job,{recursive:true});
let src=fs.readFileSync(art+'/MemphisCars/build.cjs','utf8').split('vehicle(true);')[0].replaceAll("require('../","require('"+art+"/");
function swap(a,b){if(!src.includes(a))throw Error(a);src=src.replace(a,b)}
swap("'../../../MemphisCars'","'"+job+"/Wrecks'");
swap("truck?'wicked_dodge':'wicked_montecarlo'","truck?'wreck_ram':'wreck_monte'");
swap("save(truck?'1980':'1977'","save(''");
swap('const pixel=detail?.(u,v,w,h,b,i,j)??c;', weather.toString()+'\n   const pixel=weather(id,u,v,w,h,detail?.(u,v,w,h,b,i,j)??c);');
function weather(part,x,y,w,h,paint){
 const p=x/w,q=y/h;
 const grit=hash(x,y,55),flake=noise(x/4,y/3,26),patch=noise(x/21,y/14,73);
 const iron=patch*.85+flake*.36+grit*.26+noise(x/3,y/28,7)*.23;
 if(part.includes('glass')||part==='opera'){
  const u=p-(part==='glass0'?.32:.71),v=(q-.45)*.49;
  const r=hypot(u,v),angle=Math.atan2(v,u);
  const rim=.115+noise(x/9,y/9,2)*.057+sin(angle*11)*.016;
  if(r<rim || (part==='sideglass' && q<.55+patch*.23))return [10,9,13];
  if(r<rim+.013||abs(sin(angle*6+sin(r*61)*.18))<.012/(r+.01)||abs(r-.24+sin(angle*9)*.023)<.005&&grit<.75)return [83,85,77];
  return paint.map((v,i)=>v*.85+[3,5,2][i]+patch*9);
 }
 if(['black','dark','wheel'].includes(part))return paint.map(v=>v*.77);
 const lower=part==='flank'?q*.51:0;
 const rust=iron+lower;
 const stain=paint.map((v,i)=>v*.48+[12,9,8][i]+patch*10+flake*3);
 if(part==='nose' && ((p<.26||p>.74)&&q<.44) && iron<.59)return [13,10,14];
 if(rust<.42)return stain;
 if(rust<.48)return stain.map(v=>v+14);
 const oxide=rust>.94?[38,23,22]:rust>.68?[85,41,26]:[59,33,25];
 return oxide.map(v=>v+flake*12+grit*12-5);
}
swap('let axis=cross(sub(b,a),sub(c,a));',bend.toString()+'\n  a=bend(a);b=bend(b);c=bend(c);let axis=cross(sub(b,a),sub(c,a));');
function bend([x,y,z]){
 const truck=tex==='wreck_ram';
 const front=Math.max(0,Math.min(1,(-z-22)/65));
 const corner=front*(.53+x/98);
 const roof=Math.max(0,y-(truck?47:36));
 // Twisted front passenger corner and collapsed suspension. Preserve the rear tyre contact.
 const lower=truck?front*7:Math.max(0,.55+z/133)*6.5;
 return [x+corner*4-roof*.12,Math.max(0,y-lower-corner*7-roof*(truck?.22:.63)*(1+x/95)),z+corner*(truck?21:16)+roof*.09];
}
swap("const inside=hoop(rr-tire*.5,rad),outside=hoop(rr+tire*.5,rad);","const size=z===(truck?fw:rw)?rad*.45:rad; const inside=hoop(rr-tire*.5,size),outside=hoop(rr+tire*.5,size);");
swap("disc(outside,'wheel',mul(X,s));","disc(outside,size===rad?'wheel':'chrome',mul(X,s));");
swap("part(left?'top':'trunk'","part(truck&&left?'black':left?'top':'trunk'");
swap('const A=112,B=185,H=46,F=24;',[
 'const A=112,B=185,H=46,F=24;',
 'const panel=[[-32,46,-37],[32,46,-37],[32,82,-77],[-32,82,-77]];',
 "face(...panel,Y,'top');face(...panel,[0,-1,0],'wall');",
 "box(0,47,-62,34,10,28,'dark','liner');",
 "box(17,46,-61,7,7,25,'wall','trim');"
].join('\n'));
swap("exportGlb(m,false)","void 0");
src+="\nvehicle(true);vehicle(false);\n";
src+="\nconst f=frame(1060,690,[67,56,55]);\nfor(let i=0;i<4;i++){\n const x=i%2*520+270,y=i<2?235:564,s=157,a=i<2?-.93:2.24,p=i<2?25:45;\n for(let j=0;j<690;j++)for(let k=0;k<1060;k++){\n  let u=(k-x)/s,v=(y-j)/s/Math.sin(p*PI/180);\n  let d=hypot(max(0,abs(u*cos(a)+v*sin(a))-.48),max(0,abs(-u*sin(a)+v*cos(a))-1.21));\n  if(d<.85)for(let c=0;c<3;c++)f.d[4*(j*1060+k)+c]*=1-.66*Math.exp(-d*6);\n }\n draw(f,models[i%2],x,y,s,a,p,0,1,0,0);\n}\nfs.writeFileSync(base+'/../wrecks.png',png(1060,690,f.d));\n";
const script=job+'/wreck-pattern.cjs';
fs.writeFileSync(script,src);
require(script);
for(const name of ['wreck_monte','wreck_ram'])for(const ext of ['png','mtl','obj']){
 const dest='/Assets/HotW/Art/World/WestWood/Street/'+name+'.'+ext;
 fs.copyFileSync(job+'/Wrecks'+dest,'HotW-Client'+dest);
}
