using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class Belfry {
    const float ParryTime=13.53f, Crush=15.04f, ChimeHit=16.35f, BeatAside=18.42f;

    // Absolute roof coordinates. The hind feet move one at a time; the
    // shoulder passes the planted foot before the trailing hock catches up.
    readonly Footwork innerHind=new Footwork(260,(14.31f,14.65f,226,8));
    readonly Footwork outerHind=new Footwork(315,(14.66f,15.17f,277,11));
    readonly Footwork innerFore=new Footwork(213,(13.91f,14.3f,188,12));
    readonly MotionPath haunches=new MotionPath(
        (11.57f,300,135),(12.04f,298,140),(12.63f,305,137),(13.03f,303,139),
        (13.35f,295,132),(13.58f,290,135),(13.74f,291,138),(14.04f,300,135),
        (14.33f,289,143),(14.54f,282,136),(14.76f,273,132),(15.04f,261,135),
        (15.19f,259,143),(15.51f,264,139),(15.91f,266,135),(16.31f,266,132),
        (16.49f,270,135),(16.77f,274,141),(17.12f,266,134),(17.59f,263,141),
        (17.95f,265,143),(18.28f,260,134),(18.49f,258,138),(18.71f,251,133),
        (18.9f,248,138),(19.17f,252,143),(19.8f,263,135),(20.5f,262,138));
    readonly MotionPath breast=new MotionPath(
        (11.57f,269,104),(12.13f,264,115),(12.71f,274,102),(13.15f,274,95),
        (13.36f,262,98),(13.53f,248,104),(13.66f,245,110),(13.83f,252,105),
        (14.13f,266,98),(14.38f,259,109),(14.59f,249,99),(14.76f,238,95),
        (14.92f,226,102),(Crush,219,115),(15.14f,218,125),(15.33f,220,122),
        (15.7f,228,111),(16.1f,235,100),(ChimeHit,238,97.5f),(16.393f,240,97),
        (16.56f,248,94),(16.75f,244,101),(17.13f,231,110),(17.34f,228,109),
        (17.71f,225,120),(17.94f,229,115),(18.22f,232,99),(BeatAside,222,102),
        (18.54f,217,109),(18.65f,216,105),(ClawTime,203,113),(18.91f,202,122),
        (19.13f,208,126),(19.47f,215,118),(20.1f,226,113),(20.6f,227,116));

    // The paw hits at speed. Replace just the part of its arc in contact
    // with an exact constraint to the moving sword or pauldron.
    readonly MotionPath talonPath=new MotionPath(
        (12.07f,265,Deck),(12.39f,247,146),(12.8f,253,99),(13.15f,260,79),
        (13.33f,238,78),(13.45f,211,91),(ParryTime,184,118),(13.54f,181,121),(13.67f,166,110),
        (13.78f,197,101),(13.97f,226,88),(14.26f,251,86),(14.51f,253,70),
        (14.66f,238,69),(14.8f,203,88),(14.94f,168,122),(Crush,158,Deck),
        (15.33f,158,Deck),(15.49f,167,166),(15.78f,198,150),(16.01f,221,157),
        (16.15f,230,Deck),(18.22f,230,Deck),(18.39f,232,143),(18.53f,226,94),
        (18.6f,211,84),(18.7f,178,95),(18.81f,132,127),(18.902f,119,150),
        (19.048f,140,165),(19.29f,163,158),(19.74f,211,154),(20.02f,227,Deck));
    readonly MotionPath offTalonPath=new MotionPath(
        (17.73f,188,Deck),(17.94f,190,154),(18.12f,187,115),(18.26f,179,88),
        (18.36f,170,96),(BeatAside,168,117),(18.47f,165,126),(18.566f,167,155),(18.71f,170,Deck),
        (19.51f,170,Deck),(19.79f,185,158),(20.16f,192,Deck));

    struct BeastFrame {
        public V hip,chest,skull,foot,farFoot,claw,farClaw,collar;
        public float wake,jaw,nod,flap,beat,twist,swing;
    }

    BeastFrame BeastAt(float q,Actor knight,float pitch){
        float wake=Cue(q,5.76f,7.83f),awake=Sin(q*3.2f)*wake,sway=Sin(q*4.12f+.45f)*wake;
        float bend=Pulse(q,6.17f,6.8f)*.39f+.55f*Pulse(q,11.31f,12.4f);
        float jaw=.42f*Pulse(q,6.91f,7.98f)+Pulse(q,10,11.92f)
            +.69f*Pulse(q,13.2f,13.86f)+.53f*Pulse(q,14.69f,15.42f)
            +.87f*Pulse(q,16.414f,17.4f)+.92f*Pulse(q,18.49f,19.41f);
        float shift=Cue(q,11.56f,12.04f);
        V hip=V.Lerp(new V(300,133+14*(1-wake)+bend*10+awake*1.6f),haunches.At(q),shift);
        V chest=V.Lerp(new V(268+sway*2,103+26*(1-wake)+bend*18+awake*2-4*jaw),breast.At(q),shift);
        float wind=Pulse(q,12.09f,13.41f)+Pulse(q,14.08f,14.86f)+Pulse(q,18.25f,18.78f);
        float drive=Pulse(q,13.31f,13.87f)+Pulse(q,14.74f,15.45f)+Pulse(q,18.61f,19.18f);
        float guard=Cue(q,15.66f,16.32f)*(1-Cue(q,16.35f,16.81f));
        float recoil=Pulse(q,16.39f,17.17f);
        float twist=wind-.81f*drive-.74f*Pulse(q,17.91f,18.62f);
        // Keep the eye on the knight. The head trails the base of the
        // neck and recoils only after the bell has begun to move.
        V lag=breast.At(q-.074f)-breast.At(q);
        V skull=chest+new V(-32+5*(1-wake),-18+14*(1-wake)+bend*5-4*jaw+2*sway)
            +shift*(.39f*lag+new V(-4*wind+7*guard+5*recoil,-5*guard-7*recoil+6*drive-1.6f*sway));
        V claw=talonPath.At(q);
        if(q>=ParryTime&&q<13.84f){
            float hold=1-Cue(q,13.73f,13.84f);
            V flat=knight.hand+Polar(pitch,16+15*Cue(q,ParryTime,13.73f));
            claw=V.Lerp(claw,flat,hold);
        }
        if(q>=Crush&&q<=15.33f)claw=new V(158,Deck);
        else if(q>14.94f&&q<Crush)claw=ArcPoint(new V(168,122),new V(160,143),
            new V(158,Deck),InverseLerp(14.94f,Crush,q));
        if(q>18.74f&&q<18.86f){
            V shoulder=WoundPoint(knight)+new V(356,-299)*(ClawTime-q);
            claw=V.Lerp(claw,shoulder,Cue(q,18.74f,ClawTime)*(1-Cue(q,ClawTime,18.86f)));
        }
        V farClaw=q<17.73f?innerFore.At(q,Deck,out _):offTalonPath.At(q);
        if(q>18.365f&&q<18.66f){
            V edge=knight.hand+Polar(pitch,26-6*Cue(q,BeatAside,18.57f));
            // Match the position at impact, but preserve approach speed.
            if(q<BeatAside)edge+=new V(76,-358)*(BeatAside-q);
            farClaw=V.Lerp(farClaw,edge,Cue(q,18.365f,BeatAside)*(1-Cue(q,18.57f,18.66f)));
        }
        // The chain overshoots a checked lunge. A bell hit changes angular
        // velocity immediately, while the much heavier body is still rising.
        float dt=Max(0,q-Crush),ring=Max(0,q-ChimeHit);
        float swing=.108f*sway+.21f*wind+.27f*drive-.36f*Pulse(q,13.56f,14.26f)
            -.47f*Exp(-2.44f*dt)*Sin(9.4f*dt);
        swing=Lerp(swing,.07f,Cue(q,16,ChimeHit)*(1-Cue(q,ChimeHit,16.82f)))
            +.8f*Exp(-2.7f*ring)*Sin(12.7f*ring);
        float flap=wake*(.48f+.1f*Sin(q*3)+.45f*Pulse(q,10.05f,11.98f)
            +.28f*wind-.26f*drive+.38f*Pulse(q,15.01f,15.73f)+.45f*recoil);
        return new BeastFrame{
            hip=hip,chest=chest,skull=skull,wake=wake,jaw=jaw,
            foot=outerHind.At(q,Deck,out _),farFoot=innerHind.At(q,Deck,out _),
            claw=claw,farClaw=farClaw,collar=chest+new V(-17,1+5*(1-wake)),swing=swing,
            nod=-.46f*(1-wake)+.19f*jaw+.19f*recoil-.19f*bend+.046f*sway
                -.14f+.081f*twist-.16f*Pulse(q,15.04f,15.55f)-.15f*Pulse(q,18.88f,19.91f),
            twist=twist,flap=Clamp01(flap),
            beat=Sin(q*5.3f+.7f)*wake*(.23f+.77f*flap)+.78f*Pulse(q,14.28f,14.81f)
                -.88f*Pulse(q,14.8f,15.34f)+.49f*Pulse(q,16.47f,17.02f)
        };
    }

    // Leave sparks where the steel touched the claw. Sample the contact
    // at emission time so stepping backwards gives the same trajectory.
    void SteelContact(float q,float start,float slide,V tip){
        float age=q-start;
        if(age<slide)p.Glow(tip.x,tip.y,7,6,0xffd798,.59f*Tail(q,start,slide));
        for(int i=0;i<17;i++){
            float emit=start+slide*(i%9)*(i%9)/76;
            float dt=q-emit,life=.095f+.029f*(i%6);
            if(dt<0||dt>life)continue;
            var at=WalkerOnRoof(emit,out float tilt);
            float run=Cue(emit,start,start+slide);
            V origin=at.hand+Polar(tilt,start==ParryTime?16+15*run:26-6*run);
            V vel=Polar(i*137.5f,57+i%7*9)+new V(start==ParryTime?-14:12,start==ParryTime?-31:16);
            V point=origin+dt*vel+new V(0,193*dt*dt);
            int color=p.Mix(0xffedb5,0xb05a31,dt/life);
            p.Line(point,point-(vel+new V(0,386*dt))*.027f,color,.65f);
        }
    }

    static readonly V[] fracture={
        new V(158,0),new V(152,3),new V(153,5),new V(144,8),
        new V(145,10),new V(136,11),new V(137,13),new V(128,18)
    };
    void DamagedCoping(float q){
        if(q<Crush)return;
        float age=q-Crush,split=Cue(q,18.79f,19.13f);
        float through=5*Cue(age,0,.24f)+2*split;
        for(int i=0;i<through;i++){
            V a=fracture[i]+new V(0,Deck),b=V.Lerp(a,fracture[i+1]+new V(0,Deck),through-i);
            p.Line(a+V.up,b+V.up,0x64687a,.56f);
            p.Line(a,b,0x0d0e17,1.22f+split);
        }
        if(split>0){
            p.Line(128,Deck+18,131,Deck+18-14*split,0x11121b,1.6f*split);
            p.Line(131,Deck+4,128,Deck+4-4*split,0x11121b,1.9f*split);
        }
        for(int i=0;i<15;i++){
            float dt=age-.005f*(i%5);
            if(dt<0||dt>.74f)continue;
            float x=158+(i%3==0?1:-1)*dt*(28+9*(i%7));
            float y=Deck+dt*(228*dt-65-13*(i%6));
            V c=new V(x,y),u=Polar(i*137+dt*460,1+i%4*.37f),v=new V(-u.y,u.x);
            p.Poly(0x171621,c-u,c-.7f*v,c+u,c+v);
            p.Line(c-u,c-.7f*v,0x858796,.6f);
        }
    }
}
