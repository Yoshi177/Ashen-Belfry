using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class Belfry {
    const float ThresholdShot=82.95f, Departure=95.88f;
    static float Rising(float s)=>Cue(s,62.24f,64.17f)-.12f*Pulse(s,63.14f,64.75f);

    // Keep the head, throat and sternum together when breathing. A nod
    // turns about the nape, with only a small movement in the shoulders.
    static void Attend(ref Actor a,float tilt,float breath,float nod){
        a.neck.y+=breath+nod*.51f;
        a.tilt=tilt+a.face*nod*7;
        a.head=a.neck+Polar(a.tilt-90,7.85f)+new V(a.face,0);
    }

    // Rest the wounded arm across her waist. The hand stays low and
    // relaxed even when she nods or offers the other hand to the bard.
    static void RestingWrist(ref Actor a,float rest,float s){
        V d=CastVertical(a),f=LimbSide(d,a.face);
        V upper=(d-.17f*f).normalized;
        V elbow=Shoulder(a)+13.8f*upper;
        V palm=elbow+12.6f*f-d*(4.7f+.46f*Sin(3*s));
        a.elbow=V.Lerp(Elbow(a),elbow,rest);
        a.hand=V.Lerp(a.hand,palm,rest);
    }

    void Recovery(){
        if(t>=ThresholdShot){AtThreshold();return;}
        float sit=Rising(t),look=Cue(t,63.29f,64.19f),listen=Pulse(t,74.18f,77.81f);
        float wince=Pulse(t,62.86f,63.8f);
        float decide=Cue(t,78.79f,80.34f);
        Actor a=Reclining(198,139,.86f*sit,.49f*sit);
        a.bandage=1;
        a.blink=Clamp01(1-Cue(t,61.92f,62.59f)+.72f*wince+Pulse(t,64.95f,65.19f)
            +Pulse(t,68.18f,68.44f)+Pulse(t,72.05f,72.35f)+Pulse(t,74.19f,74.47f)
            +Pulse(t,77.63f,78.02f)+Pulse(t,79.48f,79.76f)+Pulse(t,82.09f,82.33f));
        Attend(ref a,a.tilt-20*look-6*listen+1*decide,-.29f*Sin(t*4.44f),wince+1.3f*Pulse(t,67.48f,69.14f)
            +.87f*Pulse(t,71.71f,74.12f)+.8f*Pulse(t,79.32f,80.55f));
        a.smile=.34f*Pulse(t,66.84f,68.36f);
        a.farHand=V.Lerp(a.farHand,a.hip+new V(-13,2),sit);
        // Keep the wounded side close to the ribs as she sits up.
        RestingWrist(ref a,Cue(t,62.23f,63.55f),t);
        float bend=Pulse(t,62.42f,65.97f)+.68f*Pulse(t,70.6f,74.01f);
        var b=Figure(237-2.6f*bend,128+.28f*Sin(t*3),-16-5*bend,-1,true);
        Plant(ref b,b.hip+new V(10,33),b.hip+new V(-16,30));
        b.blink=Pulse(t,62.91f,63.13f)+Pulse(t,65.64f,65.91f)+Pulse(t,70.76f,71.04f)
            +Pulse(t,74.83f,75.04f)+Pulse(t,78.29f,78.52f)+Pulse(t,81.79f,82.16f);
        b.smile=.58f*Pulse(t,65.65f,69.3f);
        Attend(ref b,-19+18*look+9*listen-6*decide,.28f*Sin(t*2.7f),
            Pulse(t,65.71f,66.42f)+Pulse(t,71.07f,71.8f)+.73f*Pulse(t,78.42f,79.29f));
        b.hand=b.hip+new V(-10,.65f*Sin(t*2.7f));
        b.farHand=b.hip+new V(-17,-2+Sin(t*2.1f));
        float help=Cue(t,62.56f,63.26f)*(1-Cue(t,64.53f,65.71f));
        b.hand=V.Lerp(b.hand,b.neck+new V(-20,17),help);
        // Cut on a change of attention. A longer two-shot lets the distant
        // bell interrupt their conversation before either looks up.
        float cam=201+6*look,cy=117-8*look,z=2.06f+1.12f*look;
        if(t>=65.7f&&t<68.97f){cam=222;cy=101+.5f*Sin(t*2);z=3.81f+.11f*Cue(t,65.7f,68.97f);}
        else if(t>=68.97f&&t<71.12f){cam=195;cy=107;z=4.72f;}
        else if(t>=71.12f&&t<79.96f){
            float draw=Cue(t,71.12f,74.79f);
            cam=213-5*draw;cy=102+3*draw;z=3.78f-.73f*draw;
        }else if(t>=79.96f){cam=195+1.1f*decide;cy=107;z=4.7f+.46f*Cue(t,79.96f,82.88f);}
        Lodging((cam-190)*.27f);
        p.Camera(cam,cy,z);
        ActorArt(b,1);Cot(false);ActorArt(a);ActorArt(b,2);Cot(true);
        DustMotes(t);
    }

    // He cups her sound hand, leaving the bandaged upper arm untouched.
    // The palms meet before the nod and separate after her answer.
    void PartingPair(float s,out Actor a,out Actor b){
        float offer=Cue(s,86.2f,87.49f)*(1-Cue(s,94.44f,95.7f));
        float grip=Cue(s,86.49f,87.49f)*(1-Cue(s,94.44f,95.51f));
        float breath=Sin(s*3.13f);
        a=Figure(171+1.65f*offer,134.26f+.17f*breath,3+6*offer+.42f*breath);
        b=Figure(214-1.56f*offer,134.0f+.14f*Sin(2.4f*s),-3-7*offer,-1,true);
        Plant(ref a,new V(165,171),new V(179,171));
        Plant(ref b,new V(221,171),new V(207,171));
        a.bandage=a.wound=1;
        a.wind=-.22f+.04f*breath;b.wind=.19f+.05f*Sin(s*3.8f);
        a.blink=Pulse(s,84.6f,84.86f)+Pulse(s,86.49f,86.78f)+Pulse(s,88.76f,89.06f)
            +Pulse(s,92.88f,93.22f)+Pulse(s,95.11f,95.39f);
        b.blink=Pulse(s,85.19f,85.44f)+Pulse(s,87.65f,87.92f)+Pulse(s,90,90.23f)
            +Pulse(s,93.71f,93.96f)+Pulse(s,95.26f,95.56f);
        a.smile=.76f*Cue(s,92.33f,93.84f);
        b.smile=.64f*Cue(s,90.34f,92.88f);
        float down=Pulse(s,86.09f,88.07f);
        Attend(ref a,-15+24*down+.65f*breath,.16f*breath,
            Pulse(s,84.76f,85.64f)+.93f*Pulse(s,88.51f,89.53f)+1.4f*Pulse(s,94.63f,95.69f));
        Attend(ref b,-6-13*Pulse(s,86.53f,88.49f),-.22f*breath,
            .94f*Pulse(s,83.8f,84.7f)+1.3f*Pulse(s,89.9f,90.88f)+Pulse(s,95.12f,96.11f));
        RestingWrist(ref a,1,s);
        V meeting=new V(192.6f+.38f*breath,128.8f+.28f*Sin(3.35f*s)-1.4f*Pulse(s,88.23f,89.86f));
        a.farHand=V.Lerp(a.hip+new V(9,5),meeting,offer);
        b.hand=V.Lerp(b.hip+new V(-7,6),meeting+new V(1.38f,1.56f),grip);
        b.farHand=b.hip+new V(3,5);
    }

    void AtThreshold(){
        if(t>=Departure){
            // Cut to the far side of the arch, heading towards the first
            // playable stretch of the drains. Short, careful steps.
            float phase=(t-Departure)*1.8f;
            float x=148+17*phase;
            var walk=WalkAt(x,162,phase,17,false,false);
            walk.wound=walk.bandage=1;
            RestingWrist(ref walk,1,t);
            walk.farHand=walk.neck+new V(5+10*Cos(PI*phase),24);
            walk.tilt=5-11*Cue(phase,.12f,2.1f);
            walk.blink=Pulse(phase,.49f,.95f);
            Aqueduct(-9+phase*3);
            p.Camera(172+phase*5,122,1.89f);
            Railing(23,348,162);Masonry(23,348,162,45,true);
            p.Oval(walk.hip.x,162,15,1,0x15141d);
            ActorArt(walk);
            p.Camera();return;
        }
        PartingPair(t,out Actor a,out Actor b);
        float cam=193,cy=129-12*Cue(t,83,86.89f),z=1.69f+.88f*Cue(t,83,86.89f);
        if(t>=86.89f&&t<88.03f){cam=193;cy=124;z=5.25f;}
        else if(t>=88.03f&&t<90.18f){cam=182;cy=107;z=4.12f;}
        else if(t>=90.18f&&t<93.14f){cam=208;cy=107;z=4.16f;}
        else if(t>=93.14f){cam=193;cy=109;z=3.48f-.34f*Cue(t,93.14f,95.88f);}
        Lodging(17+.24f*(cam-193));
        p.Camera(cam,cy,z);
        Masonry(43,340,171,45,false);
        p.Oval(171,171,17,1.26f,0x17121c);p.Oval(214,171,17,1.26f,0x17121c);
        ActorArt(b,1);ActorArt(a);ActorArt(b,2);
        DustMotes(t);
    }
}
