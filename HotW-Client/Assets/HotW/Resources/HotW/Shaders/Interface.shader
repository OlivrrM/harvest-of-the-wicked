// IMGUI has already multiplied the lettering by its coverage on the UI target.
// A second SrcAlpha blend here would darken every fine stroke over the world.
Shader "HotW/Interface"
{
    Properties { _MainTex ("Interface", 2D) = "white" {} }
    SubShader
    {
        Blend One OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 frag(v2f_img i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                c.a = max(c.a, max(c.r, max(c.g, c.b)));
                return c;
            }
            ENDCG
        }
    }
}
