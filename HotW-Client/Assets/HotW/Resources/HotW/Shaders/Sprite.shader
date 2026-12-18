// Character and creature billboards (SpriteRenderer). Alpha tested so sprites write depth and sort
// correctly against walls, lit by the same light texture as the world.
// Armour: pixels marked red in _MaskTex (the sprite set's clothing mask) have their hue rotated around the
// grey axis. _Hue = (cos, sin, strength, 0) of the rotation, set per renderer with a MaterialPropertyBlock.
Shader "HotW/Sprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [PerRendererData] _MaskTex ("Clothing Mask", 2D) = "black" {}
        [PerRendererData] _Hue ("Hue Rotation (cos, sin, strength)", Vector) = (1, 0, 0, 0)
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite On
        Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _MaskTex;
            float4 _Hue;
            fixed _Cutoff;
            sampler2D _HotWLightTex;
            float4 _HotWLightRect;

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
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = mul(UNITY_MATRIX_MVP, v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.luv = (wp.xz - _HotWLightRect.xy) * _HotWLightRect.zw;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                // Rodrigues rotation of the colour around the grey axis k = (1,1,1)/sqrt(3).
                float m = tex2D(_MaskTex, i.uv).r * _Hue.z;
                float3 k = float3(0.57735, 0.57735, 0.57735);
                float3 rot = c.rgb * _Hue.x + cross(k, c.rgb) * _Hue.y + k * dot(k, c.rgb) * (1.0 - _Hue.x);
                c.rgb = lerp(c.rgb, saturate(rot), m);
                c *= i.color;
                clip(c.a - _Cutoff);
                fixed4 light = tex2D(_HotWLightTex, i.luv);
                // Keep characters readable at night: they never get darker than 35% of the light.
                fixed3 l = max(light.rgb * 2.0, fixed3(0.35, 0.35, 0.4));
                c.rgb *= l * light.a;
                c.a = 1.0;
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
