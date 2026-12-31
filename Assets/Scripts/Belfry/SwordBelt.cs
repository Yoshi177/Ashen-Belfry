using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class Belfry {
    const float DrawStart=8.09f, DrawClear=8.57f;
    const float Sheathed=5.45f, Extracted=46.5f;
    const float DrawPitch=158;
    // The guard is in front of the hip. The belt holds the mouth of the
    // scabbard; the long end hangs behind, free to lag by a few degrees.
    readonly struct SwordBelt {
        public readonly V mouth,axis,side,loop;
        public readonly float pitch,draw;
        public SwordBelt(Actor a,float q){
            float run=1-Cue(q,BrakeTime,ReadyTime);
            float brace=Cue(q,7.77f,8.17f)*(1-Cue(q,8.59f,8.99f));
            float pull=Cue(q,8.18f,DrawClear)*(1-Cue(q,8.58f,9.12f));
            float step=(q-FirstBoot)*PI/BootInterval;
            float pendulum=run*(2.45f*Sin(step-.88f)+1.2f*Sin(step*2-1.6f))
                +3*Pulse(q,3.4f,3.96f)-2.4f*Pulse(q,4.04f,4.65f);
            float empty=16*Cue(q,8.64f,9.34f);
            pendulum+=empty*(.12f*Sin(7*q)+.17f*Sin(3.2f*q))
                +11*Cue(q,11.86f,12.41f)*(1-Cue(q,13.3f,13.57f))
                -5*Pulse(q,13.58f,14.01f)-8*Pulse(q,14.18f,14.75f)
                +14*Pulse(q,15.77f,16.54f)-7*Pulse(q,16.54f,17.22f);
            V spine=CastVertical(a),front=LimbSide(spine,1);
            float roll=Atan2(-spine.x,spine.y)*Rad2Deg;
            float tumble=Cue(q,18.86f,19.22f);
            pitch=Lerp(155+pendulum-.37f*empty,DrawPitch,brace);
            // Keep the chape clear of the stones while she ducks.
            float limit=180-Asin(Clamp01((Deck-a.hip.y+1)/42))*Rad2Deg;
            pitch=Lerp(Max(limit,pitch),161+roll+8*Sin((q-19.13f)*7),tumble);
            axis=Polar(pitch,1);side=new V(axis.y,-axis.x);
            loop=a.hip-2.4f*spine-3.1f*front;
            // The empty sheath follows the outside of the turning hip.
            mouth=loop+front*(2.35f-3.1f*a.open)-spine*(1.05f-.74f*a.open);
            mouth=V.Lerp(mouth,a.hip+new V(-1.6f-10.25f*pull,-4.3f),brace);
            draw=Lerp(Sheathed,Extracted,Cue(q,DrawStart,DrawClear));
        }
        public V At(float along,float outwards=0)=>mouth+along*axis+outwards*side;
        public V Handle=>At(-draw);
    }

    static void HandleSword(ref Actor a,float q,ref float angle){
        if(q>=8.94f)return;
        var belt=new SwordBelt(a,q);
        if(q<=DrawClear){
            a.hand=belt.Handle;
            angle=belt.pitch;
            a.elbow=V.zero;
        }
        // Her off hand pushes the leather back until the point is clear.
        float brace=Cue(q,7.67f,8.04f)*(1-Cue(q,8.62f,8.94f));
        a.farHand=V.Lerp(a.farHand,belt.At(2.4f),brace);
        // Return along the belt, then come up to the pommel. A straight
        // interpolation passes through the shoulder and inverts the elbow.
        float reach=Sin(PI*Cue(q,8.62f,8.94f));
        a.farHand+=new V(3,14)*reach;
        if(brace>0){
            V root=Shoulder(a,true);
            V across=(a.farHand-root)*.5f;
            V crossed=root+across+LimbSide(across.normalized,1)*Flex(14.1f,across.magnitude);
            a.farElbow=V.Lerp(Elbow(a,true),crossed,brace);
        }
    }

    void Scabbard(SwordBelt b){
        V P(float x,float y=0)=>b.At(x,y);
        void Band(float x,float width){
            p.Line(P(x,-width),P(x,width),0x1b1119,1.67f);
            p.Line(P(x,-width),P(x,width),0x96643b,.94f);
            p.Line(P(x,-width),P(x,.14f),0xe0b675,.56f);
            p.Dot(P(x,-width).x,P(x,-width).y,0xffdda0);
        }
        // Oxblood leather, two narrow suspension straps, brass throat
        // and chape. Draw the seam along the same axis as the steel.
        p.Line(b.loop,P(1),0x20161a,2.4f);
        p.Line(b.loop,P(1),0x996547,1);
        p.Line(b.loop-2*V.right,P(7),0x231821,2.5f);
        p.Line(b.loop-2*V.right,P(7),0x774231,1.22f);
        p.Poly(0x100d17,P(0,-2.14f),P(39.2f,-1.34f),P(41.8f),P(39.2f,1.34f),P(0,2.14f));
        p.Poly(0x663431,P(.36f,-1.52f),P(39,-.77f),P(40.9f),P(39,.83f),P(.36f,1.45f));
        p.Line(P(1,.8f),P(39,.51f),0x301b23,.92f);
        p.Line(P(1,-1.24f),P(39,-.64f),0xac6c48,.46f);
        for(int i=1;i<14;i++)p.Line(P(i*2.55f,-.5f),P(i*2.55f+.77f,-.31f),0x9d5a40,.28f);
        Band(.3f,1.98f);Band(2.1f,1.89f);Band(7,1.67f);Band(37,1.21f);
        p.Line(P(38),P(40.4f),0xa77749,1.7f);
        p.Line(P(38,-.54f),P(40.4f),0xf4cb89,.48f);
    }

    void RoofWeapon(Actor a,float q,float angle){
        var b=new SwordBelt(a,q);
        // As the far arm crosses the breastplate it passes behind the
        // sword arm and in front of the bodice.
        if(q>=7.81f&&q<8.795f)ReachArm(a,true);
        Scabbard(b);
        // Only the fingertips wrap over the near side of the scabbard.
        if(q>=7.95f&&q<8.69f){
            V fore=(a.farHand-Elbow(a,true)).normalized;
            knightRig.glove.Place(p,a.farHand,138,197,LimbSide(fore,1)*.097f,-fore*.107f,.73f);
        }
        // A very short moving reflection, sampled on the path actually
        // taken by the point during the fastest part of the cut.
        if(q>16.21f&&q<16.37f){
            for(int i=1;i<=6;i++){
                float s=q-i*.0021f;
                var prev=WalkerOnRoof(s,out float pitch);
                V tip=prev.hand+Polar(pitch,43);
                p.Glow(tip.x,tip.y,1.9f,1.9f,0xffedc1,(7-i)*.024f*Pulse(q,16.21f,16.37f));
            }
        }
        if(q<=DrawClear)SwordAt(a.hand,angle,b.draw);
        else if(q<ReleaseTime)SwordAt(a.hand,angle);
        else LooseSword(q-ReleaseTime);
    }
}
