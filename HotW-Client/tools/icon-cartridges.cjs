// Same cartridge mould, different paper labels. Paint in cartridge space,
// then tilt the entire object to keep the label and edge connector aligned.
'use strict';
module.exports=function cartridges({studio,g}){
 return [[72,cartridge(false)],[73,cartridge(true)]];

 function cartridge(cube){
   const s=studio(72);
   const xy=(x,y)=>[29.5+.97*x+.205*y,30-.205*x+.94*y];
   const map=a=>a.flatMap((x,i)=>i%2?[]:xy(x,a[i+1]));
   const P=(a,...args)=>s.poly(map(a),...args);
   const L=(a,...args)=>s.stroke(map(a),...args);
   const O=(x,y,...args)=>s.oval(...xy(x,y),...args);
   const G=(x,y,u,v,...inks)=>g(...xy(x,y),...xy(u,v),...inks);
   const ink=0x08060a;
   s.wash(32,30,24,cube?0x161624:0x221618);
   // Stepped shoulders, recessed pins, and dark sidewall of the moulding.
   P([-24,-22,-21,-26,21,-26,28,-19,28,25,25,29,-17,29,-25,23],ink);
   P([18,-25,23,-24,28,-19,28,23,24,28,18,24],
      G(20,-23,28,23,0x969199,0x473f43,0x2c2731,0x151219,0x41363a));
   L([24,-20,25,21],1.47,0x14121a);
   L([27,-15,27,18,26,23],1.18,0x59505a);
   P([-24,21,22,19,27,25,24,29,-18,29],G(-17,24,22,23,0x595255,0x1b151b,0x30272b));
   P([-24,-22,-21,-25,20,-25,23,-22,23,22,20,25,15,25,13,20,-13,20,-14,25,-21,25,-24,22],
      G(-20,-24,15,26,0x928985,0x554e4e,0x38333a,0x494346,0x282328,0x17141c));
   // Worn light on the raised lip. The far edge stays in shadow.
   L([-23,21,-23,-21,-20,-24,19,-24,22,-21],2.1,0x988e83);
   L([-23,-8,-23,-21,-19,-24,-7,-24],1.85,0xefe2c7);
   L([7,-24,18,-24],1.33,0xc9baaa);
   L([22,-19,22,20,20,23],1.9,0x100e13);
   L([-22,22,-19,24,-15,24],1.53,0xa79985);
   P([-19,-20,18,-20,21,-17,21,13,-21,13,-21,-17],ink);
   L([-20,13,20,13,20,-15],1.3,0x71686b);
   if(cube)cubeFall();else jumpyCoupe();
   // Paper has a crushed corner, kept clear of the main silhouette.
   P([15,-18,19,-18,19,-14],0x918777);
   L([-17,-18,-6,-18],1.03,0xf0d5ae,.67);
   L([-19,16,17,16],2.2,0x120e14);
   L([-18,17,9,17],1.25,0x8d7e76);
   P([-14,21,14,21,16,29,-11,29],0x0b090d);
   P([-12,21,12,21,14,28,-10,28],0x423021);
   for(let i=-11;i<=10;i+=4.2){
     P([i,21,i+2.6,21,i+4.6,27,i+1.9,27],
       G(i,21,i+2,27,0x9b5c29,0xfbd68a,0x95532a));
   }
   L([-13,20,13,20],1.65,0x100d12);
   L([17,21,19,20],1.35,0x76645a);
   return s.finish();

   function jumpyCoupe(){
     // The green starter car against a burnt sunset. Keep the wheels and
     // windscreen separate at 1x, with one band of light along the hood.
     P([-19,-18,19,-18,19,11,-19,11],
       G(0,-18,0,10,0x54264d,0xc24739,0xffaf4a,0x652435,0x22111f,0x0d0812));
     O(7,-9,7.7,7.4,0xffdd80);
     L([-18,-12,-4,-12],1.6,0xff9761);
     P([-19,-6,-15,-8,-11,-7,-9,-10,-5,-4,8,-4,17,-9,19,-8,19,4,-19,4],0x36142a);
     L([-17,7,13,8],1.75,0xd48452);
     P([-17,-6,-11,-7,-6,-13,5,-12,10,-4,16,-2,18,4,11,8,-14,5],ink);
     P([-16,-4,-10,-5,-6,-12,4,-11,9,-3,16,-1,17,4,9,6,-16,3],
       G(1,-11,0,5,0xb5e35a,0x468332,0x84cb35,0x28521a));
     P([-10,-5,-5,-11,-1,-10,-1,-4],0x141724);
     P([1,-10,4,-10,8,-3,1,-4],0x162023);
     L([-6,-12,4,-11,9,-3],1.58,0xe6f687);
     P([-2,-3,9,-3,16,0,7,1],0xa6df47);
     L([-16,-1,6,1],1.52,0xe3f2ab);
     P([7,1,17,0,17,4,8,5],0x17131a);
     L([8,1,10,1],2.4,0xffffc8);
     O(16,1,1.1,1.4,0xffffb6);
     L([9,5,17,4],1.56,0xc6b6a1);
     for(const x of [-10,3]){
       const y=x<0?3:5;
       O(x,y,3.56,3.85,0x090710);
       O(x,y,1.66,1.82,0xc8bda4);
     }
   }

   function cubeFall(){
     P([-19,-18,19,-18,19,11,-19,11],
       G(-5,-18,4,11,0x41135a,0x301449,0x090d29,0x183e65));
     // A glimpse of the two platform colours and a tumbling white cube.
     L([-18,-16,-6,-16],2.6,0xf654bb);
     L([8,-16,18,-16],2.6,0xcb368c);
     L([13,-12,16,-12],1.6,0x893d94);
     L([-18,9,-8,9],2.7,0x27eee8);
     L([12,8,18,8],2.96,0x20bfcf);
     L([-15,-11,-15,-4],1.7,0x6176c7);
     L([14,-6,14,2],1.52,0x33589f);
     P([-12,-10,5,-14,13,-7,10,7,-5,10,-13,3],0x05091b);
     P([-11,-9,4,-13,12,-7,-3,-4],G(-7,-12,11,-6,0xd4abf5,0xfff7ff,0xdbccff));
     P([-11,-9,-3,-4,-5,8,-12,3],G(-11,-5,-4,6,0x8172bf,0x5064ad,0x2399b1));
     P([-3,-5,12,-7,9,6,-5,8],G(2,-5,6,7,0xffffff,0xeeffff,0x92deee));
     L([-10,-9,3,-12,10,-8],1.4,0xffefff);
     L([0,-2,-.5,1],2.34,0x0b1026);
     L([6,-3,5.5,0],2.34,0x0b1026);
   }
 }
};
