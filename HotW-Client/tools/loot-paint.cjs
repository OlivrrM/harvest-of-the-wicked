// Brushwork over the 3D light study. Work in the same 64 units as the
// medallion sculpt. Leave some lost edges on the shadow side of each object.
'use strict';
module.exports=({studio,g},id,base)=>{
 const {poly:P,stroke:L,oval:O,finish}=studio(849+id,64);
 const ink=0x10090e,cream=0xffedbb,white=0xfff7d8;
 const {floor,round,hypot,min,max,cos,sin}=Math;
 // Block the middle values into warm light and cooler shadows. Keep the continuous
 // shading in the halftones so the new paint still follows the underlying form.
 P([0,0,64,0,64,64,0,64],(x,y)=>{
   const i=4*(64*floor(y)+floor(x));
   const v=.30*base[i]+.56*base[i+1]+.14*base[i+2];
   const light=min(1,v/115),shadow=1-light;
   const step=round(v/24)*24-v;
   return [0,1,2].map(c=>max(0,min(255,
     base[i+c]*(1.02+.09*light)+.27*step+shadow*[-2,-1,4][c]+light*[6,7,9][c])));
 });
 if(id===0){
   // The head turns left. Keep the two orbital cavities at different widths.
   const ochre=0xb38b58,umber=0x643b23,blood=0x75150e;
   for(const [x,y] of [[12,17],[51,17],[10,41],[52,42]]){
     L([x-1,y+2,x-1,y,x+1,y-1],1.35,cream,.77);
     L([x-1,y+3,x+1,y+2],1.2,ink);
   }
   L([14,22,20,15,27,11,33,10,39,11,45,15,48,20],1.7,ink);
   P([14,26,17,19,24,14,31,11,37,11,29,14,23,18,26,18,19,23],cream,.83);
   L([18,19,22,15,29,12,33,12],1.45,white);
   P([46,17,48,21,47,27,42,26,43,22,36,19,42,19],0x412129,.59);
   P([25,25,30,21,39,22,34,23,31,25],0x684637,.62);
   L([22,15,22,18,25,19,24,22,27,25],.95,umber);
   L([24,22,20,21,18,23],.7,umber);
   L([23,17,26,19,25,21],.82,white);
   // Broken ivory brow, cheek planes, and a thin clot under the eye.
   P([13,31,16,28,21,27,25,29,23,33,19,31,16,31,13,34],0xd4b783,.83);
   P([15,34,17,31,21,31,24,34,23,39,17,38],0x0c080a,.88);
   P([28,31,32,27,38,28,40,32,36,36,31,36,29,34],0x10090b,.72);
   L([13,32,17,29,20,29],1.45,white);
   L([26,31,31,26,35,25,39,26],1.6,cream);
   L([28,30,33,26,35,26],1.05,white);
   L([31,37,36,37,40,33],2,umber);
   P([33,37,38,36,41,32,43,33,40,37,36,39,32,39],ochre,.78);
   L([34,38,39,36,41,33],1.3,cream);
   P([24,32,27,31,26,38,22,42],0xd7ba83,.86);
   L([25,33,23,39],.95,cream);
   P([26,37,29,42,27,44,24,42],ink);
   L([20,39,22,42,21,44,22,49],1.05,blood);
   L([35,37,34,40,35,43],1,blood);
   L([15,39,20,40,22,43],1.2,0xdebb89);
   L([30,41,35,42,39,39],1.15,0x321416);
   L([21,46,28,45,36,43],1.25,umber);
   for(let j=0;j<6;j++){
     const x=22.6+2.8*j,y=46.3-.55*j;
     if(j!==3)L([x,y,x+.5,y+2.5-j*.12],1.65,j<4?cream:0xc49964);
     L([x+1.5,y+.7,x+2,y+3.5],.9,ink,.86);
   }
   L([29,48,31,47,32,49],1.25,ink);
   L([46,18,48,22,47,27],.95,0xa44122);
   for(let j=0;j<4;j++)L([36+j*2,17+j,34+j*2,20+j],.72,umber,.55);
 }else if(id===1){
   const linen=0xdeb477,cord=0xf8d48a,leather=0x704329;
   // Raw hem and compressed folds above the two binding cords.
   L([27,15,26,11,29,10,33,11,37,10,41,11,43,9],2,ink);
   P([26,11,30,10,34,12,42,10,40,13,31,14],0x391a13);
   L([26,11,30,10,34,12,39,11,42,10],1.3,linen);
   P([27,12,30,13,33,18,30,17],0xae7443);
   L([33,12,34,16,36,17,36,13,40,12],1.5,leather);
   L([28,13,31,16],1.2,cream);L([37,14,40,12],1.1,0xd1864d);
   // The two lit planes on either side of the deep central crease.
   P([22,26,29,22,22,36,21,34,15,41,18,34],g(27,24,18,40,0xb57c43,0xf1c890,0x956041),.85);
   P([21,38,24,29,27,25,25,32,31,29,25,38,23,45,18,49],0x462119,.78);
   P([31,23,34,23,32,30,29,32,26,39,26,34],linen,.71);
   P([33,24,34,28,30,34,28,44,24,49,31,46,35,35],0x261319,.69);
   P([37,23,40,23,37,30,37,35,33,41,34,32],0xb77342);
   P([40,22,42,22,47,30,46,38,43,33],0x55251a);
   L([16,40,20,32,24,29],1,cream);
   L([16,43,15,47,18,46,22,41],1.4,0xbe8856);
   L([26,39,27,34,30,30],1.1,0xf7cc86);
   L([39,24,42,28,43,33],1.22,linen);
   L([44,24,48,28,50,37],1,0xb75428);
   // A fraying stitched seam with small, uneven cross stitches and dark seepage.
   L([40,29,42,34,39,41,36,44,35,49],2.2,ink);
   L([42,33,41,40,36,46,37,51],1.4,0x811812);
   for(let j=0;j<5;j++){
     const x=41.2-.3*j*j,y=32+3*j;
     L([x-1.6,y-1,x+2,y+1],1.05,j<3?linen:0xb0693c);
   }
   L([14,40,12,46,14,50,21,53,33,54,44,50],1.8,ink);
   L([14,46,14,49,18,51,24,51],1.12,0x9e4122);
   L([28,18,22,18,19,21,19,25,22,26,29,19,25,25,24,35,21,39],3,ink);
   L([28,18,22,18,19,21,19,25,22,26,29,19,25,25,24,35,21,39],1.38,linen);
   L([27,17,35,18,41,16,41,20,35,22,26,21,26,18],3.6,ink);
   L([27,17,35,18,41,16,41,20,35,22,26,21,26,18],1.8,0xc58e48);
   L([27,17,35,18,39,17],1.3,white);
   L([27,20,35,21],1.1,cord);
   for(let x=28;x<39;x+=3)L([x,18,x+1,21],.85,leather,.95);
   L([30,21,32,24,30,28],1.2,cord);
 }else{
   // Dome and side panel. Short strokes follow the boards into the shadow.
   const steel=0xaba599,copper=0xd88e44,oak=0xa65d2c;
   L([9,33,10,24,14,17,19,14,24,14,45,19,51,21,54,28,55,40,44,51,12,46,9,43,9,33],1.8,ink);
   P([15,28,19,20,26,15,36,18,30,19,24,27],g(23,16,26,30,0xc68244,0x7c3917,0x341614),.88);
   P([29,28,36,18,43,19,40,22,34,24,30,31],0xa85221,.52);
   for(let j=0;j<3;j++){
     const x=20-j*2.2,y=19+j*4.6;
     L([x,y,x+22,y+4.8],1.55,0x2c1110,.86);
     L([x,y+1,x+9,y+3],.95,oak);
     L([x+13,y+3.8,x+19,y+5],.8,0xab5726);
     L([15,36+j*4,39,40+j*4],1.1,ink,.85);
   }
   P([45,35,49,26,52,26,54,34,51,40,46,44],0x54231c,.72);
   L([44,37,54,30],1.6,ink);L([45,40,54,33],.9,ink);
   L([45,39,53,33],.88,oak);
   L([45,47,53,40,54,33],1.2,0x9d4d27);
   // Taper the lit edge of the lid. No light source inside the chest.
   L([10,32,25,34,43,38,54,30],3.3,ink);
   L([10,31,25,33,43,37,54,29],1.55,0xba6731);
   L([12,31,21,32],1,cream);
   for(const x of [14,39]){
     const y=x===14?0:5;
     const band=[x,45+y,x-1,30+y,x,25+y,x+3,19+y,x+7,15+y,x+11,15+y];
     L(band,5.3,ink);L(band,3.3,g(x,16+y,x,46+y,0xab8963,0x6a625e,0x261c1c,0x756253),.92);
     P([x-2,26+y,x+1,20+y,x+5,16+y,x+10,14+y,x+6,17+y,x+4,20+y,x+1,27+y],steel,.83);
     L([x-1,26+y,x+1,21+y,x+5,16+y,x+9,15+y],1.4,cream);
     L([x-2,29+y,x-1,36+y],1.07,steel);
     L([x+1,32+y,x+2,42+y],.8,0x958171);
     for(let j of [25,36,43]){
       O(x-.4,j+y,1.37,1.33,ink);O(x-.65,j+y-.44,.8,.8,cream);
     }
   }
   L([24,32,25,25,29,20,35,17],3.8,ink);
   L([24,31,25,25,29,20,35,17],2.2,0x897961);
   L([24,27,27,21,31,18],1.1,white);
   L([14,45,42,50,53,41],2.3,0x302224);
   L([14,44,22,46,31,47],1.1,steel);
   L([36,48,42,49,48,44],1.15,0xc78e54);
   L([44,33,47,26,50,24,53,29],.98,0xc07743);
   L([49,39,53,36],1,0x9c4826);
   // Irregular brass escutcheon and deep keyway.
   P([20,32,24,30,31,33,32,39,29,44,23,43,20,39],ink);
   P([21,33,25,31,30,33,30,39,28,43,23,41],g(22,31,30,43,0xf0ce88,0x995c24,0x472217,0xc37b37));
   L([21,33,24,31,29,33],1.35,cream);L([22,35,23,40,27,42],1.05,copper);
   O(26,35.8,1.96,1.87,ink);P([25,36,27,36,28,40,25,40],ink);
   L([27,38,28,40,26,40],.76,copper);
 }
 const marks=finish();
 // The recess stays dark. Break up the smooth rim with slivers of rubbed brass.
 for(let j=0;j<64;j++)for(let i=0;i<64;i++){
   const p=(j*64+i)*4,x=i-31.5,y=j-31.5,r=hypot(x,y);
   marks[p+3]=base[p+3];
   if(r<28){
     // Glaze the shadows back through the brushwork, especially on worn iron.
     const glaze=[.15,.19,.24][id];
     for(let c=0;c<3;c++)marks[p+c]=round(marks[p+c]*(1-glaze)+base[p+c]*glaze);
     continue;
   }
   const key=max(0,(-.65*x-.76*y)/r);
   const glint=(r>=30&&r<31?1:r>=28.4&&r<29?.55:0)*key;
   const chip=.48+.34*sin(x*2.3+y*.71)+.18*cos(y*3);
   for(let c=0;c<3;c++)marks[p+c]=min(255,round(base[p+c]+[84,82,71][c]*glint*chip));
 }
 return marks;
};
