// West Wood teller fascia. Coordinates shared with HudUI.Atm, drawn at HUD scale.
const {png,root}=require('./creature-render.cjs');
const w=448,h=344,buf=Buffer.alloc(w*h*4);
const {sin,cos,min,max,abs,hypot}=Math;
let seed=822;
const rand=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
for(let y=0;y<h;y++) for(let x=0;x<w;x++){
 const edge=(a,b,c,d)=>min(x-a,c-x,y-b,d-y);
 const e=edge(0,0,w-1,h-1),cut=min(x,w-1-x)+min(y,h-1-y);
 const pits=sin(x*.11+y*.05)+cos(x*.021-y*.2)+cos(.017*x+y*.04)+rand()*.72;
 let c=[59,57,52],l=.96+.06*sin(x*.31+y*7)+.17*rand()-.31*y/h;
 if(pits>2.21)c=[67,50,38];
 if(pits>2.8&&rand()<.57)c=[97,65,41];
 if(e<9){l*=e===1||e===7?.2:e===2||e===6?1.64:.74;c=[90,73,57];}
 if(e<1||cut<7)l=.11;
 if(e>10&&e<15)l*=e===11?1.1:.4;
 if(y>16&&y<49&&x>15&&x<w-16)l*=x<101?.42:.72;
 if(y===48||y===49)l*=y===48?.15:1.5;
 if(edge(117,23,206,39)>=0)l*=x%6===0?1.49:x%6<4?.13:.91;
 // Feed slit and pilot lamp.
 let slit=edge(261,23,385,39);
 if(slit>=0){l*=slit===0?.25:slit===1?1.54:slit===2?.6:slit>4?.14:.87;if(y===36)c=[138,126,90];}
 const r=hypot(x-246,y-31);
 if(r<6)c=r>4?[17,13,10]:r<2?[247,169,88]:[115,41,17];
 const bezel=edge(20,54,427,162);
 if(bezel>=0){
   c=[54,50,41];l*=bezel===1?1.84:bezel<3?.31:bezel<8?(y>116?1.26:.55):.18;
   if(bezel>=11){
     const v=1-((x-224)/216)**2-((y-108)/78)**2;
     c=[14,39,30];l=(.69+.39*v)*(y%3?.94:.79)+.055*rand();
   }
 }
 if(edge(20,168,427,325)>=0)l*=.31;
 for(const sx of [13,w-14])for(const sy of [13,h-14]){
   const dx=x-sx,dy=y-sy,r=hypot(dx,dy);
   if(r<5){c=[102,88,68];l*=r>3.8||abs(dx+dy)<1?.15:dy<0?1.25:.61;}
 }
 buf.set([...c.map(a=>Math.floor(a*l)),cut<6?0:255],(y*w+x)*4);
}
png(root+'Resources/HotW/Hud/CashMachine.png',1,1,[buf],w,h);