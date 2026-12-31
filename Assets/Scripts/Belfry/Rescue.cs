using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class Belfry {
    void RescueSequence(){
        if(t<42.52f){CarryHome();return;}
        if(t>=54.3f&&t<54.89f){MemoryOfClaws();return;}
        if(t>=60.31f){Recovery();return;}
        float sit=.62f*Pulse(t,50.1f,52.95f)+.15f*Pulse(t,46.84f,49.8f);
        float startle=Pulse(t,54.86f,57.58f);
        Actor a=Reclining(198,139,sit,.58f*sit);
        a.blink=1-Cue(t,44.82f,45.55f)+Pulse(t,45.97f,46.19f)+Pulse(t,48.05f,48.91f)
            +Pulse(t,52.81f,53.35f)+Pulse(t,55.47f,55.94f)+Cue(t,57.3f,58.21f);
        a.blink=Clamp01(a.blink);
        a.tilt+=5*Sin(t*3)*startle-18*Pulse(t,51.58f,53.09f);
        a.mouth=.46f*Pulse(t,47.51f,48.43f)+.23f*startle;
        float bind=Cue(t,58.46f,59.94f);
        a.bandage=bind;
        // A protective flinch turns into a deliberate reach for his hand.
        float flinch=Cue(t,52.03f,53.27f)*(1-Cue(t,57.62f,58.63f));
        V touch=new V(194,118);
        a.hand=V.Lerp(a.hand,V.Lerp(a.neck+new V(7,-20),touch,Cue(t,55.88f,57.2f)),flinch);
        a.hand+=new V(1.4f,1.3f)*Sin(t*26)*startle;
        V injury=WoundPoint(a);

        float lean=Pulse(t,42.4f,45.2f)+Pulse(t,47.24f,49.46f)+Pulse(t,52.31f,53.51f);
        float turn=Cue(t,44.63f,46.09f);
        float tend=Cue(t,42.66f,43.32f)*(1-Cue(t,44.27f,45.46f))
            +Cue(t,48.67f,49.34f)*(1-Cue(t,50.28f,51.25f))
            +Cue(t,55.55f,57.37f)*(1-Cue(t,59.86f,60.3f));
        bool serving=t>=44.6f&&t<49.3f;
        var dose=serving?new ServingPose(a,t):default;
        float bring=dose.drink;
        Actor b=Figure(205-5*lean-5.3f*tend,
            127+4*lean+5.6f*tend,-24-9*lean+9*turn-5*tend,-1,true);
        // Follow the spoon with his body. Keep his elbow down, including
        // during the withdrawal when the wrist comes back towards him.
        if(serving){
            float bow=Cue(t,46.94f,47.87f)*(1-Cue(t,48.38f,49.12f));
            b=Figure(206.5f-5.9f*bow,127+3.3f*bow,-15-10*bow,-1,true);
        }
        Plant(ref b,b.hip+new V(10,33),b.hip+new V(-16,30));
        b.tilt=-24+3*Sin(3*t)+11*turn-9*tend;
        b.blink=Pulse(t,43.04f,43.25f)+Pulse(t,47,47.21f)+Pulse(t,57.48f,57.76f);
        b.hand=injury+new V(.8f,.42f)*Sin(4.4f*t);
        b.farHand=V.Lerp(a.hip+new V(9,-5),a.neck+new V(-4,1),Cue(t,42.8f,43.68f));
        // The two cuts to black conceal picking up and setting down the dose.
        // Outside this shot neither object remains attached to a resting hand.
        if(serving){
            b.hand=dose.wrist;
            b.farHand=dose.bottleHand;
        }
        if(t>=49.3f){
            b.hand=V.Lerp(injury+new V(10,-4),injury,Cue(t,51.32f,52.79f));
            b.hand=V.Lerp(b.hand,new V(202,109),Cue(t,53.11f,54.27f));
            b.hand=V.Lerp(b.hand,touch,Cue(t,55.97f,57.2f));
            b.hand=V.Lerp(b.hand,injury+Polar(-79+598*bind,6-4*bind),Cue(t,57.66f,58.53f));
            b.farHand=V.Lerp(b.farHand,injury+new V(-2,2),Cue(t,57.66f,58.84f));
        }
        // A hand on the pillow bears weight. Follow it with the ribcage
        // and pelvis, then ease the hidden supporting hand towards the nape.
        {
            V lead=b.hand-Shoulder(b);
            V load=lead.normalized*Min(6,Max(0,lead.magnitude-27.4f));
            b.hip+=load*.67f;b.neck+=load;b.head+=load;
            if(serving)FollowSupport(ref b);
            else{
                V socket=Shoulder(b,true);
                b.farHand=socket+V.ClampMagnitude(b.farHand-socket,28.6f);
            }
        }
        if(t<42.94f){
            CarriedPair(42.52f,out Actor previousBard,out Actor previousKnight);
            float settle=Cue(t,42.52f,42.94f);
            b=Between(previousBard,b,settle);
            a=Between(previousKnight,a,settle);
        }
        float focus=Pulse(t,45.19f,49.48f);
        float cam=194,cy=118,z=2.31f;
        if(t<44.6f){cam=191-8*Cue(t,42.51f,44.58f);cy=116+9*Cue(t,42.51f,44.58f);z+=1.36f*Cue(t,42.51f,44.58f);}
        else if(t<49.3f){cam=184-4*bring;cy=113+5*bring;z=3.14f+.61f*focus;}
        else if(t<54.3f){cam=190-8*Cue(t,49.32f,54.21f);cy=115+4*Sin(t*3);z=2.89f+1.51f*Cue(t,52.64f,54.31f);}
        else if(t<58.48f){cam=Lerp(173,190,Cue(t,55.6f,57.12f));cy=124-10*Cue(t,55.75f,57.22f);z=5.31f-2.27f*Cue(t,55.71f,57.36f);}
        else{cam=injury.x+3;cy=injury.y-1;z=6.01f-.53f*bind;}
        Lodging((cam-190)*.27f);
        p.Camera(cam,cy,z);
        ActorArt(b,1,serving?dose.tilt:-1);
        Cot(false);
        ActorArt(a);
        if(t>=43.12f&&t<44.58f||t>=58.46f&&t<60.27f)Bandage(injury,b.hand,bind);
        if(serving){
            ReachArm(b,false,false);
            ServeDose(b,dose);
        }else ActorArt(b,2);
        Cot(true);
        DustMotes(t);
    }

    void MemoryOfClaws(){
        float q=t-54.3f;
        // Two close-ups from the original action. The same wrists, blade,
        // bell and striking claw meet at exactly the same instants.
        RoofAt(q<.25f?16.285f+.66f*q:18.674f+.84f*(q-.25f),true);
        p.Veil(0xb22d2a,.32f*Cue(q,.28f,.58f));
    }

    void PullFromWater(){
        float q=t-32,pull=Cue(q,.27f,2.4f);
        Aqueduct(-33+12*pull);
        Actor a=HaulPose(t),b=KneelingBard(t,a);
        // Keep the pivot from chest-down to supine out of a profile view.
        // Match on the trailing heel as it clears the wet stone.
        if(t<HeelClose){
            float draw=Cue(t,32.37f,33.95f),push=Cue(t,32,32.62f);
            p.Camera(177+14*push-26*draw,123-4*draw,1.53f+.72f*push-.4f*draw);
        }else if(t<TurnEnd){
            p.Camera(202-17*Cue(t,HeelClose,TurnEnd),143,5.12f);
        }else{
            float breathe=Cue(t,34.31f,35.35f);
            p.Camera(131-9*breathe,119+2*breathe,2.41f+.43f*breathe);
        }
        Shore();
        LanternAt(LanternRest,2,.82f);
        ActorArt(b,1);ActorArt(a,1);
        // The gloved fingertips wrap over the far edge of the belt.
        if(t>CatchBelt-.13f&&t<TurnOver){
            float wrap=Cue(t,CatchBelt-.13f,CatchBelt+.03f);
            V axis=(b.farHand-b.farElbow).normalized;
            V wrist=V.Lerp(b.farHand,b.farElbow,.48f*wrap);
            bardRig.cuff.Link(p,wrist,b.farHand,810,779,842,795,-.166f*wrap,.69f);
            bardRig.glove.Place(p,b.farHand,256,381,axis*(.153f*wrap),-LimbSide(axis,.15f*wrap),.88f);
        }
        ActorArt(b,2);ActorArt(a,2);
        Canal(155,191);BankRipples(q+5.08f);Rings(216,155,q,49,203);
        Burst(new V(205,155),q-.34f,0x8db6cd,59,39,true);
        Burst(new V(198,155),q-1.09f,0x8db6cd,72,41,true);
        Burst(new V(213,155),q-1.49f,0x8db6cd,41,21,true);
        Burst(new V(189,143),q-2.14f,0x8db6cd,28,12,true);
    }

    const float FirstStep=36.91f, StepBeat=.47f, Pace=21.5f;
    const float Door=40.08f;
    // The column conceals the change between the two spaces. Knees, hands,
    // carried weight and gait use one continuous coordinate system throughout.
    static V LoadedStep(float phase,bool near,out float roll){
        float at=near?120:148;
        roll=0;
        for(int i=near?2:1;i<=9;i+=2){
            float next=120-i*Pace;
            float u=InverseLerp(i-.85f,i,phase);
            if(u<=0)break;
            if(u<1){
                float arc=Sin(PI*u);
                roll=-23*arc*Cos(PI*u-.39f);
                return new V(Lerp(at,next,u*u*(3-2*u)),143-arc*arc*(6+1.6f*Cos(PI*u)));
            }
            at=next;
        }
        return new V(at,143);
    }
    static float CarryPhase(float time)=>(time-FirstStep)/StepBeat;
    static float WalkWeight(float phase)=>Cue(phase,-.42f,.43f)*(1-Cue(phase,8.48f,9.34f));
    static float LoadBob(float phase){
        float cycle=2*PI*phase;
        // The planted knee gives just after contact. It then extends as
        // the hip crosses it. The injured side puts more weight on one arm.
        return WalkWeight(phase)*(1.57f*Cos(cycle-.82f)+.17f*Cos(2*cycle-.66f)+.34f*Sin(PI*phase));
    }

    Actor Porter(float s,float phase,V shift){
        float stride=WalkWeight(phase), steps=Clamp(phase,0,9);
        float forward=stride*Sin(PI*phase);
        float lower=Cue(s,41.23f,42.33f);
        V h=rescuerWeight.At(s);
        h.x-=steps*Pace-.62f*stride*Sin(phase*PI*2);
        h.y+=LoadBob(phase);
        h.x-=2*Pulse(s,41.27f,42.47f);
        // She is lowered over the nearest side of the cot. He stays
        // standing behind it, taking her weight on his forearms until
        // her hips and then the back of her head have found the bed.
        h.y+=.8f*lower;
        h.x-=2*lower;
        V angles=rescuerPosture.At(s);
        float absorb=stride*Sin((phase-.14f)*2*PI);
        float counter=2.3f*stride*Sin((phase-.11f)*PI);
        float gather=Pulse(s,35.72f,36.33f),brace=Pulse(s,36.33f,36.98f);
        var b=Figure(h.x,h.y,angles.x+counter-1.6f*absorb-27*lower-5*gather+4*brace,-1,true);
        b.twist=1+1.35f*forward-1.1f*absorb;
        b.tilt=angles.y+1.9f*stride*Sin((phase-.28f)*2*PI)-5*gather-4*brace
            -13*Pulse(s,37.18f,38.39f)-15*lower;
        b.head+=new V(-.42f*forward,.8f*(LoadBob(phase-.16f)-LoadBob(phase)));
        b.blink=Pulse(s,35.88f,36.11f)+Pulse(s,37.67f,37.89f)+Pulse(s,40.31f,40.55f);
        b.mouth=.22f*Pulse(s,35.96f,36.75f);
        b.wind=.38f*stride;
        b.trail=.07f*forward;
        V front=LoadedStep(phase,true,out b.soleRoll),rear=LoadedStep(phase,false,out b.farSoleRoll);
        Plant(ref b,front,rear);
        b.farKnee=V.Lerp(new V(131,139),b.farKnee,Cue(s,35.99f,36.54f));
        b.hip+=shift;b.neck+=shift;b.head+=shift;
        b.foot+=shift;b.farFoot+=shift;b.knee+=shift;b.farKnee+=shift;
        return b;
    }

    Actor Cradle(float s,float phase,Actor b){
        // His elbows take up the load before his knees straighten. Her trunk
        // follows the step; boots, head and gauntlet have different lag times.
        float lift=Cue(s,35.89f,36.58f),gather=Cue(s,35.56f,36.28f);
        float settle=Pulse(s,36.45f,36.93f);
        float lower=Cue(s,41.3f,42.26f),lay=Cue(s,41.69f,42.5f);
        float stride=WalkWeight(phase),sweep=Sin(PI*(phase-.28f))*stride;
        float lag=LoadBob(phase-.18f)-LoadBob(phase);
        float nod=LoadBob(phase-.29f);
        float breath=Sin(s*3.1f)*.2f;
        // Keep the pelvis close to his centre of mass so the supporting
        // elbow can stay bent under the shoulder blade through each stride.
        V h=b.hip+new V(.85f+.88f*sweep,.85f+lag*.63f+1.4f*settle);
        // Lift the knees over the end-board before turning to the mattress.
        h.y-=10*Cue(s,39.86f,40.31f);
        h=V.Lerp(new V(138,137),h,lift);
        h=V.Lerp(h,new V(198,139),lower);
        float support=gather*(1-lay);
        float curl=support*(.78f+.054f*sweep+.054f*nod);
        Actor a=Reclining(h.x,h.y,.09f*(1-lay)+support*(.11f-.022f*nod)+.07f*lower*(1-lay),curl);
        // Back against his supporting forearm. Pivot about the pelvis and
        // keep the spine at a constant length even when the head lags.
        float lean=Atan2(a.neck.y-h.y,a.neck.x-h.x)*Rad2Deg;
        a.neck=h+Polar(lean+support*(.89f*nod+breath-1.62f*settle),24);
        a.tilt+=support*(-15+2.3f*nod-3.1f*sweep-6*settle)+5*Pulse(s,42.17f,42.5f);
        a.head=a.neck+Polar(a.tilt-90,7.85f);
        a.drape=.94f-.3f*support;
        a.trail=.09f*sweep*support;
        // Her injured forearm settles across the breastplate, independent
        // of the boot swing. The bard never uses the arm as a support.
        float free=lift*(1-Cue(s,40.91f,42.14f));
        a=RestArm(a,support,nod*support);
        RestFarArm(ref a,free);
        float kick=12*stride*Sin(PI*phase-1.45f)+13*settle-10*Pulse(s,41.28f,42.02f);
        a.foot=V.Lerp(a.foot,a.knee+Polar(50+kick,19),free);
        a.farFoot=V.Lerp(a.farFoot,a.farKnee+Polar(45+.77f*kick,19),free);
        a.soleRoll=free*(14-4*sweep);a.farSoleRoll=free*(9-4*sweep);
        a.blink=1;
        return a;
    }

    void CarriedPair(float s,out Actor b,out Actor a){
        float phase=CarryPhase(s);
        V shift=s>=Door?new V(268,27):V.zero;
        b=Porter(s,phase,shift);
        a=Cradle(s,phase,b);
        float collect=Cue(s,35.51f,35.99f);
        V back=OnBack(a,.45f,9.05f);
        V knee=a.knee+new V(-3-7*(1-Cue(s,36.03f,36.63f)),4);
        b.hand=back;
        b.farHand=knee;
        if(collect<1){
            var ready=KneelingBard(s,a);
            b=Between(ready,b,collect);
            b.farHand=ArcPoint(ready.farHand,a.hip+new V(-3,-8),knee,collect);
        }
        if(s>42.14f){
            float release=Cue(s,42.14f,42.52f);
            // Slide the hand back from under the knees on the far side of the
            // mattress. His other palm stays under the nape until it settles.
            b.farHand=V.Lerp(b.farHand,a.hip+new V(9,-5),release);
            b.hand=V.Lerp(b.hand,OnBack(a,0,6.35f),release);
        }
        b.twist+=.9f*Cue(s,35.79f,36.51f)*(1-Cue(s,41.28f,42.25f));
        FollowSupport(ref b);
        // Support from below instead of rotating the elbow through the patient.
        V shoulder=Shoulder(b,true),reach=b.farHand-shoulder;
        float bend=Flex(14.1f,.5f*reach.magnitude);
        V hold=shoulder+reach*.51f+LimbSide(reach.normalized,-1)*bend;
        b.farElbow=V.Lerp(Elbow(b,true),hold,Cue(s,35.61f,36.02f)*(1-Cue(s,42.04f,42.41f)));
    }

    void CarryHome(){
        if(t<35.51f){PullFromWater();return;}
        CarriedPair(t,out Actor b,out Actor a);
        float phase=CarryPhase(t),lower=Cue(t,41.3f,42.52f);
        bool room=t>=Door;
        float ground=room?170:143;
        float travel=Clamp(phase,0,9)*Pace;
        if(room)Lodging(-28+28*lower);
        else Aqueduct(-21-travel*.44f);
        float widen=Cue(t,35.51f,36.95f);
        float track=131-travel+(room?268:0);
        float aimX=Lerp(122,track-5-9*Pulse(t,36.21f,39.43f)+6*Pulse(t,39.43f,41.42f),widen);
        float aimY=Lerp(121,ground-(room?40:35),widen);
        float zoom=Lerp(2.84f,1.73f,widen)+.15f*Pulse(t,37.24f,40.18f);
        p.Camera(Lerp(aimX,191,lower),Lerp(aimY,116,lower),Lerp(zoom,2.31f,lower));
        if(room){
            ActorArt(b,1);
            Cot(false);
        }else{
            Masonry(-377,191,ground,72,true);
            if(track>52)LanternAt(LanternRest,2,.82f);
            LanternAt(new V(60,47),6*Sin(3*t),1.37f);
            IronCable(60,-55,13,.02f);
            p.Oval(b.hip.x,ground,21,1.5f,0x15121c);
        }
        if(!room)ActorArt(b,1);
        ActorArt(a,1);
        // His far arm runs behind her legs; the cuff and fingers
        // close from below, moving around the outside of the thigh.
        float wrap=Cue(t,35.77f,36.06f)*(1-Cue(t,41.89f,42.16f));
        if(wrap>0){
            // Use the real forearm to place the wrist crease; only reveal
            // the part that curls up in front of the outside of her knee.
            V at=b.farHand;
            V wrist=(at-b.farElbow).normalized;
            V palm=V.Lerp(wrist,new V(.56f,-.83f),.76f).normalized;
            V seam=V.Lerp(at,b.farElbow,.30f*wrap);
            bardRig.cuff.Link(p,seam,at,810,779,842,795,-.166f*wrap,.69f);
            bardRig.glove.Place(p,at,253,381,palm*(.155f*wrap),LimbSide(palm,.155f*wrap),.86f);
        }
        ActorArt(b,2);
        // Keep the folded arm in front of his supporting sleeve.
        if(room)Cot(true);
        else if(phase>=0){
            int index=FloorToInt(phase);
            Burst(new V(120-index*Pace,ground),StepBeat*(phase-index),0x9ca5b4,31,9,true);
        }
        ActorArt(a,2);
        p.Camera();
        float pier=192+(t-Door)*757;
        if(Abs(pier-192)<411){
            p.Rect(pier-191,0,382,216,0x0b0b14);
            for(int j=-1;j<=1;j+=2){
                p.Rect(pier+j*190-7,0,14,216,0x181724);
                p.Rect(pier+j*190,0,2,216,0x2d2936);
            }
        }
    }

    float CutToBlack(float at,float span)=>1-Cue(Abs(t-at),.04f,span);
    // The lines, speaking turns and mouths use the same timeline. The
    // pauses let a glance or gesture finish before the next reply.
    static readonly (float start,float end,bool knight,string words)[] dialogue={
        (32.04f,34.46f,false,"Держись за край! Я тебя подхвачу."),
        (34.68f,35.97f,false,"Дышит…"),
        (36.14f,38.62f,false,"Потерпи. Мой дом совсем рядом."),
        (45.12f,46.94f,false,"Отвар снимет боль."),
        (47.05f,49.12f,false,"Маленький глоток. Вот так."),
        (51.14f,53.62f,false,"Не вставай. Рана ещё кровит."),
        (53.82f,55.15f,true,"Этот звон…"),
        (55.31f,57.02f,true,"Где гаргулья?"),
        (57.2f,59.86f,false,"Мы в Стоках. Сюда она не доберётся."),

        (62.89f,65.48f,true,"Это ты вытащил меня из канала?"),
        (65.84f,68.62f,false,"Да. Ты уже еле держалась за край."),
        (69.02f,70.93f,true,"Сколько я здесь пролежала?"),
        (71.15f,74.12f,false,"Трое суток. Жар спал только под утро."),
        (75.01f,77.4f,true,"Я думала, мне снится этот звон."),
        (77.72f,79.8f,false,"Его весь город слышит."),
        (80.12f,82.48f,true,"Мне надо вернуться на звонницу."),

        (83.62f,86.51f,false,"Через Коллектор выйдешь к Паперти."),
        (87.17f,89.83f,true,"Спасибо, что остался со мной."),
        (90.36f,92.89f,false,"Вернёшься — спою тебе одну песню."),
        (93.37f,95.26f,true,"Тогда до встречи, бард.")
    };

    static float LipMovement(float s,bool bard){
        foreach(var line in dialogue){
            if(s<line.start)break;
            if(s>=line.end||bard==line.knight)continue;
            // Group consonants with adjacent vowels. Pause on punctuation
            // and close the lips for the bilabial consonants.
            float f=InverseLerp(line.start,line.end,s);
            float at=f*line.words.Length;
            int k=Min((int)at,line.words.Length-1);
            float Open(char c){
                c=char.ToLowerInvariant(c);
                if("аояёэ".IndexOf(c)>=0)return .97f;
                if("уюиые".IndexOf(c)>=0)return .68f;
                return "бпм .,!…?".IndexOf(c)>=0?0:.32f;
            }
            float target=Open(line.words[k]);
            float next=k+1<line.words.Length?Open(line.words[k+1]):0;
            float prev=k>0?Open(line.words[k-1]):0;
            float part=at-k;
            float amount=part<.5f?Lerp(.5f*(prev+target),target,part*2)
                :Lerp(target,.5f*(target+next),2*part-1);
            return amount*Cue(s,line.start,line.start+.09f)*(1-Cue(s,line.end-.12f,line.end));
        }
        return 0;
    }

    void Captions(){
        float fade=1-Cue(t,0,.61f)+CutToBlack(44.6f,.14f)+CutToBlack(49.3f,.14f)
            +Cue(t,59.86f,60.31f)-Cue(t,61.83f,62.52f)+CutToBlack(82.95f,.42f)
            +Cue(t,FilmLength-1.08f,FilmLength);
        if(fade>0)Box(0,0,960,540,A(Color.black,fade));
        if(t>60&&t<62.4f)Mid("Три дня спустя",246,22,A(gold,Cue(t,60.23f,60.64f)*(1-Cue(t,61.64f,62.12f))));
        foreach(var line in dialogue){
            if(t<line.start)break;
            if(t<line.end){Line(line.words,line.start,line.end,line.knight);break;}
        }
    }
}
