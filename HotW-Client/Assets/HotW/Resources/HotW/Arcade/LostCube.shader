Shader "HotW/OutsideCube" {
 SubShader {
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct V {float4 pos:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;};
   struct F {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float shade:TEXCOORD1;};
   F vert(V v){
     F o;
     o.pos=mul(UNITY_MATRIX_MVP,v.pos);
     o.uv=v.uv;
     o.shade=.79+.23*dot(UnityObjectToWorldNormal(v.n),normalize(float3(.38,.85,-.38)));
     return o;
   }
   fixed4 frag(F i):SV_Target{
     float2 d=abs(i.uv-.5);
     if(abs(d.x-.16)<.05 && d.y<.14)return fixed4(.023,.018,.035,1);
     return fixed4(fixed3(.96,1,.88)*i.shade,1);
   }
   ENDCG
  }
 }
}
