Shader "Belfry/Prologue/Exposure"
{
    Properties { _MainTex ("Cel", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZTest Always ZWrite Off
        Pass
        {
            // Premultiplied transparencies allow light and solid cels in one batch.
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex project
            #pragma fragment expose
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Cel {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                float2 light : TEXCOORD1;
                float4 tint : COLOR;
            };
            struct Film {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 light : TEXCOORD1;
                float4 tint : COLOR;
            };
            Film project(Cel v){
                Film o;
                o.position=UnityObjectToClipPos(v.position);
                o.uv=v.uv;
                o.light=v.light;
                o.tint=v.tint;
                return o;
            }
            float4 expose(Film i) : SV_Target {
                float4 c=tex2D(_MainTex,i.uv)*i.tint;
                float2 radius=i.uv*2-1;
                float k=saturate(1-dot(radius,radius));
                c.a*=lerp(1,k*k*k,i.light.x);
                return float4(c.rgb*c.a,c.a*(1-i.light.y));
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment printFilm
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Air;     // timeline, rain, waterline (from top), underwater
            float4 _Lens;    // defocus, eyelids, fire, lightning
            float hash(float2 p){
                float3 s=frac(p.xyx*float3(.1031,.1030,.0973));
                s+=dot(s,s.yzx+33.33);
                return frac((s.x+s.y)*s.z);
            }
            float rain(float2 uv,float depth){
                float2 p=float2(uv.x+.146*uv.y,uv.y-_Air.x*depth*1.72);
                p*=float2(58,14)/depth;
                float2 cell=floor(p);
                float r=hash(cell);
                float2 local=frac(p)-.5;
                float x=abs(local.x+.88*(r-.5));
                return saturate(1-26*x)*(1-2*abs(local.y))*smoothstep(.72,1,r);
            }
            // A common ink and paper value ties together slate, candlelight and garnet.
            // Quantise in display space, then return to Unity's working space.
            float3 inks(float3 c, float2 pixel) {
                float value=dot(c,float3(.26,.61,.13));
                float warmth=c.r-c.b;
                bool red=c.r-c.g>max(.162,.83*c.g) && c.r-c.g>1.32*(c.g-c.b);
                bool brass=warmth>.065 || (c.r-c.g>.054 && c.r>c.b);
                bool rose=brass && c.r-c.g>.66*warmth;
                if(brass) value+=.021*smoothstep(.15,.55,value);
                bool canal=c.g-c.r>.069 && c.g+.04>=c.b;
                float2 lo=fmod(pixel,2), hi=fmod(floor(pixel*.5),2);
                float bayer=(4*(lo.x*2+lo.y*3-4*lo.x*lo.y)
                           + hi.x*2+hi.y*3-4*hi.x*hi.y-7.5)/16;
                // Keep the halftone sparse and locked to the grid, even on a camera move.
                float l=value + .031*bayer*smoothstep(.04,.19,value);
                float3 ink=float3(15,14,22);
                if (l>.071) ink=float3(26,24,34);
                if (l>.133) ink=brass?float3(54,36,39):float3(37,37,48);
                if (l>.199) ink=brass?float3(81,50,45):float3(53,54,67);
                if (l>.274) ink=brass?float3(112,70,53):float3(72,75,90);
                if (l>.355) ink=brass?float3(141,90,64):float3(93,100,112);
                if (l>.45) ink=brass?float3(169,115,78):float3(118,131,137);
                if (l>.557) ink=brass?float3(198,146,101):float3(151,161,161);
                if (l>.67) ink=brass?float3(220,179,128):float3(188,193,181);
                if (l>.795) ink=brass?float3(236,206,159):float3(216,216,195);
                if (rose && l>.133 && l<=.795)
                    ink=l<.199 ? float3(53,36,45) : l<.274 ? float3(78,51,55) :
                        l<.355 ? float3(108,69,67) : l<.45 ? float3(138,92,81) :
                        l<.557 ? float3(166,118,98) : l<.67 ? float3(198,151,126) : float3(224,188,153);
                if (canal && l>.199 && l<=.557)
                    ink=l<.274 ? float3(44,61,68) : l<.355 ? float3(59,85,91) :
                        l<.45 ? float3(78,111,113) : float3(110,143,141);
                if (red) {
                    float v=l+(c.r-c.g)*.19;
                    ink=v<.16 ? float3(54,29,39) : v<.24 ? float3(83,36,49) :
                        v<.34 ? float3(130,46,53) : v<.48 ? float3(174,54,50) :
                        v<.64 ? float3(211,77,52) : v<.74 ? float3(237,125,75) : float3(247,175,108);
                }
                if(l>.915) ink=float3(251,235,199);
                return ink/255.;
            }
            float4 printFilm(v2f_img i) : SV_Target {
                float2 uv=i.uv;
                float2 p=float2(uv.x,1-uv.y);
                float t=_Air.x;
                float water=smoothstep(_Air.z,_Air.z+.055,p.y);
                float ripples=sin(p.y*241+t*7+sin(54*p.x+t*2))*sin(p.x*67-3*t+p.y*139);
                uv.x+=water*(ripples*.0024+sin(p.y*318-t*4.4)*.0016);
                float2 d=uv-.5;
                float edge=dot(d,d);
                const float2 texel=float2(1./320,1./180);
                float2 h=texel*(.25+_Lens.x*.8);
                float2 k=float2(h.x,-h.y);
                float3 c=(tex2D(_MainTex,uv+h).rgb+tex2D(_MainTex,uv-h).rgb+
                       tex2D(_MainTex,uv+k).rgb+tex2D(_MainTex,uv-k).rgb)*.25;
                float2 x=texel*float2(1,0), y=texel*float2(0,1);
                float3 rim=(tex2D(_MainTex,uv+x).rgb+tex2D(_MainTex,uv-x).rgb+
                       tex2D(_MainTex,uv+y).rgb+tex2D(_MainTex,uv-y).rgb)*.25;
                float diff=dot(c-rim,float3(.26,.61,.13));
                c=max(0,c+clamp(diff*.38,-.035,.13)*(1-_Lens.x));
                if(_Air.y>0){
                    float drops=rain(p,.68)*.22+rain(p,1.31)*.39+rain(p,2.1)*.34;
                    c+=float3(.29,.44,.55)*(drops*_Air.y+_Lens.w*(.14+1.3*c));
                }
                float flame=sin(t*12)+.44*sin(t*24.5)+.37*sin(t*39);
                c+=_Lens.z*float3(1,.48,.16)*(.001+.001*flame+(.11+.036*flame)*c.r);
                c+=water*float3(.012,.036,.043)*max(0,ripples);
                float rays=sin(31*p.x+7*p.y+t*.74+sin(p.x*63+.81*t));
                c+=_Air.w*float3(.025,.083,.086)*(.5+.5*rays)*(1-p.y);
                c*=1-smoothstep(.04,.48,edge)*.57;
                #ifndef UNITY_COLORSPACE_GAMMA
                c=LinearToGammaSpace(c);
                #endif
                c=inks(c,floor(i.pos.xy));
                #ifndef UNITY_COLORSPACE_GAMMA
                c=GammaToLinearSpace(c);
                #endif
                float slit=.63*(1-_Lens.y)-.54*d.x*d.x;
                c*=1-smoothstep(slit-.025,slit+.009,abs(d.y));
                return float4(c,1);
            }
            ENDCG
        }
    }
}
