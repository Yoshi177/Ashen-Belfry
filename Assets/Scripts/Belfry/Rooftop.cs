using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class Belfry {
    // The coping, iron tracery and brocade are cut from the same sheets as
    // the playable district. Keep only the small visible strips during playback.
    sealed class FilmProp {
        readonly int w,h;
        readonly int[] texels;
        public FilmProp(Texture2D src,int x,int y,int width,int height,System.Func<Color32,int,int,int> paint){
            w=width;h=height;
            texels=new int[w*h];
            Color32[] pixels;
            if(src.isReadable){
                var block=src.GetPixels(x,src.height-y-h,w,h);
                pixels=new Color32[block.Length];
                for(int i=0;i<block.Length;i++)pixels[i]=block[i];
            }else{
                var old=RenderTexture.active;
                var tmp=RenderTexture.GetTemporary(src.width,src.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                var strip=new Texture2D(w,h,TextureFormat.RGBA32,false);
                try{
                    Graphics.Blit(src,tmp);
                    RenderTexture.active=tmp;
                    strip.ReadPixels(new Rect(x,src.height-y-h,w,h),0,0,false);
                    pixels=strip.GetPixels32();
                }finally{
                    RenderTexture.active=old;
                    RenderTexture.ReleaseTemporary(tmp);
                    UnityEngine.Object.Destroy(strip);
                }
            }
            for(int j=0;j<h;j++)for(int i=0;i<w;i++){
                var c=pixels[(h-1-j)*w+i];
                if(c.a>=96)texels[j*w+i]=paint(c,x+i,y+j);
            }
        }
        // Repeat in world space so the seams stay on the same stones when
        // the camera crosses the heroine or changes focal length.
        public void Place(Pix p,float l,float top,float width,float height,float tile=0,float clip=999){
            float z=p.scale*2;
            float x0=l*z+p.tx*2,y0=top*z+p.ty*2;
            int a=Max(0,RoundToInt(x0)),b=Min(Pix.W,RoundToInt(x0+width*z));
            int u=Max(0,RoundToInt(y0)),v=Min(Pix.H,RoundToInt(y0+Min(height,clip)*z));
            if(a>=b||u>=v)return;
            float step=w/((tile>0?tile:width)*z),dy=h/(height*z);
            float start=(a+.5f-x0)*step+(tile>0?Repeat(l,tile)*w/tile:0);
            start=Repeat(start,w);
            for(int y=u;y<v;y++){
                int source=Min(h-1,(int)((y+.5f-y0)*dy))*w,dest=y*Pix.W;
                float sx=start;
                for(int x=a;x<b;x++){
                    if(sx>=w)sx-=w;
                    int col=texels[source+(int)sx];
                    if(col!=0)p.ink[dest+x]=col;
                    sx+=step;
                }
            }
        }
    }
    FilmProp parapet,ironwork,quilt,bolster,bedrail,finial;
    Pattern spoon;
    float spoonDensity;
    void ClearFilmProps(){parapet=ironwork=quilt=bolster=bedrail=finial=null;spoon=null;}
    void PrepareFilmProps(){
        var gates=Resources.Load<Texture2D>("Gates");
        var rescue=Resources.Load<Texture2D>("Rescue");
        // Steel blue on exposed planes. The sheltered stone retains its moss.
        parapet=new FilmProp(Resources.Load<Texture2D>("Street"),0,726,1672,215,(c,x,y)=>{
            int value=(c.r*3+c.g*5+c.b*2)/10;
            int moss=Max(0,c.g-c.b);
            int blue=y<730?9:4;
            int red=value*85/100;
            return (red<<16)|((red+value/14+moss/4)<<8)|Min(255,red+blue+value/6);
        });
        ironwork=new FilmProp(gates,89,909,288,261,(c,x,y)=>{
            int light=(c.r*4+c.g*5+c.b)/10;
            return ((8+light*57/100)<<16)|((8+light*56/100)<<8)|(15+light*60/100);
        });
        bedrail=new FilmProp(gates,882,628,95,16,(c,x,y)=>
            ((c.r*69/100)<<16)|((c.g*61/100)<<8)|(c.b*58/100+5));
        finial=new FilmProp(gates,198,675,75,137,(c,x,y)=>
            (Min(255,c.r*93/100+6)<<16)|((c.g*71/100)<<8)|(c.b*63/100+4));
        var draught=Resources.Load<Texture2D>("Draught");
        // Keep only the bowl and stem from the original underhand pose.
        // The flipped hand now overlaps the rigid stem from the near side.
        spoonDensity=draught.width/764f;
        int[] cut={0,0,259,0,259,249,0,249};
        for(int i=0;i<cut.Length;i++)cut[i]=RoundToInt(cut[i]*spoonDensity);
        spoon=new Pattern(draught.GetPixels32(),draught.width,cut);
        int Wine(Color32 c)=>((c.r*92/100)<<16)|((c.g*85/100)<<8)|(c.b*81/100);
        quilt=new FilmProp(rescue,922,1119,315,116,(c,x,y)=>{
            int hem=985-(y-1120)*55/100;
            return x<hem?0:x<hem+3?0x1e121b:Wine(c);
        });
        bolster=new FilmProp(rescue,846,1168,75,65,(c,x,y)=>{
            float u=(x-883)/37f,v=(y-1201)/30f;
            float d=u*u+v*v;
            return d>1?0:d>.91f?0x21121c:Wine(c);
        });
    }

    // All actors, shadows and reflected rain share the coping's top row.
    void Masonry(float l,float r,float y,int depth,bool wet){
        float sy=p.ty+y*p.scale;
        if(sy>216||sy+depth*p.scale<0)return;
        parapet.Place(p,l,y,r-l,Max(72,depth),540,depth);
        if(!wet)return;
        int first=CeilToInt(Max(l,-p.tx/p.scale-5)/10);
        int last=FloorToInt(Min(r,(384-p.tx)/p.scale+5)/10);
        for(int i=first;i<=last;i++){
            int h=Chip(i,13);
            float x=i*10+(h%9),age=Repeat(t*(1.9f+.03f*h)+i*.376f,1);
            if(x-4<l||x+4>=r)continue;
            float radius=age*(1.35f+.08f*h);
            if(age<.82f)p.Line(x-radius,y,x+radius,y,p.Mix(0xc8d3da,0x525566,age),.38f);
            if(age<.31f)p.Dot(x-5*age,y-1.6f*Sin(age*10),0xa9bdcd);
        }
    }
    void Railing(float l,float r,float y){
        ironwork.Place(p,l,y-32,r-l,32,49);
    }
    void Flock(float s,float x,float y){
        for(int i=0;i<9;i++){
            float drift=s-.056f*i;
            if(drift<0)continue;
            float beat=drift*(18+i%4)+i;
            float a=x+12*i-(75+11*(i%4))*drift;
            float b=y+7*Cos(13*i)-drift*(29+2*i)+1.4f*Cos(beat);
            p.Line(a-3,b,a+2,b,0x0d0d16,1.3f);
            for(int j=-1;j<=1;j+=2){
                V mid=new V(a+3*j,b-2*Sin(beat)-1);
                p.Line(new V(a,b),mid,0x141422,1.4f);
                p.Line(mid,new V(a+6*j,b-4*Sin(beat-.55f)),0x141422);
            }
        }
    }
    void IronCable(float x,float y,int links,float swing,float size=1){
        for(int i=0;i<links;i++){
            float a=x+swing*i,b=y+8*i*size;
            float w=i%2==0?2.45f:1.52f;
            p.Oval(a,b,w*size,5.6f*size,0x0d0c16);
            p.Line(a-w*size+1,b-2,a-w*size+1,b+1,0x44404c);
            if(i%2==0)p.Line(a,b-size*2,a,b+size*2,0x282837);
        }
    }
    void RoofSequence(){
        if(t>=9.05f&&t<10){WatchfulEye();return;}
        RoofAt(Max(0,t),false);
    }
    void RoofAt(float q,bool memory){
        var a=WalkerOnRoof(q,out float angle);
        var beast=BeastAt(q,a,angle);
        float x=a.hip.x,distance=x-LandingX(0)+ReachAhead+FirstBoot*RunningSpeed;
        float kick=Tail(q,13.53f,.24f)+Tail(q,15.04f,.31f)+Tail(q,16.35f,.2f)+Tail(q,18.8f,.3f);
        float aimX=x+68,aimY=110,zoom=1;
        if(q<5.4f){
            aimX=x+65+37*Cue(q,2.4f,5.4f);
            zoom=.91f+.33f*Pulse(q,0,4.23f)+.17f*Cue(q,3.4f,5.4f);
            aimY=112+9*Pulse(q,0,4.23f);
        }else if(q<8){
            float pull=Cue(q,5.44f,7.96f);
            aimX=244-6*pull;aimY=123-34*pull;zoom=1.87f+.91f*pull;
        }else if(q<9.05f){
            float outOfSheath=Cue(q,8.06f,8.78f);
            aimX=77+23*outOfSheath;
            aimY=130-16*Cue(q,8.77f,9.05f);
            zoom=2.65f-.66f*Cue(q,8.21f,9.05f);
        }else if(q<11.56f){
            float pull=Cue(q,10,11.56f);
            aimX=238+8*pull;aimY=92+7*pull;zoom=2.28f-.16f*pull;
        }else if(q<13.04f){
            // A full figure against the sky. Show the heel, both gloves
            // and the entire diagonal of the blade in the same shot.
            float settle=Cue(q,11.56f,13.04f);
            aimX=157+4*settle;aimY=137-1.6f*settle;zoom=1.86f-.09f*settle;
        }else{
            float meet=Cue(q,13.04f,13.62f),evade=Cue(q,13.73f,14.94f);
            float rise=Cue(q,15.39f,16.01f)*(1-Cue(q,16.19f,16.54f));
            float counter=Cue(q,15.26f,16.33f),closeIn=Cue(q,17.29f,18.60f);
            aimX=213-8*meet-18*evade+8*counter-25*closeIn;
            aimY=112+4*meet-9*evade-2*rise+5*counter+3*closeIn;
            zoom=1.15f+.09f*meet-.18f*evade+.15f*counter-.09f*rise+.085f*closeIn;
        }
        float depart=Cue(q,ClawTime,19.13f);
        aimX=Lerp(aimX,x+38,depart);aimY=Lerp(aimY,a.hip.y-31,depart);
        zoom=Lerp(zoom,1.28f,depart);
        if(memory){
            bool bell=q<17;
            aimX=bell?188:x+12;aimY=bell?119:125;
            zoom=bell?3.55f:3.98f;
        }
        RoofSky((aimX-20)*.15f);
        if(q<3.4f)Flock(q+.2f,128,95);
        if(q>6&&q<8)Flock(q-6.4f,117,131);
        if(motion){
            float parry=Tail(q,13.53f,.18f),smash=Tail(q,15.04f,.24f);
            float ring=Tail(q,16.35f,.2f),blow=Tail(q,ClawTime,.21f);
            aimX+=1.8f*ring-1.6f*parry-2.4f*blow;
            aimY+=1.15f*Tail(q,BeatAside,.16f);
            aimY+=2.6f*smash*Cos(39*(q-15.04f))+.85f*(parry+blow+ring);
        }
        p.Camera(aimX,aimY,zoom);
        Railing(-620,520,Deck);
        Masonry(-620,520,Deck,43,true);
        DamagedCoping(q);
        Gargoyle(q,beast);
        if(a.stride>0)RunnerShadow(a);
        else p.Oval(x,Deck,19,1,0x12121b);
        ActorArt(a,1);
        RoofWeapon(a,q,angle);
        ActorArt(a,2);
        // The guard is beyond the leading knuckles and the pommel beyond
        // the trailing hand. Close the gauntlets on the same rigid grip.
        if(a.open>0){
            GuardGlove(a,true,angle);
            GuardGlove(a,false,angle);
        }
        // The last swipe is on our side of the blade and the wounded
        // shoulder. Preserve depth ordering even in the flashback.
        if(q>=18.36f&&q<18.685f)cathedralBeast.ForegroundPaw(beast.farClaw);
        if(q>=18.68f)cathedralBeast.ForegroundArm(beast);
        if(q>=ParryTime&&q<ParryTime+.7f)SteelContact(q,ParryTime,.2f,beast.claw);
        if(q>=BeatAside&&q<BeatAside+.7f)SteelContact(q,BeatAside,.15f,beast.farClaw);
        Burst(new V(226,Deck),q-14.65f,0xa0c7d7,52,15,true);
        Burst(new V(188,Deck),q-14.3f,0xa0c7d7,58,18,true);
        Burst(new V(158,Deck),q-Crush,0xa0c7d7,119,51,true);
        Burst(new V(277,Deck),q-15.17f,0xb7d5da,71,22,true);
        Burst(new V(214,Deck-55),q-ChimeHit,0xffca61,134,31);
        Burst(new V(170,Deck),q-18.71f,0xb7d5da,61,23,true);
        if(q>=ClawTime)Burst(WoundPoint(WalkerOnRoof(ClawTime,out _)),q-ClawTime,0xcb4334,76,15);
        BootSpray(q);
        p.Camera();
        float flash=Tail(q,6.45f,.21f)+.47f*Tail(q,6.88f,.1f)+Tail(q,11.67f,.25f);
        if(q<3.3f)IronCable(355-distance*1.35f,-2,19,.61f,1.7f);
        Weather(1,aimX*.48f);
        p.Veil(0xd7e2e8,.33f*flash+.08f*kick);
    }

    const float ReleaseTime=ClawTime+.069f;
    const float SwordSpin=165.4f;
    V FlightGrip(float age,out float spin){
        // The sword follows the recoiling hand for four frames. Free flight
        // starts from the actual grip and orientation, with no reset.
        var last=WalkerOnRoof(ReleaseTime,out float pitch);
        // Once the fingers open, angular momentum carries the point through
        // the failed parry. Rotate about the balance point, not the pommel.
        const float pivot=9;
        // The sword carries forward as the knight is thrown back. Let
        // the point clear her knees before it turns towards the canal.
        float drift=age*(-36-6.2f*age); // the same crosswind that pulls the cape
        V center=last.hand+Polar(pitch,pivot)+new V(drift,age*(62*age-58));
        spin=pitch+SwordSpin*age;
        return center-Polar(spin,pivot);
    }
    void LooseSword(float age){
        V grip=FlightGrip(age,out float spin);
        SwordAt(grip,spin);
    }

    // The lead foot catches the charge. The rear leg takes the parry and
    // releases into the hop. The lunge lands heel first, before the blade hits.
    readonly Footwork settleRear=new Footwork(BrakeHeel,(5.64f,6.03f,GuardHeel,3));
    readonly Footwork rearStep=new Footwork(ParryHeel,
        (13.58f,13.81f,132,3),(14.19f,14.59f,93,9),(15.32f,15.57f,110,5),
        (16.37f,16.65f,124,5),(16.78f,17.045f,106,5),(18.13f,18.48f,117,4));
    readonly Footwork leadStep=new Footwork(ParryLead,
        (13.88f,14.13f,156,4),(14.30f,14.78f,124,12),
        (15.97f,16.28f,157,4.8f),(17.066f,17.41f,139,5),(18.46f,18.77f,149,4));

    // Pelvis (screen y increases downwards), spine lean and blade pitch.
    // These are intentionally independent. A strike is led by the hips and
    // followed by the shoulder and wrist. Wind-up and recovery use different arcs.
    readonly MotionPath balance=new MotionPath(
        (3.17f,38.87f,141),(3.36f,66.3f,137.54f),(3.45f,77,140.7f),(3.56f,83.8f,139.45f),
        (3.61f,85,139.83f),(3.685f,85.6f,141.8f),(3.82f,85,141),(4.15f,82,141.5f),
        (5.4f,85,140),(5.96f,79,144),(6.45f,77,145),(7.5f,82,141),(8.64f,84,143),
        (9.18f,84,143),(9.42f,84,142),(9.69f,94,146),(9.91f,102,143),
        (10.12f,108,140),(10.32f,112,142),(10.67f,123,148),(10.9f,128,144),
        (11.18f,131,142),(11.54f,130,141.65f),(11.92f,131,141.2f),
        (12.36f,132.5f,141.5f),(12.64f,132,142),(12.84f,130,143.5f),
        (12.98f,134,144),(13.075f,141,145.5f),(13.19f,148,147),
        (13.31f,152,145),(13.415f,155,147),(13.53f,158,145),
        (13.59f,155,148),(13.69f,149,152),(13.92f,149,146),(14.16f,146,150),
        (14.3f,138,144),(14.445f,124.5f,137.5f),(14.59f,111,144),
        (14.715f,103,151),(14.84f,99,149),(15.065f,93,155),
        (15.19f,96,153),(15.44f,109,147),(15.67f,115,142),(15.95f,114,145),
        (16.075f,116,147),(16.19f,124,145),(16.28f,132,147),(16.35f,135,149),
        (16.39f,137,150),(16.53f,142,148),(16.68f,143,145),(16.8f,142,147),
        (17.045f,132,150),(17.13f,131,150),(17.24f,126,147),(17.42f,121,147),(17.68f,121,142.8f),
        (17.95f,120.8f,142.6f),(18.22f,121.5f,143),(18.44f,128,144),(18.7f,132,147),(18.8f,133,144),
        (18.87f,132,145),(18.99f,124,140),(19.13f,108,133),(19.3f,87,127));
    readonly MotionPath attackAngles=new MotionPath(
        (3.36f,10,155),(3.63f,8,155),(3.85f,-5,155),(4.16f,6,155),(4.55f,7,155),
        (5.49f,9,155),(5.9f,4,155),(6.55f,-7,155),(7.7f,3,155),(8.05f,9,158),
        (8.35f,15,158),(8.57f,21,158),(8.64f,20,147),(8.74f,16,96),
        (8.85f,9,14),(8.99f,3,-74),(9.075f,3,-87),(9.56f,5,-58),(10.14f,7,-54),
        (10.48f,9,-34),(10.75f,7,-24),(11.2f,6,-29),(11.56f,6,-37),
        (11.94f,6,-39),(12.35f,7,-36),(12.67f,6,-37),(12.83f,8,-33),
        (13.01f,12,-27),(13.17f,13,-24),(13.33f,11,-33),(13.455f,9,-46),(13.53f,5,-60),
        (13.60f,-3,-77),(13.67f,-4,-81),(13.82f,5,-58),(13.99f,9,-38),
        (14.18f,16,-24),(14.35f,8,-39),(14.53f,1,-45),(14.73f,13,-34),
        (14.87f,18,-20),(15.04f,21,32),(15.17f,20,30),
        (15.45f,18,-15),(15.72f,6,-63),(15.92f,-4,-117),(16.066f,-7,-142),
        (16.15f,1,-137),(16.225f,12,-107),(16.28f,18,-67),
        (16.35f,23,-9.5f),(16.381f,26,-6),(16.48f,28,-24),(16.64f,20,-14),
        (16.86f,11,14),(17.06f,5,18),(17.27f,4,-9),(17.46f,5,-29),
        (17.72f,6,-39),(17.96f,7,-36),(18.23f,6,-38),(BeatAside,8,-37),
        (18.47f,9,-21),(18.56f,17,19),(18.61f,19,27),(18.715f,13,19),
        (18.8f,6,9),(18.84f,-5,13),(18.89f,-19,27),(19.13f,-45,40));

    // Hand offset from the pelvis, in world units. The blade is 44 units
    // long. Contact one is on its strong half, contact two is on the tip.
    readonly MotionPath swordHand=new MotionPath(
        (8.57f,31.263f,-21.72f),(8.64f,31,-22),(8.74f,27,-25),
        (8.85f,22,-22),(8.99f,15,-19),(9.13f,14,-20),(9.71f,16,-14),
        (10.43f,19,-12),(10.81f,20,-9),(11.19f,21,-10),(11.57f,22.4f,-11.2f),
        (11.99f,22.7f,-11.5f),(12.35f,23.2f,-11),(12.72f,22.7f,-11.2f),(12.86f,22,-10.7f),
        (13.01f,21,-9),(13.17f,21,-8.6f),(13.34f,19,-10),(13.46f,17,-11),(13.53f,18,-13.144f),
        (13.585f,13,-11),(13.66f,12,-12),(13.78f,18,-17),(13.99f,22,-13),
        (14.18f,18,-10),(14.38f,13,-14),(14.58f,13,-14),(14.77f,18,-11),
        (15.04f,21,-9),(15.24f,20,-10),(15.49f,22,-14),(15.73f,19,-25),
        (15.94f,10,-39),(16.045f,6,-42),(16.13f,11,-43),(16.215f,21,-41),
        (16.28f,29,-33.5f),(16.32f,33.2f,-27),(16.35f,35.6f,-20.74f),(16.38f,34,-19),
        (16.49f,26,-21),(16.65f,23,-15),(16.825f,20,-9),(17.05f,16,-9),
        (17.3f,20,-10),(17.47f,21,-10.6f),(17.72f,22.2f,-11.4f),(17.98f,22.7f,-11),
        (18.27f,21.6f,-11.5f),(BeatAside,21,-11),(18.49f,18,-10),(18.59f,14,-6.5f),
        (18.69f,16,-8),(18.8f,17,-8),(18.85f,13,-11),(18.89f,8,-18),
        (19.02f,16,-14),(19.13f,17,-9));

    Actor WalkerOnRoof(float q,out float angle){
        if(q<BrakeTime){
            var runner=RoofRunner(q);
            angle=0;
            HandleSword(ref runner,q,ref angle);
            RunningLegs(ref runner,q,1);
            return runner;
        }
        V h=balance.At(q);
        V direction=attackAngles.At(q);
        float alert=Cue(q,5.1f,6.65f);
        float ready=Cue(q,8,8.69f)*(1-Cue(q,9.23f,10.96f));
        float block=Cue(q,13,13.43f)*(1-Cue(q,13.95f,14.41f));
        float cut=Cue(q,16.04f,16.32f)*(1-Cue(q,16.5f,16.92f));
        float hold=Cue(q,8,8.69f)*(1-Cue(q,18.765f,18.94f));
        float duck=Pulse(q,14.73f,15.39f);
        float impact=Tail(q,13.53f,.25f)+Tail(q,15.04f,.28f)+Tail(q,16.35f,.2f);
        float idle=1-Cue(q,11.42f,11.97f);
        float breath=Sin(q*3.48f)+.23f*Sin(q*6.96f-.7f);
        float quiet=idle*(1-ready);
        // The waist rotates before the blade, and the back yields a
        // fraction later than the wrists when the parry takes the load.
        float turn=-2.9f*Pulse(q,13.54f,13.78f)+3.6f*Pulse(q,16.06f,16.3f);
        var a=Figure(h.x,h.y,direction.x+.88f*quiet*breath+turn);
        a.open=OpenStance(q);
        // Keep the eye on the opponent as the torso drops.
        float anticipate=Pulse(q,11.58f,12.64f)+Pulse(q,15.59f,16.32f);
        a.tilt=Lerp(2,-13,alert)+2.4f*Sin(q*2.7f)*idle+5*anticipate
            -7*ready-6*block+8*duck-6*Pulse(q,17.69f,18.37f);
        a.neck.y-=.53f*breath*idle;
        a.head=a.neck+Polar(-92+attackAngles.At(q-.065f).x*.45f,7.9f)
            +new V(1.33f+.74f*anticipate+.3f*breath*idle,0);
        a.blink=Pulse(q,3.86f,4.04f)+Pulse(q,6.48f,6.64f)+Pulse(q,11.68f,11.81f)
            +Pulse(q,13.54f,13.71f)+Pulse(q,15.04f,15.23f)+Pulse(q,17.02f,17.18f);
        a.mouth=.11f*quiet+.34f*Pulse(q,13.51f,13.96f)+.65f*Pulse(q,16.16f,16.61f);
        a.twist=1.6f*block+4.06f*cut-1.54f*Pulse(q,15.36f,16.21f)
            +2.6f*Pulse(q,8.16f,8.94f)-1.4f*Pulse(q,14.24f,14.78f)-1.46f*a.open;
        a.tilt-=7*Pulse(q,15.27f,16.54f)+9.5f*a.open;
        a.blink+=Pulse(q,ChimeHit,16.476f)+Pulse(q,BeatAside,18.535f);
        a.tilt+=9*Pulse(q,18.46f,18.75f);
        a.twist-=1.5f*Pulse(q,18.48f,18.73f);
        a.wind=-.6f-.17f*Sin(q*2.67f)-.15f*Pulse(q,12,13.45f);
        a.trail=.48f*Pulse(q,14.21f,14.88f)-.3f*Pulse(q,15.06f,15.52f)
            -.27f*Pulse(q,16.12f,16.52f)+.26f*Pulse(q,16.6f,17.37f)
            +.13f*Sin(19*q)*impact-.23f*Pulse(q,18.45f,18.68f);
        if(q>=AdvanceStart&&q<AdvanceEnd){
            Approach(ref a,q);
            h=a.hip;
        }else if(q>=ReadyTime){
            V rear=(q<AdvanceStart?settleRear:rearStep).At(q,Deck,out a.soleRoll);
            V lead=q<AdvanceStart?new V(LeadHeel,Deck):leadStep.At(q,Deck,out a.farSoleRoll);
            if(q<=ClawTime){
                // Compress through the hip if a wide stance is about to
                // overextend either leg. This keeps both heels on their marks.
                // Release support continuously through toe-off. A binary
                // threshold here used to throw the hip upward in a single frame.
                V Swing(V point,V pelvis){
                    float release=Cue(Deck-point.y,0,3.8f);
                    return V.Lerp(point,pelvis+V.ClampMagnitude(point-pelvis,37.7f),release);
                }
                rear=Swing(rear,a.hip);
                lead=Swing(lead,a.hip);
                float stance=Max((rear-a.hip).magnitude,(lead-a.hip).magnitude);
                float crouch=Max(0,stance-37.7f)*1.24f;
                V compress=new V(0,crouch);
                a.hip+=compress;a.neck+=compress;a.head+=compress;h+=compress;
            }
            if(q<AdvanceStart)Plant(ref a,rear,lead);
            else{
                // Roll the rear heel up as she drives her hips into the cut.
                // There is no horizontal travel under either planted sole.
                a.soleRoll+=14*Pulse(q,13.42f,13.68f)+24*Pulse(q,14.05f,14.33f)
                    +36*Cue(q,16.09f,16.37f)*(1-Cue(q,16.37f,16.59f));
                a.farSoleRoll+=15*Pulse(q,14.19f,14.43f)-9*Pulse(q,16.18f,16.35f)
                    +8*Pulse(q,16.97f,17.165f);
                a.foot=rear;a.farFoot=lead;
                SolveStride(ref a,1-Cue(q,ClawTime,19.1f));
            }
        }
        a.hand=h+swordHand.At(q)+quiet*new V(.39f*Sin(q*3.4f),.51f*Sin(q*3.48f-.48f));
        angle=direction.y+1.6f*quiet*Sin(q*3.48f-.9f);
        a.hand.y=Min(a.hand.y,Deck-1-45*Max(0,Sin(angle*Deg2Rad)));
        a.farHand=a.neck+new V(-7,24);
        // Once the shock throws the second hand off the pommel, tuck
        // it in front of the breastplate; lift the forearm at the next swipe.
        float protect=Cue(q,18.47f,18.815f);
        a.farHand=V.Lerp(a.farHand,a.neck+new V(12+5*protect,13-10*protect),
            Cue(q,16.88f,17.24f));
        // Both gauntlets share the same rigid hilt from the block through
        // the cut. The off hand draws the pommel, the other drives the guard.
        a.farHand=V.Lerp(a.farHand,a.hand-Polar(angle,5.25f),hold);
        if(q<ReadyTime){
            var runner=RoofRunner(BrakeTime);
            float stand=Cue(q,BrakeTime,ReadyTime);
            V shift=h-runner.hip;
            runner.hip=h;runner.head+=shift;runner.neck+=shift;
            runner.hand+=shift;runner.farHand+=shift;
            runner.farElbow+=shift;
            a=Between(runner,a,stand);
            RunningLegs(ref a,q,1-Cue(q,SetDown,ReadyTime));
            V f=a.farElbow;
            a.farElbow=V.zero;
            a.farElbow=V.Lerp(f,Elbow(a,true),Cue(q,BrakeTime,BrakeTime+.05f));
        }
        HandleSword(ref a,q,ref angle);
        if(q>=ClawTime){
            var fall=Tumble(h,-45,0);
            float fling=Cue(q,ClawTime,19.13f);
            V leadKnee=a.farKnee,leadFoot=a.farFoot;
            V grip=a.hand;
            a=Between(a,fall,fling);
            // The off hand opens and travels up around the shoulder on
            // the way to the falling pose, keeping the elbow below the fist.
            a.farHand+=new V(12,-10)*Sin(PI*fling);
            a.hand=V.Lerp(grip,fall.hand,Cue(q,ReleaseTime,19.13f));
            a.farFoot=V.Lerp(leadFoot,fall.farFoot,Cue(q,18.865f,19.13f));
            a.farKnee=V.Lerp(leadKnee,fall.farKnee,Cue(q,18.9f,19.13f));
            a.tilt=LerpAngle(a.tilt,fall.tilt,Cue(q,18.82f,19.03f));
            a.wound=Cue(q,18.8f,18.86f);
            a.blink=Max(a.blink,Pulse(q,ClawTime,19.08f));
            a.farFoot=a.hip+V.ClampMagnitude(a.farFoot-a.hip,38.2f);
            FixAnatomy(ref a);
        }
        return a;
    }
}
