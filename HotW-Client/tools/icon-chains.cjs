// Four settings after the original ball chain. Coordinates are in the same
// 64-unit paint space as item-icons.cjs. Only the inset takes a stat colour.
'use strict';
module.exports=function chains({studio,g,colour,glassChain},stoneFor){
 const {cos,sin,PI,round,min}=Math;
 const list=[];
 for(let tier=1;tier<=5;tier++){
   for(let i=0;i<9;i++){
     const id=1012+(tier-1)*9+i;
     const stone=stoneFor(id);
     if(stone===null)continue;
     list.push([id,tier===1?glassChain(stone):pendant(tier,stone)]);
   }
 }
 return list;

 function pendant(tier,stone){
   const {poly:P,stroke:L,oval:O,wash,finish}=studio(2100+tier);
   const jewel=(v,b=0)=>colour(stone).reduce((n,c)=>n*256+min(255,round(c*v+b)),0);
   const [glint,light,body,shadow,edge]=[
     [0xdfd8cc,0x998e83,0x675d57,0x2c2323,0x131015],
     [0xffecc4,0xd8a164,0x936135,0x40201a,0x190f0e],
     [0xfff7ca,0xf4b14e,0xc27827,0x703318,0x281319],
     [0xffffe8,0xffce64,0xdc8421,0x793516,0x301213]
   ][tier-2];
   wash(35,35,25,tier===2?0x18181d:0x241110);
   // Paint each link along the chain's path. Its open centre and the
   // dark crossing under the next link are visible even at native size.
   function link(x,y,angle,w,h,thick){
     const c=cos(angle),s=sin(angle);
     const arc=(from,to)=>{
       const pts=[];
       for(let i=from;i<=to;i++){
         const u=cos(i*PI/6)*w,v=sin(i*PI/6)*h;
         pts.push(x+u*c-v*s,y+u*s+v*c);
       }
       return pts;
     };
     L(arc(0,12),thick+2.4,0x090508);
     L(arc(0,12),thick,g(x,y-h,x,y+h,light,shadow,body,shadow));
     L(arc(6,10),thick*.75,light);
     L(arc(7,9),thick*.42,glint);
     L(arc(2,4),thick*.44,body);
   }
   // A broad, faceted oval with a different outline from the glass bead.
   function faceted(x,y,w,h,chipped){
     const map=p=>p.map((v,i)=>i%2?y+v*h/10:x+v*w/10);
     const f=(p,...a)=>P(map(p),...a);
     f([-10,-2,-7,-8,0,-10,7,-8,10,-3,9,5,4,10,-5,9,-10,4],jewel(.57));
     f([-10,-2,-7,-8,0,-10,-4,-3],jewel(1.36,38));
     f([-4,-3,0,-10,7,-8,4,-3],jewel(.91,5));
     f([4,-3,7,-8,10,-3,5,2],jewel(1.22,16));
     f([10,-3,9,5,4,10,5,2],jewel(.77));
     f([-10,-2,-4,-3,-6,2,-5,9,-10,4],jewel(.85));
     f([-6,2,-4,-3,4,-3,6,3,0,8,-5,9],g(x-4,y-3,x+4,y+6,jewel(.16),jewel(.37),jewel(1.17)));
     f([-5,9,0,6,5,3,9,5,4,10],jewel(1.28,22));
     f([-9,-4,-7,-8,-2,-8,-5,-4],0xfffdfa);
     O(x+w*.5,y+h*.58,1.5,1.15,0xfff6ce);
     if(chipped)f([10,-2,5,2,10,4],edge);
   }
   if(tier===2){
     // A bent curb chain with a small, off-axis tin bezel.
     for(const a of [[0,15,.7],[8,22,.64],[17,26,.06],[25,30,.68],[62,1,2.12],[56,10,2.05],[50,19,2.3],[43,25,2.8],[36,29,2.52]])
       link(...a,6.3,3.7,3.1);
     L([27,30,30,37,35,27],6.5,edge);
     L([27,30,30,37,35,27],3.5,light);
     O(32,46,15.5,17,0x080609);
     O(32,46,14,15.8,g(21,34,44,54,light,glint,body,shadow,body,glint));
     O(32,46,11,13,edge);
     faceted(32,46,10,11.7,true);
     L([20,44,21,39,24,36],2.05,glint);
     L([18,45,19,51,22,54],2.5,0x663825);
     L([25,55,23,58],2.5,light);
     L([37,36,39,33],2.9,glint);
     L([42,51,44,53],2.1,body);
   }
   if(tier===3){
     // The long link in a Figaro leads into a scuffed horizontal nameplate.
     for(const a of [[-1,13,.93],[4,21,.99],[9,27,.6],[55,18,2.3],[61,11,2.21],[64,4,2.1]])
       link(...a,4.7,3.5,2.85);
     link(14,33,1.02,8,4.3,3.1);
     link(51,26,2.25,8,4.2,3.1);
     P([4,33,54,25,63,32,61,50,10,60,3,54],0x070508);
     P([5,35,54,26,61,33,60,49,11,58,5,53],g(19,28,25,58,light,body,glint,shadow,body,edge));
     P([7,36,55,28,59,32,57,46,11,54,6,49],g(8,35,57,46,glint,light,body,shadow,light,shadow));
     L([7,48,11,53,56,45],1.9,0x4e2e1e);
     L([6,36,29,32,53,28],1.74,glint);
     L([12,55,55,47],1.56,light);
     P([9,43,19,40,14,44,11,45],0x80613f);
     P([50,34,57,33,53,36,46,38],0x5e4530);
     P([15,43,30,24,48,36,36,55],edge);
     P([17,43,30,26,47,36,35,53],g(25,26,41,51,glint,body,shadow,light));
     P([20,43,30,29,44,36,35,51],edge);
     P([21,43,30,30,43,36,35,50],jewel(.6));
     P([21,43,30,30,30,37],jewel(1.32,27));
     P([30,30,43,36,36,39,30,37],jewel(.94));
     P([35,50,36,39,43,36],jewel(1.25,22));
     P([26,42,30,36,37,38,35,45],g(31,37,34,45,jewel(.2),jewel(.56)));
     L([27,37,30,33],2.44,0xfffffa);
     O(38,42,1.53,1.11,0xfff5d5);
   }
   if(tier===4){
     // Twisted pawnshop rope and a long fluted gold drop.
     for(const side of [-1,1]){
       const x=i=>32+side*(4+3.65*i), y=i=>23-1.25*i-.20*i*i;
       L([x(0),23,x(5),y(5),x(10),y(10)],10,edge);
       for(let i=9;i>=0;i--){
         const u=x(i),v=y(i);
         const pts=[u-3*side,v-4,u+side,v-1,u+1.6*side,v+4];
         L(pts,5.5,edge);L(pts,4.1,body);
         L(pts.slice(0,4),3.2,light);
         O(u-side,v-2.4,1.85,1.69,glint);
       }
     }
     O(32,22,7,9,edge);
     O(32,21,5.8,8,g(26,21,38,21,body,glint,light,shadow,body));
     P([32,15,43,26,51,42,49,53,40,61,29,63,17,57,12,46,16,32],0x080407);
     P([32,17,44,29,50,42,47,52,38,60,29,61,18,56,14,45,18,33],
         g(18,29,46,55,glint,light,shadow,edge,light,shadow));
     for(let i=0;i<16;i++){
       const a=i*PI/8;
       const v=cos(a),w=sin(a),r=18+Math.max(0,-w)**5*7;
       L([32+v*12,43+w*12,32+v*r,43+w*r],3.3,shadow);
       L([31+v*13,42+w*13,31+v*r,42+w*r],1.68,i<4?light:glint);
     }
     O(32,43,13.6,16,edge);
     O(32,43,12.4,14.8,g(21,31,45,55,glint,body,edge,glint));
     O(32,43,11.25,13.5,0x0d0809);
     faceted(32,43,10.45,12.5,false);
   }
   if(tier===5){
     // Heavy, flat-cut Cuban links. The square box lock is part of the chain.
     const metal=g(18,13,43,54,light,glint,body,shadow,light,body,edge);
     for(let i=-3;i<=3;i++){
       const x=32+i*11,y=34-i*5.6;
       if(!i)continue;
       P([x-17,y-7,x-9,y-13,x+6,y-14,x+16,y-6,x+15,y+7,x+7,y+13,x-8,y+13,x-15,y+7],0x0d0808);
       P([x-15,y-5,x-8,y-12,x+5,y-12,x+14,y-6,x+13,y+6,x+6,y+11,x-7,y+11,x-13,y+6],
          g(x-7,y-10,x+6,y+9,glint,body,shadow,light,body));
       L([x-12,y+4,x-13,y-4,x-7,y-11,x,y-11],2.4,glint);
       P([x-8,y-3,x+4,y-5,x+8,y+3,x-5,y+6],edge);
       P([x-13,y-9,x-4,y-12,x+7,y+3,x,y+7],g(x-10,y-8,x+3,y+5,body,light,glint,shadow));
       L([x-3,y+9,x+8,y+8],2,light);
     }
     P([6,25,43,6,59,43,20,62],0x0e0707);
     P([8,26,42,9,57,42,21,60],metal);
     L([9,27,41,10,50,29],2.7,glint);
     L([21,57,54,41],2.5,light);
     P([13,28,41,14,52,41,23,54],shadow);
     P([15,29,40,16,50,40,24,52],g(21,27,45,46,edge,body,glint,light));
     P([16,29,40,18,49,39,24,50],0x12080a);
     P([18,30,39,20,47,38,25,48],jewel(.69));
     P([18,30,39,20,36,27,26,32],jewel(1.32,29));
     P([18,30,26,32,29,41,25,48],jewel(.94));
     P([25,48,29,41,41,35,47,38],jewel(1.27,15));
     P([39,20,47,38,40,35],jewel(.55));
     P([25,32,36,26,41,36,29,42],g(29,30,37,40,jewel(.18),jewel(.42),jewel(.92)));
     L([23,29,30,26],2.55,0xffffff);
     L([38,41,42,39],1.6,0xfff6cf);
   }
   // Same upper-left shadow for every stat on this setting.
   for(let i=0;i<5;i++)P([0,0,25-i,0,15-i,19-i,0,23-i],0x050305,.19);
   return finish();
 }
};
