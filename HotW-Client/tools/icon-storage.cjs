// Storage items and supplies. See icon-hud.cjs for the empty sockets and loot seals.
module.exports=({studio,g})=>{
 const ink=0x0c0709,brass=0xba874a,bone=0xeedaa7;
 function bag(){
   const {poly:P,stroke:L,oval:O,wash,finish}=studio(70);
   wash(22,19,32,0x583626);
   const hemp=g(10,26,55,45,0x806046,0xc1a475,0x856044,0x503429,0x291d1d);
   // The heavy body pulls the fabric down beneath the knotted neck.
   P([10,52,6,41,10,29,23,19,16,9,19,4,29,6,38,2,48,7,40,18,54,29,60,46,56,56,39,62,18,59],ink);
   P([12,51,8,41,12,30,26,19,37,18,51,29,57,46,54,54,38,59,19,56],hemp);
   P([18,54,11,46,9,38,14,30,26,21,17,36,25,29,18,44,32,55,46,52,38,59],0x4a2d22,.78);
   P([27,21,23,29,17,35,20,29,12,36,15,30],0xffdf9f,.77);
   P([28,21,33,20,42,32,31,25,30,34,24,42],0xffdb92,.55);
   P([34,20,40,23,48,37,50,51,45,45,44,32],0x2a1b18,.85);
   L([34,21,37,28,37,32],2,0x432616);
   L([39,22,46,27,52,34,55,45],1.6,0xc69660);
   P([25,18,18,8,19,5,28,8,39,4,46,8,37,18],hemp);
   P([21,8,29,9,37,6,42,8,33,12,35,17,29,16],0x281717);
   L([20,6,28,8,38,5],2,bone);
   L([24,18,37,15,39,19,26,22,22,20,16,23,15,28,21,28,24,20,22,33],4,ink);
   L([23,18,37,15,39,19,26,22,22,20,16,23,15,28,21,28,24,20,22,33],1.9,0xd59449);
   L([24,18,31,16],1.6,0xffe391);
   P([27,40,37,36,42,47,31,51],0x301c19);
   P([27,39,36,36,40,45,31,49],g(28,41,41,44,0x986144,0x613322));
   for(let i=0;i<3;i++)L([28+i*1.5,41+i*3,25+i*1.5,42+i*3],1.35,bone);
   L([12,47,18,53,23,54],1.4,brass);
   L([44,53,53,45,56,42],2,ink);
   return finish();
 }
 function belt(){
   const {poly:P,stroke:L,oval:O,wash,finish}=studio(71);
   wash(34,30,33,0x4f352c);
   const hide=g(21,22,30,55,0xa3603b,0x64341e,0x361919,0x180e10);
   const metal=g(19,23,39,44,bone,brass,0x674125,0xe3b363);
   O(32,27,31,22,ink);O(32,26,29,19,hide);
   O(32,24,26,14,g(28,11,30,30,0x321817,0x140c11,0x08060a));
   L([5,20,12,14,22,10,34,8,47,10,55,15],1.7,0xdc9458);
   for(let i=0;i<3;i++)O(17+7*i,18-i,1.6,1.9,0x050405);
   P([2,24,20,31,44,26,60,17,61,34,48,45,21,54,4,46],0x261514);
   L([3,25,18,32,42,28,57,21],2,0xcc7746);
   // Snapped pockets sit either side of the buckle.
   function pouch(x,y,w,h){
     P([x-2,y,x+w-2,y-6,x+w+3,y+h-4,x+4,y+h+2,x,y+h-2],ink);
     P([x,y,x+w-3,y-4,x+w+1,y+h-6,x+5,y+h-1],g(x,y,x+w,y+h,0xbe7041,0x63321f,0x341617,0x190d11));
     L([x+1,y+4,x+6,y+h-3,x+w-4,y+h-6],1.7,0xc58151);
     L([x,y+6,x+8,y+12,x+w-2,y+4],3,ink);
     P([x-1,y,x+w-3,y-4,x+w-1,y+4,x+8,y+11,x+1,y+8],g(x,y,x+5,y+11,0xce8354,0x744022,0x432318));
     L([x,y,x+w-5,y-4],1.8,0xe9ae6a);O(x+8,y+7,2.4,2.5,0x271112);O(x+7.5,y+6,1.6,1.6,bone);
   }
   pouch(5,32,16,25);pouch(42,25,17,28);
   L([22,31,39,26,43,43,26,49,22,31],8,ink);
   L([22,31,39,26,43,43,26,49,22,31],4.8,metal);
   L([20,30,37,25],1.6,0xffebae);L([23,33,26,45],1.3,0xffcd79);
   L([25,40,36,36],4,ink);L([25,39,35,36],2.4,bone);
   L([30,50,39,47],1.6,brass);return finish();
 }
 // The F4 remains carry ammunition. The escape reward is a broken fragment
 // of the cartridge. Both use ordinary stacks in the loot window.
 function rounds(size){
   const {poly:P,stroke:L,oval:O,wash,finish}=studio(30+size);
   wash(35,32,29,0x553426);
   const pitch=13+size*3;
   for(let i=0;i<(size===2?2:3);i++){
     let x=8+i*pitch-(i===1?2:0)+(size===2?6:0),y=37+i*6+(i===1?6:0);
     const length=21+size*4, wide=5+.6*size;
     const casing=g(x-wide,y-wide,x+wide,y+wide,0x542810,0xeab55a,0xffeb99,0x8e4b1c,0x32140c);
     const lead=g(x+14,y-22,x+23,y-13,0x4f2820,0xe09357,0xffdec2,0x924128,0x431b16);
     L([x,y,x+length,y-length],wide*3.2,ink);
     L([x+length-9,y-length+9,x+length,y-length],wide*2.27,lead);
     if(size)P([x+length-4,y-length-4,x+length+9,y-length-9,x+length+4,y-length+4],lead);
     const a=x+length-7,b=y-length+7;
     P([x-wide,y-wide,a-wide,b-wide,a+wide,b+wide,x+wide,y+wide],casing);
     L([a-wide,b-wide,a+wide,b+wide],1.4,0xffdc7c);
     L([x-wide+3,y-wide-3,x+wide+3,y+wide-3],2,0x452115);
     O(x,y,wide+1,wide+1,0xdda658);O(x,y,wide,wide,0x824722);
     O(x,y,wide*.54,wide*.54,ink);O(x,y,wide*.31,wide*.31,bone);
   }
   return finish();
 }
 function fragment(){
   const {poly:P,stroke:L,wash,finish}=studio(74);
   wash(30,29,26,0x3c454a);
   P([7,22,36,5,56,16,57,42,42,54,35,48,25,58,9,52],ink);
   P([9,22,36,7,54,17,27,32],g(15,18,48,21,0xbcb49b,0x777c7b,0x393845));
   P([9,23,27,32,25,55,11,49],g(12,24,25,50,0x636769,0x241e26));
   P([28,33,54,18,54,41,44,46,40,39,36,46,27,54],g(42,20,49,43,0x38444b,0x110e17));
   L([9,22,27,32,53,17],2,0xe3d7ac);
   L([14,20,29,12,34,15,40,12],2,ink);
   L([32,33,41,28],2.4,0xffead1);L([45,26,48,23,48,34],2.4,0xffead1);
   for(let i=0;i<3;i++)L([14+4*i,40+2*i,14+4*i,48+2*i],2.3,brass);
   return finish();
 }
 return {items:[[70,bag()],[71,belt()]],supplies:[[30,rounds(0)],[31,rounds(1)],[32,rounds(2)],[74,fragment()]]};
};
