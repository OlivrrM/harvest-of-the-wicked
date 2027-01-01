// The world once world art exists (see WorldArt.cs and GeometryBuffer.cs). Like HotW/World, lighting comes
// from the HotW light texture, vertex alpha below 1 marks emissive parts and light alpha 0 blanks tiles. On
// top of that each vertex samples its texture from the world atlas, pixel for pixel:
//   uv0 = texture coordinates (they may run past 0..1 to repeat), uv1 = the texture's rectangle in the atlas,
//   uv2.rgb = faction colour shown where the texture's mask is red, uv2.a = 2 for untextured placeholder
//   geometry (adds the detail grain) or 0..1 for how much of an overlay ground tile shows (ragged edges). Ground
//   has no red in its mask, so its overlays use uv2.r for their edge shade, g for soft and b for reach (below).
//   Overlay grounds add 4 to uv2.a per layer. They lie in the ground's own plane, so the edges of neighbouring
//   tiles meet exactly whatever their layers, and only their depth is lifted (0.003 tiles a layer), so each
//   layer is drawn over the ones below it.
// Pixels whose texture alpha is below half are cut out; green in the mask glows in the dark, and on buildings,
// whose windows are marked in the mask's alpha (WorldArt.MarkWindows), goes out by day. An overlay ground
// shows where its cover is above a threshold. Half of it shows where the cover is at the edge noise's level (0.35
// to 0.75), so where two grounds meet the edge wanders through the lower-priority tile, 0.25 to 0.65 of a tile
// in. Each pixel's threshold is nudged by clumpy noise (_HotWDitherTex, one value per 2 x 2 block of ground
// pixels) and by the overlay's relief (blue in the mask: how much brighter a pixel is than those around it), up
// to _HotWBlendSoft either way: so the overlay thins out in clumps, its bright details lasting longest, and
// fades into the other ground instead of cutting off. Overlays on ground you cannot walk on (water, extra.g = 0)
// keep their edge 0.2 to 0.45 in and hardly fade at all, and past that edge a band of mud (the dirt texture,
// darkened: _HotWShore, _HotWShoreRect) runs _HotWShore.x further into the water, its outer edge smooth: the
// outline round every pond and stream. Water tiles flag their own layer with a negative rect.z; it then reads
// the current frame of the water's animation sheet (_HotWWaterTex, _HotWWaterCell: see WorldArt.AnimateWater)
// texel for texel instead of the still water texture.
// Black fog (see Fog.cs) darkens everything with distance from the player; height counts as nearness, so tree
// tops and walls stand out of it a little.
// _HotWFade below 1 thins a mesh out in an ordered screen-door dither (the sawmill's canopy fades so the player
// can be seen working under it); everything else keeps the default, 1.
Shader "HotW/WorldArt"
{
    Properties
    {
        _HotWFade ("Fade", Float) = 1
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
            // Daytime grade (LightField): x = saturation, y = how far colours sink into the haze, rgb of _HotWHaze
            // its colour. Identity (1, 0) at night and in menus. z = how far the evening's house lights have come
            // on (0 by day and in menus, 1 at night).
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
            sampler2D _HotWAtlas;
            sampler2D _HotWMaskAtlas;
            sampler2D _HotWBlendTex;
            float _HotWBlendScale;
            sampler2D _HotWDitherTex;
            float _HotWBlendSoft;
            float _HotWBlendRelief;
            #include "NightMist.cginc"
            float4 _HotWFog;        // x: where it starts (tiles), y: 1 / (end - start), z: strength, w: height lift
            float4 _HotWFogCentre;  // xy: the player's position
            float _HotWFade;
            sampler2D _HotWWaterTex;
            // The water's frame: xy its lower-left corner in the sheet (0..1), z its size in texels (0: no sheet),
            // w 1 / the sheet's width in texels.
            float4 _HotWWaterCell;
            // The shore's mud: its texture's rectangle in the atlas, and x = how far the band reaches (tiles),
            // y = how dark it is, z = 1 / the tiles one copy of the texture covers.
            float4 _HotWShoreRect;
            float4 _HotWShore;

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
                float3 wp : TEXCOORD4;    // world position: x, z, height
                float4 sp : TEXCOORD5;    // screen position, for the fade's dither
            };

            // A 4 x 4 ordered dither value (0..15/16) for a screen pixel.
            float Bayer2(float2 a)
            {
                a = floor(a);
                return frac(a.x * 0.5 + a.y * a.y * 0.75);
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = mul(UNITY_MATRIX_MVP, v.vertex);
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float layer = floor(v.extra.a * 0.25 + 0.05);
                float4 lifted = mul(UNITY_MATRIX_VP, float4(wp.x, wp.y + 0.003 * layer, wp.z, 1.0));
                o.pos.z = layer > 0.0 ? lifted.z : o.pos.z;
                o.wuv.xy = (wp.xz - _HotWLightRect.xy) * _HotWLightRect.zw;
                o.wuv.zw = wp.xz * 0.37 + wp.y * float2(0.29, 0.53);
                o.wp = float3(wp.x, wp.z, wp.y);
                o.color = v.color;
                o.uv = v.uv;
                o.rect = v.rect;
                o.extra = v.extra;
                o.sp = ComputeScreenPos(o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // In the house atlas, -2 selects the plain oak counterpart at dusk.
                float2 uv = i.uv + i.extra.gb * step(i.extra.r, -1.5) * step(0.5, _HotWGrade.w);
                float2 auv = i.rect.xy + frac(uv) * abs(i.rect.zw);
                fixed4 tex = tex2D(_HotWAtlas, auv);
                fixed4 mask = tex2D(_HotWMaskAtlas, auv);
                // Animated water: the same texel of the current frame of the water sheet.
                float2 wt = floor(frac(i.uv) * _HotWWaterCell.z) + 0.5;
                fixed4 water = tex2D(_HotWWaterTex, _HotWWaterCell.xy + wt * _HotWWaterCell.w);
                tex = lerp(tex, water, step(i.rect.z, 0.0) * step(0.5, _HotWWaterCell.z));
                fixed edge = tex2D(_HotWBlendTex, i.wp.xy * _HotWBlendScale).r;
                // One random value per 2 x 2 block of ground pixels (ground textures have 32 a tile).
                fixed dither = tex2D(_HotWDitherTex, floor(i.wp.xy * 16.0) * (1.0 / 64.0) + (0.5 / 64.0)).r;
                // The margin keeps an overlay edge with no cover (exactly 4) on its own layer when interpolation
                // rounds it down a hair (3.9999 would otherwise read as layer 0, fully covered).
                float layer = floor(i.extra.a * 0.25 + 0.05);
                float a = i.extra.a - 4.0 * layer;
                // Only overlays fade (the base layer's cover is 1, above any threshold). On ground you cannot
                // walk on (extra.g 0: water) the edge stays closer to the tile edge and fades over a shorter way.
                float over = step(0.5, layer);
                // An overlay whose ground keeps close to its tiles (extra.b below 1: gravel, lawn) spreads over
                // only that share of the way, its whole fade drawn in towards the tile edge.
                float spread = lerp(1.0, max(i.extra.b, 0.05), over);
                float cover = 1.0 - (1.0 - min(a, 1.0)) / spread;
                float crisp = over * (1.0 - i.extra.g);
                float mid = lerp(0.35 + 0.4 * edge, 0.55 + 0.25 * edge, crisp);
                float soft = _HotWBlendSoft * (1.0 - 0.9 * crisp);
                // f: where in the fade this pixel gives way, below 0 past the edge (bright details lean that way),
                // above 0 towards full cover; eased, so the fade thins to nothing at both ends rather than stopping
                // at a line. It ends at 0.88 cover, so the overlay is whole along the tile edge where it meets its
                // own ground (a fade cut off there would show the edge as a straight line).
                float f = 2.0 * saturate(dither + (0.5 - mask.b) * _HotWBlendRelief) - 1.0;
                f = sign(f) * (1.0 - sqrt(1.0 - abs(f)));
                float reach = f < 0.0 ? min(soft, mid - 0.02) : min(soft, 0.88 - mid);
                float threshold = mid + f * reach * over;
                // Along a shore the land gives way to a band of mud before the water: kept down to a smooth line
                // band further out, drawn as mud wherever the land itself does not show.
                float band = crisp * _HotWShore.x;
                float landCut = clamp(threshold, 0.02, 0.98);
                float cut = band > 0.0 ? clamp(mid - soft - band, 0.01, 0.98) : landCut;
                clip(min(tex.a - 0.5, cover - cut));
                fixed mud = step(0.0001, band) * step(cover, landCut);
                // Gravel darkens towards its edge where it spills onto other ground (extra.r: how dark at the edge,
                // 1 for no shade; ground masks have no red, so it tints nothing else): from nothing where the
                // overlay is whole along the tile edge down to extra.r at its noise-cut edge and past it, as the
                // art's street preview draws its paths, so a path has a rim that gives it depth.
                float rim = over * (1.0 - saturate((cover - mid) / max(1.0 - mid, 0.05)));
                tex.rgb *= lerp(1.0, i.extra.r, rim);
                fixed3 silt = tex2D(_HotWAtlas, _HotWShoreRect.xy + frac(i.wp.xy * _HotWShore.z) * _HotWShoreRect.zw).rgb * _HotWShore.y;
                tex.rgb = lerp(tex.rgb, silt, mud);
                // Lit windows go out by day. On a building's texture the mask's alpha is how far a pixel is window
                // light and its blue when in the dusk that window switches on, against _HotWGrade.z (how far the
                // evening's lights have come on: LightField.WindowLights). Out, the glass is drained to a dark
                // blue-grey that keeps a trace of its painted shading, and is lit like any other surface.
                float off = mask.a * saturate(0.5 - (_HotWGrade.z - mask.b) * 16.0);
                fixed glass = dot(tex.rgb, fixed3(0.299, 0.587, 0.114));
                tex.rgb = lerp(tex.rgb, (0.07 + 0.32 * glass) * fixed3(0.86, 0.94, 1.12), off);
                // Suppress only warm painted light between the blinds. Keep the sill and wallpaper.
                float blinds = saturate(1.0 - abs(i.extra.r + 1.0)) * _HotWGrade.w;
                tex.rgb = lerp(tex.rgb, glass * fixed3(.19,.22,.31), blinds * saturate((tex.r - tex.b - .16) * 5.0));
                float2 px = i.sp.xy / max(i.sp.w, 0.0001) * _ScreenParams.xy;
                float bayer = Bayer2(px * 0.5) * 0.25 + Bayer2(px);
                clip(_HotWFade - bayer - 0.03);

                fixed4 light = tex2D(_HotWLightTex, i.wuv.xy);
                fixed detail = tex2D(_HotWDetailTex, i.wuv.zw).r;
                fixed grain = saturate(a - 1.0);
                fixed3 tint = lerp(fixed3(1.0, 1.0, 1.0), i.extra.rgb, mask.r);
                fixed3 col = tex.rgb * tint * i.color.rgb * (1.0 + (detail - 0.5) * _HotWDetailStrength * grain);
                fixed emissive = max(1.0 - i.color.a, mask.g * (1.0 - off));
                fixed3 lit = Grade(col * light.rgb * 2.0);
                col = lerp(lit, col, emissive) * light.a;

                // Black fog; lamps and flames shine through it a little.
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
