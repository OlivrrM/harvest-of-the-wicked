// The Hoarder's salvage. Each face references one of sixteen 64-pixel swatches.
// Creases, handles, knobs, book spines, mould and labels are all paint.
const fs=require('fs'),{png,root}=require('./creature-render.cjs');
const {floor,cos,sin,abs,hypot,min,max}=Math, dir=root+'Art/World/WestWood/Joinery/';
let seed=244;
const noise=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296)-.5;
const tones=[[115,80,54],[132,98,68],[93,65,47],[83,63,52]];
const spines=[[85,46,44],[55,61,55],[83,67,53],[124,103,80],[51,43,44],[136,116,87],[71,54,50]];
function paint(n,x,y){
 const edge=min(x,63-x,y,63-y);
 let c=tones[n%4], v=.95+.15*noise()+.049*sin(x*.4+y*.03)+.07*sin(y*.115+x*.097);
 if(n<6){
   const tape=(n%2?17:34)+floor(y/28);
   if(n>=4){
     if(abs(x-31)<=1)v*=.32;
     if(abs(x-32)<6||abs(y-9)<4||y>54)v*=1.18;
   }else{
     if(y<8)v*=1.08;
     if(y===8||y===9)v*=.48;
     if(abs(x-tape)<5 && y<17+n*7)v*=1.24;
     if(n===1&&x>27&&x<57&&y>24&&y<45){
       c=[173,150,119];if(x>30&&x<54&&((y>26&&y<32&&x%4!==2)||(y>35&&y%3===0&&x<48)))v*=.44;
     }
     if(n===2&&x>7&&x<22&&y>17&&y<40)c=[102,41,33];
     if(n===3&&hypot((x-30)*.32,y-18)<4)v*=.19;
     if(y>43&&sin(x*.36)+noise()+(y-54)*.2>.15)v*=.62;
     if(abs(x-4-y*.125)<1)v*=.68;
   }
 }else if(n===6||n===7){
   // Box of thrift paperbacks and a raided milk crate.
   let k=floor((x+y*.065)/7),t=(x+y*.065)%7;
   c=spines[(k+2)%7];
   if(t<1||y<(k*7)%11)v*=.34;
   if((y===15||y===17||y===52)&&k%2===0)v*=1.55;
   if(y>20&&y<40&&t>2&&t<5&&y%3!==0)v*=1.46;
   if(n===7&&y>=22){c=[61,65,58];v*=(y<27||y>57||x%12<2||y%11<2)?1.1:.29;}
 }else if(n===8){
   c=[149,126,95];v*=.69+.21*sin(y*1.91)+.16*noise();
   if(y%12<2||x<4||x>60){c=spines[floor(y/10)%7];v*=.88;}
 }else if(n===9||n===10){
   c=[61,51,47];v*=.89;
   if(n===9){
     let dx=(x-25)/21,dy=(y-29)/23;
     const a=dx**6+dy**6;
     if(a<1.38)v*=.26;
     if(a<.92){c=[67,74,72];v*=3.7*(1-.42*a+.23*cos(y*.12)+.2*(x+y<34));}
     if(x>49&&x<60&&y>6&&y<54)v*=.44;
     if(x>50&&y>32&&y%4===0)v*=2;
     if(hypot(x-55,y-15)<4||hypot(x-55,y-26)<3)v*=3;
   }else if(y>7&&y<47&&x>7&&x<57&&x%4<2)v*=.32;
 }else if(n===11||n===12){
    // Creased quilt in a carton. Top swatch has unsealed edges.
    c=[87,54,54];
    if((x+floor(sin(y*.25)*2))%13<2||y%15<2)v*=1.44;
    v*=.87+.23*sin(x*.49+y*.17)+.14*sin(y*.35+x*.2);
    if(n===12&&edge<6){c=tones[2];v*=edge<2?1.5:.5;}
 }else if(n===13){
    c=[47,44,43];
    if(x%17<3||y%16<2)v*=.4;
    if(x%17>4&&x%17<15&&y%16>3&&y%16<9){c=spines[(floor(x/17)+floor(y/16))%7];v*=1.55;}
 }else if(n===14){
    c=[87,62,47];v*=1+.09*sin(x*3+y*.08);
    if(x%16===0)v*=.45;
    if(y<9||y>54||abs(x-y)<6){v*=.72;if(abs(x-y)===5||y===8)v*=1.8;}
 }else{
    c=[75,73,65];
    if(y<5||y>58||x<5||x>57)v*=.54;
    if(x>25&&x<39&&y>25&&y<34)v*=.28;
    if(sin(y*.19+x*.24)+noise()>1.02)c=[95,56,39];
 }
 if(edge<2)v*=.59;else if(edge===2)v*=1.17;
 if(noise()>.47)v*=.71;
 return c.map(q=>Math.round(min(255,max(0,q*v))));
}
let buf=Buffer.alloc(256*256*4,255);
for(let y=0;y<256;y++)for(let x=0;x<256;x++)
 buf.set(paint(floor(x/64)+4*floor(y/64),x%64,y%64),(y*256+x)*4);
// Pack each painted face at the same texel density as West Wood walls.
// The 64px swatches are painting masters only, never projected onto a tiny prop.
const pages=[0,1].map(()=>({pixels:Buffer.alloc(256*256*4),columns:Array(256).fill(0),tiles:new Map()}));
let misc=false;
function tile(n,pts){
 const source=misc?salvage:buf,page=pages[+misc];
 const size=j=>max(2,Math.round(hypot(...pts[0].map((v,i)=>v-pts[j][i]))*32));
 const w=size(1),h=size(3),key=[n,w,h].join('/');
 if(page.tiles.has(key))return page.tiles.get(key);
 let left=0,base=256;
 for(let x=0;x+w+2<=256;x++){
   const y=max(...page.columns.slice(x,x+w+2));
   if(y<base){left=x;base=y;}
 }
 if(base+h+2>256)throw Error('Hoard page full');
 const ox=left+1,oy=base+1;
 page.columns.fill(base+h+2,left,left+w+2);
 for(let j=-1;j<=h;j++)for(let i=-1;i<=w;i++){
   const u=min(w-1,max(0,i)),v=min(h-1,max(0,j));
   let count=0,a=0,r=0,g=0,b=0;
   for(let y=floor(v*64/h);y<floor((v+1)*64/h);y++)
   for(let x=floor(u*64/w);x<floor((u+1)*64/w);x++){
     const p=((floor(n/4)*64+y)*256+n%4*64+x)*4;
     count++;if(!source[p+3])continue;
     r+=source[p];g+=source[p+1];b+=source[p+2];a++;
   }
   if(a<count*.36)continue;
   const grey=(r*.3+g*.55+b*.15)/a;
   const tint=(c,f)=>Math.round(min(255,(c/a*.62+grey*.38)*f));
   const tin=misc&&n===9;
   page.pixels.set(tin?[r/a,g/a,b/a,255]:[tint(r,.735),tint(g,.72),tint(b,.82),255],
     ((oy+j)*256+ox+i)*4);
 }
 const rect=[ox+.5,oy+.5,w-1,h-1];page.tiles.set(key,rect);return rect;
}
let obj,num;
function face(pts,n){
 const [ox,oy,w,h]=tile(n,pts);
 pts.forEach(([x,y,z],k)=>{
  obj+='v '+[-x,y,z].map(v=>v.toFixed(5)).join(' ')+'\nvt '+(ox+(k===1||k===2?w:0))/256+' '+(1-(oy+(k>1?h:0))/256)+'\n';
 });
 for(let k of [1,2])obj+='f '+[1,k+2,k+1].map(i=>(num+i)+'/'+(num+i)).join(' ')+'\n';
 num+=4;
}
function box(x,base,z,w,h,d,front,top,side=front,yaw=0,tilt=0){
 let p=Array.from({length:8},(_,j)=>{
   let a=w*(j&1?.5:-.5),b=h*(j&2?1:0),c=d*(j&4?.5:-.5);
   let q=a*cos(tilt)-b*sin(tilt);
   return [x+q*cos(yaw)+c*sin(yaw),base+a*sin(tilt)+b*cos(tilt),z+c*cos(yaw)-q*sin(yaw)];
 });
 for(let [seq,tex] of [[[2,3,1,0],front],[[7,6,4,5],side],[[6,7,3,2],top],[[6,2,0,4],side],[[3,7,5,1],side]])
    face(seq.map(i=>p[i]),tex);
}
function pile(name,build){
 misc=name.startsWith('misc_');
 obj='o hoard_'+name+'\n';num=0;build();
 fs.writeFileSync(dir+'hoard_'+name+'.obj',obj);
}
pile('tower',()=>{
 box(-.03,0,.015,.77,.48,.73,14,4,14,.135);
 box(-.09,.465,.02,.61,.45,.59,1,5,0,-.32,.05);
 box(.04,.92,.04,.55,.4,.55,2,4,3,.29,.055);
 box(-.035,1.31,.04,.41,.13,.35,8,11,8,-.42,.05);
});
pile('cartons',()=>{
 box(.02,0,.04,.72,.54,.61,1,4,3,-.24);
 box(-.12,.54,.02,.5,.41,.55,0,5,1,.14);
 box(.22,.54,.03,.14,.55,.44,8,6,11,.02,-.145);
 box(-.12,.95,.06,.42,.13,.34,13,10,13,-.16);
});
pile('open',()=>{
 box(0,0,0,.74,.36,.66,2,12,3,.03);
 box(.04,.34,.085,.55,.24,.33,6,8,11,.08);
 box(-.045,.31,-.134,.58,.16,.18,11,11,11,-.035);
 box(.386,.315,-.015,.25,.029,.62,0,0,2,0,.48);
 box(-.355,.345,0,.18,.026,.64,0,1,0,0,-.23);
});
pile('tapes',()=>{
 box(0,0,.08,.77,.31,.57,13,10,14,.035);
 box(-.07,.31,.085,.62,.44,.53,9,10,10,-.29);
 box(-.07,.75,.12,.41,.111,.31,13,15,10,.32);
 box(-.21,0,-.3,.34,.17,.2,8,11,8,.11);
});
pile('books',()=>{
 box(.015,0,.13,.65,.5,.44,7,8,7,.26);
 box(-.124,0,-.247,.49,.24,.31,8,2,8,-.07);
 box(-.19,.23,-.18,.38,.132,.33,8,11,8,-.46,.09);
 box(.275,.01,-.18,.112,.46,.29,11,6,6,-.04,.18);
});
pile('low',()=>{
 box(.04,0,.01,.63,.27,.63,15,15,15,-.33);
 box(-.025,.27,.01,.45,.23,.45,3,12,0,.26);
 box(.12,.49,.01,.29,.083,.33,8,11,8,-.09);
});

// A second page for cutout props. Their large outlines and grilles are painted,
// so one old desk fan costs just two quads above the stand.
const salvage=Buffer.from(buf);
function stamp(n,draw){
 for(let v=0;v<64;v++)for(let u=0;u<64;u++){
   const px=draw(u,v),i=((floor(n/4)*64+v)*256+n%4*64+u)*4;
   salvage.set(px?[...px.map(val=>min(255,max(0,val))),255]:[0,0,0,0],i);
 }
}
stamp(11,(x,y)=>{
 let a=x-31,b=y-31,r=hypot(a,b),t=Math.atan2(b,a);
 if(r>31)return;
 let v= .83-.27*b/31+.22*noise();
 if(r>28||abs(r-15)<.8||abs(sin(13*t))*r<9||r<6)
   return [161,148,123].map(c=>c*v*(r>30||r>27&&r<29?.45:1));
 if(cos(t*3-r*.048)>.05 && r<=26)return [94,101,87].map(c=>c*v);
});
stamp(12,(x,y)=>{
 let r=hypot(x-32,y-31);
 if(r>30||y>59)return;
 if(r<8)return [127,52,38];
 return [37,33,37].map(c=>c*(.83+.11*sin(3*r)+.25*cos(Math.atan2(y-31,x-32)*2)));
});
stamp(15,(x,y)=>{
 let col=null;
 for(let [u,v,a,w,h,k] of [[8,39,-.27,6,9,0],[20,42,.3,8,10,1],[13,41,-.72,6,10,2],[50,6,.5,9,4,1],[45,21,.29,7,11,0],[28,54,.9,3,4,2],[41,11,-.12,7,8,2]]){
   let j=(x-u)*cos(a)+(y-v)*sin(a),l=(y-v)*cos(a)-(x-u)*sin(a);
   if(abs(j)>w||abs(l)>h)continue;
   let f=(abs(j)>w-1||l>h-1?.38:l< -h+2?.94:abs(j)<w-2&&l%3<1?.64:.85)+noise()*.21;
   col=[[145,122,89],[116,92,72],[101,92,75]][k].map(c=>c*f);
 }
 return col;
});

function card(x,y,z,s,tile,angle){
 const dx=cos(angle)*s/2,dz=sin(angle)*s/2;
 const points=[[x-dx,y+s,z-dz],[x+dx,y+s,z+dz],[x+dx,y,z+dz],[x-dx,y,z-dz]];
 face(points,tile);face([points[1],points[0],points[3],points[2]],tile);
}
pile('misc_fan',()=>{
 box(0,0,.06,.74,.41,.62,0,4,2,-.09);
 box(-.04,.41,.05,.4,.058,.42,10,10,10,-.12);
 box(-.04,.46,.044,.079,.31,.098,10,10,10);
 card(-.04,.545,-.02,.57,11,.12);
 box(.158,0,-.29,.45,.21,.18,8,2,8,.12);
});
pile('misc_records',()=>{
 box(.025,0,.04,.76,.28,.62,3,5,1,.14);
 box(.11,.27,.14,.43,.365,.3,6,8,6,.13);
 card(.028,.25,-.07,.444,12,-.12);
 box(-.03,.218,-.23,.68,.14,.05,0,3,0,.02);
});
pile('trunk',()=>{
 box(-.01,0,.015,.76,.45,.62,15,15,15,-.25);
 box(-.146,.45,.024,.42,.219,.44,8,11,8,.35);
 box(.214,.45,.095,.11,.416,.31,6,8,11,.06,.14);
 box(.105,.45,-.21,.34,.134,.22,13,10,10,.13);
});
pile('archive',()=>{
 box(-.115,0,.04,.49,.38,.68,3,4,0,.08);
 box(-.13,.38,.041,.45,.41,.535,1,5,2,-.06);
 box(-.174,.79,.11,.36,.236,.34,13,10,7,.05,.04);
 box(.269,.018,.08,.225,.86,.48,14,14,14,.02,.132);
 box(.189,0,-.259,.42,.215,.213,8,2,8,-.09);
});
pile('misc_papers',()=>{
 face([[-.49,.016,.49],[.49,.016,.49],[.49,.016,-.49],[-.49,.016,-.49]],15);
});

// Torn sleeves, a leaning frame and a spill of old records in the aisle.
// The crushed side of a carton folds out across the floor, exposing its contents.
pile('wreck',()=>{
 box(-.12,.046,.095,.62,.47,.62,0,5,2,-.205,-.16);
 box(-.14,.46,.12,.54,.22,.51,8,11,8,.24,-.14);
 box(-.11,.65,.12,.43,.37,.47,1,4,2,-.31,-.14);
 box(.25,.096,.05,.33,.39,.43,7,8,7,.39,-.48);
 box(-.036,.017,-.349,.545,.132,.307,8,3,13,-.32,.06);
 box(.178,.021,-.26,.327,.112,.39,13,10,13,.612,-.1);
});
pile('tumble',()=>{
 box(.14,.076,.11,.6,.5,.62,2,4,3,.31,.25);
 box(.06,.518,.11,.47,.41,.48,1,5,3,-.16,.25);
 box(-.336,.036,-.038,.32,.29,.576,8,2,7,-.34,-.22);
 box(.046,.02,-.313,.56,.168,.32,6,8,7,.25,-.05);
 box(.236,.138,-.275,.294,.071,.31,8,11,8,-.29,-.053);
});
pile('misc_spill',()=>{
 box(-.23,.04,.03,.36,.55,.52,14,0,2,.22,-.25);
 box(.18,0,.09,.37,.14,.54,8,1,8,-.27);
 box(.16,.14,.03,.42,.045,.39,6,12,8,.53);
 box(.04,0,-.327,.47,.09,.29,8,2,13,-.36);
 box(-.28,.017,-.22,.29,.14,.34,13,3,13,.62,.12);
});
pile('lean',()=>{
 box(.07,0,.095,.59,.38,.55,3,5,1,.27);
 box(.12,.36,.08,.47,.19,.44,8,11,8,-.33,.09);
 box(-.015,.53,.089,.46,.3,.36,2,4,0,.31,.09);
 box(-.35,.015,.01,.12,.94,.64,14,10,14,-.07,-.29);
 box(.06,0,-.276,.49,.25,.31,7,8,7,-.26);
});
// Flattened grocery sack and loose sleeves; these can sit in a walkable cell.
pile('litter',()=>{
 box(-.22,.013,.067,.335,.021,.402,8,1,8,-.45);
 box(-.02,.018,-.027,.318,.018,.413,8,5,8,.66);
 box(.083,.038,-.21,.246,.039,.26,8,11,8,.97);
 box(.28,0,.164,.214,.086,.139,10,13,10,-.47);
});
stamp(9,(x,y)=>{
 // Old yellowfin label. Rolled metal rims and rust live in the paint.
 const rust=sin(52*x+7*y)*cos(x+y*12);
 if(y<8||y>54)return rust>.61?[111,66,37]:[194,187,159];
 if(y<14||y>48)return [59,74,69];
 if(y<20||y>43)return [133,52,30];
 return abs(y-32)+abs(x-33)*.44<9?[71,70,53]:[193,165,102];
});
stamp(13,(x,y)=>{
 const r=hypot(x-32,y-32);
 return r>26?[169,162,127]:r>19?[98,96,75]:[55,51,28];
});
pile('misc_can',()=>{
 box(.005,0,.025,.7,.43,.56,14,14,14,.23);
 box(-.16,.428,.04,.32,.04,.31,8,1,8,-.46);
 const ring=(r,y)=>Array.from({length:8},(_,i)=>{
   const angle=i*Math.PI/4, k=i===2?.61:i===5?.78:1;
   return [cos(angle)*r*k+(y-.55)*.2,y+(i===2?.026:0),sin(angle)*r*k];
 });
 const foot=ring(.17,.453),lip=ring(.185,.666);
 for(let i=0;i<8;i++){
   const j=(i+1)%8;
   face([lip[i],lip[j],foot[j],foot[i]],9);
 }
 for(let i=0;i<3;i++)face([lip[0],lip[7-i*2],lip[6-i*2],lip[5-i*2]],13);
 // A peeled lid, still joined at one corner.
 face([[-.111,.79,.205],[.083,.79,.205],[.105,.666,.09],[-.087,.666,.09]],13);
});
pages.forEach((page,i)=>png(dir+(i?'hoard_misc':'hoard')+'.png',1,1,[page.pixels],256,256));
