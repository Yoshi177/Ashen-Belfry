using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class Belfry {
    // All contacts are expressed in the same frame as the stone or armour
    // carrying the load. The injured arm never supplies a target for his hands.
    static V StoneGrip=>new V(183,141.5f);
    static V LanternRest=>new V(155,130);
    const float CatchBack=32.23f,CatchBelt=33.16f,HeelClose=33.82f,TurnOver=34.02f,TurnEnd=34.29f;
    static V OnBack(Actor a,float along,float outwards){
        V d=CastVertical(a);
        return a.neck+d*along-LimbSide(d,a.face)*outwards;
    }
    static V BackGrip(Actor a)=>OnBack(a,9,10.5f);
    static V BeltGrip(Actor a)=>OnBack(a,21,8.5f);

    // A leather loop fixed to the backplate and a brass keeper on the belt.
    // These are exposed when the soaked cloak falls to one side at the wall.
    void BackStrap(Actor a){
        V loop=BackGrip(a),belt=BeltGrip(a);
        V d=CastVertical(a),side=-LimbSide(d,a.face);
        V top=OnBack(a,4.2f,6.1f),bottom=OnBack(a,15.2f,6.2f);
        void Leather(V start,V end){
            p.Line(start,end,0x151219,2.38f);
            p.Line(start,end,0x673c33,1.48f);
            p.Line(start+.49f*side,end+.49f*side,0xa36e51,.36f);
        }
        void Rivet(V point){
            p.Oval(point.x,point.y,1.12f,1.12f,0x251820);
            p.Oval(point.x,point.y,.66f,.66f,0xaf8055);
            p.Dot(point.x-.18f,point.y-.32f,0xf2d498);
        }
        Leather(top,loop-1.6f*d);Leather(loop-1.6f*d,loop+2*d);
        Leather(loop+2*d,bottom);Leather(bottom,belt);
        Leather(belt,OnBack(a,21,-1));
        Rivet(top);Rivet(bottom);
        p.Line(belt-1.1f*d,belt+1.1f*d,0xc19668,.87f);
        p.Line(belt-1.1f*d,belt-1.1f*d-side*1.6f,0xbd8a54,.63f);
        p.Line(belt+1.1f*d,belt+1.1f*d-side*1.6f,0x775135,.56f);
    }

    // He sets down the lamp, kneels, reaches over the wall, draws her
    // shoulders clear, re-braces, then takes the belt before sitting back.
    readonly MotionPath rescuerWeight=new MotionPath(
        (31.27f,149,115),(31.56f,161,122),(31.87f,166,124),(32,169,125),
        (32.24f,173,126),(32.38f,172,127),(32.7f,167,122.4f),(32.9f,164,119.7f),
        (33.16f,166,123),(33.28f,165,122),(33.62f,150,117),(33.83f,144,118),
        (34.06f,138,122),(34.35f,131,125),(34.62f,131,125),(35.08f,134,128),
        (35.53f,133,126),(35.86f,135,129),(36.09f,134,127),(36.39f,132,116),
        (36.63f,129,109),(36.79f,130,111),(36.91f,131,112));
    readonly MotionPath rescuerPosture=new MotionPath(
        (31.27f,32,14),(31.56f,48,30),(31.87f,61,44),(32,72,48),
        (32.24f,84,47),(32.38f,81,46),(32.7f,65,41),(32.89f,56,34),
        (33.18f,68,35),(33.27f,65,33),(33.61f,46,24),(33.82f,34,11),
        (34.04f,9,-3),(34.26f,-18,-22),(34.44f,-29,-29),(34.89f,-36,-40),
        (35.18f,-33,-31),(35.48f,-18,-17),(35.9f,-13,-23),(36.19f,-17,-24),
        (36.58f,1,-9),(36.91f,4,-10));
    readonly MotionPath haul=new MotionPath(
        (31.6f,218,162),(32.02f,217,161.5f),(32.26f,216,159),(32.37f,215.5f,158.5f),
        (32.68f,207.5f,147.2f),(32.92f,201,143.5f),(33.05f,200,145.5f),(33.23f,198,144),
        (33.43f,190,139),(33.67f,177,135),(33.84f,168,134.5f),(34.06f,153,134.6f),
        (34.36f,139,136),(34.59f,138,137));
    readonly MotionPath rollOnStone=new MotionPath(
        (31.6f,43,-23),(32.02f,44,-20),(32.26f,43,-17),(32.44f,46,-12),
        (32.79f,49,-18),(32.98f,44,-30),(33.21f,40,-37),(33.48f,35,-28),
        (33.75f,28,-33),(33.96f,15,-52),(34.21f,18,-57));
    readonly MotionPath bootHeel=new MotionPath(
        (31.6f,244,181),(32.06f,242,179),(32.34f,235,184),(32.62f,239,168),
        (32.93f,234,160),(33.2f,233,158),(33.49f,222,155),(33.68f,213,151),
        (33.87f,204,147),(34.06f,190,139),(34.19f,182,141),(34.44f,175,141));

    static Actor RestArm(Actor a,float load,float sway){
        // The elbow rests against her side, the gauntlet settles on her
        // cuirass. Its motion comes from the chest, even during a step.
        V d=CastVertical(a),f=LimbSide(d,1);
        V fold=a.neck+d*(16.8f+.3f*load)-f*(3.25f+1.14f*load+.25f*sway);
        V palm=a.neck+d*(9.6f+1.75f*load+.51f*sway)+f*(5.6f+.74f*load);
        a.hand=palm;a.elbow=fold;
        return a;
    }

    // The other forearm settles around the opposite side of the waist.
    // Keep the elbow below the ribcage even when the body rolls on the cot.
    static void RestFarArm(ref Actor a,float free){
        V d=CastVertical(a),f=LimbSide(d,1);
        a.farElbow=a.neck+d*16.6f-f*(4+.8f*free);
        a.farHand=a.neck+d*(23+.8f*free)+f*(6-.9f*free);
    }

    static void HookOverLip(ref Actor a,float plant,float s=0,float release=0){
        V socket=Shoulder(a,true);
        a.farHand=socket+V.ClampMagnitude(a.farHand-socket,28.2f);
        a.farElbow=V.zero;
        // Once the glove is planted the forearm rests over the coping.
        // As her shoulder passes above it the elbow folds away from camera,
        // then lands flat again before the free hand slides along the stone.
        V bend=Elbow(a,true);
        V brace=V.Lerp(new V(12.4f,-3.8f),new V(3.9f,-10.9f),Cue(s,32.27f,32.54f));
        brace=V.Lerp(brace,new V(5.8f,-.5f),Cue(s,32.54f,32.73f));
        brace=V.Lerp(brace,new V(12.7f,-.4f),Cue(s,32.73f,32.89f));
        V elbow=V.Lerp(bend,a.farHand+brace,plant);
        if(release>0)bend.y=Min(141.15f,bend.y);
        elbow=V.Lerp(elbow,bend,release);
        a.farElbow=socket+V.ClampMagnitude(elbow-socket,14.4f);
    }

    Actor Unconscious(float x,float y,float sit=0){
        var a=Reclining(x,y,sit);
        a.blink=1;
        RestFarArm(ref a,0);
        return RestArm(a,0,0);
    }

    Actor HaulPose(float s){
        V hip=haul.At(s),angles=rollOnStone.At(s);
        var a=Unconscious(hip.x,hip.y,.09f);
        a.face=s>=TurnOver?1:-1;
        a.neck=hip-Polar(angles.x,24);
        a.tilt=angles.y;
        a.head=a.neck+Polar(a.tilt-90,7.85f);
        // The sound palm stays down through the first pull. After her
        // breastplate clears the lip her elbow bends and she goes limp.
        float release=Cue(s,32.77f,33.56f);
        a.farHand=V.Lerp(StoneGrip,new V(a.neck.x-9,141),release);
        HookOverLip(ref a,1,s,release);
        GuardInjury(ref a,1,.6f*Pulse(s,32.38f,33));
        a.hand.y=Min(140.5f+14*Cue(a.hand.x,191,201),a.hand.y);
        a.elbow.y=Min(140.4f+15.5f*Cue(a.elbow.x,191,205),a.elbow.y);
        a.blink=.75f-.65f*Pulse(s,31.87f,32.76f)+.25f*Cue(s,32.8f,33.24f);
        a.mouth=.52f*Pulse(s,32.15f,32.72f)+.21f*Pulse(s,32.85f,33.32f);
        a.drape=.88f+.1f*Cue(s,32.7f,33.39f);
        // The last kick breaks the surface. The two heels clear the lip
        // at different instants, while the hips stay on the stone.
        V foot=bootHeel.At(s),far=bootHeel.At(s+.085f);
        far+=new V(-1.5f,-3-4*Pulse(s,32.46f,33.1f));
        a.foot=hip+V.ClampMagnitude(foot-hip,37.7f);
        a.farFoot=hip+V.ClampMagnitude(far-hip,37.4f);
        // Knees trail below the pelvis while prone. The far boot rolls
        // first, then the near one as he turns her over the hip on the bank.
        V TrailingKnee(V heel,float lead){
            V down=BentKnee(hip,heel,-1),up=BentKnee(hip,heel,1);
            V joint=V.Lerp(down,up,Cue(s+lead,33.56f,34.21f));
            joint.y=Min(139.4f+19*Cue(joint.x,190,204),joint.y);
            return joint;
        }
        a.knee=TrailingKnee(a.foot,0);
        a.farKnee=TrailingKnee(a.farFoot,.09f);
        a.soleRoll=54*(1-Cue(s,33.51f,34.32f))-9*Pulse(s,34,34.41f);
        a.farSoleRoll=62*(1-Cue(s,33.48f,34.19f));
        var supine=Unconscious(138,137,.09f);
        var pose=Between(a,supine,Cue(s,TurnOver,34.55f));
        if(s>=TurnOver){
            // During the insert only the heels are visible. Complete the arm
            // roll before showing the face again, keeping both wrists attached.
            pose=RestArm(pose,0,0);
            RestFarArm(ref pose,0);
        }
        return pose;
    }

    static V BracedElbow(V socket,V palm){
        V reach=palm-socket;
        return socket+.5f*reach+LimbSide(reach.normalized,1)*Flex(14.1f,.5f*reach.magnitude);
    }

    // Close the distance with the body first. Extending an already straight
    // arm would lengthen the sleeve and cause a pop as the weight changes.
    static void FollowSupport(ref Actor b){
        for(int i=0;i<2;i++){
            V left=b.hand-Shoulder(b),right=b.farHand-Shoulder(b,true);
            V reach=left.sqrMagnitude>right.sqrMagnitude?left:right;
            float amount=Max(0,reach.magnitude-27.95f);
            if(amount==0)break;
            V lean=reach.normalized*amount;
            b.neck+=lean;b.head+=lean;
            b.hip+=.62f*lean;
        }
    }

    Actor KneelingBard(float s,Actor a){
        V hip=rescuerWeight.At(s);
        V angles=rescuerPosture.At(s);
        bool turns=s>=TurnOver;
        Actor b=Figure(hip.x,hip.y,angles.x,turns?-1:1,true);
        b.tilt=angles.y;
        b.blink=Pulse(s,32.58f,32.76f)+Pulse(s,33.17f,33.35f)+Pulse(s,34.75f,34.91f);
        b.twist=1.5f*Pulse(s,32.23f,33.19f);
        if(!turns){
            float rear=Cue(s,32.95f,33.43f),lead=Cue(s,33.47f,33.92f);
            Plant(ref b,new V(140-19*rear,143-5*Sin(PI*rear)),
                new V(179-26*lead,143-6*Sin(PI*lead)));
            float brace=Cue(s,31.25f,31.62f)*(1-Cue(s,32.78f,33.31f));
            b.knee=V.Lerp(b.knee,new V(158,139),brace);
            // The near hand opens over the dorsal handle. His other palm
            // pushes against the stones until the belt comes within reach.
            V ledge=new V(176,141);
            b.hand=ArcPoint(b.neck+new V(-6,15),new V(205,104),BackGrip(a),
                Cue(s,31.41f,CatchBack));
            float lift=Cue(s,31.25f,31.62f);
            b.farHand=ArcPoint(b.neck+new V(13,10),new V(171,126),LanternRest,lift);
            b.farHand=V.Lerp(b.farHand,ledge,Cue(s,31.62f,31.99f));
            float change=Cue(s,32.74f,CatchBelt);
            if(change>0)b.farHand=ArcPoint(ledge,new V(192,103),BeltGrip(a),change);
            V root=Shoulder(b);
            b.hand=root+V.ClampMagnitude(b.hand-root,28.6f);
            b.elbow=BracedElbow(root,b.hand);
            // No crossing through the other forearm on the second reach.
            V other=Shoulder(b,true);
            b.farHand=other+V.ClampMagnitude(b.farHand-other,28.5f);
            b.farElbow=Elbow(b,true);
        }else{
            Plant(ref b,new V(120,143),new V(148,143));
            b.farKnee=new V(131,139);
            b.farHand=a.hip+new V(-3,-7);
            V nape=OnBack(a,.4f,7.5f);
            b.hand=V.Lerp(nape,new HeadFrame(a).At(193,175)+new V(1,1.8f),Pulse(s,34.39f,35.54f));
            float listen=Pulse(s,34.38f,35.55f);
            V bow=new V(-1.6f,2.25f)*listen;
            b.neck+=bow;b.head+=bow;
            b.tilt-=6.5f*listen;
            b.twist=Cue(s,34.38f,34.8f);
            FollowSupport(ref b);
        }
        return b;
    }
}
