using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class Belfry {
    // The projected shadows narrow as the bolster compresses into the wool.
    void Cot(bool front){
        float sag=Cue(t,42,42.4f)*1.5f+.72f*Pulse(t,42.28f,42.72f);
        if(!front){
            p.Oval(203,171,69,4,0x151219);
            p.Oval(203,170,59,2,0x0d0b12);
            for(int i=0;i<2;i++){
                float x=148+108*i,y=i==0?101:118;
                p.Rect(x-3,y+10,6,162-y,0x150f14);
                p.Rect(x-2,y+11,4,159-y,0x332024);
                p.Line(x-2,y+12,x-2,168,0x764a36,.38f);
                finial.Place(p,x-7,y,14,34);
                finial.Place(p,x-7,137,14,35);
                p.Glow(x-1,y+3,5,8,0xe68c47,.11f);
            }
            p.Rect(148,140,110,23,0x1f131a);
            bedrail.Place(p,148,153,110,9,38);
            p.Oval(202,141+sag,54,9,0x2d1a23);
            p.Oval(202,140+sag,53,8,0x49232d);
            p.Oval(166,141+sag,17,3,0x25111b);
            p.Oval(174,142+sag,21,2.4f,0x201321);
            // Show the rolled end and the length of cloth trailing behind it.
            p.Oval(169,135+sag,14,7-sag*.5f,0x381921);
            p.Oval(168,134+sag,13,6-sag*.5f,0x5a2933);
            p.Line(159,130+sag,173,128+sag,0x885054,.47f);
            bolster.Place(p,152,127+sag,18,16-sag*.4f);
            return;
        }

        // Narrow, uneven ridges catch firelight while the pleats stay dark.
        for(int i=0;i<212;i++){
            float x=149+i*.5f;
            float h=143+sag+.7f*Sin(i*.084f)+.28f*Cos(i*.21f);
            float fold=Sin(i*.17f+.63f*Sin(i*.062f))+Cos(i*.38f+.7f*Sin(i*.1f))*.29f;
            float fall=9.5f+2.6f*Sin(i*.04f)+.5f*fold;
            float k=.43f+.41f*fold+Chip(i,7)*.003f;
            int c=p.Mix(0x291721,0x653140,k);
            p.Rect(x,h,.5f,fall,0x1e121b);
            p.Rect(x,h+.5f,.5f,fall-1,c);
            p.Rect(x,h+.5f,.5f,1,p.Mix(c,0xaf6060,.5f*k));
            p.Rect(x,h+fall-3.7f,.5f,.34f,p.Mix(c,0xc68a5c,.48f*k));
            p.Rect(x,h+fall-1.6f,.5f,.5f,p.Mix(c,0xcc9468,.61f*k));
            float stitch=Abs((i%8)-4)*.36f;
            p.Rect(x,h+fall-3.4f+stitch,.5f,.4f,p.Mix(c,0xe9b178,.51f*k));
            if(Chip(i,29)>27)p.Dot(x,h+fall*.44f,0x2a1320);
        }
        // The cut after laying her down gives the bard time to cover her legs.
        if(t>=44.6f){
            float lift=3*Pulse(t,50.1f,52.95f)+4*Rising(t);
            float top=124-lift+.23f*Sin(t*4.44f);
            quilt.Place(p,186,top,71,151-top);
        }
    }

    Actor Reclining(float hipX,float hipY,float sit,float curl=0){
        V hip=new V(hipX,hipY);
        float b=Sin(4.44f*t)*.64f;
        V neck=hip+Polar(191+83*sit,24)+new V(0,b);
        float tilt=-62+64*sit-4*curl;
        Actor a=new Actor{hip=hip,neck=neck,head=neck+Polar(tilt-90,7.8f),
            scale=1,face=1,wound=1,blink=1,drape=.94f,tilt=tilt};
        a.knee=hip+Polar(-8-27*curl,19);
        a.foot=a.knee+Polar(8+28*curl,19);
        a.farKnee=hip+Polar(-13-31*curl,19);
        a.farFoot=a.farKnee+Polar(10+27*curl,19);
        // Weight on the heels brings the soles down to the bedding. The
        // ankles hang freely again once he has lifted her clear of the pier.
        float rest=(1-Cue(t,35.6f,36.86f))+Cue(t,41.55f,42.52f);
        a.knee.y+=1.2f*rest; a.farKnee.y+=1.4f*rest;
        a.foot.y+=3.8f*rest; a.farFoot.y+=4*rest;
        a.hand=V.Lerp(neck+new V(23,4),hip+new V(-14,4),sit);
        a.farHand=V.Lerp(neck+new V(19,-4),hip+new V(19,-10),sit);
        return a;
    }
    // One rigid coordinate frame for the wrist, fist, handle and bowl.
    // The lip can be constrained to the mouth by moving the entire wrist.
    readonly struct ServingPose {
        public const float Size=.0285f, WristX=438, WristY=106;
        public readonly V axis,down,wrist,bottleHand;
        public readonly float drink,tilt;
        public V At(float x,float y)=>wrist+Size*(axis*(x-WristX)+down*(y-WristY));
        public V Lip=>At(16,187);
        public V Bowl=>At(119,187);

        public ServingPose(Actor patient,float s){
            float lift=Cue(s,44.61f,45.55f);
            float retire=Cue(s,48.55f,49.29f);
            drink=Cue(s,47.02f,47.96f)*(1-Cue(s,48.41f,49.14f));
            float sip=Cue(s,47.95f,48.27f)*(1-Cue(s,48.36f,48.65f));
            float rotate=Cue(s,45.81f,46.24f)*(1-Cue(s,46.76f,47.14f));
            tilt=123*rotate;
            float pitch=6*(1-lift)-2.4f*drink-9.4f*sip+8*retire+.52f*Sin(s*4.6f);
            axis=Polar(pitch,1);down=new V(-axis.y,axis.x);
            V lips=new HeadFrame(patient).At(192,166);
            V target=lips-Size*(axis*(16-WristX)+down*(187-WristY));
            V atRest=new V(182.5f-1.5f*(1-lift)+2*retire,
                114.7f+4.6f*(1-lift)+5.2f*retire-.18f*Sin(s*3));
            V ready=atRest-Size*(axis*(119-WristX)+down*(187-WristY));
            wrist=V.Lerp(ready,target,drink)-new V(0,2.4f*Sin(PI*drink));
            // Turn the flask in the other hand. Keep the spout above the
            // bowl for the pour, then return it behind the far side of the cot.
            float lower=Cue(s,47.04f,47.98f);
            V upright=new V(175.05f+3*(1-lift),105.7f+6.6f*(1-lift));
            V neck=Polar(tilt-90,7);
            V overBowl=atRest-new V(0,6.35f)-neck;
            V bottle=V.Lerp(upright,overBowl,rotate);
            bottle=ArcPoint(bottle,new V(188,108),new V(201,131),lower);
            bottleHand=bottle+FlaskGrip(tilt);
        }
    }

    static V FlaskGrip(float tilt){
        V d=Polar(tilt-90,1);
        return new V(2.7f,1.3f)-d*1.65f+new V(-3,1.7f)*(tilt/123);
    }

    void MedicineFlask(V hand,float angle){
        V bottle=hand-FlaskGrip(angle);
        V d=Polar(angle-90,1),n=new V(d.y,-d.x);
        V neck=bottle+7*d;
        // The fluid stays level inside the turning flask and falls as it empties.
        float level=-1.05f+1.94f*Cue(t,46.19f,46.91f)+.23f*Sin(t*17)*Sin(angle*Deg2Rad);
        p.Oval(hand.x,hand.y,2.4f,2.15f,0x271822);
        p.Oval(hand.x,hand.y,2.19f,1.88f,0x926759);
        p.Oval(bottle.x,bottle.y,4.14f,4.14f,0x170f18);
        p.Oval(bottle.x,bottle.y,3.8f,3.8f,0x735445);
        p.Oval(bottle.x,bottle.y,3.55f,3.56f,0x40252b);
        p.Oval(bottle.x+.44f,bottle.y-.73f,2.77f,2.61f,0x674039);
        for(int i=0;i<18;i++){
            float y=level+i*.24f;
            if(y>=3.33f)break;
            float dx=Sqrt(11.1f-y*y);
            int c=i==0?0xd99351:p.Mix(0x631e1e,0xd66a21,Clamp01(y*.29f));
            p.Rect(bottle.x-dx,bottle.y+y,dx*2,.24f,c);
        }
        p.Oval(bottle.x-.95f,bottle.y+2.18f,1.28f,.47f,0xffaf54);
        p.Oval(bottle.x-2,bottle.y-1.6f,.63f,.86f,0xffdea7);
        p.Oval(bottle.x-2.7f,bottle.y-.31f,.18f,.31f,0xbb9480);
        p.Oval(bottle.x+2.97f,bottle.y+.81f,.25f,.61f,0xefaf7d);
        p.Line(bottle+2.96f*d,neck,0x28141a,3.55f);
        p.Line(bottle+2.96f*d,neck,0x905837,2.8f);
        p.Line(bottle+2.71f*d,neck,0x642820,1.65f);
        p.Line(bottle+3*d+.82f*n,neck+.82f*n,0xf2bc73,.37f);
        p.Line(neck-1.69f*n,neck+1.69f*n,0x301924,1.38f);
        p.Line(neck-1.62f*n,neck+1.62f*n,0xc48557,.79f);
        p.Line(neck+.44f*n,neck+1.5f*n,0xffdda3,.48f);
        // A narrow brass binding around the foot of the neck.
        V ring=bottle+3.48f*d;
        p.Line(ring-1.48f*n,ring+1.48f*n,0x301921,.82f);
        p.Line(ring-1.39f*n,ring+1.39f*n,0xbb7d4b,.44f);
        p.Line(ring+.49f*n,ring+1.22f*n,0xffd989,.34f);
        // Fingertips wrap in front of the glass, the palm and sleeve stay behind.
        V grip=(hand-bottle).normalized,across=new V(-grip.y,grip.x);
        for(int i=-1;i<2;i++){
            V knuckle=bottle+grip*3.48f+across*(i*1.04f);
            V pad=knuckle-grip*(i==0?1.86f:1.42f)+across*.16f;
            p.Line(knuckle+grip*.5f,pad,0x211720,1.24f);
            p.Line(knuckle+grip*.26f,pad,0x966d63,.88f);
            p.Line(knuckle,pad,0xd4ab97,.45f);
        }
    }

    // Half a turn about the long axis of the forearm. The old palm and
    // exposed fingernails faced the lens. With the back of the hand visible
    // the thumb is under the stem, the curled fingers pass in front of it.
    // These are local coordinates on the 764-wide spoon drawing, not screen
    // pixels. Rolling the whole drawing would turn the medicine upside down.
    void OverhandGrip(ServingPose pose){
        V D(float x,float y)=>pose.At(x,y);
        void Stroke(float x,float y,float u,float v,int ink,float w){
            p.Line(D(x,y),D(u,v),ink,w*ServingPose.Size);
        }
        const int edge=0x241620,leather=0x50313d,light=0x84535a;
        // Tip of thumb under the handle on the far side.
        Stroke(365,116,290,151,edge,43);
        Stroke(356,121,290,151,0x95605a,32);
        Stroke(317,142,290,149,0xc38977,17);
        // Rigid continuation of the stem right through the closed fist.
        Stroke(248,135,488,39,edge,23);
        Stroke(246,135,486,39,0x976441,14);
        Stroke(247,131,488,35,0xe5b071,5);
        Stroke(251,138,488,42,0x553435,6);
        p.Poly(edge,D(425,44),D(485,13),D(507,23),D(512,46),D(482,64),D(432,72));
        p.Poly(0x916045,D(428,49),D(484,22),D(501,28),D(502,43),D(481,56),D(436,67));
        Stroke(452,49,492,31,0xecbd7a,6);Stroke(467,50,491,42,0x492631,6);
        // Fingerless, oxblood leather. The broad plane here is the back
        // of the glove. The lower edges wrap around the underside of the stem.
        p.Poly(edge,D(264,111),D(276,82),D(337,43),D(390,38),D(450,56),D(465,136),
            D(420,142),D(360,144),D(288,155));
        p.Poly(leather,D(272,112),D(282,85),D(342,49),D(387,46),D(447,63),
            D(454,124),D(412,134),D(320,139),D(277,138));
        p.Poly(0x68414a,D(275,103),D(338,52),D(378,44),D(416,60),D(350,85),D(315,113));
        Stroke(319,69,363,48,light,9);Stroke(365,48,401,53,0xab7668,5);
        Stroke(373,87,428,73,0x734552,8);Stroke(365,110,422,104,0x381e31,9);
        for(int i=3;i>=0;i--){
            float x=287+30*i,y=103-15*i+3*i*i;
            float depth=55+9*Sin(i*1.63f)-i*1.9f;
            float baseX=x+12-i*4;
            Stroke(x+8,y-7,x-4,y+24,edge,43);
            Stroke(x-4,y+24,baseX,y+depth,edge,36-i);
            Stroke(x-4,y+22,baseX,y+depth,0xa36e65,28-i);
            Stroke(x-3,y+22,baseX+2,y+depth-4,0xd19b83,18-i);
            Stroke(x-9,y+29,x-4,y+37,0xf2bd9d,6);
            Stroke(baseX+1,y+depth-9,baseX+4,y+depth-4,0x975e59,7);
            Stroke(x+9,y-7,x-4,y+15,i<2?0x734553:0x613b48,32);
            Stroke(x+2,y-9,x-7,y+6,0x95605e,11);
            Stroke(x-6,y-2,x+2,y-9,0xc18a7b,5);
            Stroke(x-14,y+16,x+4,y+25,0x49283a,6);
        }
        Stroke(425,57,446,133,edge,24);
        Stroke(424,56,444,131,0x885749,14);
        Stroke(421,54,439,126,0xc59268,4);
        Stroke(426,88,431,104,0xc09661,16);
        Stroke(426,90,429,98,0x493035,7);
    }

    void ServeDose(Actor bard,ServingPose dose){
        float size=ServingPose.Size/spoonDensity;
        spoon.Place(p,bard.hand,ServingPose.WristX*spoonDensity,ServingPose.WristY*spoonDensity,
            dose.axis*size,dose.down*size);
        OverhandGrip(dose);
        // Dark, empty metal before filling and after the sip. Only the
        // liquid changes level, never the outline or length of the spoon.
        float fill=Cue(t,46.38f,46.94f)*(1-Cue(t,48.04f,48.36f));
        V center=dose.Bowl;
        for(int i=-8;i<=8;i++){
            float v=i/8f;
            float width=2.28f*Sqrt(1-v*v);
            V c=center+dose.down*(.61f*v)-dose.axis*.04f;
            int empty=p.Mix(0x371e21,0x956138,.38f+.25f*v);
            int colour=p.Mix(empty,p.Mix(0x56141b,0xc34b1b,.5f+.45f*v),fill);
            p.Line(c-width*dose.axis,c+width*dose.axis,colour,.14f);
        }
        V glint=center-.89f*dose.axis-.28f*dose.down;
        p.Line(glint,glint+.83f*dose.axis,fill>.2f?0xffdda1:0xcca579,.21f);
        if(t<46.24f||t>46.92f)return;
        // Drops fall vertically from the rotating neck. The last drop can
        // land after the wrist has already started turning the flask upright.
        V spout=t<46.76f?bard.farHand-FlaskGrip(dose.tilt)+Polar(dose.tilt-90,7)
            :center-new V(0,6.35f);
        for(int i=0;i<19;i++){
            float age=(t-46.24f-i*.028f)/.159f;
            if(age<0||age>1)continue;
            V at=V.Lerp(spout,center,age*age);
            p.Oval(at.x,at.y,.21f,.31f+.3f*age,i%4==0?0xffefb5:0xffac37);
        }
        p.Glow(center.x,center.y,7,5,0xff9836,.19f*Pulse(t,46.31f,46.92f));
    }
    void Bandage(V wound,V hand,float fold){
        V d=(hand-wound).normalized,n=new V(-d.y,d.x);
        for(int i=0;i<=16;i++){
            float u=i/16f-.5f;
            int c=p.Mix(0x7d6258,0xffe6be,.53f-.7f*u+.13f*Sin(i*1.52f));
            if(i==0||i==14)c=0xeecf9e;
            if(i==16)c=0x5d4140;
            V a=wound+n*(4*u),b=hand+n*(3.25f*u);
            p.Line(a,b,c,.34f);
            if(i%3==0)p.Dot(a.x,a.y,0x794139);
        }
        p.Oval(hand.x,hand.y,2.44f,2.69f,0x352325);
        p.Oval(hand.x,hand.y,2.26f,2.49f,0x916d55);
        p.Oval(hand.x-.24f,hand.y-.32f,1.99f,2.08f,0xd5b18a);
        for(int j=0;j<20;j++){
            float a=660*fold+39*j;
            p.Line(hand+Polar(a,j*.09f),hand+Polar(a+39,(j+1)*.09f),j<11?0x694e40:0xae8568,.24f);
        }
    }
}
