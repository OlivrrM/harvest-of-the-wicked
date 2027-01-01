// Run from the project root. All plates use additive colour and point sampling.
const {png,root,clamp} = require('./creature-render.cjs');
const {abs,atan2,cos,sin,exp,hypot,max,round} = Math;
const N=128;
function plate(light){
  const data=Buffer.alloc(N*N*4);
  for(let y=0;y<N;y++)for(let x=0;x<N;x++){
    const u=(2*x+1)/N-1, v=1-(2*y+1)/N;
    const w=4*(y*N+x), r=hypot(u,v), a=atan2(v,u);
    const value=clamp(light(u,v,r,a)*clamp((.99-max(abs(u),abs(v)))*8));
    // A short ramp from copper through honey into hot ivory.
    const hot=Math.sqrt(value);
    data[w]=255;
    data[w+1]=round(102+146*hot);
    data[w+2]=round(35+187*value);
    data[w+3]=round(255*value);
  }
  return data;
}
const core=plate((x,y,r,a)=>{
  const grain=1+.10*sin(17*a+3*r)+.06*cos(9*a-2*r)+.05*cos(28*a);
  return 1.12*exp(-106*r*r)+.85*exp(-6.4*r)*grain+.21*exp(-3.6*r);
});
// Uneven lengths and widths leave dark wedges between the shafts.
const rays=plate((x,y,r,a)=>{
  let sum=0;
  for(let i=0;i<41;i++){
    const angle=2.39996*i+.12*sin(i*4.1);
    const d=x*cos(angle)+y*sin(angle);
    if(d<=0)continue;
    const width=.007+d*(.014+.011*cos(i*1.17));
    const side=(y*cos(angle)-x*sin(angle))/width;
    const end=.58+.32*cos(i*1.67);
    sum+=(.27+.18*sin(i*2.3))*exp(-side*side)*clamp(1-d/end);
  }
  return sum*clamp(r*7);
});
const shaft=plate((x,y)=>{
  const t=abs(y), taper=clamp(1-t*(y<0?1.7:1));
  const edge=abs(x)*(.82+t);
  return taper*(.75*exp(-21*edge)+.22*exp(-6*edge)+
    .16*exp(-50*abs(x+.17-.06*y))+.095*exp(-45*abs(x-.26+.075*y)));
});
const streak=plate((x,y)=>{
  const t=abs(x);
  return (.9*exp(-18*abs(y))+.27*exp(-5*abs(y)))*clamp(1-t)*(1-.35*t);
});
// Four torn lances. The tip faces right. Shorter barbs and a broken
// second filament catch the light separately from the long central taper.
function lance(i){
  return plate((x,y)=>{
    const u=(x+1)*.5, remaining=.957-u, side=i%2?1:-1;
    const v=y*side-.026*sin(5*u+i)*remaining;
    const d=abs(v), length=.16+.024*i;
    const needle=i<2;
    const spine=(.25+u*1.1)*exp(-d/(.022+.033*u))*clamp(remaining*22);
    const bloom=.46*exp(-d*6.5)*u*clamp(remaining*10);
    // Keep two profiles long and fine. The others split off a single
    // broken barb, with a dimmer return edge rather than a solid triangle.
    const blade=clamp(remaining*32)*clamp((length*1.3-remaining)*9);
    const wing=abs(v+remaining*(needle?.34:1.23));
    const barb=blade*(.86*exp(-22*wing)+.42*exp(-23*abs(v-remaining*(needle?.24:.82))));
    const head=blade*.58*clamp((remaining*(needle?.28:.81)-d)*8);
    const glint=exp(-24*abs(v-.23+.17*u))*clamp((.69+.069*i-u)*14);
    const shard=exp(-22*abs(v+.39-.25*u))*clamp((.34+.12*i-u)*18);
    const grain=.96+.04*sin(109*u+14*v+i);
    return clamp(u*2.15)*grain*(spine+bloom+barb+head+.57*glint+.47*shard);
  });
}
png(root+'Resources/HotW/Effects/level_light.png',2,4,[core,rays,shaft,streak,...[0,1,2,3].map(lance)],N,N);
