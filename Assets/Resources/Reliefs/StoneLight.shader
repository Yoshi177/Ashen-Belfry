Shader "Belfry/StoneLight" {
    Properties { _MainTex ("Illustration", 2D) = "white" {} }
    SubShader {
        Cull Off ZWrite Off ZTest Always
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            // Interpolate with Catmull-Rom weights. Combine the two central taps
            // of each axis using the GPU's linear sampler.
            half4 frag(v2f_img i):SV_Target {
                float2 size = _MainTex_TexelSize.zw;
                float2 p = i.uv * size;
                float2 base = floor(p - .5) + .5;
                float2 f = p - base;
                float2 a = -.5*f*(1-f)*(1-f);
                float2 d = -.5*f*f*(1-f);
                float2 c = f*(.5+f*(2-1.5*f));
                float2 m = 1-a-d;
                float2 lo = (base-1)/size;
                float2 mid = (base+c/m)/size;
                float2 hi = (base+2)/size;
                half3 centre = tex2D(_MainTex,mid).rgb;
                half3 upper = tex2D(_MainTex,float2(mid.x,lo.y)).rgb;
                half3 lower = tex2D(_MainTex,float2(mid.x,hi.y)).rgb;
                half3 left = tex2D(_MainTex,float2(lo.x,mid.y)).rgb;
                half3 right = tex2D(_MainTex,float2(hi.x,mid.y)).rgb;
                half3 rgb = a.y*(a.x*tex2D(_MainTex,lo).rgb + m.x*upper + d.x*tex2D(_MainTex,float2(hi.x,lo.y)).rgb)
                          + m.y*(a.x*left + m.x*centre + d.x*right)
                          + d.y*(a.x*tex2D(_MainTex,float2(lo.x,hi.y)).rgb + m.x*lower + d.x*tex2D(_MainTex,hi).rgb);
                half3 detail = centre - .25*(left+right+upper+lower);
                half3 limit = .003 + centre*.19;
                return half4(centre + clamp(rgb-centre + .24*detail,-limit,limit),1);
            }
            ENDCG
        }
    }
}
