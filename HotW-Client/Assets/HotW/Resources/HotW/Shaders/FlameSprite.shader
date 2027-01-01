// Flame sprite sheets on braziers and ritual fires (see FireSprites.cs): unlit, straight alpha, drawn after the
// world with depth testing but no depth writes, so logs and basket spikes hide the flame's foot. The day/night
// light does not dim them; tiles the player cannot see (light alpha 0) hide them, and the black fog only
// half-darkens them, as it does lamps.
Shader "HotW/FlameSprite"
{
    Properties
    {
        _MainTex ("Sheet", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent+6" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile __ HOTW_MAW
            #include "UnityCG.cginc"

            sampler2D _MainTex;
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
                #ifdef HOTW_MAW
                // Centre each sample inside its own 4x4 sheet cell. The source
                // alpha alone controls coverage, including the small sparks.
                float2 count = max(1.0, floor(i.color.rg * 255.0 + 0.5));
                float2 sheet = i.uv * 4.0;
                float2 pixel = (floor(frac(sheet) * count) + 0.5) / count;
                fixed4 c = tex2D(_MainTex, (floor(sheet) + pixel) * 0.25);
                c.rgb *= half3(1.0, 0.843, 0.631);
                #else
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                #endif
                c.a *= tex2D(_HotWLightTex, i.luv).a;
                float fd = length(i.wp.xy - _HotWFogCentre.xy) - i.wp.z * _HotWFog.w;
                float fog = saturate((fd - _HotWFog.x) * _HotWFog.y);
                fog = fog * fog * (3.0 - 2.0 * fog) * _HotWFog.z;
                c.rgb *= 1.0 - 0.5 * fog;
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
