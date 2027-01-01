// node HotW-Client/tools/portrait.cjs from the repository root. No runtime 3D portrait.
// Close-up derived from player_1's south-facing hood rings. Keep the same void, eyes and material.
// +Z is toward the viewer. Y runs down the finished tile. Angles are in radians.
const {png,root,clamp,mix,tau}=require('./creature-render.cjs');
const {sin,cos,exp,max,min,hypot,abs,floor,PI}=Math;
const skull=require('./portrait-skull.cjs');
const sky=require('./west-wood-hud.cjs').woods(64,64,1,true);
const W=64, S=4, size=W*S;
const sub=(a,b)=>a.map((p,i)=>p-b[i]);
function normal([a,b,c],[x,y,z]){
 const n=[b*z-c*y,c*x-a*z,a*y-b*x], l=hypot(...n)||1;
 return n.map(k=>k/l*(n[2]<0?-1:1));
}
const sq=x=>x*x;
// Columns 0–11 breathe, 12–26 follow the in-world glance, 27–28 pulse,
// 29–31 recoil. Row 3 has a single static skull. See HudUI.PortraitFrame.
const cols=32;
// The six beats of player_1's idle, with extra in-betweens for the close-up.
// Keep the hold while the right cuff is up, then cut the gaze past it.
function idle(t){
 const keys=[
   // seconds, cuff, pitch, yaw, roll
   [0,0,0,0,0],[.17,0,0,0,0],[.28,.22,.05,-.21,.10],
   [.42,.72,.17,-.45,.245],[.57,1,.23,-.42,.29],
   [.85,1,.23,-.42,.29],[1.01,.89,.07,.25,.035],
   [1.17,.38,-.04,.31,-.07],[1.38,0,0,0,0]
 ];
 let j=1;
 while(t>keys[j][0])j++;
 const a=keys[j-1],b=keys[j],f=(t-a[0])/(b[0]-a[0]);
 return a.slice(1).map((v,i)=>mix(v,b[i+1],f));
}
function frame(stage,i,visitor=null) {
 const dead=stage===3, damage=min(stage,2);
 const breath=!dead&&i<12?(1-cos(i*tau/12))*.5:0;
 const [cuff,nod,glance,cant]=idle(i>=12&&i<27?(i-12)*1.38/15:0);
 const hit=i>=29?[1,.38,-.24][i-29]:0;
 const turn=(visitor?visitor.turn:.25)+glance-.12*cuff-.12*hit;
 const tilt=(visitor?visitor.pitch:.16)+.074*damage-.17*hit+.021*breath+.77*nod;
 const roll=(visitor?visitor.roll:-.035)+.012*breath+[0,.055,-.093,0][stage]+.18*hit+cant;
 const bow=damage*1.9+breath*.68-hit+nod*2.1;
 const depths=new Float32Array(size*size).fill(-100),rgb=new Uint8ClampedArray(size*size*3);
 // Pull the Sawyer back to include the knife pleats and leather yoke.
 const work=visitor&&visitor.patch;
 // The hood hangs over the yoke. Keep its depth range clear of the collar
 // as the head turns, including the dark cloth recessed inside the rim.
 const camera=([x,y,z])=>work?[32.5+.834*(x-32),30.4+.834*(y-32),.834*z]:[x,y,z];
 function head([x,y,z]){
   if(visitor){
     x*=visitor.width;
     if(y>57)x+=visitor.hook*(y-57);
     y=47+(y-47)*visitor.height;
   }
   const a=x*cos(turn)+z*sin(turn), b=z*cos(turn)-x*sin(turn);
   y=47-y;
   const c=y*cos(tilt)+b*sin(tilt);
   return camera([30.5+1.72*(a*cos(roll)-c*sin(roll)),36.8+bow+1.69*(c*cos(roll)+a*sin(roll)),1.71*(b*cos(tilt)-y*sin(tilt))+(work?36:0)]);
 }
 function triangle(a,b,c,color){
   let [ax,ay,az]=a,[bx,by,bz]=b,[cx,cy,cz]=c;
   let den=(by-cy)*(ax-cx)+(cx-bx)*(ay-cy);
   if(abs(den)<.000001)return;
   let left=max(0,Math.ceil(min(ax,bx,cx)*S-.5)),right=min(size-1,floor(max(ax,bx,cx)*S-.5));
   for(let y=max(0,Math.ceil(min(ay,by,cy)*S-.5));y<=min(size-1,(max(ay,by,cy)*S-.5));y++)
    for(let x=left;x<=right;x++){
      let dx=(x+.5)/S-cx, dy=(y+.5)/S-cy;
      const u=((by-cy)*dx+(cx-bx)*dy)/den, v=((cy-ay)*dx+(ax-cx)*dy)/den;
      if(u<0||v<0||u+v>1)continue;
      const z=cz+(az-cz)*u+(bz-cz)*v,k=y*size+x;
      if(z>depths[k]){
        depths[k]=z;
        // Fine slubs in the cloth follow the surface instead of flickering in screen space.
        const grain=1+.09*sin(19*u+84*v)*cos(87*u-31*v)+.069*sin(95*u+67*v);
        rgb[3*k]=color[0]*grain;rgb[3*k+1]=color[1]*grain;rgb[3*k+2]=color[2]*grain;
      }
    }
 }

 const blend=(a,b,t)=>a.map((x,j)=>mix(x,b[j],t));
 const ring=fn=>Array.from({length:16},(_,j)=>fn(j*tau/16,j));
 const both=half=>half.concat(half.slice(1,-1).reverse().map(([x,y,z])=>[-x,y,z]));
 // Retain low-poly planes. Additional seams and tears live in local model space.
 function face(a,b,c,k,project=head){
   const A=project(a),B=project(b),C=project(c);
   const [x,y,z]=normal(sub(B,A),sub(C,A));
   const l=clamp(.17-.68*y+.27*z-.36*x);
   let value=k*(.082+.93*l*l+.31*(1-z)**3);
   let rim=k*clamp(x*.88-.44*y-.21*z)**2;
   const col=[3+55*value+116*rim,1+32*value+8*rim,3+35*value+9*rim];
   if(visitor){
     const lamp=visitor.lamp;
     for(let n=0;n<3;n++)col[n]=3+(value*41+rim*92)*lamp[n];
   }
   triangle(A,B,C,col);
 }
 function band(a,b,shade,project=head){
   for(let j=0;j<a.length;j++){
     const next=(j+1)%a.length,k=typeof shade==='function'?shade(j):shade;
     face(a[j],b[j],b[next],k,project);
     face(a[j],b[next],a[next],k,project);
   }
 }
 // player_1's opening is wider at the cheek, with a high pointed brow.
 const hem=work?both([[0,35.3,13.8],[5.4,36.2,13.5],[9.1,38.8,11.5],[11.7,38.6,7.6],[12.6,38,1],[11,39,-3],[8.4,40,-5],[4.3,40,-7],[0,40,-7.5]]):both([[0,35,12],[5,36,11.5],[8.8,38.6,10],[10.2,40,6],[10,40,1],[9,40,-2],[7.5,40,-5],[4.1,40,-7],[0,40,-7.5]]);
 const cheek=work?both([[0,44,14.9],[6,44.3,14.4],[9.9,45,12.6],[11.8,46,8.5],[11.7,46,2],[10.6,46,-3],[8,46,-6.6],[4.2,46,-8.4],[0,46,-9.2]]):both([[0,44,14.9],[6,44.3,14.4],[9.3,45,12.6],[11.25,46,8.5],[11.6,46,2],[10.6,46,-3],[8,46,-6.6],[4.2,46,-8.4],[0,46,-9.2]]);
 const brow=both([[0,56,10.7],[5,54.6,11],[9.3,50.2,11.7],[10.3,52.5,7.6],[10.2,53.7,2],[9.4,54,-2.6],[6.65,54,-6.5],[3.3,54,-8],[0,54,-8.8]]);
 const crown=both([[0,60,7],[4.5,58,7.25],[7,56,6.8],[8.4,56,4.5],[8.5,57,1],[7.55,57.7,-2.6],[6,58,-5.5],[3,58.1,-7.25],[0,58,-8.1]]);
 const curl=(x,y,z,w,d,slant)=>ring(a=>[x+w*sin(a),y+.5*cos(a)+slant*sin(a),z+d*cos(a)]);
 const top=curl(-1.4,60.3,-1.45,5.95,5.87,-.22);
 const bend=curl(-3.7,63.1,-5,3.7,4.35,-.32);
 const hook=curl(-6.8,64.3,-8.3,1.7,2.25,-1.49);
 const tip=ring(()=>[-12,54+cuff*.45,-10.5]);
 const opening=j=>j<2||j>=14?0:.87;
 if(!dead){
   if(work){
     // A loose second fold of cloth beyond the opening, flaring out over
     // the shoulders and dipping just below the chin.
     const edge=both([[0,32.4,13],[6.1,33.6,13.5],[10.2,36.3,11],[12.1,35.8,7],[13,36.9,1],[12,38,-3],[9,39,-5],[5,39,-7],[0,39,-7.5]]);
     band(edge,hem,j=>[.42,.58,.84,.69,.52,.47,.41,.36,.33,.31,.36,.44,.36,.4,.38,.32][j]);
   }
   band(hem,cheek,opening);band(cheek,brow,opening);// Slightly raised stitched edge and alternating fabric planes under the brow.
   const fold=brow.map((p,j)=>{
     const q=blend(p,crown[j],.32);
     q[2]+=(j%2===0?.54:.15);
     return q;
   });
   band(brow,fold,.81);band(fold,crown,j=>j%2===0?1.28:.96);
   if(visitor && visitor.worker>=6){
      // A pawn ticket clasp on the temple, or a soot-black repair with copper staples.
      const pin=(x,y,z,w,h,col)=>{
         const a=head([x-w,y,z]),b=head([x,y+h,z]),c=head([x+w,y,z]),d=head([x,y-h,z]);
         triangle(a,b,c,col);triangle(c,d,a,col.map(v=>v*.55));
      };
      if(visitor.worker===6){
        pin(-7.3,53,12.8,1.65,2.05,[172,113,49]);
        pin(-7.3,53,13,1,1.2,[59,29,21]);
        pin(-7.3,53.3,13.3,.42,.58,[231,182,93]);
      }else for(let k=0;k<3;k++)pin(5.2+k,56-k,12,.83,.4,[132,88,57]);
   }
   if(visitor && visitor.patch){
      const patch=(A,B,C,m)=>triangle(head(A),head(B),head(C),[84*m,50*m,29*m]);
      const [a,b,c,d]=[[4,56.15,11.4],[8,53,12.3],[8,56,7.5],[4.5,58.7,7.7]];
      patch(a,b,c,.83);patch(a,c,d,1.13);
   }
   band(crown,top,.99);band(top,bend,1.05);band(bend,hook,1.09);band(hook,tip,1.12);
   const lip=[hem[0],hem[1],hem[2],cheek[2],brow[2],brow[1],brow[0],brow[15],brow[14],cheek[14],hem[14],hem[15]];
   const seam=t=>lip.map(p=>{const q=blend(p,[0,46,13],t);q[2]+=.65;return q;});
   band(seam(-.061),seam(.031),1.68);band(seam(.031),seam(.085),.44);
 }
 if(work){
   // The far shoulder sits high, the near shoulder drops away. Each row
   // follows a continuous contour from collar to shoulder to hanging cloth.
   // The folds fall from the turned neck rather than from the frame edges.
   const shawl=([x,y,z])=>[x+.22*breath,y+.69*breath,z];
   function drape(a,b,tones){
     for(let j=0;j<a.length-1;j++){
       const A=shawl(a[j]),B=shawl(a[j+1]),C=shawl(b[j+1]),D=shawl(b[j]);
       const l=tones[j],ink=k=>[l*k,l*k*.74,l*k*.78];
       triangle(A,B,C,ink(1.06));triangle(A,C,D,ink(.94));
     }
   }
   const neck=[[15,38,-2],[16,36,0],[18,36,1],[19,35,3],[23,36,5],
     [29,37,5],[37,35,4],[40,34,2],[42,34,1],[43,35,0],[44,36,-1],[45,37,-2]];
   const crest=[[7,49,0],[11,46,2],[14,45,4],[16,44,5],[20,47,11],
     [28,49,14],[36,47,12],[41,44,9],[44,42,6],[47,43,5],[51,45,3],[54,47,1]];
   const hemline=[[2,56,0],[7,53,4],[11,51,7],[14,50,8],[19,53,13],
     [26,57,16],[35,55,17],[43,50,13],[47,47,10],[51,46,9],[55,48,6],[59,51,2]];
   const lower=[[-5,70,1],[1,67,6],[9,65,11],[12,68,13],[17,69,14],
     [23,72,16],[34,71,16],[44,69,14],[52,68,11],[55,67,10],[59,66,7],[67,68,3]];
   drape(neck,crest,[38,48,25,23,14,12,20,31,45,38,28]);
   drape(crest,hemline,[48,32,17,21,12,9,24,32,46,28,21]);
   drape(hemline,lower,[29,14,23,16,10,9,14,22,13,24,12]);
   // Two overlapping bias folds across the throat under the hood.
   drape([[12,44,8],[17,47,14],[24,50,18],[32,50,18],[41,46,15],[46,42,8]],
         [[12,46,8],[16,49,14],[23,54,18],[31,53,18],[41,49,15],[46,45,8]],
         [34,27,20,16,28]);
   drape([[17,49,14],[21,52,17],[28,54,19],[37,50,19],[45,44,14]],
         [[16,50,14],[22,54,17],[27,57,19],[39,53,19],[46,45,14]],
         [18,10,28,40]);
   // Old leather crosses the nearer shoulder and curves towards the chest.
   const strap=[[46,44,11],[45,46,14],[43,51,16],[39,57,17],[34,66,18]];
   const width=[2.6,3.55,4.4,4.6,4.6];
   const strip=f=>strap.map(([x,y,z],i)=>[x+f*width[i],y+f*(i===0?-.2:1.6),z]);
   function web(lo,hi,k){
     const a=strip(lo),b=strip(hi);
     for(let j=0;j<4;j++){
        const c=[77,47,29].map(v=>v*k*[1.02,1.15,.81,.62][j]);
        triangle(shawl(a[j]),shawl(a[j+1]),shawl(b[j]),c);
        triangle(shawl(b[j+1]),shawl(a[j+1]),shawl(b[j]),c);
     }
   }
   web(-.3,0,.19);web(0,.21,1.21);web(.21,.87,.93);web(.87,1.13,.45);
   drape([[15,47,10],[14,53,13],[12,63,15],[12,68,17]],
         [[17,48,11],[17,54,14],[15,63,16],[15,68,17]],[46,35,29]);
 }else{
   // Shoulder and neck rings share the robe's vertical knife pleats, separate from the head turn.
   const torso=([x,y,z])=>camera([30+1.86*x-.18*cuff*z,35.8+(47-y+z*.18)*1.74+breath*1.1+cuff*min(0,x)*.33,z*1.73]);
   const cape=(w,h,d,dip,fold)=>ring((a,j)=>[(w+(j%2)*fold)*sin(a),h-dip*cos(a)**2,(d+(j%2)*fold)*cos(a)-1.2]);
   const collar=cape(11,41,11,4,1.4);
   const shoulders=cape(16.5,37,13.5,4,1.8);
   band(cape(8,44,9,5,1),collar,.56,torso);
   const pleat=collar.map((p,j)=>{
     const q=blend(p,shoulders,j%2===0?.36:.57);
     q[1]+=j%2===0?-.18:.18;
     return q;
   });
   band(collar,pleat,.98,torso);
   band(pleat,shoulders,1.06,torso);
   band(shoulders,cape(23,23,16,1,2.1),.61,torso);
 }
 // The close crop leaves the wrist below frame, keeping the nod and shoulder turn.
 if(dead){
   // The hood has slipped back. Its lining sits behind the cranium and
   // the fluted lip comes forward around the temples and under the chin.
   const cloth=([x,y,z])=>[x,y,z];
   const cowl=(width,height,z,fold)=>ring((a,n)=>{
     const t=cos(a), ridge=(n%2)*fold;
     return [31+sin(a)*(width+ridge+2.5*t)-t,31-t*(height+ridge),
             z+ridge-5*t+1.5*sin(3*a)];
   });
   const edge=cowl(20,30,20,1.4);
   band(cowl(0,0,-7,0),cowl(18,28,8,0),.09,cloth);
   band(cowl(18,28,8,0),edge,.51,cloth);
   band(edge,cowl(21.6,31.7,19,1.1),1.07,cloth);
   band(cowl(21.6,31.7,19,1.1),cowl(25.6,34,5,2),j=>j%2?.6:1,cloth);
   skull(rgb,depths,size);
 }
 const eyes=dead?[]:[-1,1].map(side=>{
   let energy=stage===0?1:stage===1?(side<0?.38:.96):(side<0?0:.66);
   if(visitor)energy*=visitor.energy;
   energy*=1-.056*breath+.34*hit;
   if(i===27||i===28){
     if(stage===1&&side<0)energy=i===27?.05:.86;
     if(stage===2&&side>0)energy=i===27?.21:1.18;
   }
   return [...head([side*(visitor?visitor.eyes:4.15)+glance*1.12,47.1,11.8]),energy];
 });
 const ash=[0,.49,.86,.32][stage];
 // Sodium light gives way to a cold, almost colourless treeline.
 const wash=[[1,1,1],[1.17,1.22,.68],[.63,.88,1.25],[1,.91,.93]][stage];
 const buf=Buffer.alloc(W*W*4);
 for(let y=0;y<W;y++)for(let x=0;x<W;x++){
   let k=(y*W+x)*4, out=[0,0,0];
   for(let dy=0;dy<S;dy++)for(let dx=0;dx<S;dx++){
     const idx=(y*S+dy)*size+x*S+dx;
     for(let c=0;c<3;c++)out[c]+=(depths[idx]===-100?(visitor?visitor.scene:sky)[k+c]:rgb[idx*3+c])/(S*S);
   }
   // The forest recedes into a cold eclipse as the eyes fail.
   const dusk=dead?.41:damage*.16;
   if(work && y>48 && depths[(y*S+1)*size+x*S+1]<20){
     // Broken highlights in the grain of the strap, moving with the cloth.
     const dy=y-.69*breath-53.4,dx=x+.62*dy-.22*breath-44;
     if(abs(dx)<1.85 && abs(dy)<9){
       const light=(.93+.09*sin(dx*33+dy*21)+.09*cos(17*dy))*(abs(dx+1.42)<.28&&sin(2*dy)>.2?1.38:1);
       for(let c=0;c<3;c++)out[c]*=light;
       const d=hypot(dx-.24,dy-2-dx*.32);
       if(d<1.36)out=[112,78,44].map(n=>n*(d<.8?1.2:.33));
     }
   }
   const vignette=clamp((sq(x-32)+sq(y-32)-320)/870);
   const gray=out[0]*.24+out[1]*.49+out[2]*.27;
   for(let c=0;c<3;c++)out[c]=mix(out[c],gray,ash)*wash[c]*(1-dusk*(.35+.61*vignette));
   for(let [ex,ey,,p] of eyes){
     const d=sq(x+.5-ex)+sq(y+.5-ey);
     out[0]+=p*(173*clamp(2.72-Math.sqrt(d))+141*exp(-d/23));
     const core=exp(-d/3.5);
     out[1]+=p*[24,103,26,24][stage]*core;
     out[2]+=p*(stage===2?32:6)*exp(-d/7);
     if(stage===1)out[1]+=p*30*exp(-d/17);
     if(stage===2&&i===28&&p>0){out[1]+=134*core;out[2]+=75*core;}
   }
   for(let c=0;c<3;c++)buf[k+c]=min(255,Math.round(out[c]));
   buf[k+3]=255;
 }
 return buf;
}
module.exports=frame;
if(require.main===module){
const frames=[];
for(let stage=0;stage<3;stage++)
 for(let i=0;i<cols;i++)frames.push(frame(stage,i));
frames.push(frame(3,0));
png(root+'Resources/HotW/Hud/Wicked.png',cols,4,frames,W,W);
if(process.argv[2])png(process.argv[2],4,1,[0,1,2,3].map(row=>frames[cols*row]),W,W);

}
