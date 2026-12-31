using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class Belfry {
    // Hermite tangents carry velocity through a key, but never overshoot a stop
    // or a reversal. Sampling absolute film time also works during editor scrubbing.
    sealed class MotionPath {
        readonly float[] seconds;
        readonly V[] point,velocity;
        static float Slope(float a,float b)=>a*b<=0?0:2*a*b/(a+b);
        public MotionPath(params (float t,float x,float y)[] keys){
            int n=keys.Length;
            point=new V[n];velocity=new V[n];seconds=new float[n];
            for(int i=0;i<n;i++){
                seconds[i]=keys[i].t;
                point[i]=new V(keys[i].x,keys[i].y);
            }
            for(int i=1;i<n-1;i++){
                V a=(point[i]-point[i-1])/(seconds[i]-seconds[i-1]);
                V b=(point[i+1]-point[i])/(seconds[i+1]-seconds[i]);
                velocity[i]=new V(Slope(a.x,b.x),Slope(a.y,b.y));
            }
        }
        public V At(float s){
            if(s<=seconds[0])return point[0];
            int i=1;
            while(i<seconds.Length&&s>seconds[i])i++;
            if(i==seconds.Length)return point[i-1];
            float span=seconds[i]-seconds[i-1],u=(s-seconds[i-1])/span;
            float v=1-u;
            return point[i-1]*(v*v*(1+2*u))+point[i]*(u*u*(3-2*u))
                 +span*u*v*(velocity[i-1]*v-velocity[i]*u);
        }
    }

    // Only the moving sole leaves its particular patch of stone. The heel
    // comes up first, then the heel leads and the toe follows it down.
    readonly struct Footwork {
        readonly float start;
        readonly (float up,float down,float x,float h)[] steps;
        public Footwork(float x,params (float up,float down,float x,float h)[] path){start=x;steps=path;}
        public V At(float q,float ground,out float roll){
            roll=0;
            float from=start;
            foreach(var step in steps){
                if(q<step.up)break;
                if(q<step.down){
                    float f=(q-step.up)/(step.down-step.up);
                    float wave=Sin(PI*f);
                    roll=Min(26,3*step.h)*wave*Cos(PI*f-.32f)*Sign(step.x-from);
                    return new V(Lerp(from,step.x,f*f*(3-2*f)),
                        ground-step.h*wave*wave*(1+.31f*Cos(PI*f)));
                }
                from=step.x;
            }
            return new V(from,ground);
        }
    }

    // A soft reach zone avoids the elbow or knee snapping straight when a
    // planted extremity reaches the edge of its arc.
    static float Flex(float length,float half){
        float band=length*.075f;
        float free=length-half;
        if(free<band)free=band*Exp((free-band)/band);
        return Sqrt(Max(0,free*(2*length-free)));
    }
    static void FixAnatomy(ref Actor a){
        V d=CastVertical(a);
        a.neck=a.hip-24*d;
        a.head=a.neck+(a.head-a.neck).normalized*7.9f;
    }

    static V ArcPoint(V from,V through,V to,float u){
        float v=1-u;
        return from*(v*v)+through*(2*u*v)+to*(u*u);
    }
}
