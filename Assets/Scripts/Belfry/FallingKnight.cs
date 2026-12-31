using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class Belfry {
    // The local frame follows her spine. Direction and angular velocity come
    // from the fall rather than a sequence of rotated whole-body images.
    Actor Tumble(V hip,float roll,float s){
        V d=Polar(90+roll,1),n=new V(d.y,-d.x);
        var a=new Actor{hip=hip,face=1,scale=1,wound=1,blink=.7f+.3f*Sin(s*3),mouth=.44f,
            tilt=roll-11+Sin(5*s)*10,wind=-.99f};
        a.neck=hip-24*d;
        a.head=a.neck+Polar(a.tilt-90,7.8f);
        a.knee=hip+Polar(roll+31+21*Sin(3*s)+19*Cue(s,.18f,.96f),19);
        a.foot=a.knee+Polar(roll+94+28*Sin(3.2f*s)+14*Pulse(s,.16f,1.08f),19);
        a.farKnee=hip+Polar(roll+82+18*Sin(s*3.1f),18);
        a.farFoot=a.farKnee+Polar(roll+117+27*Sin(s*3.1f),19);
        a.hand=a.neck+n*(20+2*Sin(s*3))+d*(7-4*Cos(s*3));
        // The sword arm recoils. Only the sound arm reaches for a hold.
        GuardInjury(ref a,Cue(s,.1f,.84f),.8f*Sin(s*3));
        a.farHand=a.neck+Polar(roll-109+29*Sin(s*5)+29*Cue(s,.31f,1.46f),23);
        a.trail=.24f*Sin(3*s)-.5f*Cue(s,1.36f,3.5f);
        a.wind=-.99f+.51f*Cue(s,.55f,3.44f);
        a.soleRoll=-15*Sin(s*3.1f);a.farSoleRoll=12*Sin(s*3.1f);
        return a;
    }
    void Plunge(){
        if(t<22.79f){
            float q=t-19.13f;
            float y=133-39*q+62*q*q;
            float x=108-124*q+13*q*q;
            float chase=Cue(q,.22f,1.48f);
            float roll=-45-49*q+16*Sin(3.1f*q)+118*Cue(q,2.4f,3.8f);
            RoofSky(18.9f+q*7);
            p.Camera(x+38-33*chase,y-31+38*chase,1.28f+.47f*Pulse(q,.53f,2.4f));
            // The damaged run of stones shears away. Intact courses continue
            // under the gargoyle, including the full width of its hind feet.
            // The loose railing descends with its own course of stones.
            // It was still on screen when the camera cut to the fall.
            if(q<1.6f){
                for(int i=0;i<5;i++){
                    float drop=Max(0,q-i*.068f);
                    float right=128-49*i;
                    Railing(right-49,right,Deck+drop*drop*(79+5*i));
                }
            }
            Railing(128,498,Deck);
            Masonry(128,498,Deck,38,true);
            DamagedCoping(t);
            Gargoyle(t,BeastAt(t,default,0));
            for(int i=0;i<17;i++){
                float delay=Max(0,q-i*.024f);
                float sx=120-14*i+Sin(i*67)*delay*38;
                float sy=Deck+delay*delay*(61+i%5*7);
                V c=new V(sx,sy+4),u=Polar(delay*(i%2==0?83:-72),1),v=new V(-u.y,u.x);
                p.Poly(0x1c1c29,c-7*u-4*v,c+6*u-4*v,c+5*u+4*v,c-u+5*v,c-7*u+2*v);
                p.Line(c-6*u-4*v,c+5*u-4*v,0x6c7280);
                p.Line(c-5*u-v,c+2*u-v,0x41404e);
                for(int k=1;k<5;k++)p.Oval(sx-6*delay*k,sy-7*Sin(delay*5+k)+delay*k*8,1,.6f,0x4f4d5b);
            }
            for(int i=0;i<4;i++){
                float h=331+i*187;
                for(int j=0;j<7;j++)VaultPier(97-j*77,h+13);
                Masonry(-292,207,h,14,false);Railing(-292,207,h);
            }
            var falling=Tumble(new V(x,y),roll,q);
            ActorArt(falling,1);
            Scabbard(new SwordBelt(falling,t));
            ActorArt(falling,2);
            LooseSword(t-ReleaseTime);
            p.Camera();
            IronCable(391-84*q,-18+Repeat(-y*1.7f,12),24,.17f,1.55f);
            for(int i=0;i<74;i++){
                float a=Repeat(93*i+58*q,390);
                float b=Repeat(23*i-y*1.6f,258)-14;
                p.Line(a,b,a+2,b-6-4*q,i%5==0?0x90929e:0x505369);
            }
        }else if(t<24.15f)WaterImpact();
        else if(t<26.92f)DeepWater();
        else Landing();
    }
    // Continue the courses of the tower down through the pointed arches.
    void VaultPier(float x,float y){
        float z=2*p.scale,cx=x*z+2*p.tx,cy=y*z+2*p.ty;
        int a=Max(0,RoundToInt(cx-38.5f*z)),b=Min(768,RoundToInt(cx+38.5f*z));
        int bottom=Min(380,RoundToInt(cy+175*z));
        if(a>=b)return;
        for(int j=Max(42,RoundToInt(cy));j<bottom;j++){
            float v=Max(0,(j-cy)/z);
            float h=Clamp01((48-v)/47);
            float width=7+32*(1-Sqrt(1-h*h));
            if(v>44&&v<49||v>157&&v<163)width+=2;
            int row=Min(467,(int)(v*2.67f))*watchWall.width;
            for(int i=Max(a,FloorToInt(cx-width*z));i<Min(b,CeilToInt(cx+width*z));i++){
                float u=(i-cx)/z,dist=width-Abs(u);
                int sx=v<44?(int)(80+u*1.98f):(int)(26+u*2.58f);
                int c=watchWall.ink[row+Clamp(sx,0,160)];
                if(dist<.9f)c=p.Mix(c,0x848191,u<0?.39f:.13f);
                else if(dist<2||dist>4&&dist<5)c=p.Mix(c,0x100f16,.58f);
                p.ink[j*768+i]=c;
            }
        }
    }

    // Stagger the jets from each edge of the impact. A sheet breaks up into
    // individual droplets that slow at their crest and fall back under gravity.
    void Spray(float x,float age,float size){
        if(age<0||age>.95f)return;
        float z=p.scale*2;
        for(int i=0;i<60;i++){
            int side=(i%2)*2-1;
            float seed=Chip(i,2)/31f;
            float start=.004f*Chip(i,7);
            float drift=side*(15+102*seed);
            float lift=116+3.46f*Chip(i,13)-52*seed;
            for(int j=0;j<28;j++){
                float dt=age-start-j*.0088f;
                if(dt<=0)break;
                float speed=lift*(1-j*.018f);
                float rise=dt*(speed-282*dt);
                if(rise<0)continue;
                float a=Chip(i,j)*.034f;
                float u=x+size*(side*(5+12*seed)+drift*dt+3*(a-.5f));
                float v=156-size*rise+.08f*Chip(i,41);
                int sx=RoundToInt(u*z+p.tx*2),sy=RoundToInt(v*z+p.ty*2);
                if((uint)sx>=765||(uint)sy>=377)continue;
                int index=sy*768+sx;
                int c=j<4||a>.93f?0xc1c7ce:a>.5f?0x7d8b99:0x435064;
                float weight=(.62f+.29f*a)*(1-.5f*age);
                p.ink[index]=p.Mix(p.ink[index],c,weight);
                if(j>2){
                    p.ink[index+768]=p.Mix(p.ink[index+768],c,weight*.8f);
                    p.ink[index+1]=p.Mix(p.ink[index+1],c,weight*.64f);
                }
            }
        }
        p.Glow(x,154,49*size,9*size,0xacc4d5,.22f*Pulse(age,0,.81f));
        for(int i=0;i<164;i++){
            float a=age-.005f*Chip(i,0);
            if(a<=0)continue;
            float reach=(i%2*2-1)*(3+Chip(i,7)*1.6f)*size;
            float wave=156+Chip(i,10)*.13f-.9f*Sin(12*a+i);
            float u=x+reach*Sqrt(1.8f*a);
            p.Line(u,wave,u+.1f*(i%13),wave,p.Mix(0xa6b2be,0x252635,a),.27f);
        }
    }
    void WaterImpact(){
        float q=t-Splash;
        Aqueduct(-13+6*q);
        p.Camera(205,113,1.06f+.14f*Cue(q,0,.86f));
        Masonry(-33,112,139,36,true);
        Masonry(111,145,149,28,true);
        ActorArt(Tumble(new V(217-35*q,147+284*q+67*q*q),-73+44*q,4+q));
        SwordAt(new V(289,125+245*q),33+SwordSpin*q);
        Canal(156,-30);
        Rings(217,156,q);Rings(286,156,q-.12f,39);
        Spray(218,q,1);
        Spray(289,q-.09f,.39f);
        p.Camera();Weather(.27f);
        p.Veil(0x0d1521,Cue(q,.58f,.91f)*.8f);
    }
    // Moving refraction at the surface casts a continuous fan of soft light
    // through the sediment. The same wave crests scatter the skylight above.
    readonly float[] currents=new float[1088];
    void DeepWater(){
        float q=t-24.15f,d=Cue(q,.1f,2.86f);
        for(int i=0;i<currents.Length;i++){
            float drift=Sin(.046f*i+t*3)+.52f*Cos(.118f*i-1.6f*t);
            float wave=.54f+.14f*Sin(.147f*i+drift+q*3.4f)+.23f*Sin(.049f*i+drift*.51f-q*2.6f)
                +.18f*Cos(.017f*i+drift*.64f+q*.96f);
            currents[i]=wave*wave;
        }
        for(int j=42;j<380;j++){
            float depth=(j-42)/338f;
            float fall=(1-depth)*(1-depth);
            int baseColor=p.Mix(0x0b111c,0x263346,fall);
            int near=RoundToInt(11*Sin(j*.38f+t*3.7f)+6*Cos(j*.77f-t*5));
            int shift=RoundToInt(j*.48f+16*Sin(j*.012f+t*.71f));
            int row=(433+j%8)*sewerArch.width;
            for(int i=0;i<768;i++){
                int k=i+shift;
                float light=currents[k]*.57f+currents[k+12]*.43f;
                int color=p.Mix(baseColor,0x829eaa,(.26f*light+.037f)*fall);
                if(j<90){
                    float ripple=currents[i+43+near];
                    float edge=51+13*currents[i+18];
                    float opacity=Clamp01((edge+12-j)/20);
                    int reflection=sewerArch.ink[row+109+i+near];
                    color=p.Mix(color,p.Mix(reflection,0xaac6ce,ripple*.74f),opacity);
                }
                p.ink[j*768+i]=color;
            }
        }
        p.Glow(168,4,284,190,0x455662,.38f);
        for(int i=0;i<316;i++){
            float x=Repeat(79*i+7*q+4*Sin(q*2+i),384);
            float y=Repeat(13*i+q*(i%13-8),190);
            int c=p.Mix(0x2a3641,0x718496,.43f+.41f*Sin(i+q));
            p.Dot(x,y,c);
        }
        float h=98+39*Sin(q*1.39f);
        var a=Tumble(new V(209,h),-46+19*Sin(q*2.35f),5.13f+.4f*q);
        // One stroke, then a kick. She can no longer reach with the sword arm.
        a.farHand=ArcPoint(a.farHand,a.neck+new V(25,2),a.neck+new V(9,-20),d);
        float stroke=Pulse(q,1.18f,2.52f);
        a.knee+=new V(-6,6)*stroke;a.foot+=new V(-2,11)*Pulse(q,1.49f,2.72f);
        a.tilt+=22*d;a.blink=1-Cue(q,.7f,1.44f);
        p.Camera(203,105-9*d,1.44f+.3f*d);
        ActorArt(a);
        p.Veil(0x132632,.28f);
        for(int i=0;i<84;i++){
            float s=Repeat(i*.239f+q*(.56f+.21f*(i%3)),1);
            float x=154+i*59%83+5*Sin(7*s+i),y=158-125*s;
            float r=.18f+(i%7)*.158f;
            float aspect=.76f+.11f*Sin(17*s+i);
            // A glint on the crown and a broken rim leave the centre clear.
            for(int j=0;j<12;j++){
                if(j==1||j==5||j==6)continue;
                float angle=j*.524f;
                p.Dot(x+Cos(angle)*r,y+Sin(angle)*r*aspect,j==8?0xbcced3:j>6?0x718a93:0x364554);
            }
            p.Dot(x-.48f*r,y-.58f*r,0x9baeb8);
        }
    }
    Actor Swimmer(float q){
        float rise=Cue(q,0,1.08f),reach=Cue(q,.92f,1.86f),sink=Cue(q,2.24f,3.8f);
        float heave=Pulse(q,1.86f,2.66f)+.32f*Pulse(q,3.21f,3.83f);
        float x=262-25*rise-15*reach-5*heave;
        float y=192-33*rise+3*sink+1.6f*Sin(q*4.9f)-2.5f*heave;
        var a=Tumble(new V(x,y),-72+42*rise-18*reach+7*heave,5.6f+q*.58f);
        a.face=-1;
        a.head=a.neck+Polar(-116-9*sink+11*heave,8);
        // Only the undamaged arm hooks over the coping. Keep that hand on
        // the same stone even as the weight of the wet armour pulls her down.
        a.farHand=ArcPoint(a.neck+new V(-6,-19),new V(191,120),StoneGrip,reach);
        HookOverLip(ref a,Cue(q,1.42f,1.92f));
        a.tilt=-7+7*Sin(q*2)-18*sink+14*heave;
        a.wind=-.22f;a.drape=.47f+.41f*sink;
        a.blink=Max(.77f*sink,Pulse(q,1.14f,1.31f)+Pulse(q,2.22f,2.53f));
        a.mouth=.52f*Pulse(q,.64f,1.62f)+.63f*heave;
        a.trail=.11f*Sin(q*3.1f);
        GuardInjury(ref a,1,.4f*heave);
        if(q>3.64f)a=Between(a,HaulPose(26.92f+q),Cue(q,3.64f,4.68f));
        return a;
    }

    Actor AtLedge(float q,Actor swimmer){
        var b=WalkAt(25+q*98,143,(q-.13f)/.29f,28.42f,true,true);
        b.farHand=b.neck+new V(17,9+3*Cos(q*13));
        b.hand=b.neck+new V(-15*Cos(10.83f*q),17+3*Cos(q*13));
        if(q<1.01f)return b;
        var pose=Between(b,KneelingBard(30+q,swimmer),Cue(q,1.01f,1.36f));
        pose.blink=Pulse(q,1.48f,1.63f);
        return pose;
    }
    void Landing(){
        float q=t-26.92f;
        float turn=Cue(t,29.61f,31.28f);
        Aqueduct(-5-28*turn);
        p.Camera(228-51*turn,144-21*turn,2.31f-.78f*turn);
        Shore();
        var swimmer=Swimmer(q);
        // Shoulder and jaw occlude the supporting arm behind them.
        // Its hand rests above the coping, clear of the folded sword arm.
        ActorArt(swimmer);
        if(t>=30){
            var b=AtLedge(t-30,swimmer);
            LanternAt(t<31.62f?b.farHand:LanternRest,-18*Sin(10*t)*(1-Cue(t,31.2f,31.62f)),.82f);
            ActorArt(b);
        }
        Canal(155,191);
        BankRipples(q);
        Burst(new V(213,155),q-.63f,0xabc4ce,71,35,true);
        Burst(new V(189,144),q-1.81f,0xadcad4,38,21,true);
        p.Camera();Weather(.24f*(1-Cue(q,4.59f,5.08f)));
    }
    void BankRipples(float q){
        Rings(228,155,q,56,203);Rings(209,155,q-1.21f,50,203);Rings(208,155,q-3.39f,43,203);
    }
    void Shore(){
        Masonry(-74,191,143,98,true);
        Masonry(191,203,152,42,true);
    }
}
