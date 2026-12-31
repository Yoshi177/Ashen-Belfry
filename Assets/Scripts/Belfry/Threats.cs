using UnityEngine;
using static UnityEngine.Mathf;

public partial class Belfry {
    readonly Color warning=Dye(0xff5634),ember=Dye(0xffb15a),ice=Dye(0x9be8ed);
    void Warn(float centre,float half,float level,float progress,Color color){
        float l=Max(0,centre-half),r=Min(width,centre+half),w=r-l;
        Box(l,level-8,w,9,A(ink,.93f));Box(l,level-6,w,5,color);
        Box(l,level-2,w*progress,2,ivory);
        for(int i=0;i<6;i++)Box(l,level-12-i*5,w,5,A(color,(6-i)*.043f));
        for(int k=0;k<2;k++){
            float a=k==0?l:r;
            Box(a-1,level-25,2,26,ivory);Gem(a,level-25,6,color);Gem(a,level-25,3,ivory);
        }
    }
    void DrawThreats(Mob m){
        bool charging=m.state==Intent.Wind;
        float q=m.Progress,s=m.sign,a=m.x,b=m.level,p=charging?q:1;
        switch(m.move){
            case Move.Claw:
                if(charging||q<.45f)Warn(a+s*(clawRange-25)*.5f,(clawRange+25)*.5f,b,p,warning);
                if(charging){
                    Halo(a+s*70,b-123,98,A(warning,q));
                    Gem(a+s*70,b-134,13,ink);
                    Word("!",a+s*70-14,b-152,28,24,ivory,true);
                }else if(q<.75f){
                    for(int i=0;i<25;i++){
                        float t=Clamp01(q*2.7f-i*.02f);
                        for(int j=0;j<3;j++)
                            Box(a+s*(47+117*Sin(t*1.57f)-j*8),b-142+116*t*t+j*5,6,4,A(j==1?ivory:warning,1-i*.04f));
                    }
                }
                break;
            case Move.Dive:
                Warn(m.target,diveRadius,b,p,warning);
                for(int i=0;i<3;i++){
                    float y=Repeat(270*clock+i*61,184);
                    for(int j=-13;j<=13;j++)Box(m.target+j,b-237+y-Abs(j),2,3,A(ember,.86f));
                }
                for(int i=0;i<50;i++){
                    float angle=2*PI*i/50;
                    Box(m.target+diveRadius*Cos(angle),b-7+13*Sin(angle),6,3,ember);
                }
                break;
            case Move.Roar:
                if(charging)Warn(a+s*(roarRange-12)*.5f,(roarRange+12)*.5f,b,p,ember);
                for(int i=0;i<3;i++){
                    float t=Repeat(q+i/3f,1);
                    float radius=charging?22+(1-t)*44:t*265;
                    for(int j=-18;j<=18;j++){
                        float angle=j*.04f;
                        Box(a+s*(73+radius*Cos(angle)),b-121+radius*Sin(angle),4,5,A(ivory,1-t));
                    }
                }
                break;
            case Move.Rocks:
                for(int j=0;j<8;j++){
                    float u=RockX(m,j);
                    Warn(u,rockRadius,b,p,warning);
                    FallingStone(u,charging?28+44*q:-8+q*q*(b-10),false);
                }
                break;
            case Move.Sweep:
                if(charging||q<.5f)Warn(a,sweepRange,b,p,ice);
                if(!charging){
                    float spread=sweepRange*Cue(q,0,.49f);
                    for(int i=0;i<6;i++){
                        float span=spread*(1-i*.075f);
                        Box(a-span,b-20-i*6,2*span,3,A(i==0?ivory:ice,(1-q)*.9f));
                    }
                }
                break;
            case Move.Cyclones:
                if(charging){
                    for(int i=0;i<4;i++)Gem(s>0?pan+24:pan+936,b-85*i-60,6+q*6,ice);
                }else for(int i=0;i<2;i++){
                    float u=WindX(m,i);
                    if(u>=-80&&u<=width+80)Tornado(u,b);
                }
                break;
            case Move.Meteors:
                Warn(m.target,rainRadius,b,p,warning);
                for(int j=0;j<3;j++){
                    float t=(m.age-.54f*j)/.50f;
                    if(!charging&&(t<0||t>1))continue;
                    for(int i=-2;i<=2;i++){
                        float u=m.target+i*72;
                        if(charging)Box(u,0,2,b,A(ember,.15f+.09f*Sin(clock*12+i)));
                        else FallingStone(u+70*(1-t),Lerp(-16,b-16,t),true);
                    }
                }
                break;
        }
    }
    void FallingStone(float a,float b,bool fire){
        if(fire){
            Halo(a,b,144,warning);
            for(int i=0;i<14;i++){
                float len=26-i*1.7f;
                Box(a+i*1.5f-len/2+Sin(i+clock*35)*4,b-6-i*7,len,10,A(i<4?ivory:i<9?ember:warning,1-i*.055f));
            }
        }
        Gem(a,b,26,ink);Gem(a,b-2,22,fire?warning:iron);
        Gem(a-2,b-4,17,fire?ember:silver);Gem(a+4,b+2,14,fire?rust:soot);
        Gem(a-4,b-11,6,ivory);
    }
    void Tornado(float u,float b){
        Pic(glow,u-84,b-530,168,600,A(ice,.35f));
        for(int j=0;j<31;j++){
            float t=Repeat(j/31f+sim*.72f,1),h=b-t*480;
            float radius=15+51*t;
            float centre=u+Sin(9*t-sim*7)*11;
            for(int i=0;i<11;i++){
                float phase=sim*16+t*17-i*.25f;
                Box(centre+radius*Cos(phase),h+9*Sin(phase)+i,12,4,A(i<3?ivory:ice,.9f-.063f*i));
            }
        }
        Box(u-32,b-5,64,5,ice);
    }
}
