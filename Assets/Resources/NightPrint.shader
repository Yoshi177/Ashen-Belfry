Shader "Belfry/NightPrint"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment grade
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Stone, _Sky;
            float _Fire;
            float4 _Eclipse;
            float4 grade(v2f_img input) : SV_Target
            {
                float2 d = _MainTex_TexelSize.xy * .74;
                float2 uv = input.uv;
                float3 raw = .44*tex2D(_MainTex,uv).rgb
                    + .14*(tex2D(_MainTex,uv+d).rgb+tex2D(_MainTex,uv-d).rgb+
                           tex2D(_MainTex,uv+float2(d.x,-d.y)).rgb+tex2D(_MainTex,uv+float2(-d.x,d.y)).rgb);
                #ifndef UNITY_COLORSPACE_GAMMA
                raw = LinearToGammaSpace(raw);
                #endif
                float luma = dot(raw,float3(.258,.637,.105));
                float shadow = smoothstep(.032,.39,luma);
                float3 base = lerp(float3(.064,.059,.073),_Stone.rgb,shadow);
                base = lerp(base,_Sky.rgb,smoothstep(.33,.96,luma));
                // Keep the windows warm while ash, moonlight and stone share the same ink.
                float ember = smoothstep(.09,.39,raw.r-raw.b)*smoothstep(.41,.9,raw.r);
                base += (raw-luma)*.035;
                base = lerp(base,lerp(float3(.38,.17,.086),float3(.99,.835,.56),luma*luma),saturate(_Fire*ember));
                // The brightest disks in the two skyline plates are the same red moon.
                float2 delta = (uv - _Eclipse.xy) * float2(1.,.5625);
                float disk = _Eclipse.w * (1.-smoothstep(_Eclipse.z-.004,_Eclipse.z+.004,length(delta)));
                disk *= smoothstep(.49,.73,luma);
                base = lerp(base,float3(.68,.27,.31)+(luma-.77)*.42,disk);
                float2 p = input.pos.xy;
                float grain = frac(52.982*frac(dot(floor(p),float2(.06711,.005837))));
                float hatch = fmod(floor(p.x)+floor(p.y),4.)<1. ? -.18 : .06;
                base = floor(saturate(base)*35+grain*.44+.29+hatch*.48)/35;
                #ifndef UNITY_COLORSPACE_GAMMA
                base = GammaToLinearSpace(base);
                #endif
                return float4(base,1);
            }
            ENDCG
        }
    }
}