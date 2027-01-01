// Character and creature billboards (SpriteRenderer). Alpha tested so sprites write depth and sort
// correctly against walls, lit by the same light texture as the world.
// Armour: pixels marked red in _MaskTex (the sprite set's clothing mask) are coloured, set per renderer with a
// MaterialPropertyBlock. Art with coloured clothing has its hue rotated around the grey axis: _Hue = (cos, sin,
// strength, 0) of the rotation. Art with white clothing is dyed: multiplied by _Dye.rgb, with _Dye.a the strength.
// Both happen before lighting. Black fog (see Fog.cs) darkens sprites with distance from the player, but only
// part as much as the world (_HotWFogCentre.z), so characters stay readable in it.
Shader "HotW/Sprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [PerRendererData] _MaskTex ("Clothing Mask", 2D) = "black" {}
        [PerRendererData] _Hue ("Hue Rotation (cos, sin, strength)", Vector) = (1, 0, 0, 0)
        [PerRendererData] _Dye ("Clothing Dye (rgb, strength)", Vector) = (1, 1, 1, 0)
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
        [HideInInspector] _DepthWrite ("Depth write", Float) = 1
        [HideInInspector] _DstBlend ("Destination blend", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite [_DepthWrite]
        Blend SrcAlpha [_DstBlend]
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
            float4 _Dye;
            fixed _Cutoff;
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
            #include "NightMist.cginc"
            float4 _HotWFog;        // x: where it starts (tiles), y: 1 / (end - start), z: strength, w: height lift
            float4 _HotWFogCentre;  // xy: the player's position, z: how much of the fog sprites take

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
                float3 wp : TEXCOORD2;    // world position: x, z, height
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
                fixed4 c = tex2D(_MainTex, i.uv);
                float cloth = tex2D(_MaskTex, i.uv).r;
                // Hue shift: Rodrigues rotation of the colour around the grey axis k = (1,1,1)/sqrt(3).
                float3 k = float3(0.57735, 0.57735, 0.57735);
                float3 rot = c.rgb * _Hue.x + cross(k, c.rgb) * _Hue.y + k * dot(k, c.rgb) * (1.0 - _Hue.x);
                c.rgb = lerp(c.rgb, saturate(rot), cloth * _Hue.z);
                // Dye: white clothing takes the armour's colour, keeping the art's shading.
                c.rgb = lerp(c.rgb, c.rgb * _Dye.rgb, cloth * _Dye.a);
                clip(c.a - _Cutoff);
                c.rgb *= i.color.rgb;
                fixed4 light = tex2D(_HotWLightTex, i.luv);
                // Keep characters readable at night: they never get darker than 35% of the light.
                fixed3 l = max(light.rgb * 2.0, fixed3(0.35, 0.35, 0.4));
                c.rgb = Grade(c.rgb * l) * light.a;
                float fd = length(i.wp.xy - _HotWFogCentre.xy) - i.wp.z * _HotWFog.w;
                float fog = saturate((fd - _HotWFog.x) * _HotWFog.y);
                c.rgb *= 1.0 - fog * fog * (3.0 - 2.0 * fog) * _HotWFog.z * _HotWFogCentre.z;
                c.rgb = NightMist(c.rgb,i.wp,_HotWFogCentre.xy,.42*light.a,light.rgb);
                c.a = i.color.a;
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
