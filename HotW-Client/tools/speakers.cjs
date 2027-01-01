// Three lighting rows per role. The Sawyer always stands by the same mill wall.
const {png,root,clamp}=require('./creature-render.cjs');
const frame=require('./portrait.cjs');
const {sin,cos,exp,hypot,abs,floor}=Math;
function room(day){
 const buf=Buffer.alloc(64*64*4);
 for(let y=0;y<64;y++)for(let x=0;x<64;x++){
    const u=x, v=y+(x-32)*.075;
    let grain=sin(x*71+y*92)*cos(x*423-y*11);
    let light=.21+.73*exp(-(((x-43)/25)**2+((v-12)/35)**2));
    let col=[92,59,48];
    light*=.85+.11*sin(u*.74)*sin(v*.39)+(v>45?-.5:0);
    if(u>42&&u<66&&v>=4&&v<39){
      col=day?[239,152,77]:[57,49,49];
      light=(v%4<1.3?.15:.75)*(abs(u-55)<1.5||u<=44||v>37?.14:1);
    }
    if(u<18&&v>27&&v<30){col=[82,49,31];light=.86;}
    if(u<16&&u>2&&v<28&&v>22&&((u%7<5&&v>25)||u%7==0)){col=[192,150,108];light=.66;}
    const shade=clamp(1.27-hypot(x-32,y-28)/61);
    for(let c=0;c<3;c++)buf[4*(y*64+x)+c]=Math.max(0,col[c]*light*shade*(1+.23*grain));
 }
 return buf;
}
const woods=require('./west-wood-hud.cjs').woods(64,64,1,true);
// A close crop of the old vertical boards and saw blade. No sky or blinds.
// The same neutral bounce light works on either side of the mill door.
function millWall(){
 const buf=Buffer.alloc(64*64*4);
 for(let y=0;y<64;y++) for(let x=0;x<64;x++){
   const grain=sin(x*61+y*93)*cos(63*x-y*22);
   const u=x+.25*sin(y*.19+x*.07)+.025*(y-32);
   const joints=[-5,6,16,25,38,50,58,70];
   const board=joints.findIndex(b=>b>u)-1;
   const s=u-joints[board], t=joints[board+1]-u;
   const knot=hypot((x-54)*2.3,y-34);
   let a=.85+.16*sin(board*6.89)+.12*sin(u*3+.45*cos(y*.27)+1.6*exp(-knot/11)*sin(.8*knot))+.11*grain;
   if(knot<2.8) a*=.45;
   if(s<1.1) a*=.22;
   else if(t<1.3) a*=.54;
   else if(s<2.1) a*=1.32;
   if(y===9||y===10) a*=s>3&&s<5?.35:1;
   let col=[81,61,51];
   // A loose diagonal batten casts a lip of shadow near the top.
   const rail=y-.093*x;
   if(rail<4){col=[72,49,37];a=.84+grain*.22+.14*cos(rail*4);}
   else if(rail<6)a*=.32;
   const ax=x-7,ay=y-21+.07*x,r=hypot(ax,ay),ang=Math.atan2(ay,ax);
   const edge=11.5+1.85*(ang*2.95-floor(ang*2.95));
   if(r<edge){
     col=[144,127,113];
     a= r<1.74?.11:.65+.20*cos(ang*2-.82)+.10*sin(r*5)+grain*.1;
     if(r>11)a*=1.18;
   }else if(hypot(ax-.7,ay-1.5)<edge)a*=.24;
   const light=.29+.75*exp(-(((x-23)/39)**2+((y-16)/33)**2));
   for(let k=0;k<3;k++)buf[4*(y*64+x)+k]=col[k]*a*light;
 }
 return buf;
}
const wall=millWall();
const cast=[ // turn, pitch, roll, width, height, peak bend, eyes
 [-.29,.24,.07,1.16,.94,.88,4.35],
 [.38,.14,-.02,1.03,1,-.14,4.1],
 [-.16,.31,-.075,1.12,.96,.16,3.76],
 [.21,.25,.13,.97,1.07,-.31,4.45],
 [.32,.085,-.14,.87,1.055,-.12,4.65],
 [-.19,.35,-.095,1.20,.93,-.58,3.65],
 [.41,.18,.11,.95,1.02,.73,3.85],
 [-.42,.31,-.065,1.13,.97,-.91,4.6]
];
// Collapsing tea cartons, manila labels and cloth tape under a bare bulb.
const attic=room(false);
for(let y=0;y<64;y++)for(let x=0;x<64;x++){
 const v=y+(x<32?.08:-.09)*x, row=floor((v+9)/17);
 const u=(x+row*5)%23,k=(v+9)%17;
 let h=(u<1||k<2)?.15:k<3?1.4:u<5?.57:1;
 if(u>=12&&u<=14)h*=1.43;
 if(u>5&&u<11&&k>5&&k<10)h*=k<7||k>8?1.75:.75;
 const light=(.34+.53*exp(-(((x-11)/33)**2+((y-13)/28)**2)))*(.92+.14*sin(71*x+y*13));
 for(let c=0;c<3;c++)attic[4*(y*64+x)+c]=[124,84,58][c]*h*light;
}
function backdrop(shop){
 const buf=Buffer.from(woods);
 for(let y=0;y<64;y++)for(let x=0;x<64;x++){
   let grain=sin(x*83+y*19)*cos(43*x-y*52);
   let p=4*(x+y*64),v=floor(y-x*.04+3)%16,u=x%14;
   if(shop){
     let brass=abs(hypot(u-7,v-7)-3.6)<.74 && y<16;
     let rgb=brass?[157,118,67]:v>12?[74,49,34]:v>=4&&v<12&&y>=16&&u>1?[44,37,34]:[19,12,12];
     let a=(v===13?1.5:v===15?.35:.79)+.15*grain;
     for(let k=0;k<3;k++)buf[p+k]=rgb[k]*a;
   }else{
     let heat=exp(-hypot(x-57,y-36)/13);
     let iron=x>43+y*-.18 || x<5;
     let a=(v===11?.36:v===10?1.24:.8)+grain*.24;
     for(let k=0;k<3;k++)buf[p+k]=(iron?[52,44,42][k]*a:buf[p+k]*.49)+[210,67,13][k]*heat;
   }
 }
 return buf;
}
const shop=backdrop(true),stack=backdrop(false);
const frames=[], proof=[];
for(let i=0;i<8;i++)for(let env=0;env<3;env++){
 const [turn,pitch,roll,width,height,hook,eyes]=cast[i];
 const scene=i===6?shop:i===7?stack:i===5?attic:i===0?wall:env===0?woods:room(env===2);
 const lamp=i===6?[1.58,1.21,.69]:i===7?[1.07,.98,.97]:i===0?[1.38,.92,.81]:env===0?[1.43,.41,.44]:env===1?[1.29,.83,.54]:[1.56,1.05,.77];
 for(let j=0;j<6;j++){
   const pulse=[0,.19,.67,1,.42,.18][j];
   const tile=frame(0,j*2,{worker:i,turn:turn+(.5-pulse)*.073,pitch:pitch+.067*pulse,roll:roll+.022*pulse,width,height,hook,eyes,patch:i===0,energy:.77+.28*pulse,scene,lamp});
   frames.push(tile);
   if(j===0)proof.push(tile);
 }
}
// One extra performance, in the Hoarder's lamplit room. He pulls back,
// throws his head up, then leans into the last word before settling.
const cry=[];
for (const [pitch,turn,roll,width,energy] of [
 [.42,-.23,-.12,1.18,.57],[-.12,-.05,.04,1.23,1.86],
 [.14,-.09,-.03,1.24,1.2],[-.18,.07,.05,1.26,2.0],
 [.26,-.025,-.06,1.36,1.74],[.32,-.12,-.09,1.26,1.09]]){
 const pose=frame(0,0,{turn,pitch,roll,width,height:.93,hook:-.58,eyes:3.65,
    patch:false,energy,scene:attic,lamp:[1.38,.77,.54]});
 frames.push(pose);
 cry.push(pose);
}
if(process.argv[3])png(process.argv[3],6,1,cry,64,64);
png(root+'Resources/HotW/Hud/Speakers.bytes',6,25,frames,64,64);
if(process.argv[2])png(process.argv[2],3,8,proof,64,64);
