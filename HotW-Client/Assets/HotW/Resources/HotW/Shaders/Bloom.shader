// The halo round flames and lit windows (see FireSprites.cs): a soft, plain bloom, additive, as if baked into a
// pre-rendered frame. Each quad's glow falls off smoothly from its middle, a bright core and a long, faint skirt,
// and fades where the tiles are unseen or fogged. Vertex colour is the glow's colour, its alpha the strength.
Shader "HotW/Bloom"
{
    Properties
    {
    }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off
        Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _HotWLightTex;
            float4 _HotWLightRect;
            float4 _HotWFog;
            float4 _HotWFogCentre;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                float2 luv : TEXCOORD1;
                float3 wp : TEXCOORD2;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = mul(UNITY_MATRIX_MVP, v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.luv = (wp.xz - _HotWLightRect.xy) * _HotWLightRect.zw;
                o.wp = float3(wp.x, wp.z, wp.y);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 d = i.uv * 2.0 - 1.0;
                float r = saturate(1.0 - length(d));
                // A bright core and a long, faint skirt.
                float glow = r * r * 0.55 + r * r * r * r * 0.45;
                float fd = length(i.wp.xy - _HotWFogCentre.xy) - i.wp.z * _HotWFog.w;
                float fog = saturate((fd - _HotWFog.x) * _HotWFog.y);
                fog = fog * fog * (3.0 - 2.0 * fog) * _HotWFog.z;
                fixed4 c = i.color;
                c.a = i.color.a * glow * tex2D(_HotWLightTex, i.luv).a * (1.0 - 0.6 * fog);
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
