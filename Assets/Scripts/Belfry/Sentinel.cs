using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector2;

public partial class Belfry {
    CathedralBeast cathedralBeast;
    void Gargoyle(float q,BeastFrame b){
        if((b.hip.x-190)*p.scale+p.tx>384)return;
        cathedralBeast.Pose(p,q,b);
    }

    // The first row of the game's enemy atlas contains the keeper in two poses.
    // The masks below use the original 1536x1024 top-left pixel coordinates.
    sealed class CathedralBeast {
        Pix p;
        float age, awake;
        const int Ink=0x100f19,Bone=0xf5dfaa, Gold=0xd6ac6f, Brass=0x94613a, Patina=0x56352c;
        static V D(float x,float y)=>new V(x,y);
        static V N(V v)=>new V(v.y,-v.x);
        static V Arc(float a)=>D(Cos(a),Sin(a));
        static V At(V a,V b,float u)=>a+(b-a)*u;
        void L(V a,V b,int color,float width=.55f)=>p.Line(a,b,color,width);
        void Dot(V o,int color)=>p.Dot(o.x,o.y,color);
        void Disc(V o,float rx,float ry,int color)=>p.Oval(o.x,o.y,rx,ry,color);

        sealed class Part {
            readonly int left,top,w,h;
            readonly int[] texels;
            // Cast brass in the same light as the carved stone. Horizontal flutes,
            // incised chevrons and the broken lip stay fixed to the swinging body.
            public Part(){
                left=0;top=0;w=120;h=96;texels=new int[w*h];
                int[] brass={0x100f19,0x201820,0x332127,0x4c302b,0x603e30,0x83573b,
                    0xa47449,0xc6935e,0xe6b77a,0xffddb0};
                var rand=new System.Random(184);
                for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                    float a=Abs(x-60),b=y-13;
                    float rim=21+Max(0,b)*.16f+.033f*Max(0,b-32)*Max(0,b-32);
                    if(y<13)rim=Sqrt(Max(0,1-(y-13)*(y-13)/121f))*21;
                    if(y>63)rim=y<74?50:52;
                    if(y>82-5*a/52||a>rim+2||y<2)continue;
                    float u=(x-60)/rim;
                    int k=3;
                    if(u<-.77f)k=5;
                    if(u<-.96f)k=6;
                    if(u>-.71f&&u<-.23f)k=6;
                    if(u>-.51f&&u<-.41f)k=8;
                    if(u>-.23f&&u<.1f)k=5;
                    if(u>.39f)k=2;
                    if(u>.85f)k=4;
                    if(y<9)k+=2;
                    if(y<6)k-=3;
                    int level=RoundToInt(y+a*.08f);
                    if(level==15||level==19||level==51||level==55||level==68||level==75)k-=3;
                    if(level==14||level==18||level==50||level==54||level==67||level==74)k+=2;
                    if(level>20&&level<49){
                        int longEdge=Abs(((x+2)%22)-11);
                        int notch=Abs(level-34)-longEdge;
                        if(Abs(notch)<=1)k-=2;
                        if(notch==-2)k+=2;
                        if(longEdge>8&&Abs(level-34)<3)k+=1;
                    }
                    if(level>75)k=1;
                    if(rand.Next(7)==0)k+=rand.Next(-2,3);
                    int crack=66+Abs((y%24)-12)/2+Max(0,y-57)/2;
                    if(y>33&&x>crack&&x<crack+1+(y-28)/8)k=0;
                    if(y>37&&x==crack)k=7;
                    if(a>rim-1||y<4||y>79-5*a/52)k=0;
                    texels[y*w+x]=brass[Clamp(k,0,9)];
                }
            }

            public Part(Color32[] atlas,int stride,int rows,int light,params int[] pts){
                left=1536;top=512;int right=0,bottom=0;
                for(int i=0;i<pts.Length;i+=2){
                    left=Min(left,pts[i]);top=Min(top,pts[i+1]);
                    right=Max(right,pts[i]);bottom=Max(bottom,pts[i+1]);
                }
                w=right-left;h=bottom-top;texels=new int[w*h];
                int[] edges=new int[pts.Length/2];
                for(int y=top;y<bottom;y++){
                    int n=0,j=pts.Length-2;
                    for(int i=0;i<pts.Length;j=i,i+=2){
                        if((pts[i+1]>y)==(pts[j+1]>y))continue;
                        int x=pts[j]+(y-pts[j+1])*(pts[i]-pts[j])/(pts[i+1]-pts[j+1]);
                        int k=n++;
                        while(k>0&&edges[k-1]>x){edges[k]=edges[k-1];k--;}
                        edges[k]=x;
                    }
                    int row=(rows-1-y*rows/1024)*stride;
                    for(int i=0;i+1<n;i+=2)for(int x=edges[i];x<edges[i+1];x++){
                        Color32 c=atlas[row+x*stride/1536];
                        if(c.a<120)continue;
                        // Cool greys in the moonlight. Preserve the natural stone grain.
                        int v=(c.r*2+c.g*5+c.b)/8;
                        int r=5+((v*3+c.r)*light>>10),g=5+((v*3+c.g)*light>>10);
                        int b=8+((v*2+c.b*2)*light>>10);
                        if(x>119&&x<142&&y>268&&y<296&&c.r>c.g*1.35f)r=g=b=16;
                        texels[(y-top)*w+x-left]=r<<16|g<<8|b;
                    }
                }
            }

            // Inverse mapping keeps the engraved detail intact at every camera distance.
            public void Place(Pix p,V from,V to,V across,V down){
                float scale=2*p.scale;
                V origin=(to+across*(left-from.x)+down*(top-from.y))*scale+D(p.tx*2,p.ty*2);
                across*=scale;down*=scale;
                V u=across*w,v=down*h;
                int x0=Max(0,FloorToInt(origin.x+Min(0,u.x)+Min(0,v.x)));
                int y0=Max(0,FloorToInt(origin.y+Min(0,u.y)+Min(0,v.y)));
                int x1=Min(Pix.W,CeilToInt(origin.x+Max(0,u.x)+Max(0,v.x)));
                int y1=Min(Pix.H,CeilToInt(origin.y+Max(0,u.y)+Max(0,v.y)));
                if(x0>=x1||y0>=y1)return;
                float det=across.x*down.y-across.y*down.x;
                if(Abs(det)<.00001f)return;
                V dx=D(down.y,-across.y)/det,dy=D(-down.x,across.x)/det;
                V start=dx*(x0+.5f-origin.x)+dy*(y0+.5f-origin.y);
                for(int y=y0;y<y1;y++){
                    float a=start.x,b=start.y;
                    int row=y*Pix.W;
                    for(int x=x0;x<x1;x++,a+=dx.x,b+=dx.y){
                        if(a<0||b<0||a>=w||b>=h)continue;
                        int c=texels[(int)b*w+(int)a];
                        if(c!=0)p.ink[row+x]=c;
                    }
                    start+=dy;
                }
            }
            public void Turn(Pix p,V from,V to,float angle,float size){
                V right=Arc(angle)*size;
                Place(p,from,to,right,-N(right));
            }
            public void Link(Pix p,V a,V b,V start,V end,float width){
                V axis=(b-a).normalized;
                V y=(end-start)/(b-a).magnitude, x=N(y.normalized)*width;
                Place(p,a,start,x*axis.y+y*axis.x,y*axis.y-x*axis.x);
            }
        }

        readonly Part bell=new Part();
        readonly Part wing,farWing,head,tongue,mandible,torso,mane,gorget,arm,forearm,paw,
            hind,shin,foot,rearHind,rearShin,rearFoot,backArm,backForearm,backPaw;
        public CathedralBeast(){
            Texture2D f=Resources.Load<Texture2D>("Foes");
            Color32[] pixels=f.GetPixels32();
            Part Cut(int light,params int[] shape)=>new Part(pixels,f.width,f.height,light,shape);
            int[] sails={368,34,385,6,478,0,685,73,715,352,661,510,606,507,556,345,480,306,
                416,267,387,233,355,249,324,213,362,193,393,144,401,67,363,77};
            wing=Cut(201,sails);farWing=Cut(126,sails);
            head=Cut(241,77,159,153,151,154,199,186,186,183,148,221,164,225,222,215,249,
                196,260,259,240,201,293,179,297,190,325,163,345,154,339,
                150,316,132,311,128,331,87,334,78,288);
            tongue=Cut(228,117,322,135,301,164,309,155,355,121,359);
            mandible=Cut(224,108,334,153,347,156,312,177,308,178,338,145,381,114,385);
            torso=Cut(175,178,296,235,239,284,231,354,194,380,215,397,257,418,267,420,293,446,296,437,331,398,372,355,376,255,353,182,339);
            mane=Cut(211,166,292,210,239,239,202,269,192,286,178,337,161,284,231,256,268,255,353,180,329);
            gorget=Cut(187,151,284,180,263,245,242,306,213,338,252,304,298,281,347,221,352,174,327);
            arm=Cut(230,258,239,270,218,285,207,306,211,329,218,345,247,354,284,365,301,366,317,371,336,368,359,357,367,344,369,331,355,317,361,299,345,292,308,262,282);
            forearm=Cut(237,294,391,321,369,343,351,358,351,370,369,385,358,391,367,379,386,368,411,337,432,317,467,286,461);
            paw=Cut(237,214,458,252,441,276,444,299,423,315,438,335,461,341,509,214,509);
            backArm=Cut(144,258,239,270,218,285,207,306,211,329,218,345,247,354,284,365,301,371,336,385,360,362,382,336,364,317,361,299,345,292,308,262,282);
            backForearm=Cut(225,177,366,206,353,231,384,215,430,200,469,135,463);
            backPaw=Cut(216,63,450,143,437,187,433,208,484,202,512,61,512);
            hind=Cut(209,397,373,429,333,466,339,493,356,501,374,477,410,450,425,422,419,405,404,399,389);
            shin=Cut(221,435,408,443,368,473,349,497,375,535,470,510,488,479,462);
            foot=Cut(227,392,470,402,460,419,456,459,454,485,447,517,448,535,469,535,512,393,512);
            rearHind=Cut(122,397,373,429,333,466,339,493,356,501,374,477,410,450,425,422,419,405,404,399,389);
            rearShin=Cut(132,435,408,443,368,473,349,497,375,535,470,510,488,479,462);
            rearFoot=Cut(135,392,470,402,460,419,456,459,454,485,447,517,448,535,469,535,512,393,512);
        }

        void Wing(V root,float spread,float beat,float floor,bool far){
            // Opening the shoulder first unfolds the sail; the tip trails the beat.
            float size=far?.21f:.255f,sign=far?-1:1;
            float a=-.1f+.34f*spread+.13f*beat;
            V outwards=D(sign*Cos(a),Sin(a))*size*(.62f+.48f*spread);
            V vertical=D(-sign*Sin(a),Cos(a))*size*(.84f+.17f*spread+.035f*beat);
            // The membrane folds above the coping, even at full crouch.
            float drop=outwards.y*268+vertical.y*291;
            if(drop>0)vertical.y-=Max(0,drop+root.y-floor+3)/291;
            (far?farWing:wing).Place(p,D(366,209),root,outwards,vertical);
        }

        void Leg(V hip,V sole,bool far){
            float air=Clamp01((Deck-sole.y)/12);
            V ankle=sole+D(1,-8);
            V axis=ankle-hip;
            // Keep the hock tucked as the knee passes the planted leg.
            V bend=-N(axis.normalized);
            // Fold towards the camera if the heel is coming up under the
            // knee. The joint must clear both the toe and the masonry.
            V line=At(hip,ankle,.46f);
            float room=Max(0,ankle.y-6-line.y)/Max(.01f,bend.y);
            V knee=line+bend*Min(Min(19,room),Flex(27,axis.magnitude*.5f));
            L(hip,knee,Ink,15);L(knee,ankle,Ink,12);
            L(ankle,sole+D(-3,-4),Ink,10);
            Disc(knee,7.3f,7,0x272433);
            (far?rearShin:shin).Link(p,D(461,383),D(507,464),knee,ankle,.247f);
            (far?rearHind:hind).Link(p,D(467,362),D(429,394),hip,knee,.257f);
            (far?rearFoot:foot).Turn(p,D(504,502),sole,-air*.31f,.248f);
        }

        float PawAngle(V tip,float ground,out float curl){
            curl=Clamp01((ground-tip.y)/30f);
            float parry=Pulse(age,13.23f,13.87f),smash=Pulse(age,14.61f,15.46f);
            float swipe=Pulse(age,18.48f,19.36f);
            return curl*(.25f+.06f*Sin(age*4.4f)+.22f*parry-.28f*smash+.15f*swipe);
        }

        public void ForegroundPaw(V tip){
            float angle=PawAngle(tip,Deck,out float curl);
            backPaw.Turn(p,D(76,503),tip-N(Arc(angle))*(curl*2.7f),angle,.24f);
        }
        public void ForegroundArm(BeastFrame b)=>Arm(b.chest+D(11,-1),b.claw,Deck,false);

        void Arm(V shoulder,V tip,float ground,bool far){
            float angle=PawAngle(tip,ground,out float curl);
            V right=Arc(angle),down=-N(right);
            V wrist=tip+right*20-down*10;
            // Project the crook of the elbow towards the rear, rolling
            // under the shoulder as the forearm reaches across the screen.
            // Begin rolling before each blow, while the paw is still rising.
            V axis=wrist-shoulder;
            shoulder+=axis.normalized*Min(7,Max(0,axis.magnitude-71)*.81f);
            axis=wrist-shoulder;
            float span=axis.magnitude;
            float roll=far?1.52f*Cue(age,17.74f,18.24f)*(1-Cue(age,18.52f,18.82f))
                :1.66f*(Cue(age,12.65f,13.47f)*(1-Cue(age,13.84f,14.24f))
                    +Cue(age,14.56f,14.9f)*(1-Cue(age,15.2f,15.7f))
                    +Cue(age,18.47f,18.746f)*(1-Cue(age,19,19.5f)));
            V pole=Arc(.07f+roll);
            // Blend into a perpendicular bend when the arm uncoils. With
            // the wrist tucked behind the shoulder the elbow comes towards
            // the viewer, shortening both bones in projection.
            float open=Cue(span,29,53)*Cue(axis.y-axis.x,0,25);
            V mid=At(shoulder,wrist,.5f);
            V projected=mid+pole*27;
            V extended=mid+N(axis.normalized)*Flex(36.8f,.5f*span);
            V elbow=At(projected,extended,open);
            elbow=shoulder+V.ClampMagnitude(elbow-shoulder,37);
            elbow=wrist+V.ClampMagnitude(elbow-wrist,37);
            V knuckles=tip+right*16-down*7;
            L(shoulder,elbow,Ink,16);L(elbow,wrist,Ink,12);L(wrist,knuckles,Ink,10);
            Disc(elbow,7.8f,7.1f,far?0x211e2c:0x302e3d);
            L(elbow,wrist,far?0x201e2a:0x373445,7);
            (far?backArm:arm).Link(p,D(302,246),D(346,353),shoulder,elbow,.264f);
            if(far)backForearm.Link(p,D(204,375),D(166,462),elbow,wrist,.272f);
            else forearm.Link(p,D(350,366),D(307,457),elbow,wrist,.287f);
            (far?backPaw:paw).Turn(p,far?D(76,503):D(221,505),tip+down*(curl*2.7f),angle,.24f);
        }

        void Face(V skull,float angle,float roar){
            V east=Arc(angle)*.276f,south=-N(east);
            V F(float x,float y)=>skull+east*(x-148)+south*(y-290);
            // The jaw rotates on its own hinge, under the cheek and upper fangs.
            float close=.87f*(1-Clamp01(.16f*awake+roar));
            V hinge=F(162,323)-south*(3*close);
            tongue.Place(p,D(160,318),F(160,318),east*(1-close*.5f),south*(1-close));
            mandible.Turn(p,D(162,323),hinge,angle+close,.276f);
            head.Place(p,D(148,290),skull,east,south);
            if(awake>.025f){
                V eye=F(132,282);
                L(F(124,286),F(139,277),p.Mix(0x301522,0xe7382e,awake),1.25f);
                L(F(130,283),F(134,280),p.Mix(0x42161b,0xffddb5,awake),1);
                p.Glow(eye.x,eye.y,7+2*roar,5,0xff351f,awake*(.42f+.18f*roar));
                if(awake>.7f)Dot(eye,0xfffaeb);
            }
        }

        void Chain(V from,V to,int count){
            V axis=(to-from).normalized,across=N(axis);
            for(int i=0;i<count;i++){
                V a=At(from,to,i/(float)count);
                V b=At(from,to,(i+1)/(float)count)+axis*.35f;
                V side=across*((i&1)==0?.83f:.26f);
                L(a,b,Ink,3.3f);
                L(a+side,b+side,Patina,1);
                L(a-side,b-side,Brass,.94f);
                L(b-side,b+side,Brass,.61f);
                L(a-side,a+side,Gold,.52f);
                Dot(a-side,Bone);
            }
        }

        // Two moving pivots: the chain carries the casting, the clapper lags behind.
        void Chime(V anchor,float swing,float clang){
            V down=D(Sin(swing),Cos(swing)),right=D(down.y,-down.x);
            V top=anchor+down*12;
            V P(float x,float y)=>top+x*right+y*down;
            Chain(anchor,top,5);
            bell.Place(p,D(60,4),top,right*.187f,down*.19f);
            V clapper=P(7*Sin(age*5.7f)*awake*0.2f-9*swing+clang*3,17-Abs(swing)*2);
            L(P(0,14),clapper,Ink,3);
            Disc(clapper,2,2,Patina);Dot(clapper-D(1,1),Gold);
            if(clang>0)p.Glow(top.x,top.y+10,23,17,0xff963b,clang*.42f);
        }

        public void Pose(Pix target,float time,BeastFrame b,bool shadow=true){
            p=target;age=time;awake=b.wake;
            V hip=b.hip,chest=b.chest,skull=b.skull;
            float twist=b.twist,beat=b.beat,spread=b.flap;
            if(shadow)Disc(D(hip.x-25,Deck+1),61,1.3f,0x151522);
            void Shadow(V sole,float offset){
                float contact=1-Clamp01((Deck-sole.y)/10);
                if(contact>0)Disc(D(sole.x+offset,Deck),17*contact,1.1f*contact,Ink);
            }
            if(shadow){Shadow(b.farFoot,-4);Shadow(b.foot,-4);Shadow(b.farClaw,14);Shadow(b.claw,13);}
            Wing(chest+D(-7,-3),Clamp01(spread-.14f*twist),-beat+.23f*twist,Deck,true);
            Leg(hip+D(-12,0),b.farFoot,true);
            Wing(chest+D(19,-4),Clamp01(spread+.12f*twist),beat-.36f*twist,Deck,false);
            // Spinal attachment lies inside both the jaw and the breast.
            // Keep a full strip of the stone neck under the moving cheek.
            L(chest,hip,Ink,26);L(chest,hip,0x2a2634,21);
            L(skull,chest,Ink,19);L(skull,chest,0x302e3e,15);
            torso.Link(p,D(269,270),D(420,349),chest,hip,.316f);
            Leg(hip+D(1,1),b.foot,false);
            Arm(chest+D(-14,7),b.farClaw,Deck,true);
            gorget.Link(p,D(164,293),D(273,270),skull+D(1,2),chest+D(1,1),.266f);
            mane.Link(p,D(183,290),D(262,269),skull+D(6,1),chest,.277f);
            float elapsed=time-ChimeHit;
            float clang=elapsed<0?0:Exp(-elapsed*2.7f);
            Chain(b.collar,chest+D(0,-13),8);
            Chime(b.collar,b.swing,clang);
            Face(skull,b.nod,b.jaw);
            Arm(chest+D(11,-1),b.claw,Deck,false);
        }
    }
}
