using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class Belfry {
    // All times are on the prologue clock. A left and a right landing
    // together make one full cycle. The last two landings brake the run.
    const float FirstBoot=.16f, BootInterval=.32f, StepSpan=46.2f;
    const int BrakeStep=10;
    const float BrakeTime=FirstBoot+BrakeStep*BootInterval, SetDown=3.61f, ReadyTime=3.81f;
    const float BrakeHeel=76.7f, LeadHeel=96, ReachAhead=10.4f, BootBase=5.25f;
    const float AdvanceStart=9.18f, AdvanceEnd=13.47f, GuardHeel=70, ParryHeel=142, ParryLead=171;
    const float RunningSpeed=StepSpan/BootInterval;
    static float LandingX(int step)=>BrakeHeel+(step-BrakeStep)*StepSpan;

    // Position of the lowest point of the sole above the deck. Travel
    // is measured from the PREVIOUS footprint of this same foot, so the
    // supporting leg is locked to the roof while the pelvis moves past.
    readonly MotionPath bootSwing=new MotionPath(
        (.70f,0,0),(.78f,.53f,.88f),(.91f,2.1f,5.25f),(1.04f,7.4f,11.67f),
        (1.16f,18.3f,14.4f),(1.28f,33,13.3f),(1.43f,52.4f,9.3f),
        (1.59f,70.2f,5.68f),(1.72f,82.4f,4.62f),(1.83f,89.65f,3.55f),
        (1.93f,92.17f,1.53f),(2,2*StepSpan,0));
    // The first and last overrun keys give the ankle the same velocity
    // on either side of the loop. The toe stays down through push-off.
    readonly MotionPath bootPitch=new MotionPath(
        (-.12f,-9,0),(0,-5.5f,0),(.13f,0,0),(.32f,0,0),(.45f,7,0),
        (.59f,25,0),(.70f,44,0),(.89f,62,0),(1.10f,69,0),(1.24f,62,0),
        (1.45f,44,0),(1.63f,18,0),(1.74f,4,0),(1.88f,-9,0),(2,-5.5f,0),(2.13f,0,0));

    static V RunningAnkle(V sole,float roll){
        // Pivot on heel, then ball of the foot. The offset is measured
        // from the ankle pivot of the boot on the Rescue sheet.
        float sn=Sin(roll*Deg2Rad),cs=Cos(roll*Deg2Rad);
        float pivot=roll>0?6.85f:-1.6f;
        return sole+new V(BootBase*sn+pivot*(1-cs),-BootBase*cs-pivot*sn);
    }
    static V RunningKnee(V hip,V ankle,float pole,out float depth){
        const float thigh=18.25f,shin=16.68f;
        V span=ankle-hip;
        float reach=span.magnitude;
        V d=span/reach;
        float along=(reach*reach+thigh*thigh-shin*shin)/(2*reach);
        float bend=Sqrt(Max(0,thigh*thigh-along*along));
        // The knee travels around the hip-ankle line. In a three-quarter
        // stance part of that bend points towards the viewer.
        depth=bend*Sqrt(Max(0,1-pole*pole));
        return hip+along*d+LimbSide(d,1)*(bend*pole);
    }
    V RoofBoot(float q,bool far,out float roll){
        float phase=(q-FirstBoot)/BootInterval;
        int previous=2*FloorToInt((phase-(far?1:0))*.5f)+(far?1:0);
        float u=phase-previous;
        if(q>=BrakeTime){
            if(!far){
                roll=bootPitch.At(Min(.2f,(q-BrakeTime)/BootInterval)).x;
                return new V(BrakeHeel,Deck);
            }
            if(q>=SetDown){
                roll=bootPitch.At(Min(.2f,(q-SetDown)/BootInterval)).x;
                return new V(LeadHeel,Deck);
            }
            // Shorten the recovery over the final step. Take up the same
            // horizontal speed at the start, then ease onto the front heel.
            float f=InverseLerp(BrakeTime,SetDown,q);
            float speed=(SetDown-BrakeTime)/BootInterval;
            u=1+f*Lerp(speed,1,f);
            V swing=bootSwing.At(u);
            roll=bootPitch.At(u).x;
            return new V(LandingX(BrakeStep-1)+swing.x-(LandingX(BrakeStep+1)-LeadHeel)*Cue(f,0,1),
                Deck-swing.y*(1-.23f*Pulse(f,0,1)));
        }
        V path=bootSwing.At(u);
        roll=bootPitch.At(u).x;
        return new V(LandingX(previous)+path.x,Deck-path.y);
    }

    void RunningLegs(ref Actor a,float q,float weight){
        a.foot=RoofBoot(q,false,out a.soleRoll);
        a.farFoot=RoofBoot(q,true,out a.farSoleRoll);
        SolveStride(ref a,weight);
    }

    static void SolveStride(ref Actor a,float weight){
        a.stride=weight;
        V back=RunningAnkle(a.foot,a.soleRoll),front=RunningAnkle(a.farFoot,a.farSoleRoll);
        a.knee=V.Lerp(BentKnee(a.hip,a.foot,1),RunningKnee(a.hip-GuardHip(a),back,Lerp(1,.52f,a.open),out a.kneeDepth),weight);
        a.farKnee=V.Lerp(BentKnee(a.hip,a.farFoot,1),RunningKnee(a.hip+GuardHip(a),front,Lerp(1,.94f,a.open),out a.farKneeDepth),weight);
    }

    Actor RoofRunner(float q){
        float phase=(Min(q,BrakeTime)-FirstBoot)/BootInterval;
        float beat=PI*phase;
        float check=Cue(q,2.82f,BrakeTime);
        float height=38.03f+Cos(2*beat-5.16f);
        float x=BrakeHeel-ReachAhead+RunningSpeed*(q-BrakeTime);
        // Keep the mass of the breastplate over the hips. The shoulders
        // settle just after the knee yields, and counter the leading thigh.
        float drive=Cos(beat+.71f);
        float load=Cos(2*beat-2.37f);
        float lean=14.1f+1.52f*load+.85f*Sin(beat-.8f)-5.8f*check;
        var a=Figure(x,Deck-height,lean);
        a.twist=-1.52f*drive;
        a.head=a.neck+Polar(-79+.92f*Sin(beat-.6f)-1.4f*check,7.92f);
        a.tilt=1.3f+.75f*Sin(2*beat-.5f)-5.9f*check;
        a.blink=Pulse(q,1.77f,1.92f);
        a.mouth=.11f+.1f*Sin(q*4.4f);
        a.wind=-.88f-.04f*Sin(q*3.1f);
        a.trail=.038f*Cos(2*beat-1.6f)+.024f*Sin(beat-.15f);
        // Only the free arm pumps. The sword hand follows the belt.
        V Down(float pitch)=>Polar(90-pitch,14.1f);
        a.hand=a.farHand=a.neck;
        float gather=2*Sin(q*3.4f)+6*check;
        a.farElbow=Shoulder(a,true)+Down(-19+42*drive);
        a.farHand=a.farElbow+Down(76+47*Cos(beat+.42f)-.6f*gather);
        return a;
    }

    // Close the distance while the camera follows the gargoyle. Lead
    // with the forward boot, bring the other one up without crossing.
    const float RearMark=115,FrontMark=147;
    readonly Footwork advanceRear=new Footwork(GuardHeel,
        (9.74f,10.12f,97,4),(10.71f,11.18f,RearMark,3.8f),
        (13.075f,13.405f,ParryHeel,4.2f));
    readonly Footwork advanceFront=new Footwork(LeadHeel,
        (9.28f,9.69f,119,4.7f),(10.22f,10.67f,FrontMark,4.6f),
        (12.85f,13.19f,ParryLead,4.4f));

    static V GuardHip(Actor a)=>LimbSide(CastVertical(a),1.85f*a.open);
    static float OpenStance(float q){
        // Turn the hips into a staggered guard, the point facing the opponent.
        float first=Cue(q,10.77f,11.50f)*(1-Cue(q,12.76f,13.28f));
        float recover=Cue(q,17.26f,17.74f)*(1-Cue(q,18.22f,18.66f));
        return first+recover;
    }

    void Approach(ref Actor a,float q){
        a.foot=advanceRear.At(q,Deck,out a.soleRoll);
        a.farFoot=advanceFront.At(q,Deck,out a.farSoleRoll);
        a.soleRoll+=22*Pulse(q,9.47f,9.95f)+27*Pulse(q,10.39f,10.96f)
            +36*Cue(q,12.80f,13.09f)*(1-Cue(q,13.09f,13.35f));
        a.soleRoll+=14*Pulse(q,13.42f,13.68f);
        // Keep the planted heels fixed. Let the body absorb the last
        // fraction of a long advance before the opposite heel comes down.
        V hipOffset=GuardHip(a);
        float Yield(V delta)=>delta.y-Sqrt(Max(0,34.77f*34.77f-delta.x*delta.x));
        float sink=Max(0,Max(Yield(RunningAnkle(a.foot,a.soleRoll)-a.hip+hipOffset),
            Yield(RunningAnkle(a.farFoot,a.farSoleRoll)-a.hip-hipOffset)));
        V lower=new V(0,sink);
        a.hip+=lower;a.neck+=lower;a.head+=lower;
        SolveStride(ref a,Cue(q,AdvanceStart,9.38f));
    }

    // A soft travelling shadow under the body, plus two short contacts
    // fixed to the roof. During flight both contacts fade independently.
    void RunnerShadow(Actor a){
        void Print(V sole,float roll){
            float weight=a.stride*(1-Cue(Deck-sole.y,0,4));
            if(weight<.02f)return;
            float onToe=Cue(roll,0,38);
            p.Oval(sole.x+2.55f+3.45f*onToe,Deck+.1f,
                weight*(5.6f-2.85f*onToe),.84f,0x0d0e17);
        }
        p.Oval(a.hip.x,Deck+.22f,19-3*a.stride,1-.42f*a.stride,0x12121b);
        Print(a.foot,a.soleRoll);Print(a.farFoot,a.farSoleRoll);
    }

    void BootSpray(float q){
        if(q>=10.67f&&q<13.91f){
            Burst(new V(FrontMark+2,Deck),q-10.67f,0x8c9bbb,33,7,true);
            Burst(new V(RearMark+2,Deck),q-11.18f,0x8c9bbb,28,5,true);
            Burst(new V(ParryLead+1,Deck),q-13.19f,0x8c9bbb,42,10,true);
            Burst(new V(ParryHeel+1,Deck),q-13.405f,0x8c9bbb,32,7,true);
        }
        if(q>14.3f){
            Burst(new V(162,Deck),q-14.30f,0x899cb1,36,7,true);
            Burst(new V(95,Deck),q-14.59f,0x98b1c8,53,13,true);
            Burst(new V(126,Deck),q-14.78f,0x8c9bbb,33,6,true);
            Burst(new V(111,Deck),q-15.57f,0x8c9bbb,30,5,true);
            Burst(new V(158,Deck),q-16.28f,0x98b1c8,46,12,true);
            Burst(new V(109,Deck),q-17.045f,0x8c9bbb,35,7,true);
        }
        if(q<FirstBoot||q>4.18f)return;
        int step=Min(BrakeStep,FloorToInt((q-FirstBoot)/BootInterval));
        float age=q-FirstBoot-step*BootInterval;
        Burst(new V(LandingX(step)+1.8f,Deck),age,0x889ebc,43,9,true);
        if(q>=SetDown)Burst(new V(98,Deck),q-SetDown,0x91a3bf,48,13,true);
    }
}
