// West Wood console. Two native 192 x 42 plates for the empty and powered deck.
const {png,root}=require('./creature-render.cjs');
const {abs,round,sin,cos,hypot,min,max,exp}=Math;
function panel(on){
 const pixels=Buffer.alloc(192*42*4);
 for(let y=0;y<42;y++)for(let x=0;x<192;x++){
    let noise=sin(x*45+y*89)*cos(y*33-x*11);
    let color=[59,47,44], light=.92+.14*noise+.05*sin(y*1.4)-.25*y/42;
    const lip=min(x,y,191-x,41-y);
    if(lip<3)light=lip===0?.22:lip===1?(y<2||x<2?2.1:.65):1.27;
    else if(y===4 || y===36)light=.33;
    else if(y===5||y===37)light=1.32;
    // Moulded socket on the left.
    const recess=min(15-abs(x-24),15-abs(y-20));
    if(recess>=0)light=recess===0?1.52:recess===1?.58:.17;
    if(!on&&abs(x-24)<=10&&abs(y-20)<=10){
       let dx=x-24,dy=y-20;
       light=abs(dx)===10||dy===-10?1.44:dy===10||dy===8?.31:.89;
       if(abs(dx)<=6&&dy<4&&dy>=-9)light=.46;
       if(abs(dx)<6&&dy>=8)light=dy===10?.25:(x%2?.55:1.23);
    }
    if(x>43&&x<155){
       if(y>=8&&y<=24)light=y===24?1.18:y<10?.16:.34+.09*noise;
       if(y>=27&&y<34){
         light=[.59,.08,.12,.21,.23,.39,1.78][y-27];
         if(on&&y===30&&x>=56&&x<143){color=[125,103,86];light=.9+.13*noise;}
       }
    }
    if(x>161&&x<182&&y>6&&y<25)light=[.12,1.5,.83][y%3];
    const d=hypot(x-171.5,y-29.5);
    if(d<3.6){color=d>2.5?[17,13,12]:on?[255,66,27]:[118,37,23];light=max(.25,.91+.32*(29.5-y));}
    for(const cx of [5,186])for(const cy of [8,33]){
       const ds=hypot(x-cx,y-cy);
       if(ds<=2)light=ds>1.5?.28:y===cy?.5:y<cy?1.9:.88;
    }
    for(let j=0;j<3;j++)pixels[(x+y*192)*4+j]=min(255,round(color[j]*light+(on?[91,26,9][j]*exp(-d*d/27):0)));
    pixels[(x+y*192)*4+3]=255;
 }
 return pixels;
}
png(root+'Resources/HotW/Hud/Deck.png',1,2,[panel(false),panel(true)],192,42);
