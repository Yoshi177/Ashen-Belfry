using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

// The camera and the actors work in the same coordinates. A standing figure is
// 76 dots tall at unit scale. Knots on the scarf, along the spine and at the
// wrists remain attached to their bones when the actor turns or falls.
public partial class Belfry {
    struct Actor {
        public bool bard;
        public V hip,neck,head,hand,farHand,knee,farKnee,foot,farFoot;
        public V elbow,farElbow;
        public float soleRoll,farSoleRoll,twist,trail,stride,open,kneeDepth,farKneeDepth;
        public float face,scale,wind,blink,mouth,tilt,wound,bandage,smile,drape;
    }

    static V LimbSide(V y,float face)=>new V(y.y,-y.x)*face;
    static V CastVertical(Actor a)=>(a.hip-a.neck).normalized;
    static V Shoulder(Actor a,bool far=false){
        V d=CastVertical(a);
        V root=a.neck+(d*4.85f+LimbSide(d,a.face)*(far?2.65f-.62f*a.twist:-2.2f+.62f*a.twist))*a.scale;
        V reach=(far?a.farHand:a.hand)-root;
        return root+reach.normalized*(1.1f*(1-a.stride)*Cue(reach.magnitude,22.5f,31));
    }
    static V WoundPoint(Actor knight)=>V.Lerp(Shoulder(knight),Elbow(knight),.25f);

    // The injured upper arm stays adducted. Express the fold in the
    // chest frame, so the wrist follows a roll instead of swinging free.
    static void GuardInjury(ref Actor a,float amount=1,float slack=0){
        if(amount<=0)return;
        V d=CastVertical(a),f=LimbSide(d,a.face);
        V elbow=a.neck+d*16.8f+f*(.65f-slack*.35f);
        V hand=a.neck+d*(6.4f+slack)+f*7.7f;
        a.elbow=V.Lerp(Elbow(a),elbow,amount);
        a.hand=V.Lerp(a.hand,hand,amount);
    }
    static V Elbow(Actor a,bool far=false){
        V explicitPoint=far?a.farElbow:a.elbow;
        if(explicitPoint!=V.zero)return explicitPoint;
        V start=Shoulder(a,far),end=far?a.farHand:a.hand;
        V arm=end-start;
        float half=arm.magnitude*.5f;
        V pole=-LimbSide(half>.1f?arm.normalized:CastVertical(a),a.face);
        float radius=14.1f*a.scale;
        float bend=Flex(radius,half);
        // In forward guard both elbows stay below the grip. The trailing
        // elbow tucks beside the ribs, the other follows the lead hand.
        float plane=Lerp(1,far?.788f:.97f,a.open);
        return V.Lerp(start,end,.51f)+pole*(bend*plane);
    }


    sealed class Wardrobe {
        public readonly Pattern bust,torso,sleeve,cuff,glove,hip,leg,boot,shoe,cape,lining,hair,blade,eye,skirt;
        public Wardrobe(bool minstrel,Color32[] rescue){
            Pattern R(params int[] cuts)=>new Pattern(rescue,1254,cuts);
            if(!minstrel){
                var knight=Resources.Load<Texture2D>("Knight").GetPixels32();
                Pattern K(params int[] cuts)=>new Pattern(knight,1402,cuts);
                bust=K(128,99,141,74,177,49,221,47,251,56,279,80,290,122,278,155,260,161,
                    264,181,279,190,294,212,303,265,313,297,282,268,260,258,237,251,200,249,
                    198,234,217,199,208,182,195,181,187,178,180,167,158,179,154,166,135,171,126,133);
                hair=K(261,149,285,156,324,188,317,217,347,247,334,303,320,314,296,216,287,194,249,177);
                eye=K(424,34,682,34,682,249,653,242,610,231,565,218,538,257,493,263,424,239);
                torso=R(330,288,342,267,356,258,379,265,405,259,417,266,417,301,396,308,355,296,340,297);
                hip=K(151,408,192,380,252,369,270,407,281,438,283,470,242,460,225,440,209,509,166,553,151,511);
                leg=R(395,264,431,262,469,269,488,277,512,291,543,297,555,295,556,321,
                    484,321,451,316,413,306,395,300);
                shoe=R(542,297,553,296,566,287,578,272,584,269,589,273,582,297,574,309,574,322,542,320);
                sleeve=R(324,309,327,300,330,293,336,289,344,292,358,296,367,300,
                    377,301,388,306,400,309,407,309,409,321,384,321,363,321,348,321,327,315);
                cuff=K(170,329,182,318,195,316,210,324,218,336,216,351,207,362,
                    201,366,185,366,174,360,168,349);
                glove=K(111,194,118,181,147,168,164,177,168,193,157,211,149,221,135,217,119,221,109,212);

                cape=K(1240,166,1267,132,1297,135,1327,128,1340,161,1349,273,1333,270,1308,266,1289,281,1270,263,1241,278);
                lining=K(289,271,315,279,358,433,350,435,394,643,382,645,351,593,336,583,311,607,300,594);
                blade=K(72,302,105,294,118,274,131,278,132,239,142,239,144,277,162,273,171,292,
                    188,293,187,300,163,305,154,319,140,323,141,342,153,338,148,355,146,412,
                    143,786,137,798,130,787,127,418,126,356,118,340,132,344,131,323,109,312,100,306,71,311);
            }else{
                var bard=Resources.Load<Texture2D>("Bard").GetPixels32();
                Pattern B(params int[] cuts)=>new Pattern(bard,1448,cuts);
                bust=B(106,166,125,149,154,135,181,124,201,100,217,77,248,39,260,39,268,67,
                    286,109,330,129,357,151,362,161,337,181,308,197,288,201,274,205,272,210,
                    283,214,287,230,301,247,290,263,267,269,217,249,196,254,175,275,181,252,
                    195,232,192,218,206,214,231,211,217,208,209,201,203,211,189,218,173,212,148,201,114,184);
                hair=B(197,105,182,99,157,104,144,113,153,95,170,84,143,80,125,87,133,78,
                    105,90,116,76,151,60,182,69,166,55,142,46,116,55,123,46,145,38,172,46,193,58,200,76);

                torso=B(853,153,877,133,906,132,918,150,925,218,902,206,859,255,863,221,875,179);
                cape=B(1285,161,1326,125,1367,154,1373,283,1346,276,1324,289,1288,270);
                lining=B(905,153,928,180,933,230,918,244,912,235,906,212);
                sleeve=R(746,809,750,789,752,758,757,744,769,736,781,738,795,749,810,764,
                    818,770,839,783,846,789,843,803,815,795,802,791,799,795,785,784,766,791);
                cuff=R(806,773,816,771,835,781,846,787,842,803,816,793,801,783);
                glove=B(249,366,266,365,278,377,282,385,275,399,267,402,245,392);
                leg=B(199,624,225,603,253,583,260,647,250,667,235,682,194,680,176,655,180,599);
                boot=B(244,676,276,678,274,722,281,739,279,753,244,756,240,749);
                shoe=B(242,740,279,737,279,753,309,768,316,783,245,783,240,749);
                hip=B(228,474,283,451,316,434,363,590,331,564,310,536,271,553,267,575,201,622);
                skirt=B(22,355,57,313,129,288,189,238,201,248,167,295,91,328,63,375,69,440,89,473,53,530,61,479,30,462,17,413);
            }
        }
    }
    Wardrobe knightRig, bardRig;
    void PrepareCostumes(){
        var rescue=Resources.Load<Texture2D>("Rescue").GetPixels32();
        knightRig=new Wardrobe(false,rescue);
        bardRig=new Wardrobe(true,rescue);
    }

    void ActorArt(Actor a,int layer=0,float flaskAngle=-1){
        if(layer!=2){
            CastMantle(a);
            CastLeg(a,true);
            ReachArm(a,true,flaskAngle<0);
            if(flaskAngle>=0)MedicineFlask(a.farHand,flaskAngle);
            CastLeg(a,false);
            Doublet(a);
            if(!a.bard&&t>=26.92f&&t<TurnOver)BackStrap(a);
            CastPortrait(a);
        }
        if(layer!=1)ReachArm(a,false);
    }

    void CastMantle(Actor a){
        V d=CastVertical(a),f=LimbSide(d,a.face);
        V clasp=a.neck-(4-3*a.drape)*f+2*d;
        float breeze=Abs(a.wind);
        float lie=SmoothStep(0,1,InverseLerp(.6f,.99f,Abs(d.x)));
        V gravity=V.Lerp(V.up,d,lie*(1-a.drape));
        V trail=V.Lerp(gravity-f*(.39f-.43f*a.drape),new V(a.wind,.14f),breeze);
        // Wet wool lies behind the shoulder, then folds against the cot.
        // In the canal the current draws the hem towards her heels.
        if(!a.bard&&t>=26.92f){
            V wet=new V(.92f-1.1f*Cue(t,62,64),.27f+.31f*Cue(t,33.72f,34.28f)+.91f*Cue(t,62,64));
            trail=V.Lerp(trail,wet,Cue(a.drape,.24f,.72f));
        }
        // Travel follows a continuous phase. Multiplying absolute time by
        // a changing gust speed made the hem jump when the runner braked.
        float phase=t*(a.bard?4.7f:5.8f)+.53f*Sin(t*2.7f);
        trail.y+=a.trail;
        float length=(a.bard?35:51)*(1-.57f*a.drape);
        V fall=trail.normalized*length;
        V width=LimbSide(trail.normalized,a.face);
        float billow=(.61f+2.8f*breeze)*(1-.82f*a.drape);
        if(!a.bard){
            knightRig.cape.Place(p,clasp,1298,146,width*.185f,fall/129,.72f,billow,phase);
            knightRig.lining.Place(p,clasp-2*f,305,282,-width*.145f,fall/342,.9f,billow,phase+.27f);
        }else{
            bardRig.cape.Place(p,clasp,1326,144,width*.178f,fall/141,.82f,billow,phase+.4f);
            V ribbon=V.Lerp(trail,new V(-a.face,.32f),.14f).normalized;
            bardRig.skirt.Place(p,clasp,179,255,width*.071f,ribbon*.161f,.96f,4.2f,phase);
            bardRig.skirt.Place(p,clasp-3*d,179,255,width*.058f,ribbon*.122f,.85f,4,phase+2);
        }
    }

    void CastLeg(Actor a,bool far){
        // While she rolls onto her back the feet keep their direction.
        float legFace=!a.bard&&t>=26.92f&&t<34.27f?1:a.face;
        V knee=far?a.farKnee:a.knee;
        V foot=far?a.farFoot:a.foot;
        V down=(foot-knee).normalized;
        // The ankle is a separate hinge. Keep the sole flat in the
        // contact phase and let it follow the shin as the foot lifts.
        float ground=t<19.13f?Deck:t>=30&&t<40.08f?143:t>=Departure?162:t>=ThresholdShot?171:170;
        bool planted=t<19.13f||a.bard||t>=ThresholdShot;
        float contact=planted?Cue(foot.y,ground-7,ground):0;
        // A swinging boot pitches less than the shin. Leaving the ground
        // does not turn a loaded ankle through the full bend of the knee.
        float pitch=DeltaAngle(90,Atan2(down.y,down.x)*Rad2Deg);
        if(planted)pitch=Clamp(pitch,-30,37)*(1-contact);
        V heel=Polar(90+pitch,1);
        float pivot=far?a.farSoleRoll:a.soleRoll;
        if(Abs(pivot)>.01f)heel=Polar(Atan2(heel.y,heel.x)*Rad2Deg+pivot,1);
        V ankle=foot-heel*5.1f;
        // In the running pose the sole rolls on the stone independently
        // of shin angle. Neutralise the tilt baked into the original boot.
        if(a.stride>0){
            ankle=V.Lerp(ankle,RunningAnkle(foot,pivot),a.stride);
            heel=Polar(90+pivot+Lerp(pitch,-11.2f,a.stride),1);
        }
        V shin=LimbSide(heel,legFace);
        V body=CastVertical(a);
        float light=far?.6f:.98f;
        V start=a.hip+LimbSide(body,legFace)*((far?1.35f:-1.35f)*(1-a.stride));
        knee+=.45f*(start-a.hip);
        start+=GuardHip(a)*(far?1:-1);
        p.Line(ankle,V.Lerp(foot-heel*1.6f,ankle+heel*3.5f,a.stride),0x1c151c,4.7f);
        p.Line(start,knee,0x151219,7);
        p.Line(knee,ankle,0x17141c,5.2f);
        p.Oval(knee.x,knee.y,4.4f,4,0x19151c);
        if(!a.bard){
            knightRig.leg.Limb(p,start,knee,ankle,new V(409,284),new V(474,297),new V(549,309),
                .205f*legFace,35,light);
            // The forward foot points at the target, the rear one turns
            // slightly out while keeping its heel on the same stone.
            float toeAxis=far?1:1-.19f*a.open;
            knightRig.shoe.Place(p,ankle,549,308,heel*.188f,-shin*(.174f*toeAxis),light);
        }else{
            bardRig.leg.Link(p,start,knee,222,595,218,668,-.182f*legFace,light);
            bardRig.boot.Link(p,knee,ankle+heel*.85f,261,678,260,748,.174f*legFace,light);
            bardRig.shoe.Place(p,ankle,260,747,shin*.159f,heel*.145f,light);
        }
    }

    void Doublet(Actor a){
        V d=CastVertical(a),f=LimbSide(d,a.face);
        V neck=a.neck;
        p.Line(neck+4*d,a.hip,0x17151e,12);
        p.Line(neck+2*d,a.hip,0x332732,9);
        V chest=neck+d*4.5f;
        p.Line(neck,chest+4*d,0x362630,9);
        p.Line(chest-3.4f*f,chest+3.4f*f,0x2d2332,8.2f);
        if(a.bard){
            bardRig.torso.Place(p,neck,890,136,-f*.237f,d*.288f);
            bardRig.hip.Place(p,a.hip,274,492,-f*.168f,d*.15f,.94f,.76f,t*5);
        }else{
            knightRig.torso.Place(p,neck,340,280,d*.356f,-f*(.375f+.03f*a.open));
            // The loose tabard lags the forward thigh. Its top stays
            // under the belt, which follows the rigid breastplate.
            V cloth=d;
            if(a.stride>0){
                float sweep=Clamp((a.knee.x-a.hip.x)/16,-1,1);
                cloth=(d-f*(.23f-.17f*sweep)*a.stride).normalized;
            }
            knightRig.hip.Place(p,a.hip,217,402,-f*(.15f+.009f*a.open),cloth*.137f,.97f,.57f+.26f*a.stride,4*t);
            p.Line(a.hip-6*f-1.6f*d,a.hip+6*f-d*3,0x1d141b,1.7f);
            p.Line(a.hip-6*f-2*d,a.hip+6*f-d*3.4f,0x633333,.78f);
            p.Line(a.hip+4*f-2.2f*d,a.hip+3.5f*f-d*3.9f,0xb38b60,.45f);
        }
    }

    // The wrist stays on the forearm. The knuckles wrap the common
    // sword axis, with the index finger nearest the guard on each fist.
    void GuardGlove(Actor a,bool far,float angle){
        V palm=far?a.farHand:a.hand;
        V fore=(palm-Elbow(a,far)).normalized;
        V axis=Polar(angle,1),side=LimbSide(axis,1);
        V At(float x,float y)=>palm+x*axis+y*side;
        V wrist=palm-fore*2.15f;
        p.Line(wrist,palm,0x211821,4);
        knightRig.glove.Place(p,palm,138,197,LimbSide(fore,1)*.093f,
            -fore*.102f,far?.78f:1);
        for(int i=0;i<3;i++){
            float knuckle=1.36f-i*1.25f;
            V ridge=At(knuckle,.85f);
            p.Line(At(knuckle,-.72f),ridge,far?0x695760:0xa29490,.82f);
            p.Line(ridge,At(knuckle-.3f,1.52f),far?0x988278:0xd9c8b7,.53f);
        }
        p.Line(At(1.82f,.47f),At(1.44f,-1.37f),far?0x44333b:0x684d4b,.78f);
    }

    void ReachArm(Actor a,bool far,bool showGlove=true){
        V root=Shoulder(a,far),joint=Elbow(a,far),tip=far?a.farHand:a.hand;
        V upper=(joint-root).normalized,fore=(tip-joint).normalized;
        V side=LimbSide(upper,a.face),knuckle=LimbSide(fore,a.face);
        float light=far?.63f+.11f*a.open:1;
        p.Line(root,joint,0x1c151d,6-.6f*a.open);
        p.Line(joint,tip,0x1b141d,4);
        p.Oval(root.x,root.y,3.55f,3.55f,0x2a1e27);
        p.Oval(joint.x,joint.y,2.85f-.39f*a.open,2.85f-.46f*a.open,0x30222b);
        p.Line(tip-fore*2.7f,tip+.9f*fore,0x332732,4.6f);
        if(a.bard){
            bardRig.sleeve.Limb(p,root,joint,tip,new V(768,749),new V(808,781),new V(843,795),
                .221f*a.face,62,light);
            if(showGlove)bardRig.glove.Place(p,tip,255,381,fore*.158f,-knuckle*.153f,light);
            return;
        }
        knightRig.sleeve.Limb(p,root,joint,tip,new V(337,303),new V(370,310),new V(404,315),
            (.266f-.028f*a.open)*a.face,22,light);
        knightRig.glove.Place(p,tip,138,197,knuckle*.097f,-fore*.107f,light);
        // The metal couter covers the outer bend. It rotates on the
        // angle bisector, so the two vambrace rims never open at the elbow.
        V bridge=(upper+fore).normalized;
        if(bridge.sqrMagnitude>.25f){
            V edge=LimbSide(bridge,a.face);
            knightRig.cuff.Place(p,joint,191,341,-edge*(.095f-.006f*a.open),
                bridge*(.096f-.041f*a.open),light);
            if(a.open>.38f){
                // Overlapping steel lames run across the sleeve. The leather
                // inner joint remains visible between the two rims.
                V outer=joint+fore*2.28f,inner=tip-fore*3.1f;
                float rim=2.06f*Cue(a.open,.38f,.94f);
                p.Line(outer-knuckle*rim,outer+knuckle*rim,0x251e27,1.04f);
                p.Line(outer-knuckle*rim-.27f*fore,outer+.34f*knuckle-.27f*fore,
                    far?0x766875:0xb4a8a4,.41f);
                p.Line(inner-knuckle*rim,inner+knuckle*rim,0x2a2029,.84f);
                p.Line(inner-knuckle*rim-.49f*fore,inner-.56f*fore,
                    far?0x857279:0xc2b1ad,.42f);
            }
        }
        if(far)return;
        if(a.wound>=.18f){
            V injury=WoundPoint(a);
            V At(float x,float y)=>injury+side*x+upper*y;
            // The tear follows the plate seam. A dark patch spreads onto
            // the linen, then the brighter edges vanish under overlapping wraps.
            for(int i=0;i<36;i++){
                float u=i/35f, v=u*2-1;
                float x=v*3.25f, y=v+.31f*Sin(11*u);
                float r=.12f+.47f*(1-v*v)+.2f*Sin(i*13);
                p.Line(At(x,y-r*.94f),At(x,y+r),0x401823,.29f);
                p.Line(At(x,y-r*.57f),At(x,y+r*.48f),i%4==0?0x853032:0x751d25,.25f);
                if(i%7==3)p.Line(At(x,y+r),At(x+.3f,y+r+(1-v*v)*1.76f),0x531926,.28f);
            }
            if(a.bandage>0)LinenWrap(injury,upper,side,a.bandage);
        }
    }

    // Sample complete pixel rows in arm space. Overlapping narrow lines
    // used to leave a moving grid of pinholes in the cloth on close-ups.
    void LinenWrap(V injury,V upper,V side,float progress){
        float unit=2*p.scale;
        V center=injury*unit+new V(2*p.tx-.5f,2*p.ty-.5f);
        int radius=CeilToInt(6.6f*unit);
        int left=Max(0,(int)center.x-radius),right=Min(Pix.W,(int)center.x+radius);
        int top=Max(42,(int)center.y-radius),bottom=Min(380,(int)center.y+radius);
        for(int j=top;j<bottom;j++)for(int i=left;i<right;i++){
            V delta=(new V(i,j)-center)/unit;
            float x=V.Dot(delta,side),y=V.Dot(delta,upper);
            float v=x/3.89f;
            if(Abs(v)>1)continue;
            for(int n=4;n>=0;n--){
                if(progress*5-n<.5f+.5f*v)continue;
                float h=y-(2.7f-1.21f*n+.44f*(1-v*v)+v*(n%2==0?-.49f:.34f));
                if(h< -1.24f||h>.92f)continue;
                float weave=.018f*(Chip(FloorToInt(x*3),FloorToInt(y*3))%5-2);
                float tone=.78f-.61f*v*v-.22f*v+weave-.081f*h;
                if(h>.57f)tone-=.27f;
                if(h<-.81f)tone+=.14f;
                int color=p.Mix(0x483337,0xe8cdb2,tone);
                p.ink[j*Pix.W+i]=color;
                break;
            }
        }
    }
}
