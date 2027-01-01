// Low banks of smoke in the colour of the local soil. wp is world X,Z,height.
// Use identical inscattering for the terrain and its contact shadow pass.
sampler2D _HotWMistMap;
float _HotWMist;
float4 _HotWMoonBase;
half MistLayer(float3 wp, float2 centre, half3 light)
{
    float t=_Time.y;
    float2 uv=wp.xy+float2(.06,-.08)*wp.z;
    half a=tex2D(_HotWMistMap,uv*float2(.022,.037)+float2(-.003,.001)*t).r;
    half b=tex2D(_HotWMistMap,uv.yx*float2(.044,.028)+float2(.0015,-.002)*t).g;
    half density=smoothstep(.12,.91,.63*a+.37*b);
    half farBank=smoothstep(1.5,12.0,length(wp.xy-centre));
    half low=1.0-.82*smoothstep(.06,2.45,wp.z);
    half3 extra=max(light*2.0-_HotWMoonBase.rgb,0);
    half clear=smoothstep(.018,.30,max(extra.r,max(extra.g,extra.b)));
    return (.04+.14*farBank+density*(.23+.22*farBank)*low)*_HotWMist*(1-clear);
}
fixed3 NightMist(fixed3 col,float3 wp,float2 centre,half share,half3 light)
{
    half layer=MistLayer(wp,centre,light)*share;
    // Retain the floor hue through the haze, with a muted wine-grey scattering term.
    return col*(1-.67*layer)+half3(.202,.146,.166)*layer;
}
