// West Wood skyline and the branches above the Wicked panel. Reused behind the portrait.
// Run via hud.cjs. Coordinates are in panel units, with y increasing down the screen.
const {png,root,clamp,mix}=require('./creature-render.cjs');
const {abs,sin,cos,hypot,exp,floor,ceil,min,max}=Math;
function brush(w,h,s,seed){
 const W=w*s,H=h*s,pixels=Buffer.alloc(W*H*4);
 const rnd=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);
 function dot(x,y,c){
   const p=4*(x+y*W);
   pixels[p]=c[0];pixels[p+1]=c[1];pixels[p+2]=c[2];pixels[p+3]=255;
 }
 // Tapered stroke with round ends.
 function pen(x,y,X,Y,a,b,c){
   let dx=X-x,dy=Y-y,d=dx*dx+dy*dy||1, r=max(a,b);
   const x0=max(0,floor((min(x,X)-r)*s)),x1=min(W,ceil((max(x,X)+r)*s));
   const y0=max(0,floor((min(y,Y)-r)*s)),y1=min(H,ceil((max(y,Y)+r)*s));
   for(let j=y0;j<y1;j++)for(let i=x0;i<x1;i++){
     const u=(i+.5)/s-x,v=(j+.5)/s-y, t=clamp((u*dx+v*dy)/d);
     if((u-dx*t)**2+(v-dy*t)**2<=mix(a,b,t)**2)dot(i,j,c);
   }
 }
 return {pen,rnd,dot,pixels,W,H};
}

function woods(w,h,s,portrait=false){
 const {pen,rnd,dot,pixels,W,H}=brush(w,h,s,391);
 const fog=(x,y)=>sin(.08*x+.33*y+1.2*sin(.2*y+.034*x))*.42+cos(.23*x-.35*y)*.22+
   .13*sin(.5*x+y)+.08*sin(1.9*x-1.3*y)+.5*cos(.026*x+.03*y);
 for(let j=0;j<H;j++)for(let i=0;i<W;i++){
   const x=(i+.5)/s,y=(j+.5)/s;
   const t=y/h, cloud=fog(x,y);
   const light=exp(-(((t-.34)/.38)**2))*(1+.19*cloud);
   // A small patch of pale, smoke-obscured sky behind the folded peak.
   const d=hypot(x-47,y-12),moon=portrait?exp(-(d*d)/255)+.58*clamp(7.6-d):0;
   dot(i,j,portrait?[45+95*light+54*moon,5+10*light+34*moon,10+7*light+20*moon]:
                    [23+68*light,7+7*light,10+9*light]);
 }
 function pine(x,y,height,width,color,lean){
   const base=x+lean,foot=y+height;
   pen(x,y,base,foot,.19,height*.014,color);
   for(let side of [-1,1]){
     for(let f=.035; f<.9; f+=.042+.049*rnd()){
       const a=x+f*lean,b=y+f*height;
       const len=width*(.08+.92*f**.71)*(.62+rnd()*.54);
       const rise=height*(.027+rnd()*.043);
       pen(a,b,a+side*len,b+rise,.6+f*height*.018,.16,color);
       for(let t=.1;t<=1;t+=.065+rnd()*.09){
         const px=a+side*t*len,py=b+t*rise;
         let drop=(.018+.07*rnd())*height,spread=len*(.12+.23*rnd());
         pen(px,py,px+side*spread,py+drop,.44+f*.85,.09,color);
         pen(px,py,px+side*spread*.47,py+drop*1.22,.42+f*.28,.09,color);
       }
     }
   }
 }
 // Three rows under a low ceiling of red haze. No bright spots behind text.
 for(let layer=0;layer<3;layer++){
   const color=(portrait?[[94,11,14],[49,6,10],[13,4,8]]:[[55,9,14],[30,6,11],[10,5,8]])[layer];
   for(let x=-.1*h; x<w+.1*h; x+=h*(.045+layer*.066+rnd()*.095)){
     const top=h*(.13+.35*rnd()+.12*sin(x*.06+layer)-(layer===2&&rnd()<.5?.22:0));
     pine(x,top,h*1.19-top,h*(.06+layer*.048),color,(rnd()-.5)*.13*h);
   }
 }
 for(let j=0;j<H;j++)for(let i=0;i<W;i++){
   const t=j/H,x=i/s,y=j/s,k=4*(j*W+i);
   const v=portrait?1:clamp(min(y/14,(h-y)/14))*(.83-.43*t);
   const mist=exp(-(((t-.71+.06*cos(.05*x))/.13)**2))*(.6+.33*fog(x,y));
   const grain=(rnd()+rnd()-1)*(portrait?14:7);
   // Reduce changes of contrast through the top rows of figures.
   const haze=portrait?0:.24*clamp((y-5)/13)*clamp((85-y)/38);
   for(let c=0;c<3;c++)
     pixels[k+c]=max(0,min(255,(mix(pixels[k+c],c===0?18:6,haze)+grain+mist*(c===0?28:5))*v+3));
 }
 return pixels;
}

function canopy(){
 const {pen,rnd,pixels,W,H}=brush(1280,56,2,719);
 const black=[7,4,6], bark=[47,27,26],lit=[115,72,52];
 function twig(x,y,X,Y,r){
   const mx=(x+X)*.5,my=(y+Y)*.5+(rnd()-.5)*r*2;
   pen(x,y,mx,my,r,r*.66,black);pen(mx,my,X,Y,r*.72,.15,black);
   if(r>=1){
     pen(x,y-r*.46,mx,my-r*.35,r*.42,r*.24,bark);
     pen(mx,my-r*.35,X,Y,r*.23,.12,bark);
     pen(x,y-r*.76,mx,my-r*.55,.26,.11,lit);
   }
 }
 function sprig(x,y,side,length,dy){
   const end=x+side*length;
   twig(x,y,end,y+dy,length*.056);
   for(let d=.02;d<.99;d+=.06+rnd()*.055){
     let xx=x+(end-x)*d, yy=y+dy*d, f=1-d*.6;
     let width=(3+rnd()*7)*f, drop=(rnd()*9+3)*f*(rnd()<.32?-.6:1);
     pen(xx,yy,xx+side*width,yy+drop,1.3*f,.18,black);
     for(let j=0;j<6;j++){
       let t=rnd(),a=xx+side*width*t,b=yy+drop*t;
       pen(a,b,a+side*(rnd()*5+2)*f,b+(drop<0?-1:1)*rnd()*6*f,.66,.08,j%3===0?bark:black);
     }
   }
 }
 // Boughs run along the rim. Keep the open spaces over the actual labels clear.
 for(let [x,side,len] of [[0,1,92],[137,-1,46],[137,1,62],[348,-1,56],[348,1,27],
     [576,-1,78],[704,1,81],[933,-1,64],[933,1,50],[1155,-1,65],[1155,1,37],[1280,-1,80]]){
   let y=26, root=x+side*2;
   twig(root,y+6,root+side*15,y-4,3.4);
   twig(root+side*13,y-3,root+side*len,y-3-rnd()*3,2);
   for(let i=0;i<4;i++){
     let t=i*.21;
     sprig(root+side*t*len,y+(1-t)*4-rnd()*6,side,(1-t)*len*(.45+.22*rnd()),(rnd()-.37)*10);
   }
   twig(x,25,x+side*7,14,1.35);
   twig(x+side*7,14,x+side*16,11,1.05);
   twig(x+side*7,14,x+side*8,10,.9);
   if(len>=50)twig(x+side*14,22,x+side*31,15,1.26);
 }
 // One perched crow in profile against the game world, on the outer left of the frame.
 const x=550, y=17;
 for(let i of [-1,1])pen(x+2*i,y,x+i,y+6,.75,.45,black);
 pen(x-3,y-3,x-15,y+3,2.5,.78,black);
 pen(x-5,y-4,x+2,y-7,3.4,4.35,black);
 pen(x-6,y-3,x+3,y-3,1.5,3.25,black);
 pen(x+2,y-7,x+4,y-11,3.7,3.4,black);
 pen(x+6,y-11,x+13,y-9,1.55,.14,black);
 pen(x-9,y-2,x+1,y-8,.5,1.7,[34,25,27]);
 pen(x-6,y-5,x,y-9,.22,.7,[62,45,47]);
 pen(x+5,y-12,x+5.25,y-12,.59,.48,[185,76,60]);
 // A worn red-bronze edge light on the silhouette of needles and feathers.
 for(let i=1;i<W-1;i++)for(let j=1;j<H-1;j++){
   const k=4*(i+j*W);
   if(!pixels[k+3] || pixels[k-4*W+3])continue;
   const v=clamp(.22+rnd()*.61+.23*sin(.23*i)+.21*cos(.17*i));
   pixels[k]+=96*v;pixels[k+1]+=61*v;pixels[k+2]+=53*v;
 }
 png(root+'Resources/HotW/Hud/Boughs.png',1,1,[pixels],W,H);
}
// A narrow, blackened iron sash. The inner lip is rubbed through to brass.
// Keep the mitres and nail heads small enough to read as hardware.
function portraitFrame(){
 const s=3,w=140,{W,H,rnd,dot,pen,pixels}=brush(w,w,s,716);
 const profile=[6,23,48,104,119,81,34,10,32,54,51,48,46,45,44,42,40,38,37,35,35,
                34,33,32,31,30,27,23,13,6,32,75,107,81,38,11,7,15,12,9,6,4];
 for(let j=0;j<H;j++)for(let i=0;i<W;i++){
   const u=min(i,W-1-i),v=min(j,H-1-j),d=min(u,v);
   if(d>=14*s)continue;
   const t=u<v?j:i, run=t/s, top=i===d||j===d;
   const pit=rnd(),salt=sin(run*.23+d*.33)*cos(run*.09-d*.21);
   let light=.84+salt*.18+sin(run*1.3+d*.12)*.064+.56*(rnd()-.5);
   light*=top?1.12:.92;
   // The lower mitres catch light from the adjoining brass trim. Narrow
   // the highlight along the bottom, preserving the frame's dark outline.
   const bounce=clamp((j/s-128)/10)*exp(-u/(17*s));
   if(d>1&&d<9)light+=.42*bounce;
   if(d>=30&&d<=34)light*=top?.73:1.33;
   if(pit<.067)light*=.32;
   if(pit>.972)light+=.72;
   if(abs(u-v)<=1)light*=.22;
   if(u-v===2)light*=1.34;
   const b=profile[d]*light,brass=d>=30&&d<=34;
   dot(i,j,brass?[1.38*b,1.05*b,.7*b]:[(1.14+.15*bounce)*b,b*.94,b*.78]);
 }
 // Shallow incisions, interrupted with age. Leave the middle of each rail bare.
 for(let e=0;e<4;e++){
   const pt=(x,y)=>[[x,y],[w-y,x],[w-x,w-y],[y,w-x]][e];
   for(let hand of [1,-1]){
     let a=hand>0?10:w-10,b=6.6;
     const line=(x,y,X,Y,r)=>{
       pen(...pt(x,y+.54),...pt(X,Y+.54),r,.08,[85,68,51]);
       pen(...pt(x,y),...pt(X,Y),r,.1,[10,6,6]);
     };
     for(let j=0;j<5;j++){
       let x=a+hand*(5+6*rnd()),y=5.1+rnd()*2.7;
       line(a,b,x,y,.54);
       if(j%2===0)line(x,y,x+hand*(2+4*rnd()),j===2?3.5:8.9,.4);
       a=x;b=y;
     }
   }
 }
 for(const x of [6.5,w-6.5])for(const y of [6.5,w-6.5]){
   for(let j=-9;j<=9;j++)for(let i=-9;i<=9;i++){
     const d=max(abs(i),abs(j),.68*(abs(i)+abs(j)));
     if(d>9)continue;
     const b=(d>6?6:d>4?(i+j<0?123:21):63)*(.68+rnd()*.63);
     dot(floor(x*s)+i,floor(y*s)+j,[1.19*b,b,.81*b]);
   }
 }

 png(root+'Resources/HotW/Hud/ThornFrame.png',1,1,[pixels],W,H);
}
// Keep the broader thorn relief on the bag window.
// Soot and old amber around an axe-cut clearing. Keep the middle quiet for the ledger.
function clearing(bg,W,H,s){
 for(let j=0;j<H;j++)for(let i=0;i<W;i++){
   const x=i/s,y=j/s,k=4*(j*W+i);
   const mist=sin(x*.04+y*.38)*2+sin(x*.21-y*.72);
   const a=clamp((bg[k]-12)/52);
   const d=hypot(x-249,y-134);
   const glow=a*(54*exp(-d*d/950)+clamp(18-d+mist*.24)*55);
   const light=(.65+.32*sin(x*.09+y*.035)+.22*sin(x*.21+y*.071))*a;
   const v=bg[k]*(.53+.36*light)+glow;
   bg[k]=v+6;bg[k+1]=v*.57+5;bg[k+2]=v*.23+6;
 }
 // Leaning trunks, torn bark and a bright notch in each near silhouette.
 for(let [base,width,lean,cut] of [[35,18,-15,141],[61,6,-10,168],[290,23,17,159],[267,7,8,184]]){
   let sign=base<150?1:-1;
   for(let j=0;j<H;j++)for(let i=0;i<W;i++){
     let y=j/s,u=(i/s-base-lean*(1-y/220))*sign;
     let edge=width/2+1.5*sin(y*.067)+.44*cos(y*.34)+max(0,y-167)**2*.004;
     let notch=max(0,1-abs(y-cut+.36*u)/(width*.3))*width*.65;
     if(u>edge-notch||u < -edge)continue;
     let p=4*(i+j*W),grain=sin(4*u+.077*y+2*sin(y*.07+u))*.5+.5;
     let light=notch>.3?50+26*grain:u>edge-1?36:5+grain*grain*16;
     bg[p]=light;bg[p+1]=3+.53*light;bg[p+2]=5+.29*light;
   }
 }
}
function bagFrame(forestry=false,w=316,h=220,name=null){
 const s=3, {W,H,pen,rnd,dot,pixels}=brush(w,h,s,904);
 const bg=woods(w,h,s);
 if(forestry)clearing(bg,W,H,s);
 if(name){
   // Red mist and a cloud-streaked, sinking moon behind the West Wood treeline.
   for(let y=0;y<H;y++)for(let x=0;x<W;x++){
     const p=4*(x+y*W),u=x/s,v=y/s,sky=clamp((bg[p]-17)/42);
     const glow=hypot(u-w*.795,v-h*.235),r=24;
     const cloud=.68+.12*cos(v*.5+sin(u*.045))+.09*cos(v*.81-u*.04);
     const moon=(clamp(r-glow+.4)*83+58*exp(-glow*glow/1650))*sky*cloud;
     const wash=clamp(1-v/h)*sky*18;
     bg[p]+=moon+wash;bg[p+1]+=moon*.31;bg[p+2]+=moon*.19;
   }
 }
 const border=10, side=border/2;
 const rail=[7,89,43,12,25,33,17,83,46,9];
 for(let j=0;j<H;j++)for(let i=0;i<W;i++){
   const x=i/s,y=j/s,u=min(x,w-x),v=min(y,h-y),d=min(u,v);
   if(d>=border){
     const f=4*(i+j*W);
     const shade=.93*clamp((d-border+1)/12);
     dot(i,j,[bg[f]*shade+4,bg[f+1]*shade+3,bg[f+2]*shade+4]);
     continue;
   }
   let b=rail[floor(d)]*(.73+.5*rnd());
   if(d===x||d===y)b*=1.16;
   if(abs(u-v)<.6)b*=.37;
   dot(i,j,[b*1.18,b*.94,b*.76]);
 }
 // Each length is drawn with its own dark undercut and glancing edge.
 function branch(a,b,r,t){
   const [x,y]=a,[X,Y]=b;
   pen(x,y+.54,X,Y+.54,r+.57,t+.16,[6,3,4]);
   pen(x,y,X,Y,r,t,[42,26,24]);
   pen(x-r*.32,y-r*.32,X-t*.32,Y-t*.32,r*.68,t*.64,[71,49,39]);
   pen(x-r*.57,y-r*.57,X-t*.57,Y-t*.57,r*.22,t*.18,[126,92,65]);
 }
 for(let edge=0;edge<4;edge++){
   const len=edge%2?h:w;
   const point=(x,v)=>[[x,v],[w-v,x],[w-x,h-v],[v,h-x]][edge];
   const weight=.75;
   for(let hand of [-1,1]){
     const dist=x=>hand>0?x:len-x;
     const p=(x,y)=>point(dist(x),side+y*weight);
     let prev=p(5,0);
     for(let x=12;x<=len/2;x+=7){
       let depth=sin(x*.19)*2.1+sin(.45*x)*.72;
       let q=p(x,depth),r=weight*(1.54+.45*cos(x*.22));
       branch(prev,q,r,r*.76);
       if(x%14===5){
         let a=depth>0?-1:1;
         const b=p(x+3,depth+a*3.4);
         branch(q,b,1.03*weight,.55);
         branch(b,p(x+7,a*5.5),.6,.06);
       }
       prev=q;
     }
     branch(prev,p(len/2,0),1,.45);
   }
 }
 // Small iron settings seated into the thorn relief. Keep the worn
 // upper bevel in the same light as the rails, even on the bottom corners.
 function nail(x,y){
   const tilt=(rnd()-.5)*.44, c=cos(tilt), t=sin(tilt);
   for(let j=-12;j<=12;j++)for(let i=-12;i<=12;i++){
     const u=(i*c+j*t)/s,v=(j*c-i*t)/s;
     const d=max(abs(u),abs(v)*1.08,.72*abs(u+v),.78*abs(u-v))+.1*sin(4*u+v);
     if(d>3.45)continue;
     const light=clamp(.52-.11*u-.17*v);
     // A narrow, uneven contact shadow, dark oxide and a few exposed facets.
     let b=6;
     if(d<2.95)b=d>2.14?14+95*light*light:10;
     b*=.72+.54*rnd();
     if(d<1.72){
       // Chipped oxblood enamel, pooled dark under the lip. A broken
       // glint along one bevel keeps the red from looking self-lit.
       const facet=clamp(.48-.24*u-.32*v+.08*sin(i+2*j));
       const glint=v<-.72&&u<.35&&u>-.98?1:0;
       dot(x*s+i,y*s+j,[59+73*facet+46*glint,6+14*facet+39*glint,9+9*facet+21*glint]);
     }else dot(x*s+i,y*s+j,[1.21*b,.91*b,.7*b]);
   }
 }
 for(let x of [side,w-side])for(let y of [side,h-side])nail(x,y);
 png(root+'Resources/HotW/Hud/'+(name||(forestry?'Forestry':'ForestBags'))+'.png',1,1,[pixels],W,H);
}
function menuArt(){
 bagFrame(false,284,344,'MenuForest');
 bagFrame(false,560,386,'HelpForest');
 // Three finishes for the bevelled black iron controls. One row per state.
 const w=212,h=32,s=2,{W,H,dot,pixels,rnd}=brush(w,h*3,s,2001);
 for(let j=0;j<H;j++)for(let i=0;i<W;i++){
   const x=(i+.5)/s,y=(j+.5)/s%h,row=floor(j/(s*h));
   const u=min(x,w-x),v=min(y,h-y),d=min(u,v,(u+v-3.3)*.707);
   if(d<0)continue;
   const grain=(rnd()+rnd()-1)*6, light=exp(-((y-4)**2)/66);
   const streak=sin(.4*y+.12*sin(x*.33)+.11*cos(x*.6))*1.9;
   const q=grain+streak+light*8;
   let color=[[24+q,17+q,17+q],[65+q*1.6,18+q,17+q],[96+2*q,23+q,19+q]][row];
   if(d<3.8){
     let bright=(d<1?9:d<2?92:d<2.6?25:47)*(x<u+1||y<v+1?1.15:.76);
     const f=bright*(.77+.44*rnd())*(row===2?1.83:row===1?1.21:1);
     color=[f*1.3,f,.72*f];
   }
   const stud=abs(u-11)+.78*abs(y-16);
   if(stud<3.8){
     const f=stud>2.8?9:(y<16?110:51)*(row===2?1.72:1);
     color=[f*1.3,f,f*.68];
   }
   dot(i,j,color);
 }
 png(root+'Resources/HotW/Hud/MenuPlates.png',1,1,[pixels],W,H);
}
function render(){
 menuArt();
 portraitFrame();
 bagFrame();
 bagFrame(true);
 png(root+'Resources/HotW/Hud/WestWood.png',1,1,[woods(1280,126,1)],1280,126);
 canopy();
}
if(require.main===module){bagFrame(true);menuArt();}
module.exports={woods,render};
