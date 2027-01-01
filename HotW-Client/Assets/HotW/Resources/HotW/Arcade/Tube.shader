Shader "HotW/ArcadeTube" {
 Properties { _Bezel ("Cabinet",2D)="black" {} _MainTex ("Video",2D)="black" {} _Scene ("Track",2D)="black" {} }
 SubShader {
  Tags {"Queue"="Geometry+30" "RenderType"="Opaque"}
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex, _Bezel, _Scene;
   struct In {float4 vertex:POSITION; float2 uv:TEXCOORD0;};
   struct Out {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
   Out vert(In v){ Out o; o.pos=mul(UNITY_MATRIX_MVP,v.vertex); o.uv=v.uv; return o; }
   fixed4 frag(Out i):SV_Target {
     float2 p=(i.uv-float2(.42958,.5))*float2(3.07359,2.84024);
     float2 r=max(abs(p)-float2(.89,.85),0)*float2(1.36,1);
     if(dot(r,r)>.022) return tex2D(_Bezel,i.uv);
     float2 uv=.5+.5*p*(.976+.022*p.yx*p.yx);
     fixed4 ui=tex2D(_MainTex,uv);
     float3 light=lerp(tex2D(_Scene,uv).rgb, ui.rgb, ui.a);
     float scan=.94-.065*cos(uv.y*1407.4335);
     float shine=.065*saturate(1-length((p-float2(-.69,.81))*float2(.85,2.8)));
     float shade=1.13-.18*dot(p,p);
     light=light*shade*scan+shine+float3(.008,.008,.022);
     return fixed4(light,1);
   }
   ENDCG
  }
 }
 Fallback "Unlit/Texture"
}
