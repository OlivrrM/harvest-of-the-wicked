Shader "HotW/Cartridge3D" {
 Properties { _MainTex ("Paint",2D)="white" {} _Wheels ("Tyres",2D)="white" {} _BodyMask ("Preserve trim",2D)="white" {} }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   Cull Off
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex,_Wheels,_BodyMask;
   float4 _Tint,_RoadFog,_Details,_Burst;
   float _ArrowTrim;
   struct V {float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; float2 hub:TEXCOORD1;};
   struct F {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 n:TEXCOORD1; float2 data:TEXCOORD2;};
   F vert(V v){
     F o;
     float wheel=step(-900,v.hub.x)*_Details.x;
     float s=sin(_Details.y*wheel), c=cos(_Details.y*wheel);
     float2x2 spin=float2x2(c,-s,s,c);
     v.vertex.yz=mul(spin,v.vertex.yz-v.hub)+v.hub;
     v.normal.yz=mul(spin,v.normal.yz);
     if(_Burst.z>.5 && wheel>.5){
       // All vertices of a wheel share the same hub and side of the axle.
       float side=sign(v.vertex.x), axle=sign(v.hub.y);
       float t=_Burst.x;
       float launch=7.4+side*1.3+axle*.85;
       float air=min(t,launch/11);
       float bounce=min(t-air,launch*.40/11);
       float lift=air*(launch-11*air)+bounce*(launch*.40-11*bounce);
       v.vertex.xyz+=float3(side*3*t,lift,(axle*4.8-2)*t)*_Burst.y;
     }
     o.pos=mul(UNITY_MATRIX_MVP,v.vertex);
     o.n=UnityObjectToWorldNormal(v.normal);
     o.uv=v.uv;
     o.data=float2(wheel,o.pos.w);
     return o;
   }
   fixed4 frag(F i):SV_Target{
     if(_Details.w>0.5){
       float2 q=i.uv;
       float3 sky=lerp(_RoadFog.rgb,_Tint.rgb,saturate(q.y*3.2-1.98));
       float2 r=(q-float2(.748,.812))*float2(1.42857,1);
       float d=length(r);
       float retro=_Details.z;
       sky+=float3(.34,.15,.025)*saturate(1-d*4);
       if(d<.066+retro*.067 && (retro<.5 || r.y>0 || frac(q.y*42)>.24))
          sky=lerp(float3(1,.98,.79),lerp(float3(1,.13,.44),float3(1,.93,.32),saturate(.56+r.y*4)),retro);
       if(retro>.5 && frac(sin(dot(floor(q*float2(320,224)),float2(13.673,48.3)))*4375.57)>.997) sky+=.7;
       return fixed4(sky,1);
     }
     if(_Burst.z>.5)clip(i.data.x-.5);
     if(_Details.z<-.5){
       // Three bands of warm light across each fire and smoke lobe.
       float lightDir=dot(normalize(i.n),float3(-.49,.80,.32));
       float3 shade=lightDir<-.1?float3(.63,.48,.52):
                    lightDir<.58?float3(.9,.8,.75):float3(1.13,1.08,1.05);
       return fixed4(_Tint.rgb*shade,1);
     }
     fixed4 tex=tex2D(_MainTex,i.uv);
     if(i.data.x>.5) tex=tex2D(_Wheels,i.uv);
     clip(tex.a-.4);
     if(_Details.z>2.5)tex.rgb=_Tint.rgb*(.58+tex.g*.52);
     else if(_Details.z>1.5 && i.data.x<.5)
     {
       fixed4 trim=tex2D(_BodyMask,i.uv);
       if(_ArrowTrim>.5){
         // Arrow's stock green atlas is offset from the colour overlay. Use
         // the overlay's own trim and remove green spill on antialiased edges.
         trim.g=min(trim.g,max(trim.r,trim.b));
         tex.rgb=trim.rgb;
       }
       tex.rgb=lerp(_Tint.rgb,tex.rgb,trim.a);
     }
     else if(_Details.z<1.5) tex.rgb*=_Tint.rgb;
     float3 n=normalize(i.n);
     float lambert=saturate(dot(n,float3(-.52,.78,.34)));
     float3 light=float3(.66,.69,.79)+lambert*float3(.52,.48,.39)+.09*n.y;
     float3 paint=tex.rgb*lerp(light,1,step(.5,_Details.z)*(1-step(1.5,_Details.z)));
     float fog=saturate((i.data.y-16)*_RoadFog.w);
     return fixed4(lerp(paint,_RoadFog.rgb,fog),1);
   }
   ENDCG
  }
 }
}
