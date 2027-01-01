// node HotW-Client/tools/item-icons.cjs --actions-only
// Four 32px paintings. The fourth panel button reuses the actual canvas bag.
const {root,png}=require('./creature-render.cjs');
module.exports=({studio,g})=>{
 const black=0x0d0809,gilt=0xd39850,tip=0xffe7aa;
 function draw(name,seed,paint){
   const b=studio(seed);
   const {stroke:L,oval:O,poly:P,wash}=b;
   wash(30,31,26,0x543326);
   paint(P,L,O,wash);
   png(root+'Resources/HotW/Hud/'+name+'.png',1,1,[b.finish()],32,32);
 }
 // Sample the original painting, keeping the thin, pale reflection on the left lip.
 const pixels=readQuestionMark(), small=Buffer.alloc(32*32*4);
 for(let y=0;y<32;y++)for(let x=0;x<32;x++){
   for(let c=0;c<3;c++){
     const xx=Math.round((x-15.8)*2.37+32),yy=Math.round((y-15.8)*2.37+32);
     if(xx<0||yy<0||xx>62||yy>62)continue;
     const i=(yy*64+xx)*3+c;
     const a=pixels[i],b=pixels[i+3],d=pixels[i+192],e=pixels[i+195];
     const mean=(a+b+d+e)*.25;
     const glint=Math.max(a,b,d,e)-mean;
     small[(y*32+x)*4+c]=Math.min(255,Math.max(0,Math.round((mean+glint*.42)*[.85,.89,.69][c]+(c===1?.061*pixels[i-1]:0)-3)));
   }
   const idx=(y*32+x)*4;
   const vig=Math.max(0,1-Math.hypot(x-16,y-16)/19);
   for(let c=0;c<3;c++)small[idx+c]=Math.max(small[idx+c],[12,8,9][c]+vig*[39,15,11][c]);
   small[idx+3]=255;
 }
 png(root+'Resources/HotW/Hud/Unknown.png',1,1,[small],32,32);
 draw('Pine',405,(P,L,O,wash)=>{
   // A broken pine against the last of the daylight.
   wash(29,24,27,0x85311a);
   O(30,26,22,22,g(30,4,30,48,0xffdc8a,0xc05025,0x63100c));
   L([28,59,32,13],5,black);
   L([28,55,32,12],2,0x805238);
   for(let i=3;i>=0;i--){
     const y=2+i*9,l=10+i*4;
     const points=[32,y,32+l*.56,y+11,32+l*.35,y+11,32+l,y+21,32+l*.48,y+19,32+l*.71,y+24,30,y+17,30-l,y+24,31-l*.72,y+18,31-l,y+19,31-l*.33,y+10,31-l*.62,y+11];
     P(points,black);
     P([32,y+2,32+l*.37,y+12,32+l*.18,y+11,32+l*.65,y+19,31,y+15,32-l*.74,y+21,32-l*.16,y+10,31-l*.44,y+12],g(26,y+2,32,y+19,0xd7ce8d,0x65734a,0x1c2f24));
     L([31,y+3,31-l*.36,y+11],1.6,tip);
   }
   L([7,58,22,56,29,53,44,56,55,55],2,0x473127);
   L([17,56,25,55,29,53],1.5,gilt);
 });
 draw('Trades',402,(P,L,O)=>{
   // Crossed mattock and broad axe.
   const steel=g(25,5,54,34,0xffe2b0,0x716358,0xd4c4a3,0x604c40,0x241918);
   for(let dir of [-1,1]){
     const x=dir===1?10:54,X=64-x;
     L([x,55,X,10],10,black);L([x,55,X,10],6,g(8,52,49,16,0x713215,gilt,0x623018));
     L([x-1,53,X-2,10],1.6,tip);
     if(dir===-1){
       P([3,25,6,12,12,6,23,4,35,8,23,10,15,15,9,24,6,36],steel);
       L([4,26,7,14,13,8,24,5,31,7],2,tip);
       L([11,12,17,7],4,0x554032);
     }
   }
   const blade=[33,8,39,4,53,14,53,21,61,27,57,38,51,43,43,45,37,33,41,26,40,18];
   L([...blade,33,8],4,black);P(blade,steel);
   P([40,38,49,35,57,28,60,26,58,36,51,42,43,45],g(47,35,54,42,0x867566,0xffffde,0x937b64));
   L([33,8,39,5,52,15],2,tip);L([39,14,46,21],3,0x43302a);
   L([42,44,51,42,58,36,61,28],1.6,0xffebc5);
   O(44,15,2,2,gilt);
 });
 draw('Climate',405,(P,L,O)=>{
   O(32,32,30,30,black);
   O(32,32,27,27,g(5,6,45,61,tip,0x92632d,0x332018,gilt));
   O(32,32,24,24,black);
   O(32,32,22,22,g(20,8,27,52,0x290e16,0x94261a,0x411119));
   O(37,26,14,14,g(28,12,46,39,tip,0xc58844,0x963821));
   O(31,21,11,12,0x571518);
   for(let [x,y] of [[18,24],[27,33],[43,42],[35,38],[23,43]]){
     P([x,y-10,x-6,y+4,x-3,y+3,x-8,y+10,x+7,y+9,x+3,y+3,x+6,y+5],black);
   }
   L([18,47,29,43,49,46],3,black);
   for(let a=0;a<4;a++){
    let x=32+26*Math.cos(a*1.571),y=32+26*Math.sin(a*1.571);
    O(x,y,3,3,black);O(x,y,2,2,tip);
   }
 });
 draw('Handbook',403,(P,L,O)=>{
   // Open book and a red, frayed page marker.
   P([2,18,22,13,32,18,57,13,62,49,39,54,33,58,22,53,3,51],0x722119);
   for(let sign of [1,-1]){
     const pts=q=>q.map((v,i)=>i%2?v:32+(v-32)*sign);
     let page=pts([5,12,14,11,25,13,32,17,32,50,23,45,7,44]);
     L([...page,...page.slice(0,2)],4,black);
     P(page,g(32,40,32-27*sign,13,0x754733,0xd3a965,0xffe2a6,0xb08a5b));
     for(let y=0;y<4;y++)L(pts([11,20+y*5,19,20+y*5,26-(y%2)*5,22+y*5]),1.9,0x6e492c);
     L(pts([5,12,16,11,24,13,31,17]),2,tip);
     L(pts([7,47,21,48,31,53]),2,0xda9548);
   }
   P([36,34,43,32,45,57,41,53,36,60],0x941519);L([37,36,37,55],1.6,0xe54a36);
 });
 draw('Mechanism',404,(P,L,O)=>{
   const steel=g(20,9,41,54,0xf1d7ac,0x8a7664,0x423737,0xb29469,0x49301d);
   const teeth=[];
   for(let i=0;i<9;i++)for(let [r,k] of [[22,-.5],[22,-.25],[29,-.2],[29,.2],[22,.25]]){
     let a=(i+k)*Math.PI*2/9;
     teeth.push(32+r*Math.sin(a),32-r*Math.cos(a));
   }
   L([...teeth,...teeth.slice(0,2)],4,black);P(teeth,steel);
   O(32,32,19,19,black);O(32,32,16,16,steel);O(32,32,12,12,0x351511);
   O(32,32,9,9,g(29,24,34,39,0xfd9975,0xad2316,0x48080a));O(29,28,2,2,tip);
   for(let i=0;i<9;i++){
     let a=i*Math.PI*2/9;
     L([31+28*Math.sin(a-.12),31-28*Math.cos(a-.12),31+28*Math.sin(a+.1),31-28*Math.cos(a+.1)],1.7,gilt);
   }
 });
};
// This source is a 64x64, 8-bit, non-interlaced RGB PNG. Undo its row filters
// directly so the art build still needs only Node, like the other HUD paintings.
function readQuestionMark(){
 const src=require('fs').readFileSync('Icons/questionMarkEditor.png');
 if(src.readUInt32BE(16)!==64||src.readUInt32BE(20)!==64||src[24]!==8||src[25]!==2||src[28]!==0)
   throw Error('Expected the original 64px RGB question mark');
 const parts=[];
 for(let i=8;i<src.length;){
   const len=src.readUInt32BE(i);
   if(src.toString('ascii',i+4,i+8)==='IDAT')parts.push(src.subarray(i+8,i+8+len));
   i+=len+12;
 }
 const raw=require('zlib').inflateSync(Buffer.concat(parts)),p=Buffer.alloc(192*64);
 for(let y=0;y<64;y++)for(let x=0;x<192;x++){
   const i=y*192+x,a=x>=3?p[i-3]:0,b=y?p[i-192]:0,c=y&&x>=3?p[i-195]:0;
   const da=Math.abs(b-c),db=Math.abs(a-c),dc=Math.abs(a+b-c*2);
   const paeth=da<=db&&da<=dc?a:db<=dc?b:c;
   p[i]=raw[y*193+1+x]+[0,a,b,(a+b)>>1,paeth][raw[y*193]];
 }
 return p;
}
