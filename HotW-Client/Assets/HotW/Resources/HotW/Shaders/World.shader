// Terrain, walls and props. Geometry is vertex coloured; lighting comes from the HotW light texture
// (one texel per tile around the camera, see LightField.cs). Vertex alpha below 1 marks emissive parts
// (lamps, flames) that ignore darkness. Light alpha 0 blanks tiles (outside an enclosed room).
// Black fog (see Fog.cs) darkens everything with distance from the player, less the higher it is.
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
            // Daytime grade (LightField): x = saturation, y = how far colours sink into the haze, rgb of _HotWHaze
            // its colour. Identity (1, 0) at night and in menus.
            float4 _HotWGrade;
            float4 _HotWHaze;
            fixed3 Grade(fixed3 c)
            {
                fixed lum = dot(c, fixed3(0.299, 0.587, 0.114));
                c = lerp(fixed3(lum, lum, lum), c, _HotWGrade.x);
                return lerp(c, _HotWHaze.rgb, _HotWGrade.y);
            }
            sampler2D _HotWDetailTex;
            float _HotWDetailStrength;
            #include "NightMist.cginc"
            float4 _HotWFog;        // x: where it starts (tiles), y: 1 / (end - start), z: strength, w: height lift
            float4 _HotWFogCentre;  // xy: the player's position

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
                float3 wp : TEXCOORD2;    // world position: x, z, height
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = mul(UNITY_MATRIX_MVP, v.vertex);
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.luv = (wp.xz - _HotWLightRect.xy) * _HotWLightRect.zw;
                o.duv = wp.xz * 0.37 + wp.y * float2(0.29, 0.53);
                o.wp = float3(wp.x, wp.z, wp.y);
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 light = tex2D(_HotWLightTex, i.luv);
                fixed detail = tex2D(_HotWDetailTex, i.duv).r;
                fixed3 col = i.color.rgb * (1.0 + (detail - 0.5) * _HotWDetailStrength);
                fixed emissive = 1.0 - i.color.a;
                fixed3 lit = Grade(col * light.rgb * 2.0);
                col = lerp(lit, col, emissive) * light.a;
                float fd = length(i.wp.xy - _HotWFogCentre.xy) - i.wp.z * _HotWFog.w;
                float fog = saturate((fd - _HotWFog.x) * _HotWFog.y);
                fog = fog * fog * (3.0 - 2.0 * fog) * _HotWFog.z;
                col *= 1.0 - fog * (1.0 - 0.5 * emissive);
                col = NightMist(col,i.wp,_HotWFogCentre.xy,light.a*(1.0-.85*emissive),light.rgb);
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
