// Bake grilles into each house's existing wall UVs. Leave ordinary houses untouched.
const fs=require('fs'),z=require('zlib'),{png,root}=require('./creature-render.cjs');
const dir=root+'Art/World/WestWood/House/';
function pixels(path){
 const src=fs.readFileSync(path),parts=[];
 if(src.readUInt32BE(16)!==512||src.readUInt32BE(20)!==512||src[25]!==6)throw Error(path);
 for(let i=8;i<src.length;){
  const n=src.readUInt32BE(i);
  if(src.toString('ascii',i+4,i+8)==='IDAT')parts.push(src.subarray(i+8,i+8+n));
  i+=n+12;
 }
 const raw=z.inflateSync(Buffer.concat(parts)),b=Buffer.alloc(512*2048);
 for(let y=0;y<512;y++)for(let x=0;x<2048;x++){
  const p=y*2048+x,a=x>=4?b[p-4]:0,u=y?b[p-2048]:0,c=x>=4&&y?b[p-2052]:0;
  const m=a+u-c,A=Math.abs(m-a),B=Math.abs(m-u),C=Math.abs(m-c);
  b[p]=raw[y*2049+1+x]+[0,a,u,(a+u)>>1,A<=B&&A<=C?a:B<=C?u:c][raw[y*2049]];
 }
 return b;
}
function shop(src,name,windows){
 const tex=pixels(dir+src+'.png'),mask=pixels(dir+src+'_mask.png');
 for(const [x,y,w,h] of windows){
  const pitch=w/Math.max(4,Math.round(w/9));
  for(let v=0;v<h;v++)for(let u=0;u<w;u++){
   const i=((y+v)*512+x+u)*4;
   const a=Math.round(u%pitch),cross=v<3||v>=h-3||Math.abs(v-Math.round(h*.61))<2;
   const post=a<=2||u>=w-3;
   const rivet=cross&&post&&a===1&&v%3===1;
   if(cross||post){
    const bright=(cross?v===0||v===h-3||v===Math.round(h*.61)-1:a===0);
    const patina=Math.sin(u*32+v*57)+Math.cos(u*9+v*.29);
    const n=(rivet?99:bright?72:post&&a===1?39:20)+patina*6;
    tex.set([n+4,n,n-1,255],i);
    mask.fill(0,i,i+3);
   }else if(a<5||v<6)for(let k=0;k<3;k++){tex[i+k]*=.54;mask[i+k]*=.54;}
  }
 }
 const obj=fs.readFileSync(dir+src+'.obj','utf8').replace(/^o .+$/m,'o '+name)
  .replace(/^v (\S+) (\S+) (\S+)/gm,(line,x,y,z)=>{
    // Shallow commercial pitch. Keep the wall plates and door at their stock height.
    if(+y<=1.63)return line;
    return 'v '+x+' '+(1.63+(y-1.63)*.37).toFixed(4)+' '+z;
  });
 fs.writeFileSync(dir+name+'.obj',obj);
 png(dir+name+'.png',1,1,[tex],512,512);
 png(dir+name+'_mask.png',1,1,[mask],512,512);
}
shop('building_house_1','pawn_box',[
 [33,19,85,65],[276,20,78,71],[28,150,54,60],[124,151,68,55],[249,156,40,47],
 [48,256,46,60],[162,256,46,58],[40,365,49,55],[131,363,47,57]]);
shop('wicked_house_606','pawn_tee',[
 [18,22,47,64],[99,20,46,69],[268,20,39,67],[336,19,53,69],
 [19,150,51,56],[87,149,69,56],[194,154,40,52],[147,257,55,56],
 [31,368,58,49],[148,364,59,56]]);
shop('wicked_house_707','pawn_ell',[
 [21,20,47,68],[245,20,52,65],[311,22,79,20],[15,151,57,48],[143,151,60,58],
 [242,150,42,55],[51,268,75,39],[33,364,45,56],[108,364,44,54],[180,364,43,56]]);
