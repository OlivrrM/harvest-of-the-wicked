// West Wood utility works. Paint the hardware, bands, vents, shelves and signage
// at 56 texels per tile. Only the main silhouette breaks the surface.
const fs=require('fs'),{png,root}=require('./creature-render.cjs');
const dir=root+'Art/World/WestWood/Joinery/',{sin,cos,min,max,floor,abs,hypot,PI}=Math;
let seed=91241;
const random=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
const size=640,density=56;
const atlas=Buffer.alloc(size*size*4),columns=Array(size).fill(0),cache=new Map();
// Hand-painted block lettering. Measure each stroke at the actual texel
// centre, with a narrow edge ramp to preserve sloped strokes under rotation.
const glyphs={
 P:[[.12,.92,.12,.09,.63,.09,.84,.17,.89,.34,.81,.48,.64,.55,.12,.55]],
 A:[[.08,.92,.44,.09,.57,.09,.93,.92],[.23,.64,.77,.64]],
 W:[[.05,.09,.23,.92,.32,.92,.5,.38,.68,.92,.76,.92,.95,.09]],
 N:[[.1,.92,.1,.09,.88,.92,.88,.09]],
 C:[[.91,.26,.79,.12,.56,.07,.3,.11,.12,.26,.08,.56,.18,.8,.36,.91,.68,.91,.89,.76]],
 S:[[.87,.21,.72,.1,.4,.08,.16,.2,.15,.37,.31,.46,.72,.54,.88,.67,.82,.84,.61,.92,.31,.91,.1,.78]],
 H:[[.1,.08,.1,.92],[.9,.08,.9,.92],[.1,.48,.9,.48]],
 $:[[.84,.26,.76,.19,.5,.15,.26,.19,.13,.26,.14,.36,.27,.43,.73,.54,.88,.62,.87,.72,.78,.8,.55,.85,.28,.82,.09,.74],[.5,.014,.5,.98]],
 '*':[[0,.32,.24,0,.76,0,1,.32,.5,1,0,.32,1,.32],[.24,0,.34,.32,.5,1,.66,.32,.76,0],[.34,.32,.5,0,.66,.32]]
};
// Broad sign-writer's slabs on the fascia. The machine uses a separate
// straight-sided stencil, with clipped corners on the A and a stepped M.
const fasciaLetters={
 P:[...glyphs.P,[0,.09,.3,.09],[0,.92,.33,.92]],
 A:[...glyphs.A,[0,.92,.24,.92],[.76,.92,1,.92],[.29,.09,.55,.09]],
 W:[...glyphs.W,[0,.09,.22,.09],[.78,.09,1,.09]],
 N:[...glyphs.N,[0,.09,.24,.09],[.75,.09,1,.09],[0,.92,.24,.92],[.75,.92,1,.92]]
};
const terminalLetters={
 A:[[.09,.94,.09,.28,.27,.08,.73,.08,.91,.28,.91,.94],[.09,.56,.91,.56]],
 T:[[.04,.08,.96,.08],[.5,.08,.5,.94]],
 M:[[.06,.94,.06,.08,.32,.08,.32,.28,.5,.28,.5,.54],
    [.94,.94,.94,.08,.68,.08,.68,.28,.5,.28]]
};
function stroke(x,y,a,b,c,d){
 const dx=c-a,dy=d-b,k=max(0,min(1,((x-a)*dx+(y-b)*dy)/(dx*dx+dy*dy)));
 return hypot(x-a-k*dx,y-b-k*dy);
}
function ink(x,y,text,left,top,width,height,gap,weight){
 // The pavement board was lettered by hand, with a dry, leaning brush.
 if(text==='CASH'){
  x+=(y-top-height*.5)*.21;
  weight+=.14*cos(x*1.35+y*.29);
 }
 const pitch=(width+gap)/text.length,i=floor((x-left+gap/2)/pitch);
 if(i<0||i>=text.length)return 0;
 if(text==='CASH')y+=[.25,-.43,.24,.73][i];
 const font=text==='ATM'?terminalLetters:text==='PAWN'?fasciaLetters:glyphs;
 const paths=font[text[i]],w=pitch-gap;
 let r=100;
 for(const path of paths)for(let j=2;j<path.length;j+=2)
  r=min(r,stroke(x-left-i*pitch,y-top,path[j-2]*w,path[j-1]*height,path[j]*w,path[j+1]*height));
 return min(1,max(0,weight+.55-r));
}
function blend(c,b,t){return c.map((z,i)=>z+(b[i]-z)*t);}
function paint(key,X,Y,W,H,phase){
 const u=(X+.5)/W,v=(Y+.5)/H,edge=min(X,W-1-X,Y,H-1-Y);
 let c=[79,62,52],light=.89+random()*.17+.056*sin(X*3+Y*.06)+.031*sin(7*X+Y*.13);
 if(key==='pole'||key==='beam'||key==='split'){
  const a=key==='beam'?Y:X,b=key==='beam'?X:Y;
  const k=a+.58*sin(b*.068)+.29*cos(b*.19+a*.55);
  c=[76,61,52];
  light*=.83+.18*sin(k*2.8)+.13*cos(k*5.4+b*.064)+.08*sin(b*.32);
  if(abs(k-2.2-.49*sin(b*.031))<.39 && cos(b*.09)>.03)light*=.34;
  if(key==='pole' && (Y===8||Y===9||Y===14||Y===H-17))c=Y===8?[109,99,85]:[38,35,32];
  if(key==='beam' && abs(X-W/2)<3)c=X%5===0?[86,79,70]:[39,34,32];
  if(key==='pole' && v>.7)light*=1-(v-.7)*1.1;
  if(key==='split' && v<.2)c=[116,88,60];
 }else if(key==='porcelain'){
  c=[96,107,99];
  light*=.74+.41*cos(3*(u-.31));
  if(Y%4===2||Y===H-2)light*=.42;
  if(Y%4===1)light*=1.32;
 }else if(key==='rail'){
  const a=min(X,W-1-X),p=(X+5)%12;
  let rung=Y<3||Y>=9&&Y<12||Y>=H-8&&Y<H-5;
  if(a>1&&!rung&&(p>=3||Y>=H-5))return [0,0,0,0];
  c=[50,47,45];
  light*=rung?(Y===0||Y===9||Y===H-8?1.73:.67):p===0?1.42:p===1?.87:.47;
  if(Y===12)light*=.42;
  if((Y===10||Y===H-7)&&p===1)c=[106,87,67];
  if(random()<.075)c=[82,54,37];
 }else if(key==='marquee'){
  c=blend([23,22,23],[177,159,119],ink(X,Y,'ATM',7,1.6,W-15,H-4,3.1,.95));
  if(edge===0)c=[61,52,41];
  if(edge===1&&X%9===3)light*=.62;
 }else if(key==='cashpoint'){
  c=[61,58,52];
  if(Y<13){
   c=[37,33,31];
   if(Y===11)c=[19,21,21];
  }else if(Y>=15&&Y<36&&X>=4&&X<=27){
   const dx=X-15,dy=Y-25;
   c=Y===35||X===27?[111,102,83]:[24,23,22];
   // Recessed, bowed phosphor tube, bleached centre and a single waiting cursor.
   const radius=(dx/9)**4+(dy/7.3)**4;
   if(radius<1.34)c=[12,13,12];
   if(radius<1){
    c=blend([20,26,24],[86,102,63],.7*(1-radius));
    if(Y%2)light*=.68;
    if(Y===28&&X>=10&&X<=13)c=[181,185,112];
    if(Y===21&&X>9&&X<19)light*=1.23;
   }
  }else if(X>29&&X<W-3&&Y>=17&&Y<=31){
   c=Y===21?[147,134,100]:Y===22||Y===23?[10,12,10]:[44,43,39];
   if(Y===28&&X>32&&X<W-6)c=[120,106,66];
  }else if(Y>17&&Y<34&&X<4&&Y%4<2)c=[126,118,96];
  if(edge===0||Y===12||Y===37)light*=.44;
  if(random()<.037)c=[74,50,36];
 }else if(key==='safe'){
  c=[60,59,54];
  if(edge<2||Y===12||Y===H-7)light*=.56;
  if(X>7&&X<W-8&&Y>=4&&Y<10)c=Y===4?[124,109,90]:Y===9?[83,74,63]:[17,16,15];
  if(Y>16&&Y<27&&X>6&&X<16)c=hypot(X-11,Y-21)<3?[94,87,73]:[35,33,29];
  if(X>W-10&&Y>16&&Y<H-9&&Y%3===0)c=[22,20,19];
  if(v>.67&&random()<.25)c=[77,54,40];
 }else if(key==='casing'||key==='enamel'){
  c=[59,56,49];light*=.8+.16*cos(X*.12+Y*.017);
  if(edge<2||u>.7&&Y%3===0&&v<.5)light*=.58;
  if(random()<.08)c=[76,48,30];
 }else if(key==='keypad'){
  const k=X%5,j=Y%5;
  c=[37,35,32];
  if(X>4&&X<W-3&&k<4&&j<4)c=j===0?[134,122,97]:j===3?[50,44,42]:[96,87,69];
  if(X>=W-8&&Y<5)c=[80,49,40];
  if(X>9&&X<15&&Y<5)light*=.42;
 }else if(key==='mat'||key==='kilim'||key==='carpet'){
  const rug=key==='kilim',red=key==='carpet',f=min(X,W-1-X);
  if(f<3&&(Y%5===0||random()<.29))return [0,0,0,0];
  c=red?[85,45,42]:rug?[67,50,43]:[48,40,35];
  if(red){
   const i=abs(X-W*.5),j=abs(Y-H*.5),q=i+.86*j,l=abs(q-26);
   if(edge<13)c=edge===3||edge===10?[131,94,65]:edge===0||edge===12?[41,27,25]:abs(5-(X+Y)%11)<1.8?[105,72,50]:[52,35,32];
   else if(l<3||q<7||abs(q-37)<1.4)c=[124,81,58];
   else if(l<6||q<21||X%21===8&&Y%17===10)c=[54,35,32];
   if(hypot(X-21,Y-35)<11+random()*5||sin(.062*X+Y*.097)>.92)light*=.73;
  }else if(edge===3||edge===7||f<2)c=rug?[99,74,53]:[80,63,47];
  else if(edge>9){
   if(rug&&abs(abs(X%28-14)+abs(Y-H*.5)-10)<2.5)c=[96,61,46];
   if(!rug&&Y%4===1)light*=.61;
  }
  light*=.88+.11*sin(X*.19+Y*.12)+.064*sin(Y*2.86);
  if(random()<.14)light*=.52;
 }else if(key==='stone'||key==='robe'||key==='idol'||key==='plinth'){
  const a=abs(2*u-1);
  c=[78,74,67];
  light*=.91+.08*sin(Y*.25+X*.73)+.065*cos(X*5+Y*.09);
  if(key==='idol'){
   const t=a+.77*abs(v-.57);
   if(t<.73&&v>.19)c=t<.53?[19,17,18]:[44,42,38];
   if(a<.43&&v>.47&&v<.61&&a>.16)c=[101,96,79];
   if(t>=.73&&t<.93&&v>.2)light*=1.32;
  }
  if(key==='robe'){
   light*=.75+.21*sin(X*2.3+v*5)+.1*sin(X*3.1-v*2);
   if(abs(a-v)<.13)light*=1.66;
  }
  if(key==='plinth'&&(Y===2||Y===H-3))light*=.4;
  if((Y+floor(X*.67))%19===1&&random()<.69)light*=.48;
  if(v>.75&&random()<.42)c=[56,54,40];
 }else if(key==='slag'){
  // Clinkers, cracked brick and burnt metal fragments. Mottle each facet at the atlas pitch.
  const px=X+floor(Y*.37), py=Y+floor(X*.16);
  const cell=floor(px/9)+19*floor(py/7);
  c=sin(cell*23)>.54?[87,50,37]:sin(cell*31)>.23?[65,60,54]:[46,43,42];
  const crack=min(px%9,py%7);
  light*=crack===0?.38:crack===1?1.4:.87;
  if(sin(X*17+Y*6)>.91)light*=.5;
 }else if(key==='oil'){
  c=[57,51,47];
  light*=.72+.28*sin(X*.39)+random()*.23;
  if(Y===3||Y===H-5)c=[88,70,53];
  if(Y===4||Y===H-4)c=[23,19,18];
  if(random()<.17)c=[81,46,26];
  if(v>.54&&v<.7&&X>1&&X<W-2)c=[111,92,62];
 }else if(key==='latch'){
  c=Y<3?[95,60,38]:[63,44,33];
  if(Y===3)c=[23,21,17];
  if(Y>1&&Y<7&&abs(X-W/2)<2)c=Y===2||Y===6?[114,103,73]:[37,34,29];
 }else if(key==='shade'){
  c=Y<2||X%7===0?[44,34,26]:[146,116,77];
 }else if(key==='pawn'||key==='cash'||key==='money'){
  const fascia=key==='pawn',coin=key==='money';
  const border=coin?3:fascia?3:4;
  c=coin?[70,35,30]:fascia?[135,118,94]:[114,100,80];
  light*=.92+.074*sin(Y*1.2)+.05*cos(.36*X)+.05*sin(X*.67+Y*.18);
  if(edge<border)c=edge===0?[37,26,22]:edge===1?[98,69,49]:edge===2?[63,41,32]:[142,116,83];
  else if(coin){
   const mark=ink(X,Y,'$',4,4,W-9,H-9,4,1.7);
   c=blend(c,[155,132,87],mark);
   if(edge===4)c=[110,85,61];
  }else if(fascia||Y<21){
   const mark=fascia?ink(X,Y,'PAWN',8,4,W-17,H-9,5,1.48):ink(X,Y,'CASH',6,6,W-13,12,2.2,1.09);
   c=blend(c,[72,23,20],mark);
  }else if(edge>=6&&Y>=21){
   c=blend([56,31,27],[168,135,81],ink(X,Y,'*',10,23,W-21,H-33,3,.78));
  }
  if((X===4||X===W-5)&&(Y===4||Y===H-5))c=[30,24,21];
  if(random()<.092)light*=.61;
  if(Y>H-6)light*=.79;
 }else if(key==='clock'){
  const a=X-W*.5,b=Y-W*.5,r=hypot(a,b);
  c=edge<2?[32,21,19]:edge===2?[101,72,43]:[65,40,28];
  light*=.9+.08*cos(X*1.7+Y*.051);
  if(r<W*.45){
   c=r>W*.42?[31,22,18]:r>W*.38?[134,95,54]:[177,151,111];
   if(r>W*.31&&r<W*.38&&abs(sin(Math.atan2(a,b)*6))<.21 || r<W*.32&&(a<=0&&abs(b-a*.37)<.92||b<0&&abs(a+b*.55)<.76))c=[34,23,20];
  }
  if(Y>=W&&Y<H-5&&abs(a)<W*.35){
   const d=hypot(a,Y-H+15);
   c=d<6||abs(a)<1&&Y<H-14?[137,97,48]:[29,22,19];
   if(d<6)light*=1-.07*a;
   if((X+Y)%24<2)light*=1.55;
  }
 }else if(key==='woofer'){
  const r=hypot(X-W*.5,Y-H*.63);
  c=r<3?[99,88,79]:r<W*.21?[36,30,32]:r<W*.26?[21,18,19]:r<W*.3?[71,63,55]:v<.29&&abs(u-.5)<.16?[21,18,19]:[47,37,34];
  if(v<.29&&abs(u-.5)<.16&&Y%4===0)light*=1.6;
 }else if(key==='notice'){
  c=edge<2?[36,29,25]:Y===4||Y===5?[97,35,27]:Y>7&&Y%2===0&&X>3&&X<W-4?[61,50,42]:[146,127,93];
 }else if(key==='meter'){
  c=[61,61,60];
  if(Y>22&&X%4<2)c=[24,20,21];
 }else if(key==='fuse'){
  // Weathered metal enclosure, recessed vents, porcelain fuses and side latch.
  c=[59,58,55];
  if(edge===1||Y===H-4)c=[35,33,32];
  if(edge===2)c=[87,80,69];
  if(X>=4&&X<W-4&&Y>=5&&Y<=10)c=Y%2?[24,24,23]:[83,79,67];
  if(Y>=13&&Y<=20&&X>=4&&X<W-4){
   c=[30,26,25];
   if(Y>13&&Y<20&&(X-5)%4<2)c=Y===14||Y===19?[87,62,40]:[132,123,98];
  }
  if(X>=W-3&&abs(Y-H*.61)<3)c=[93,70,46];
  if(random()<.08)c=[74,48,35];
 }else if(key==='register'){
  // Dim segmented readout, paper curling over the left guide.
  c=[63,62,53];
  if(edge<2)light*=edge===0?.41:1.47;
  if(Y>=2&&Y<H-2&&X>=8&&X<W-2){
   c=[17,25,22];
   const seg=(X-9)%4;
   if(X>8&&X<W-3&&Y>2&&Y<H-3&&(seg===0||seg===2||seg===1&&(Y===3||Y===H-4)))c=[134,152,102];
  }
  if(X>=2&&X<7&&Y<H*.68)c=Y%3?[176,158,117]:[126,111,86];
 }else if(key==='drawer'||key==='keys'){
  c=[52,50,47];
  if(key==='drawer'&&Y>=2&&Y<H-2&&X>2&&X<W-3)c=Y===2?[20,18,18]:Y===3?[106,101,84]:[64,61,56];
  if(key==='keys'&&Y>H*.51&&Y<H-2&&X>2&&X<W-3){
   c=X%3===0||Y%3===0?[28,25,22]:X>W-8?[99,45,37]:[131,117,92];
   if(Y%3===1)light*=1.32;
  }
 }else if(key==='deck'){
  c=[72,68,61];
  if(edge<2)light*=edge===0?.43:1.37;
  if(X>=3&&u<.69&&Y>=2&&Y<H-2){
   c=Y===2?[17,17,17]:[34,32,30];
   if(Y===4&&X>4&&u<.6)c=[123,117,97];
  }else if(u>.73&&u<.91&&Y===3)c=[149,64,35];
  else if(u>.74&&u<.93&&Y===H-4)c=[18,16,16];
 }else if(key==='case'){
  c=[82,51,38];
  if(Y===4||Y===H-3)c=[29,20,18];
  if(Y===3)light*=1.31;
  if(X===3||X===W-4)light*=.43;
  if(abs(X-W/2)<2&&Y>2&&Y<8)c=Y===3?[166,132,75]:Y===5?[55,36,26]:[107,79,47];
  if(edge<2&&min(X,W-1-X)<4)c=[113,92,57];
 }else if(key==='firebrick'){
  const course=floor(Y/6),a=(X+course%2*7)%15,b=Y%6;
  c=sin(course*7+floor((X+course%2*7)/15)*4)>.34?[84,51,40]:[69,48,43];
  light*=.88+random()*.32;
  if(a===0||b===0)c=[36,31,30];
  else if(b===1||a===1)light*=1.25;
  else if(b===5||a===14)light*=.74;
  const margin=min(X,W-1-X);
  if(margin<3||Y<4||Y>H-5){
   c=[51,47,46];
   if(margin===1||Y===1||Y===H-4)c=[86,75,66];
   if(margin===1&&Y%10===3)c=[31,28,29];
  }
  light*=.48+.44*sin(v*PI);
 }else if(key==='radio'){
  c=[38,32,29];
  if(edge===0||Y===H-2)c=[18,15,16];
  else if(edge===1)c=[105,78,57];
  else if(v<.41){
    c=Y===2?[151,129,88]:[70,60,46];
    if(X%3===1&&v<.34)light*=.46;
    if(X===floor(W*.66))c=[201,118,62];
  }else if(u>.71){
    c=hypot(X-W*.83,Y-H*.65)<2?[143,134,115]:[41,34,32];
  }else c=(X+Y%2)%2?[77,67,57]:[27,22,21];
 }else if(key==='rifle'){
  c=[47,32,27];
  light*=1.05+.105*sin(X*2.53+.036*Y)+.085*sin(Y*.19);
  if(X%9===2)light*=.61;
  // Three different guns, from muzzle to walnut butt, behind a glazed door.
  for(let i=0;i<3;i++){
   const a=X-(11+14*i)+(Y-33)*[.042,-.034,.058][i],m=[7,12,9][i];
   if(Y<m||Y>H-6)continue;
   if(a>-2.2&&a<1&&Y<48)c=a<-.9?[40,38,38]:a<.42?[163,154,136]:[82,79,73];
   if(Y===m+2&&abs(a)<2||Y===m+9&&abs(a)<1.8)c=[83,78,69];
   if(Y>m+13&&Y<39&&a>-.45&&a<(i===1?3:2))c=a>.8?[75,46,32]:[136,91,55];
   if(Y>=38&&Y<=48&&abs(a)<2.3)c=a<-.45?[86,78,72]:a<.72?[168,149,122]:[61,55,48];
   if(Y>=43&&Y<49&&a>=2&&a<5&&(a>4||Y===48||Y===43))c=[111,95,72];
   if(Y>47&&a>-1.85&&a<min(5,1+(Y-47)*.34))c=Y===H-6?[23,21,20]:a<-.72?[156,105,69]:a>2?[74,46,34]:[129,79,49];
   if(i===2&&Y>=31&&Y<=43&&abs(a+3)<1)c=[78,77,72];
  }
  if((X+Y)%39<3)light*=1.29;
  if(edge<4||Y===35||Y===36||Y===H-5)c=edge===0?[30,19,18]:edge===1||Y===35?[125,86,59]:[72,46,34];
  if(X===W-3&&abs(Y-41)<3)c=[159,122,72];
 }else if(key==='tray'){
  // Tarnished links on worn velvet. One chain and a watch on the smaller tray.
  c=[53,29,30];
  if(edge<3)c=edge===0?[30,20,17]:edge===1?[130,91,58]:[76,46,37];
  else{
   const ex=W>40?.32:.34,ax=X-W*ex,ay=Y-H*.44;
   const dist=hypot(ax*.85+ay*.23,ay)-H*.28;
   const bx=X-W*.72,by=Y-H*.56;
   const watch=hypot(bx,by);
   if(abs(dist)<1.17)c=(X+Y)%3===0?[198,153,84]:[135,90,45];
   if(hypot(ax+1,ay-H*.29)<2.1)c=ay<H*.3?[208,165,87]:[121,74,32];
   if(abs(bx+.28*by)<1.7&&abs(by)<H*.31)c=[112,80,49];
   if(watch<4)c=watch>2.65?[179,133,65]:bx>0&&by<0?[172,154,119]:[89,77,59];
   if((X+Y)%39<4)c=c.map((z,i)=>z+13+4*i);
  }
 }else if(key==='glass'||key==='rack'){
  light*=1.22;
  // Displays are only 52 by 27 pixels. Work at 1:1, with a shared wooden lip.
  c=[32,23,22];
  if(key==='glass'){
   // A velvet neck form, a watch on its rest and a folding knife.
   const a=X-12,b=Y-12;
   if(abs(a)<min(7,3+.67*b)&&b>=0&&b<8)c=[63,42,38];
   if(abs(a)<6&&abs(b-5+.16*a*a)<.79)c=[177,139,78];
   if(abs(a)<1&&b===6)c=[223,182,105];
   const r=hypot(X-25,Y-13);
   if(abs(X-25)<=1&&Y>=6&&Y<=19)c=[102,76,52];
   if(r<4)c=r>2.85?[169,127,71]:X===25&&Y<14||X===26&&Y===14?[50,38,26]:[166,154,124];
   if(stroke(X,Y,33,17,39,14)<1.6)c=X===34||X===38?[177,140,82]:[97,57,38];
   if(X>=39&&X<48&&Y>=12&&Y<15&&Y<14.9-(X-39)*.28)c=Y===12?[181,177,154]:[95,97,97];
   if(Y===19&&(X>6&&X<18||X>21&&X<29||X>32&&X<45))c=[97,73,48];
   if((X+Y)%23<2||Y===4)c=c.map((z,i)=>z+[17,23,26][i]);
  }else{
   // Bellows camera, brass latch case and a stack of tape boxes.
   if(X>=6&&X<22&&Y>=10&&Y<H-4){
    c=Y===10?[115,109,93]:Y===11?[71,68,59]:[38,35,34];
    const r=hypot(X-14,Y-15);
    if(r<5)c=r>4?[87,82,72]:r>3?[46,41,36]:r<1.1?[51,57,63]:[18,16,18];
    if(X===13&&Y===14)c=[129,132,119];
   }
   if(X>=10&&X<=16&&Y>7&&Y<10)c=[74,70,64];
   if(X>=25&&X<min(40,W-5)&&Y>=8&&Y<H-4){
    c=Y===8?[103,72,46]:Y===12?[32,23,20]:[69,45,33];
    if(abs(X-31)<=1&&Y>10&&Y<15)c=Y===11?[176,136,78]:[104,78,47];
   }
   if(X>41&&X<W-4&&Y>10&&Y<H-4)c=Y%4===3?[88,80,69]:Y%4===0?[28,23,21]:[58,56,52];
  }
  if(edge<3||Y===H-4)c=edge===0?[37,26,21]:edge===1?[110,76,53]:[72,49,35];
  if(edge===1&&X%13===4)light*=.56;
 }else if(key==='timber'){
  light*=.72+.21*cos(X*.61+1.8)+.17*sin(X*6.87+Y*.045);
  if(Y%68<4)c=[48,43,44];
  if(v>.82)light*=.58;
 }else if(key==='floor'){
  c=[59,45,40];light*=Y%10===0?.5:1+.11*cos(X*.018+Y*1.7);
  if(edge===1)light*=1.3;
  if((X===2||X===W-3)&&Y%10===4)light*=.36;
  if(Y%10===1)light*=1.14;
 }else{
  // Blue-black stove iron with scale where the sheets overlap. Each stack
  // facet gets a separate stain to avoid stripes repeating around the flue.
  const s=X+phase;
  const oxide=.66*sin(s*.27+.4*sin(Y*.21))+.65*cos(.13*Y+.6*sin(s*.33))+random()*.68;
  c=oxide>1.53?[86,54,37]:oxide>1.02?[65,48,43]:[52,48,49];
  light*=.91+.08*cos(Y*.22)+.08*sin(s*.54+Y*.093);
  if(key==='hood'){
   light*=[.68,.79,1.18,1.11,1,.94,.86][X%7];
   light*=.82+.15*v+.08*sin(.18*s+.15*Y);
   if(Y>H-4)light*=Y===H-3?1.43:.53;
   if(Y===H-6&&X%14===3)c=[131,107,82];
  }else if(key==='flue'||key==='stack'){
   const strap=key==='stack'?Y-2:(Y+11)%25;
   if(strap>=0&&strap<4){
    c=[[23,21,20],[76,68,63],[56,50,48],[28,24,25]][strap];
    if(strap===2&&X===5)c=[134,112,85];
   }
   if(key==='stack'&&v>.43&&v<.88&&u>.21&&u<.77)c=[13,11,13];
   if(key==='flue')light*=.6+.37*min(1,v*3)+.055*sin(s*.57+v*3);
  }else if(key==='cap')light*=.12;
  else if(Y<2||Y===H-2)light*=Y===1?1.19:.6;
 }
 // Keep details small on large surfaces: worn edges, pitted enamel and seams.
 if(key==='carpet'||key==='mat'||key==='kilim'){
  light*=.91+.13*((X+Y)%2)+.08*sin(Y*.84);
  if(edge===3 && X%4<2)light*=1.31;
 }else if(key==='timber'||key==='floor'){
  const grain=key==='timber'?X+.53*sin(Y*.14):Y+.35*sin(X*.13);
  light*=.99+.11*sin(grain*2.91)+.06*cos(grain*3.2);
  if(edge===1)light*=1.13;
 }else if(key==='metal'||key==='steel'||key==='safe'||key==='casing'||key==='hood'||key==='flue'){
  if(edge===1)light*=key==='flue'||key==='hood'?1.03:1.21;
  if(edge===2&&Y>3)light*=.75;
  if(Y%18===5&&(X===2||X===W-3))c=[132,114,90];
 }else if(key==='meter'){
  const r=hypot((X-W*.5),Y-10);
  if(r<7)c=r>5.7?[27,25,24]:r>5.1?[104,98,80]:[143,140,117];
  if(r<5&&abs(X-W*.5+(Y-11)*.46)<.68&&Y<13)c=[34,27,25];
  if(Y>18&&Y<24&&X>4&&X<W-5)c=Y===19?[127,97,48]:[69,43,29];
 }else if(key==='robe'||key==='stone'||key==='idol'||key==='plinth'){
  light*=.93+.13*random()+.054*sin(X*2.13+Y*.19);
  if((X+floor(Y*.48)+floor(1.1*cos(Y*.5)))%25===9)light*=.52;
 }else if(key==='glass'||key==='tray'||key==='rack'||key==='radio'||key==='woofer'){
  if((X+Y)%31<=1)light*=1.25;
  if(edge===1)light*=1.36;
  if(key==='woofer'&&hypot(X-W*.5,Y-H*.63)<W*.24)light*=.71+.22*((X+Y)%2);
 }
 // Local wear on high-contact surfaces. Keep the optics and inscriptions clear.
 const fleck=sin(X*147.23+Y*384.56+W*8.53+H*.71);
 if(key==='carpet'||key==='kilim'||key==='mat'){
  const path=key==='carpet'?.53:.38;
  const scuff=abs(u-path-.046*sin(v*8)+.038*fleck);
  if(scuff<.13)c=blend(c,[81,62,56],(.13-scuff)*4.3);
  const tear=min(X+H-1-Y,W-1-X+Y*.69);
  if(tear<6+fleck*3 || (edge<3&&sin(X*.73+Y*.16)+fleck>1.32))return [0,0,0,0];
  if(tear<10+fleck*3)c=[98,74,57];
  if(hypot(X-W*.81,Y-H*.63)<H*.111+fleck*2)light*=.57;
 }else if(key==='floor'||key==='timber'){
  if(edge<2 && fleck+.72*cos(.39*X+Y*.12)>1.13)c=[121,91,67];
  if(H>9&&W>16&&abs(Y-.33*H+.1*X)<.56&&X<W*.43&&fleck>-.55)c=[95,71,54];
  if(H>14&&v>.78+.06*sin(X*.4)+.038*fleck)light*=.72;
 }else if(key==='glass'||key==='rifle'||key==='rack'){
  if(edge<3&&fleck>.75)c=[142,109,80];
  // Short hairline from the top right corner of the watch display.
  if(key==='glass'&&min(stroke(X,Y,W-3,2,W-11,7),stroke(X,Y,W-11,7,W-9,8),
     stroke(X,Y,W-9,8,W-14,12),stroke(X,Y,W-11,7,W-18,6))<.46)c=blend(c,[152,141,126],.57);
  if(v>.81&&edge>2&&fleck>.67)c=blend(c,[96,77,59],.42);
 }
 if(key==='cashpoint'||key==='safe'||key==='keypad'||key==='enamel'){
  // Chipped asphalt-coloured enamel, rusty runoff below the lip and slot.
  const stain=sin(X*.68+.14*sin(Y*.42))+.46*cos(X*.26)+.2*fleck;
  if(key==='enamel')c=blend(c,[43,40,42],.45);
  if(key!=='cashpoint'||Y>12&&(X<4||X>27||Y>=36)){
   light*=.9-.21*max(0,stain)*(.45+v);
   if(edge<=2&&stain>.98||stain>1.44&&fleck>.14)c=[92,58,40];
   if(edge===1&&fleck>.79)c=[126,116,97];
  }
  if(key==='safe'){
   if(v>.69+.07*fleck)light*=.68;
   if(Y>=10&&Y<19&&X>8&&X<W-9&&stain>.69)light*=.49+.05*(Y-10);
  }
 }
 if(['firebrick','slag','flue','hood','stack','burnt'].includes(key)){
  // Cold, almost black steel. A trace of old heat still catches in the vents.
  const lum=.29*c[0]+.58*c[1]+.13*c[2];
  c=blend(c,[lum*.85,lum*.87,lum*.97],key==='firebrick'||key==='slag'?.48:.8);
  if(key==='firebrick'||key==='slag')light*=1-.31*v*v;
  if(key==='hood'||key==='flue'){
   const streak=.5+.5*sin(X*.79+phase+.23*sin(Y*.24));
   light*=.97-.37*streak**3*min(1,(1-v)*3);
   if(key==='hood')light*=.71+.25*sin(PI*v);
  }
  // Delaminating scale at the rivets, buckled seams and tar under the vents.
  const patch=sin(X*.45+Y*.13)+.62*cos(Y*.51+X*.18)+.43*fleck;
  if(key==='flue'||key==='hood'||key==='burnt'){
   const seam=key==='flue'?(Y+11)%25:H-Y;
   if(patch>1.05 && (seam<8||v>.64||edge<3)){
    c=patch>1.43?[31,24,25]:[100,76,64];
    if(fleck<.18)light*=.62;
   }
   if(key==='hood'){
    const run=sin(X*.49+phase)+.12*fleck;
    if(run>.7&&v<.46+.21*sin(X*.18))light*=.39;
    if(Y>=H-5 && patch<-.88)light*=.44;
   }
   if(key==='flue'&&phase!==0){
    const split=X-floor(W*.49+sin(.36*Y)+sin(.23*Y+phase)*1.55);
    if(Y>6+phase*.24&&Y<H*.58 && split>=0&&split<2)light*=split===0?.27:1.52;
   }
  }
  if(key==='firebrick'){
   const crack=X-floor(W*.35+sin(Y*.53)*2+Y*.19);
   if(crack===0&&v<.8||edge<3&&patch>1)light*=.38;
   if(patch<-.76&&v<.61)light*=.56;
  }
  if(key==='stack'&&v>.43&&v<.88&&u>.21&&u<.77){
   c=[12,8,13];
   if(v>.74&&u>.3&&u<.67)c=[81+24*sin(phase),23,22];
  }
 }
 return [...c.map(z=>min(255,max(0,floor(z*light*(edge===0?.7:1))))),255];
}
function tile(key,w,h){
 const phase=key==='flue'||key==='hood'||key==='stack'?(num/4)%5:0;
 w=max(3,1+Math.round(w*density));h=max(3,1+Math.round(h*density));
 const id=key+'-'+w+'-'+h+'-'+phase;if(cache.has(id))return cache.get(id);
 let oy=size,ox=0;
 for(let i=0;i<size-1-w;i++){
  let base=max(...columns.slice(i,i+w+2));
  if(base<oy){oy=base;ox=i;}
 }
 if(oy+h>=size-1)throw Error('atlas full');
 columns.fill(oy+h+2,ox,ox+w+2);
 for(let y=0;y<h;y++)for(let x=0;x<w;x++)
  atlas.set(paint(key,x,y,w,h,phase*11),4*((oy+1+y)*size+ox+1+x));
 let rect=[ox+1.5,oy+1.5,w-1,h-1];cache.set(id,rect);return rect;
}
let obj,num;
function face(p,key){
 const len=(a,b)=>hypot(...a.map((x,i)=>x-b[i]));
 const [x,y,w,h]=tile(key,(len(p[0],p[1])+len(p[2],p[3]))*.5,(len(p[1],p[2])+len(p[3],p[0]))*.5);
 p.forEach(([a,b,c],i)=>obj+='v '+[-a,b,c].map(v=>v.toFixed(4)).join(' ')+'\nvt '+(x+(i===1||i===2?w:0))/size+' '+(1-(y+(i>1?h:0))/size)+'\n');
 for(let k of [1,2])obj+='f '+[1,k+2,k+1].map(i=>(num+i)+'/'+(num+i)).join(' ')+'\n';
 num+=4;
}
function box(x,y,z,w,h,d,side,front=side,top=side,lean=0){
 let p=Array.from({length:8},(_,j)=>[x+w*(j&1?.5:-.5)+(j&2?lean:0),y+(j&2?h:0),z+d*(j&4?.5:-.5)]);
 for(let [seq,tex] of [[[2,3,1,0],front],[[7,6,4,5],side],[[6,7,3,2],top],[[6,2,0,4],side],[[3,7,5,1],side]])face(seq.map(i=>p[i]),tex);
}
function make(name,build){obj='o works_'+name+'\n';num=0;build();fs.writeFileSync(dir+'works_'+name+'.obj',obj);}
make('pawn',()=>{
 // The bars are baked onto the exact windows of each house in pawn-fronts.cjs.
 box(0,1.36,-.092,1.64,.36,.15,'floor','pawn');
 box(0,1.74,-.305,.067,.068,.61,'metal');
 box(0,1.61,-.578,.068,.18,.061,'metal');
 profile([[1.43,.16,.16,-.578,.044],[1.59,.23,.23,-.578,.056],[1.6,.37,.37,-.578,.09],[1.69,.12,.12,-.578,.04]],
 [['shade'],['metal'],['steel']],'steel');
});
make('board',()=>{
 // A pair of solid, splayed boards. Each face shares the same slope as its frame.
 for(let dir of [1,-1]){
  let p=(x,y,depth)=>[x,y,dir*(depth-.056-(.91-y)*.255)];
  const panel=[p(-.39,.89,0),p(.39,.89,0),p(.39,.13,0),p(-.39,.13,0)];
  const front=dir===1?panel:[p(.39,.89,0),p(-.39,.89,0),p(-.39,.13,0),p(.39,.13,0)];
  face(front,'cash');
  const back=front.map(([x,y,z])=>[x,y,z+.054*dir]);
  face([back[1],back[0],back[3],back[2]],'timber');
  for(let i=0;i<4;i++){
   let j=(i+1)%4;
   face([back[i],back[j],front[j],front[i]],'floor');
  }
  for(const side of [-1,1]){
    let x=.42*side;
    let span=(a,b,y)=>p(x+.034*a,y,.04*b);
    let top=[span(-1,-1,.92),span(1,-1,.92),span(1,1,.92),span(-1,1,.92)];
    if(dir<0)top.reverse();
    const base=top.map(([x,y,z])=>[x,0,z-.92*.255*dir]);
    for(let i=0;i<4;i++)face([top[i],top[(i+1)%4],base[(i+1)%4],base[i]],'timber');
  }
 }
 box(0,.89,0,.934,.063,.21,'metal');
});
// Horizontal rings with clipped corners. Adjacent faces share the same rim,
// including across a bend in the hood or the projecting keyboard.
function profile(rings,materials,cap,tilt=0){
 const rim=([y,w,d,z,bevel,shift=0])=>{
  const a=w/2,b=d/2,k=bevel;
  return [[k-a,-b],[a-k,-b],[a,k-b],[a,b-k],[a-k,b],[k-a,b],[-a,b-k],[-a,k-b]]
    .map(([x,t])=>[x+shift,y+tilt*x,z+t]);
 };
 let lo=rim(rings[0]);
 for(let i=1;i<rings.length;i++){
  let hi=rim(rings[i]),[side,front=side]=materials[i-1];
  for(let j=0;j<8;j++){
   let k=(j+1)%8;
   face([hi[j],hi[k],lo[k],lo[j]],j===0?front:side);
  }
  lo=hi;
 }
 // Three non-overlapping quads close the crown.
 for(let q of [[5,4,1,0],[6,5,0,7],[4,3,2,1]])face(q.map(i=>lo[i]),cap);
}
make('atm',()=>profile([
 [0,.79,.69,.15,.061],[.12,.88,.75,.12,.06],[.77,.88,.75,.12,.06],
 [.82,.91,.9,.04,.056],[.94,.89,.69,.145,.056],
 [1.65,.89,.63,.17,.07],[1.66,.916,.82,.075,.067],[1.81,.86,.69,.14,.055]],
 [['metal'],['enamel','safe'],['metal'],['enamel','keypad'],['enamel','cashpoint'],['metal'],['enamel','marquee']],'enamel'));
make('effigy',()=>{
 // A crooked, cowled mourner. Stone folds, hollow sockets and cracks are paint.
 profile([[0,.67,.64,0,.09],[.11,.63,.61,0,.08],[.32,.52,.5,0,.066]],[['stone'],['plinth']],'stone');
 profile([[.32,.48,.46,0,.07],[.78,.32,.35,.032,.05,.026],
  [.94,.56,.44,.011,.09,.018],[1.02,.39,.34,0,.043,-.004],
  [1.32,.414,.45,-.067,.049,-.05],[1.47,.23,.31,-.07,.056,-.09],[1.53,.106,.17,-.04,.031,-.13]],
  [['robe'],['robe'],['stone'],['stone','idol'],['stone'],['stone']],'stone');
});
make('reject0',()=>{
 profile([[0,.69,.53,0,.06],[.49,.76,.53,.06,.05,.057],[.54,.62,.46,.08,.05,.07]],
 [['timber','woofer'],['floor']],'floor');
 box(.13,.54,.09,.45,.23,.33,'casing','radio','metal',-.041);
});
make('reject1',()=>{
 box(0,0,.12,.88,.29,.59,'floor','rack');
 profile([[.29,.44,.43,.13,.05,-.14],[.55,.44,.35,.13,.067,-.07],[.61,.31,.31,.11,.056,-.03]],
 [['casing','meter'],['steel']],'metal');
 box(.12,.04,-.24,.66,.07,.26,'timber',undefined,undefined,.05);
});
make('reject2',()=>{
 box(-.22,0,0,.34,.68,.4,'metal','woofer','steel',.1);
 box(.23,0,.07,.39,.34,.53,'floor','radio','steel',-.06);
});
for(let width of [1,2])make('rail'+width,()=>{
 // Two structural posts. The entire metal lattice is a two-sided cutout.
 const a=width/2;
 for(let x of [-a+.04,a-.04])box(x,0,0,.078,.86,.092,'metal');
 const grille=[[-a+.04,.81,0],[a-.04,.81,0],[a-.04,.045,0],[-a+.04,.045,0]];
 face(grille,'rail');
 face([grille[1],grille[0],grille[3],grille[2]],'rail');
});
make('money',()=>box(0,.56,-.052,.4375,.75,.074,'floor','money'));
make('runner',()=>face([[-1.47,.021,.89],[1.45,.021,.87],[1.5,.023,-.84],[-1.43,.022,-.9]],'carpet'));
make('kilim',()=>face([[-1.29,.019,.52],[1.27,.019,.42],[1.29,.019,-.56],[-1.26,.019,-.49]],'kilim'));
make('mat',()=>face([[-.7,.019,.42],[.7,.019,.49],[.74,.019,-.4],[-.65,.019,-.46]],'mat'));
make('clock',()=>profile([[0,.76,.53,.17,.053],[.14,.63,.45,.17,.043],
 [1.46,.68,.45,.17,.036],[1.53,.78,.48,.17,.042],[1.64,.44,.35,.17,.07]],
 [['floor'],['floor','clock'],['floor'],['timber']],'floor'));
make('speaker',()=>{box(0,0,0,.62,.81,.44,'floor','woofer');box(0,.81,0,.41,.23,.29,'metal','deck');});
make('pawn_case',()=>{
 box(0,0,.2,.91,.38,.44,'floor','rack');
 box(0,.38,.2,.92,.46,.47,'floor','glass','tray');
 box(0,1.18,.21,.93,.07,.46,'floor');
 box(-.29,.85,.31,.065,.37,.1,'timber');box(.29,.85,.31,.065,.37,.1,'timber');
 box(.11,1.25,.22,.57,.25,.29,'floor','case');
});
function counter(){
 box(0,0,0,1,.39,.59,'floor');box(0,.39,0,1,.12,.66,'floor');
}
make('counter',()=>{counter();box(-.07,.51,0,.6,.037,.41,'metal','metal','tray');});
make('counter_bare',()=>{counter();box(.07,.51,.08,.43,.028,.28,'timber','timber','notice');});
make('counter_till',()=>{counter();box(.06,.51,.04,.48,.12,.37,'steel','drawer','keys');box(.06,.63,.11,.41,.17,.2,'casing','register');});
make('rifles',()=>{box(0,0,.31,.86,1.31,.28,'floor','rifle');box(0,1.31,.31,.91,.08,.31,'floor');});
function stand(tall){
 for(let x of [-.38,.38])box(x,0,.15,.073,tall,.18,'timber');
 for(let y=.14;y<tall;y+=.52){
  box(0,y,.13,.96,.075,.48,'floor');
  if(y>.2&&y<1){
   box(-.15,y+.075,.1,.29,.19,.29,'floor','notice');
   box(.19,y+.075,.1,.26,.34,.27,'metal','meter');
  }else box(y>.2?.17:-.1,y+.075,.1,.47,.36,.29,'metal',y>.2?'case':'radio');
 }
}
make('radios',()=>stand(.62));
make('cabinet',()=>{box(0,0,0,.71,.46,.5,'floor','rack');box(0,.46,0,.67,.06,.45,'metal','metal','tray');});
make('shelves',()=>stand(1.25));
function pole(){
 // Octagonal trunk. Leave the tip and the cutout in register with the cable and arc.
 profile([[0,.239,.245,0,.069],[1.24,.203,.206,.012,.061,-.045],
   [3.86,.152,.16,0,.046,-.11]],[['pole'],['pole']],'timber');
 profile([[3.47,1.28,.14,-.094,.03,-.11],[3.59,1.23,.138,-.095,.027,-.11]],
   [['beam']],'beam',-.064);
 for(let x of [-.61,.39]){
  const y=3.58-.064*(x+.11);
  profile([[y,.125,.116,-.09,.034,x],[y+.175,.089,.091,-.091,.026,x]],
    [['porcelain']],'porcelain');
  // A thin sagging iron stay, set into the arm.
  box(-.11,3.12,-.077,.049,.39,.041,'steel',undefined,undefined,(x+.11)*.8);
 }
}
make('mast',pole);
make('meter',()=>{
 pole();
 profile([[1.14,.353,.215,-.136,.035,-.05],[1.2,.432,.235,-.147,.035,-.05],
  [1.71,.432,.235,-.147,.035,-.05],[1.77,.455,.284,-.16,.036,-.05],
  [1.82,.35,.176,-.13,.041,-.05]],[['steel'],['casing','fuse'],['steel'],['metal']],'metal');
 box(-.047,.25,-.107,.044,.9,.045,'steel',undefined,undefined,-.021);
});
make('scrap',()=>{
 profile([[0,.96,.8,0,.18],[.17,.8,.66,.032,.15,-.06],[.35,.39,.34,.09,.1,.08]],
 [['slag'],['slag']],'slag');
 profile([[0,.46,.4,-.28,.1,.19],[.21,.29,.24,-.22,.08,.15]],[['slag']],'slag');
 box(-.12,.27,.03,.71,.095,.19,'timber',undefined,undefined,.086);
});
make('tools',()=>{
 // A dented oil drum, burnished spade and an old clasp box.
 profile([[0,.51,.51,.07,.148,.16],[.65,.56,.56,.07,.16,.18],[.704,.5,.5,.07,.143,.17]],
 [['oil'],['steel']],'metal');
 profile([[0,.45,.32,-.23,.047,-.174],[.24,.46,.32,-.23,.048,-.174],[.31,.31,.25,-.23,.03,-.174]],
 [['casing','latch'],['casing']],'casing');
 box(-.23,.09,.11,.069,1.27,.076,'timber',undefined,undefined,.264);
 profile([[0,.115,.071,.12,.01,-.24],[.24,.28,.085,.12,.025,-.21],[.32,.154,.072,.12,.016,-.19]],
 [['steel'],['metal']],'steel');
});
make('broken',()=>{
 profile([[0,.25,.23,0,.068,-1],[.83,.205,.21,0,.06,-.86],
   [.93,.137,.165,.015,.044,-.8]],[['split'],['split']],'timber',.39);
 profile([[.006,2.03,.122,0,.042,.12],[.085,2.16,.202,0,.063,.12],
   [.185,2.12,.11,.012,.04,.14]],[['beam'],['beam']],'beam');
 profile([[.086,.15,.81,0,.034,.9],[.216,.128,.77,0,.033,.88]],[['pole']],'timber',.12);
});
make('furnace',()=>{
 function cone(y,a,Y,b,n,key){
  let pt=(i,h,r)=>[r*sin((i-.5)*PI*2/n),h,-r*cos((i-.5)*PI*2/n)];
  for(let i=0;i<n;i++)face([pt(i,Y,b),pt(i+1,Y,b),pt(i+1,y,a),pt(i,y,a)],key);
 }
 // Patched iron skirt over four open stoking bays. Deep block piers and a slender flue.
 box(0,0,0,2.01,.19,2.01,'burnt','burnt','cap');
 box(0,1.75,0,1.35,.16,1.35,'cap');
 for(let x of [-1,1])for(let z of [-1,1]){
   box(x*.85,0,z*.85,.63,.57,.63,'firebrick');
   box(x*.85,.55,z*.85,.67,.08,.67,'burnt');
   box(x*.88,.63,z*.88,.117,.92,.117,'burnt');
   box(x*.6,.22,z*.6,.14,1.21,.14,'burnt');
 }
 for(let i=0;i<4;i++){
   let side=(w,h,d)=>[[w,h,-d],[d,h,w],[-w,h,d],[-d,h,-w]][i];
   face([side(-.6,2.03,.61),side(.6,2.03,.61),side(1.025,1.31,1.24),side(-1.025,1.31,1.24)],'hood');
   face([side(.6,2.03,.61),side(.61,2.03,.6),side(1.24,1.31,1.025),side(1.025,1.31,1.24)],'burnt');
 }
 cone(1.87,.81,2.1,.75,12,'burnt');
 cone(2.08,.73,2.43,.63,12,'stack');
 cone(2.41,.64,3.75,.46,12,'flue');
 // Keep the flared lip in silhouette. Lower straps and rivets are painted.
 cone(3.73,.46,3.81,.488,12,'burnt');
 cone(3.81,.465,3.81,.36,12,'burnt');cone(3.81,.36,3.48,.33,12,'cap');cone(3.48,.33,3.48,.01,12,'cap');
 box(-.63,.48,.08,.22,1.5,.26,'burnt','meter');
 // Slag and short lengths of burned-out pipe stay below ankle height.
 for(let [x,z] of [[1.29,-1.1],[-1.26,.62],[.52,1.32],[-.92,-1.3]]){
   profile([[0,.46,.33,z,.09,x],[.11,.28,.22,z+.051,.056,x-.06]],[['burnt']],'burnt');
 }
});
console.log('Used rows:',max(...columns));
png(dir+'works.png',1,1,[atlas],size,size);

// Ragged alpha profiles for the Cinder Maw. Keep the atlas point sampled
// like the other world effects. The larger, thinner wisps drift apart.
function plume(index){
 const n=96, pixels=Buffer.alloc(n*n*4);
 function lattice(x,y){
  let k=Math.imul(x,98567)^Math.imul(y,472937)^Math.imul(index,25759);
  k=Math.imul(k^(k>>>16),0x45d9f3b);
  return ((k^(k>>>16))>>>0)/4294967296;
 }
 function noise(x,y){
  let a=floor(x),b=floor(y),s=x-a,t=y-b;
  s*=s*(3-2*s);t*=t*(3-2*t);
  return (1-t)*((1-s)*lattice(a,b)+s*lattice(a+1,b))+t*((1-s)*lattice(a,b+1)+s*lattice(a+1,b+1));
 }
 for(let j=0;j<n;j++)for(let i=0;i<n;i++){
  const x=(i+.5)*2/n-1,y=(j+.5)*2/n-1;
  const a=noise(x*2.4+3,y*2.4+4)-.5,b=noise(x*4+7,y*4)-.5;
  const r=hypot(x+.44*b,y+.43*a);
  const f=.53*noise(x*5+a,y*5+b)+.29*noise(x*11,y*11)+.18*noise(x*24,y*24);
  const alpha=max(0,min(1,(1-hypot(x,y))*4,1-1.26*r+a*.55+(f-.5)*1.32));
  const tone=floor(146+f*98);
  pixels.set([tone,tone,tone,Math.round(255*alpha)],4*(j*n+i));
 }
 return pixels;
}
png(root+'Resources/HotW/Effects/maw_soot.png',4,4,Array.from({length:16},(_,i)=>plume(i)),96,96);
