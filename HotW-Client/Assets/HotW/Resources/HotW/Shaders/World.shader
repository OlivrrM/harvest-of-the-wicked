// Terrain, walls and props. Geometry is vertex coloured; lighting comes from the HotW light texture
// (one texel per tile around the camera, see LightField.cs). Vertex alpha below 1 marks emissive parts
// (lamps, flames) that ignore darkness. Light alpha 0 blanks tiles (outside an enclosed room).
Shader "HotW/World"
{
    Properties
    {
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _HotWLightTex;
            float4 _HotWLightRect;
            sampler2D _HotWDetailTex;
            float _HotWDetailStrength;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 luv : TEXCOORD0;
                float2 duv : TEXCOORD1;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = mul(UNITY_MATRIX_MVP, v.vertex);
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.luv = (wp.xz - _HotWLightRect.xy) * _HotWLightRect.zw;
                o.duv = wp.xz * 0.37 + wp.y * float2(0.29, 0.53);
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 light = tex2D(_HotWLightTex, i.luv);
                fixed detail = tex2D(_HotWDetailTex, i.duv).r;
                fixed3 col = i.color.rgb * (1.0 + (detail - 0.5) * _HotWDetailStrength);
                fixed emissive = 1.0 - i.color.a;
                fixed3 lit = col * light.rgb * 2.0;
                col = lerp(lit, col, emissive) * light.a;
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
