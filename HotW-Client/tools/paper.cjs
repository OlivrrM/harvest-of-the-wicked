// Inventory Foley. Run with Node from the repository root.
const {hz,rand,noise,resonance,save}=require('./west-wood-audio.cjs');
const {sin,exp,PI}=Math;
function paper(lift){
 const out=new Float64Array(Math.round(hz*.46));
 // The paper flexes, then the edges of individual notes slide past each other.
 function flick(t,len,level,tone){
   const i=Math.round(t*hz),n=Math.round(len*hz);
   let last=0,crease=0;
   const mid=resonance(970*tone,740),high=resonance(2860*tone,1680);
   for(let j=0;j<n;j++){
     const x=noise(),p=j/n,envelope=sin(PI*Math.pow(p,.64));
     crease=rand()<.079?rand()*.87:crease*.66;
     out[i+j]+=level*envelope*(.2+crease)*(.72*mid(x)+.75*high(x)+.20*(x-last));
     last=x;
   }
 }
 flick(0,.13,.31,.83);
 // Grip and release leave short quiet gaps between groups of creases.
 const creases=lift?[.007,.014,.035,.053,.132,.139,.157,.172,.186,.243,.29,.305,.328]:
                    [.001,.008,.016,.036,.052,.095,.103,.112,.135,.156,.224,.235,.277];
 for(let i=0;i<13;i++){
   const t=i/13;
   flick(creases[i],.022+rand()*.05,(lift?.51+.69*sin(PI*t):1.2-.73*t)*(.63+rand()*.57),
     .86+.2*noise()+(lift?t:1-t)*.34);
   const rattle=resonance(540+rand()*920,136);
   for(let j=0;j<400;j++)
     out[Math.round(hz*creases[i])+j]+=.65*rattle(j<16?noise():0)*exp(-j/130);
 }
 // A soft, dry stack landing. No metal click.
 if(!lift){
   const thud=resonance(235,210);
   for(let i=0;i<2100;i++)out[i+120]+=thud(noise())*.97*exp(-i/350);
 }
 for(let i=0;i<out.length;i++)out[i]=Math.tanh(1.95*out[i]);
 save(lift?'paper-lift':'paper-place',out,lift?.57:.62);
}
paper(true);paper(false);
