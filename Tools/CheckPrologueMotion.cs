// In Play Mode, run from the project root using Unity Pipeline.
// unity command script eval --file Tools/CheckPrologueMotion.cs --result-only
using UnityEngine;
using System;
using System.Reflection;

var game=UnityEngine.Object.FindAnyObjectByType<Belfry>();
if(!game||!Application.isPlaying)throw new InvalidOperationException("Run the Belfry scene in Play Mode.");
const BindingFlags all=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static;
var type=typeof(Belfry);
var clock=type.GetField("t",all);
float savedTime=(float)clock.GetValue(game);
object Call(string method,params object[] input)=>type.GetMethod(method,all).Invoke(game,input);
object New(string name,params object[] input)=>Activator.CreateInstance(type.GetNestedType(name,BindingFlags.NonPublic),all,null,input,null);
Vector2 Field(object actor,string key)=>(Vector2)actor.GetType().GetField(key,all).GetValue(actor);
Vector2 Prop(object frame,string key)=>(Vector2)frame.GetType().GetProperty(key,all).GetValue(frame);
Vector2 Point(string method,object actor)=>(Vector2)Call(method,actor);
float s=0;
void Require(bool ok,string message){
    if(!ok)throw new InvalidOperationException($"{s:F3}s {message}");
}
void Same(Vector2 a,Vector2 b,string what)=>Require(Vector2.Distance(a,b)<.01f,what);
int cups=0,sips=0;
float nearest=float.MaxValue;
try{
    // Sample one full stride and the plant on every audible step.
    object Pose(float at){
        s=at;
        clock.SetValue(game,s);
        return Call("WalkerOnRoof",s,0f);
    }
    for(int i=0;i<11;i++){
        float landing=.16f+i*.32f;
        string side=i%2==0?"foot":"farFoot";
        Vector2 contact=new Vector2(76.7f+(i-10)*46.2f,176);
        for(int k=0;k<=22;k++)Same(Field(Pose(landing+k*.01f),side),contact,"Running boot shifted");
        if(i<10){
            object flight=Pose(landing+.27f);
            Require(Mathf.Max(Field(flight,"foot").y,Field(flight,"farFoot").y)<175.9f,"Missing flight");
        }
    }
    Same(Field(Pose(3.61f),"farFoot"),new Vector2(96,176),"Final braking step");
    for(int i=0;i<640;i++){
        var a=Pose(.16f+.001f*i);
        var hip=Field(a,"hip");
        Require(176-hip.y>36.9f,"Hips too low on the running cycle");
        foreach(bool far in new[]{false,true}){
            var foot=Field(a,far?"farFoot":"foot");
            var knee=Field(a,far?"farKnee":"knee");
            float angle=(float)a.GetType().GetField(far?"farSoleRoll":"soleRoll",all).GetValue(a);
            var ankle=(Vector2)Call("RunningAnkle",foot,angle);
            Require(Mathf.Abs(Vector2.Distance(hip,knee)-18.25f)<.01f,"Thigh changed length");
            Require(Mathf.Abs(Vector2.Distance(knee,ankle)-16.68f)<.01f,"Shin changed length");
            if(foot.y>=175.999f)Require(Vector2.Angle(knee-hip,ankle-knee)<50,"Excess knee flexion under load");
        }
    }
    // The wrist must follow the actual moving throat on every footfall.
    // Steel translates on the axis until the point has cleared the leather.
    float travel=0;
    Vector2 prevElbow=Vector2.zero;
    for(int i=0;i<=1880;i++){
        s=i/100f;clock.SetValue(game,s);
        object[] pose={s,0f};
        object knight=Call("WalkerOnRoof",pose);
        object belt=New("SwordBelt",knight,s);
        Vector2 mouth=Field(belt,"mouth"),axis=Field(belt,"axis");
        Require((mouth+41.8f*axis).y<176,"Scabbard hit the stones");
        if(i>=800&&i<=905){
            var elbow=(Vector2)Call("Elbow",knight,true);
            if(i>800)Require((elbow-prevElbow).magnitude<3,"Elbow jumped on draw");
            prevElbow=elbow;
        }
        if(i<=857){
            float pitch=(float)pose[1]*Mathf.Deg2Rad;
            Same(new Vector2(Mathf.Cos(pitch),Mathf.Sin(pitch)),axis,"Blade rotated inside scabbard");
            Same(Field(knight,"hand"),Prop(belt,"Handle"),"Hand left hilt");
            float length=Vector2.Dot(mouth-Field(knight,"hand"),axis);
            Require(length+.001f>=travel,"Blade moved back into scabbard");
            if(i<=809)Require(Mathf.Abs(length-5.45f)<.001f,"Exposed blade during run");
            if(i==857)Require(length>44,"Blade tip still sheathed");
            travel=length;
        }
        if(i<938)continue;
        Vector2 hip=Field(knight,"hip");
        foreach(bool far in new[]{false,true}){
            var sole=Field(knight,far?"farFoot":"foot");
            float roll=(float)knight.GetType().GetField(far?"farSoleRoll":"soleRoll",all).GetValue(knight);
            var ankle=(Vector2)Call("RunningAnkle",sole,roll);
            var knee=Field(knight,far?"farKnee":"knee");
            // The legs open towards the viewer. Check true 3D lengths,
            // not the shorter silhouettes projected onto the film plane.
            var joint=hip+(far?1f:-1f)*(Vector2)Call("GuardHip",knight);
            float depth=(float)knight.GetType().GetField(far?"farKneeDepth":"kneeDepth",all).GetValue(knight);
            float thigh=Mathf.Sqrt((knee-joint).sqrMagnitude+depth*depth);
            float shin=Mathf.Sqrt((knee-ankle).sqrMagnitude+depth*depth);
            Require(Mathf.Abs(thigh-18.25f)<.01f,$"Duel thigh {thigh:F3} far={far}");
            Require(Mathf.Abs(shin-16.68f)<.01f,$"Duel shin {shin:F3} far={far}");
            var shoulder=(Vector2)Call("Shoulder",knight,far);
            Require((Field(knight,far?"farHand":"hand")-shoulder).magnitude<28.3f,"Overextended arm");
        }
        if((i>=1156&&i<=1275)||(i>=1774&&i<=1813)){
            bool first=i<1300;
            Same(Field(knight,"foot"),new Vector2(first?115:106,176),"Rear guard boot moved");
            Same(Field(knight,"farFoot"),new Vector2(first?147:139,176),"Lead guard boot moved");
            var wrist=Field(knight,"hand");
            Require(wrist.y<hip.y-8&&wrist.y>hip.y-14&&wrist.x>hip.x+20,"Grip is not in front");
            float guardPitch=(float)pose[1]*Mathf.Deg2Rad;
            var edge=new Vector2(Mathf.Cos(guardPitch),Mathf.Sin(guardPitch));
            Require(edge.x>.70f&&edge.y<-.50f,"Point must be forward and above the grip");
            Require((wrist-9.7f*edge).x>hip.x+11,"Pommel intersects torso");
            Require(Vector2.Distance(wrist+4*edge,mouth)>5.5f,"Hilt hides the scabbard");
            // The rear knee advances towards the centre when weight shifts.
            // Check the stagger of the whole stance, not a symmetric split.
            float rearKnee=Field(knight,"knee").x,frontKnee=Field(knight,"farKnee").x;
            float baseWidth=Field(knight,"farFoot").x-Field(knight,"foot").x;
            Require(rearKnee<hip.x&&frontKnee>hip.x&&frontKnee-rearKnee>.5f*baseWidth,
                "Guard lost its support");
            foreach(bool far in new[]{false,true}){
                Vector2 shoulder=(Vector2)Call("Shoulder",knight,far);
                Vector2 elbow=(Vector2)Call("Elbow",knight,far);
                Vector2 fist=Field(knight,far?"farHand":"hand");
                Require(elbow.y>shoulder.y+6&&fist.x>elbow.x+9&&fist.y<elbow.y,"Arm folded in guard");
                float bend=Vector2.Angle(elbow-shoulder,fist-elbow);
                Require(bend>=23&&bend<98,$"Guard elbow kink {bend:F2} far={far}");
            }
        }
        if(i>=1413&&i<=1430)Same(Field(knight,"farFoot"),new Vector2(156,176),"Retreat push-off");
        if(i>=1432&&i<=1457)Require(Mathf.Max(Field(knight,"foot").y,Field(knight,"farFoot").y)<176,"Short hop");
        if(i>=1459&&i<=1532)Same(Field(knight,"foot"),new Vector2(93,176),"Rear landing slid");
        if(i>=1478&&i<=1597)Same(Field(knight,"farFoot"),new Vector2(124,176),"Lead landing slid");
        if(i>=1557&&i<=1637)Same(Field(knight,"foot"),new Vector2(110,176),"Drive foot slid");
        if(i>=1628&&i<=1706)Same(Field(knight,"farFoot"),new Vector2(157,176),"Lunge slid");
    }
    for(int i=894;i<=1876;i++){
        s=i/100f;clock.SetValue(game,s);
        object[] pose={s,0f};
        object knight=Call("WalkerOnRoof",pose);
        float pitch=(float)pose[1]*Mathf.Deg2Rad;
        Vector2 axis=new Vector2(Mathf.Cos(pitch),Mathf.Sin(pitch));
        Vector2 hand=Field(knight,"hand");
        Same(Field(knight,"farHand"),hand-5.25f*axis,"Hilt slipped");
        if(i==1353)Same(hand+16*axis,new Vector2(184,118),"Parry missed");
        if(i==1635)Same(hand+44*axis,new Vector2(214,121),"Bell missed");
    }
    // Every contact in the duel is sampled from both actors at the
    // same instant. Include the cut to the fall at 19.13 seconds.
    string[] paws={"foot","farFoot","claw","farClaw"};
    object previous=null;
    var forearms=new Vector2[2];
    for(int i=1156;i<=2018;i++){
        s=i/100f;clock.SetValue(game,s);
        object[] pose={s,0f};
        object knight=Call("WalkerOnRoof",pose);
        object beast=Call("BeastAt",s,knight,pose[1]);
        for(int k=0;k<2;k++){
            var elbow=(Vector2)Call("Elbow",knight,k==1);
            if(previous!=null&&i<=1913)Require((elbow-forearms[k]).magnitude<5,"Elbow flipped during fight");
            forearms[k]=elbow;
        }
        int supports=0;
        foreach(var name in paws){
            Vector2 foot=Field(beast,name);
            Require(foot.y<=176.001f,$"{name} below stone");
            if(foot.y>175.999f){
                supports++;
                if(previous!=null&&Field(previous,name).y>175.999f)
                    Same(foot,Field(previous,name),$"Planted {name} slid");
            }
            if(previous!=null)Require((foot-Field(previous,name)).magnitude<8.5f,$"{name} jumped");
        }
        Require(supports>=2,"Lost support under gargoyle");
        var chest=Field(beast,"chest");
        float spine=(chest-Field(beast,"hip")).magnitude;
        Require(spine>39&&spine<56,$"Gargoyle spine {spine:F2}");
        if(previous!=null)Require((chest-Field(previous,"chest")).magnitude<2,"Chest jumped");
        var paw=Field(beast,"claw");
        Vector2 hand=Field(knight,"hand");
        float pitch=(float)pose[1]*Mathf.Deg2Rad;
        Vector2 axis=new Vector2(Mathf.Cos(pitch),Mathf.Sin(pitch));
        void OnEdge(Vector2 point,float lo,float hi){
            float along=Vector2.Dot(point-hand,axis);
            Require(along>=lo-.01f&&along<=hi+.01f,"Claw outside intended section of blade");
            Same(point,hand+along*axis,"Claw lost contact with steel");
        }
        if(i>=1353&&i<=1373)OnEdge(paw,16,31);
        if(i>=1504&&i<=1533)Same(paw,new Vector2(158,176),"Claw slid against broken stone");
        if(i==1504)Require(hand.x+44*axis.x<paw.x-4,"Sword caught in crushing blow");
        if(i==1635){
            var cast=Field(beast,"collar");
            float angle=(float)beast.GetType().GetField("swing",all).GetValue(beast);
            Vector2 down=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
            var delta=hand+44*axis-cast;
            float depth=Vector2.Dot(delta,down);
            float offset=Vector2.Dot(delta,new Vector2(down.y,-down.x));
            Require(depth>21&&depth<27&&offset>-10.5f&&offset<-6,"Missed left rim of swinging bell");
        }
        if(i>=1842&&i<=1857)OnEdge(Field(beast,"farClaw"),20,26);
        if(i==1861)Require(axis.y>.4f,"Guard not displaced");
        if(i==1880)Same(paw,Point("WoundPoint",knight),"Missed shoulder");
        previous=beast;
    }
    // The blade leaves the gauntlet without snapping to a new angle.
    // It should clear both knees before rotating back towards the knight.
    for(int i=0;i<=86;i++){
        float age=i/60f;
        s=18.869f+age;
        object[] flight={age,0f};
        var grip=(Vector2)Call("FlightGrip",flight);
        float spin=(float)flight[1]*Mathf.Deg2Rad;
        Vector2 axis=new Vector2(Mathf.Cos(spin),Mathf.Sin(spin));
        object actor;
        float fall=s-19.13f;
        if(fall<0){
            object[] pose={s,0f};
            actor=Call("WalkerOnRoof",pose);
            if(i==0){
                Same(grip,Field(actor,"hand"),"Release skipped grip");
                Require(Mathf.Abs((float)pose[1]-(float)flight[1])<.01f,"Release angle jumped");
            }
        }else{
            var hip=new Vector2(108-124*fall+13*fall*fall,133-39*fall+62*fall*fall);
            actor=Call("Tumble",hip,-45-49*fall+16*Mathf.Sin(3.1f*fall),fall);
        }
        foreach(string key in new[]{"hip","knee","farKnee","foot","farFoot"}){
            var leg=Field(actor,key);
            var closest=grip+axis*Mathf.Clamp(Vector2.Dot(leg-grip,axis),-10,44);
            Require((closest-leg).magnitude>6,"Loose blade clipped a leg");
        }
    }
    for(int i=2878;i<=4252;i++){
        s=i/100f;clock.SetValue(game,s);
        if(i>=3382&&i<3429)continue; // Insert of boots over the coping.
        object knight,bard;
        if(i<3551){
            knight=i<3200?Call("Swimmer",s-26.92f):Call("HaulPose",s);
            if(i<=3277)Same(Field(knight,"farHand"),new Vector2(183,141.5f),"Stone grip slipped");
            if(i<3223)continue;
            bard=Call("KneelingBard",s,knight);
            if(i<3382)Same(Field(bard,"hand"),Point("BackGrip",knight),"Back grip slipped");
            if(i>=3316&&i<3382)Same(Field(bard,"farHand"),Point("BeltGrip",knight),"Belt grip slipped");
        }else{
            object[] pose={s,null,null};
            Call("CarriedPair",pose);bard=pose[1];knight=pose[2];
        }
        Vector2 wound=Point("WoundPoint",knight);
        float distance=Mathf.Min(Vector2.Distance(wound,Field(bard,"hand")),Vector2.Distance(wound,Field(bard,"farHand")));
        nearest=Mathf.Min(nearest,distance);
        Require(distance>=(i>=3429&&i<3551?6f:8f),"Hand too close to wound");
    }
    for(int i=2676;i<2958;i++){
        s=i/60f;clock.SetValue(game,s);
        float sit=.15f*(float)Call("Pulse",s,46.84f,49.8f);
        object a=Call("Reclining",198f,139f,sit,.58f*sit);
        object pose=New("ServingPose",a,s);
        Vector2 lip=Prop(pose,"Lip"),bowl=Prop(pose,"Bowl");
        Require(Mathf.Abs(Vector2.Distance(lip,Field(pose,"wrist"))-12.24655f)<.001f,"Spoon length changed");
        Require(Mathf.Abs(Vector2.Distance(lip,bowl)-2.9355f)<.001f,"Spoon bowl changed");
        cups++;
        if(s>=47.96f&&s<=48.41f){
            object head=New("HeadFrame",a);
            Same(lip,(Vector2)head.GetType().GetMethod("At",all).Invoke(head,new object[]{192f,166f}),"Spoon missed lips");
            sips++;
        }
    }
    // The parting gesture joins the uninjured hand to the bard's palm.
    // Test the pause and the release, including a sample at each rendered frame.
    Vector2 previousPalm=Vector2.zero;
    for(int i=4978;i<=5752;i++){
        s=i/60f;clock.SetValue(game,s);
        object[] pair={s,null,null};
        Call("PartingPair",pair);
        var a=pair[1];var b=pair[2];
        Vector2 palm=Field(a,"farHand"),fingers=Field(b,"hand");
        if(s>=87.49f&&s<=94.44f){
            Same(fingers,palm+new Vector2(1.38f,1.56f),"Parting clasp slid");
            Require((fingers-Point("WoundPoint",a)).magnitude>10,"Bard touched bandage");
        }
        foreach(var actor in new[]{a,b})foreach(bool far in new[]{false,true}){
            var joint=(Vector2)Call("Shoulder",actor,far);
            Require((Field(actor,far?"farHand":"hand")-joint).magnitude<28.3f,"Stretched arm at doorway");
            Require(Mathf.Abs(Field(actor,far?"farFoot":"foot").y-171)<.01f,"Foot left landing");
        }
        if(i>4978)Require((palm-previousPalm).magnitude<1.6f,"Parting gesture jumped");
        previousPalm=palm;
    }
    float runningTime=(float)type.GetField("FilmLength",all).GetRawConstantValue();
    var lines=((float start,float end,bool knight,string words)[])type.GetField("dialogue",all).GetValue(null);
    float previousEnd=0;
    foreach(var line in lines){
        s=line.start;
        Require(s>=previousEnd&&line.end<=runningTime,"Subtitle overlap");
        Require(line.words.Length/(line.end-s)<15,"Reading time");
        float mouth=0;
        for(float u=s;u<line.end;u+=.05f){
            mouth=Mathf.Max(mouth,(float)Call("LipMovement",u,!line.knight));
            Require((float)Call("LipMovement",u,line.knight)==0,"Both speakers talking");
        }
        Require(mouth>.22f,"No lip animation");
        previousEnd=line.end;
    }
    var ambience=(AudioSource)type.GetField("storm",all).GetValue(game);
    Require(Mathf.Abs(ambience.clip.length-runningTime)<.01f,"Effects end before film");
}finally{clock.SetValue(game,savedTime);}
return $"OK. Run, landing, flight, scabbard, draw, forward guard, combat reach, retreat, lunge, hilt, parry, grounded gargoyle, broken stone, bell, second bind, shoulder, sword release and clearance, back and belt. Nearest wrist to wound {nearest:F3}. Rigid spoon {cups} frames, lip contact {sips}. Clasp, support, speaker timing, ambience OK.";
