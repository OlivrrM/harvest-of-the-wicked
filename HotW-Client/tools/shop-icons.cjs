const {png,root}=require('./creature-render.cjs');
module.exports=({studio,g})=>{
 for(let id of [41,46]){
  let {wash,oval:O,stroke:L,poly:P,finish}=studio(id+331);
  wash(29,29,31,0x493020);
  if(id===46){
   for(let [x,y] of [[40,35],[39,30],[41,25],[39,20],[23,44],[21,39]]){
    O(x,y+3,20,14,0x100708);O(x,y+3,18.5,12.5,g(x-19,y,x+18,y,0x5c271a,0xf19349,0x371713,0x914331));
    O(x,y,18.5,12.5,g(x-8,y-11,x+9,y+10,0xffdb91,0xb95e31,0x61251f));
    O(x,y,16,10,0x663221);O(x+.5,y+.5,14,9,g(x-7,y-10,x,y+10,0xb66537,0xe9a45e,0x77351f));
    for(let col of [0x512018,0xffda90]){
      L([x-3,y-3,x+1,y-6,x+1,y+5,x-3,y+5,x+5,y+5],2,col);y--;
    }
   }
  }else for(let [x,y] of [[6,43],[14,32],[9,21]]){
   P([x-2,y,x+42,y-26,69,y-19,x+31,y+20,x-2,y+10],0x120906);
   P([x,y,x+39,y-25,x+69,y-18,x+29,y+7],g(x,y,x+39,y-23,0xffdb8e,0xae6743,0x674733));
   for(let i=1;i<7;i++){
     let u=x+i*4,v=y+i;
     L([u,v,u+5,v-4,u+12,v-7,u+24,v-15,u+38,v-24],i%2?.8:1.4,i%2?0xeabd7a:0x5c2f22,.72);
   }
   P([x+29,y+7,x+69,y-18,x+69,y-9,x+29,y+16],g(x+28,y,x+36,y+11,0x331814,0x995836,0x351c16));
   P([x,y,x+29,y+7,x+29,y+16,x,y+9],g(x,y,x+26,y+12,0xa65830,0xeeb975,0x8b4e2d));
   for(let i=2;i<9;i+=2)L([x+1,y+i,x+11,y+i+4,x+23,y+i+5,x+28,y+i+7],.9,0x72391f,.82);
   L([x,y,x+29,y+7,x+59,y-12],1.3,0xffdea2);
   L([x+6,y+10,x+9,y+6,x+10,y+3],1.5,0x4e281b);
  }
  png(root+'Resources/HotW/ItemIcons/'+id+'.png',1,1,[finish()],32,32);
 }
}