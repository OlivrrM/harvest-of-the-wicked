// The world once world art exists (see WorldArt.cs and GeometryBuffer.cs). Like HotW/World, lighting comes
// from the HotW light texture, vertex alpha below 1 marks emissive parts and light alpha 0 blanks tiles. On
// top of that each vertex samples its texture from the world atlas, pixel for pixel:
//   uv0 = texture coordinates (they may run past 0..1 to repeat), uv1 = the texture's rectangle in the atlas,
//   uv2.rgb = faction colour shown where the texture's mask is red, uv2.a = 2 for untextured placeholder
//   geometry (adds the detail grain) or 0..1 for how much of an overlay ground tile shows (ragged edges).
// Pixels whose texture alpha is below half are cut out; green in the mask glows in the dark.
Shader "HotW/WorldArt"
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
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _HotWLightTex;
            float4 _HotWLightRect;
            sampler2D _HotWDetailTex;
            float _HotWDetailStrength;
            sampler2D _HotWAtlas;
            sampler2D _HotWMaskAtlas;
            sampler2D _HotWBlendTex;
            float _HotWBlendScale;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 rect : TEXCOORD1;
                float4 extra : TEXCOORD2;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 rect : TEXCOORD1;
                float4 extra : TEXCOORD2;
                float4 wuv : TEXCOORD3;   // xy: light texture, zw: detail grain
                float2 buv : TEXCOORD4;   // ground edge noise
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = mul(UNITY_MATRIX_MVP, v.vertex);
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.wuv.xy = (wp.xz - _HotWLightRect.xy) * _HotWLightRect.zw;
                o.wuv.zw = wp.xz * 0.37 + wp.y * float2(0.29, 0.53);
                o.buv = wp.xz * _HotWBlendScale;
                o.color = v.color;
                o.uv = v.uv;
                o.rect = v.rect;
                o.extra = v.extra;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 auv = i.rect.xy + frac(i.uv) * i.rect.zw;
                fixed4 tex = tex2D(_HotWAtlas, auv);
                fixed4 mask = tex2D(_HotWMaskAtlas, auv);
                fixed edge = tex2D(_HotWBlendTex, i.buv).r;
                float cover = min(i.extra.a, 1.0);
                clip(min(tex.a - 0.5, cover - (0.3 + 0.4 * edge)));

                fixed4 light = tex2D(_HotWLightTex, i.wuv.xy);
                fixed detail = tex2D(_HotWDetailTex, i.wuv.zw).r;
                fixed grain = saturate(i.extra.a - 1.0);
                fixed3 tint = lerp(fixed3(1.0, 1.0, 1.0), i.extra.rgb, mask.r);
                fixed3 col = tex.rgb * tint * i.color.rgb * (1.0 + (detail - 0.5) * _HotWDetailStrength * grain);
                fixed emissive = max(1.0 - i.color.a, mask.g);
                fixed3 lit = col * light.rgb * 2.0;
                col = lerp(lit, col, emissive) * light.a;
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
