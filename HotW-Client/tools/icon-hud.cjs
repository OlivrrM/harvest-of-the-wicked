// HUD illustrations use the same 64 design units as inventory paintings.
// The 32px recesses have a low value ceiling. The seals occupy 63 HUD units.
'use strict';
module.exports=({studio,g,glassChain},tiles)=>{
 const {min,sin,cos,round}=Math;
 const ink=0x090608,ivory=0xffedbd;
 function flame(){
   const {poly:P,stroke:L,oval:O,wash,finish}=studio(805);
   wash(31,40,25,0x6e241e);
   const fire=g(22,9,30,55,0x7a5047,0xffdf96,0xc57227,0x642e22);
   P([23,55,14,47,9,35,10,23,17,31,16,22,21,14,23,23,28,17,29,4,39,15,41,25,49,18,48,29,53,25,54,37,51,43,41,53,32,59],fire);
   P([14,34,22,38,21,28,30,23,34,13,36,23,32,31,43,26,40,35,51,30,46,42,33,56,22,48],0x532821);
   L([15,35,23,32,34,34,44,37,40,46,31,51,21,46,16,40],3.5,ink);
   P([15,35,24,33,38,35,46,39,36,47,27,47,20,42],ivory);
   O(31,40,6,8,ink);O(29,37,2,2,ivory);
   L([18,43,26,51,34,52],1.8,0xffc475);
   L([30,10,30,18,25,25],2.3,ivory);
   L([45,32,50,23,50,15],1.7,0xffb47b);
   return finish();
 }
 function lining(lock){
   const {poly:P,stroke:L,oval:O,wash,finish}=studio(806);
   // A gathered corner, folded diagonally into the lower right.
   wash(19,18,48,0x97623e);
   P([2,4,60,3,63,60,4,60],g(5,4,46,63,0x4e2e20,0x825235,0x4b2b21,0x281416));
   P([0,18,22,8,58,8,50,14,28,17,18,25,7,56,0,64],g(6,13,19,22,0x251613,0xb88a64,0x342019));
   P([8,54,14,29,24,14,34,12,24,25,21,55,16,63],g(12,34,23,37,0x301712,0xb6875d,0x503125));
   P([18,50,25,25,32,15,30,28,36,52,57,64,32,59,25,44,25,59],g(24,39,38,35,0x26191a,0xc38a54,0x7d5231,0x1e1011));
   P([31,18,39,12,37,26,44,39,60,47,57,57,38,46,33,33],g(33,22,43,47,0x3e2518,0x985d38,0x4d2817));
   L([2,57,5,25,14,11,25,7,60,5],3,ink);
   L([3,58,6,26,15,12,25,8,57,6],1.8,0xaf7f54);
   for(let j=0;j<6;j++)L([25+j*6,10-j*.47,28+j*6,9-j*.47],1.4,0xeec18c);
   if(lock){
     // Cast padlock with a hammered face and a deep, undercut escutcheon.
     const iron=g(15,10,46,28,0x55463b,0xffdfa4,0x837664,0x2a1d18,0xbb8a53);
     const bow=[20,32,20,22,22,16,26,12,31,11,37,12,42,15,44,22,44,32];
     L(bow,10,ink);L(bow,6,iron);L([18,24,20,16,26,10,33,9],1.6,ivory);
     P([10,28,30,23,54,28,51,52,33,59,13,53],ink);
     P([12,29,31,24,52,29,49,50,33,56,15,51],g(21,25,27,53,0xeac082,0x7f4731,0x341518,0xa96946));
     P([16,32,31,28,48,31,46,48,33,53,18,49],g(22,29,35,52,0xd18855,0x6a3728,0x392126));
     L([13,29,29,25,47,28],1.4,ivory);
     for(let x of [20,44])for(let y of [34,46]){O(x,y,2,2,ink);O(x-.6,y-1,1.3,1.3,0xffc88f)}
     O(32,39,8,10,0xb87543);O(32,38,8,10,0x46261e);
     O(32,36,4.7,4.6,ink);P([30,38,34,38,37,46,28,46],ink);
     L([29,47,36,47],1.5,0xe09d65);
   }
   return finish();
 }
 function recess(tile,peak,locked=false){
   const px=Buffer.alloc(tile.length);
   for(let i=0;i<1024;i++){
     const x=i%32,y=i>>5,k=i*4,edge=min(x,y,31-x,31-y);
     const lum=(tile[k]*.31+tile[k+1]*.55+tile[k+2]*.14)/255;
     const v=peak*lum**.82*min(1,(edge+1)/4)*(.93+.16*(1-(x+y)/32));
     const dust=sin(x*11+y*19)+cos(x*3-y*4);
     const b=12+min(4,edge)*.65+dust;
     const col=locked?[b*1.85+v,b*.49+v*.24,b*.56+v*.17]:[b+v,b*.83+v*.82,b*.78+v*.60];
     px.set([...col.map(round),255],k);
   }
   return px;
 }
 const sockets=[recess(tiles.get(1004),79),recess(tiles.get(1007),120),
   recess(flame(),72),recess(glassChain(0xa79d88),78),recess(tiles.get(70),91),
   recess(tiles.get(71),90),recess(lining(false),35),recess(lining(true),76,true)];

 return {sockets,seals:require('./loot-seals.cjs')({studio,g})};
};
