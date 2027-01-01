// Native-resolution orthographic creature renderer. Z towards viewer, Y up.
const fs=require('fs'), z=require('zlib');
const {PI,sin,cos,abs,pow,exp,max,min,floor,sqrt,hypot}=Math;
const W=96,H=64,S=3, tau=PI*2, root='HotW-Client/Assets/HotW/';
const mix=(a,b,t)=>a+(b-a)*t, clamp=x=>min(1,max(0,x));
function png(name,cols,rows,frames,W,H){
 const w=W*cols,h=H*rows, data=Buffer.alloc(h*(4*w+1)), header=Buffer.alloc(13);
 header.writeUInt32BE(w);header.writeUInt32BE(h,4);header[8]=8;header[9]=6;
 frames.forEach((frame,i)=>{if(frame)for(let y=0;y<H;y++)
   frame.copy(data,(floor(i/cols)*H+y)*(4*w+1)+1+i%cols*W*4,y*W*4,(y+1)*W*4)});
 function chunk(s,buf){
   const b=Buffer.alloc(buf.length+12); b.writeUInt32BE(buf.length);b.write(s,4);buf.copy(b,8);
   let c=-1;for(let i=4;i<b.length-4;++i){c^=b[i];for(let j=0;j<8;j++)c=c>>>1^((c&1)?0xedb88320:0)}
   b.writeUInt32BE(~c>>>0,b.length-4);return b;
 }
 fs.writeFileSync(name,Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',header),
   chunk('IDAT',z.deflateSync(data)),chunk('IEND',Buffer.alloc(0))]));
}
const sub=(a,b)=>a.map((v,i)=>v-b[i]),cross=([a,b,c],[x,y,z])=>[b*z-c*y,c*x-a*z,a*y-b*x];
function project(pixelsPerModelUnit,draw,width=W,H=64,pivot=5){
 const stride=width*S;
 const depth=new Float32Array(stride*H*S).fill(-999),pix=new Uint8ClampedArray(depth.length*3);
 // Z toward viewer, Y up. Project from a slightly raised viewpoint.
 // Optional local UV painter for cutout plumage, cloth and other fine details.
 function mesh(n,m,point,wet=.2,paint){
   const rows=[];
   for(let i=0;i<=n;i++){
     const row=[];rows.push(row);
     for(let j=0;j<=m;j++){
       const [x,y,z,r,g,b]=point(i/n,tau*j/m);
       const px=width/2+(x-1)*pixelsPerModelUnit;
       const py=H-(pivot+y*.95-z*.31)*pixelsPerModelUnit;
       row.push([px*S,py*S,(z*.95+y*.31)*pixelsPerModelUnit,r,g,b,i/n,j/m]);
     }
   }
   for(let i=0;i<n;i++)for(let j=0;j<m;j++){
     const a=rows[i][j],b=rows[i+1][j],c=rows[i][j+1],d=rows[i+1][j+1];
     const [x,y,z]=cross(sub(b,c),sub(d,a)),k=Math.sign(z)/(hypot(x,y,z)||1);
     const light=.47+.60*max(-.52,(-.48*x-.81*y+.33*z)*k);
     const glint=wet*115*pow(max(0,(-.22*x-.5*y+.837*z)*k),18);
     triangle(a,b,c,light,glint,paint);triangle(c,b,d,light,glint,paint);
   }
 }
 function triangle(a,b,c,l,s,paint){
   const dx=b[0]-a[0],dy=b[1]-a[1],ex=c[0]-a[0],ey=c[1]-a[1],det=dx*ey-dy*ex;
   if(abs(det)<1e-6)return;
   const x0=max(0,Math.ceil(min(a[0],b[0],c[0]))),x1=min(stride-1,max(a[0],b[0],c[0]));
   const y0=max(0,Math.ceil(min(a[1],b[1],c[1]))),y1=min(S*H-1,max(a[1],b[1],c[1]));
   for(let y=y0;y<=y1;y++)for(let x=x0;x<=x1;x++){
     const u=((x-a[0])*ey-(y-a[1])*ex)/det,v=((y-a[1])*dx-(x-a[0])*dy)/det,w=1-u-v;
     if(min(u,v,w)<-1e-6)continue;
     const i=y*stride+x,h=a[2]*w+b[2]*u+c[2]*v;
     if(h<depth[i])continue;
     if(paint){
       const color=paint(a[6]*w+b[6]*u+c[6]*v,a[7]*w+b[7]*u+c[7]*v,l);
       if(!color)continue;
       for(let j=0;j<3;j++)pix[i*3+j]=color[j];
       depth[i]=h;
       continue;
     }
     depth[i]=h;
     for(let j=0;j<3;j++)pix[i*3+j]=(a[j+3]*w+b[j+3]*u+c[j+3]*v)*l+s;
   }
 }
 draw(mesh);
 const out=Buffer.alloc(width*H*4);
 for(let y=0;y<H;y++)for(let x=0;x<width;x++){
   const p=(x+width*y)*4, rgb=[0,0,0];let count=0;
   for(let j=0;j<S;j++)for(let k=0;k<S;k++){
     const ix=(y*S+j)*stride+x*S+k;
     if(depth[ix]<-900)continue;
     let edge=0;
     for(const step of [S,-S,S*stride,-S*stride])if(depth[ix]-depth[ix+step]>4)edge++;
     for(let channel=0;channel<3;channel++)rgb[channel]+=pix[ix*3+channel]*(1-.19*edge);
     count++;
   }
   if(count<4)continue;
   for(let channel=0;channel<3;channel++)out[p+channel]=Math.min(255,Math.round(rgb[channel]/count));
   out[p+3]=255;
 }
 return out;
}
module.exports={project,png,W,H,root,tau,mix,clamp};
