// The contact shadows under props (see ChunkMeshBuilder.FootShadow): a quad on the ground round each prop's foot,
// darkening whatever is drawn there. uv is the point in the foot's own frame (tiles from its middle); box holds the
// foot's half size less its rounded corners (xy), how round they are (z) and how far past the foot the shadow fades
// out (w). Vertex alpha is how dark it is under the foot.
Shader "HotW/ContactShadow"
{
    Properties
    {
    }
    SubShader
    {
        // After the ground and the props, so a prop hides the shadow under it, and before anything see-through.
        Tags { "Queue"="Geometry+1" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend Zero OneMinusSrcAlpha
        ZWrite Off
        Offset -1, -1
        Cull Off
        Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 box : TEXCOORD1;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 box : TEXCOORD1;
                fixed4 color : COLOR;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = mul(UNITY_MATRIX_MVP, v.vertex);
                o.uv = v.uv;
                o.box = v.box;
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // How far outside the foot's rounded box this point is (negative inside it).
                float2 q = abs(i.uv) - i.box.xy;
                float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - i.box.z;
                // Darkest under the foot, staying dark just past it, then fading out smoothly.
                float f = saturate(1.0 - d / i.box.w);
                return fixed4(0.0, 0.0, 0.0, i.color.a * f * f * (3.0 - 2.0 * f));
            }
            ENDCG
        }
    }
    Fallback Off
}
