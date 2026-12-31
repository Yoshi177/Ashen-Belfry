using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector2;

// The bell keeper is rasterised from its joints on a fixed pixel grid. Local origin is
// the floor between the feet. Its mask, wings, bell and striking hand have separate pivots.
public partial class Belfry
{
    StoneKeeper keeper;
    sealed class StoneKeeper
    {
        public const int W=256,H=208, X=128,Y=199;
        public readonly Texture2D sheet=new Texture2D(W,H,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        public V eye, hand;
        readonly byte[] index=new byte[W*H];
        readonly Color32[] pixels=new Color32[W*H];
        readonly Color32[] colors=new Color32[24];
        int sample=-1;
        float lastWake,lastStrike,lastSpread,lastRecoil,lastLift,lastStride;
        static V P(float x,float y)=>new V(x,y);
        static V Polar(float angle,float r)=>P(Cos(angle)*r,Sin(angle)*r);
        public StoneKeeper(){
            int[] hex={0,0x0e0e0c,0x1b1b19,0x2b2e2b,0x434942,0x686b60,0x969586,0xbeba9e,
                0x301919,0x60271c,0x9c3d2c,0xd66a39,0xffdca0,0x47312b,0x886046,0xc4975c,0xede0b8};
            for(int i=1;i<hex.Length;i++)colors[i]=Dye(hex[i]);
        }
        void Dot(int x,int y,int c){
            x+=X;y=H-1-Y-y;
            if((uint)x<W&&(uint)y<H)index[y*W+x]=(byte)c;
        }
        void Stroke(int c,V a,V b,int r=0){
            int n=Max(1,CeilToInt(Max(Abs(b.x-a.x),Abs(b.y-a.y))));
            for(int i=0;i<=n;i++){
                V p=V.Lerp(a,b,i/(float)n);
                int x=RoundToInt(p.x),y=RoundToInt(p.y);
                for(int u=-r;u<=r;u++)for(int v=-r;v<=r;v++)
                    if(u*u+v*v<=r*r+1)Dot(x+u,y+v,c);
            }
        }
        void Tri(int c,V a,V b,V d){
            if(b.y<a.y)(a,b)=(b,a);
            if(d.y<a.y)(d,a)=(a,d);
            if(d.y<b.y)(d,b)=(b,d);
            if(d.y-a.y<.01f)return;
            for(int y=CeilToInt(a.y);y<d.y;y++){
                V l=y<b.y?a:b,h=y<b.y?b:d;
                float x=a.x+(d.x-a.x)*(y-a.y)/(d.y-a.y);
                float z=l.x+(h.x-l.x)*(y-l.y)/(h.y-l.y);
                for(int j=RoundToInt(Min(x,z));j<=RoundToInt(Max(x,z));j++)Dot(j,y,c);
            }
        }
        void Facet(int c,V a,V b,V d,V e){Tri(c,a,b,d);Tri(c,a,d,e);}
        void Horn(V a,V b,V tip,float w,int shade){
            V n=(tip-a).normalized;n=P(-n.y,n.x);
            Tri(shade-2,a-n*w,a+n*w,tip);Tri(shade-1,a-n*w,b,tip);
            Tri(shade,a-n*w,b,a);Stroke(shade+1,a-n*w,b);
        }
        void Bone(V a,V b,float ra,float rb,int c){
            V axis=(b-a).normalized,n=P(-axis.y,axis.x);
            if(n.x+n.y>0)n=-n;
            Facet(1,a+n*(ra+1),b+n*(rb+1),b-n*(rb+1),a-n*(ra+1));
            Facet(c-2,a+n*ra,b+n*rb,b-n*rb,a-n*ra);
            Facet(c-1,a+n*ra,b+n*rb,b-n*rb*.32f,a);
            Tri(c,a+n*ra,b+n*rb,a+n*ra*.28f);
            Stroke(c+1,a+n*ra,b+n*rb);
        }
        void Plate(V o,float size,int c){
            V a=o+P(-1,-.38f)*size,b=o+P(-.41f,-.97f)*size,d=o+P(.76f,-.62f)*size;
            V e=o+P(1,.21f)*size,f=o+P(.16f,1.1f)*size,g=o+P(-.81f,.39f)*size;
            Facet(c-2,a,b,d,e);Facet(c-2,a,e,f,g);
            Facet(c-1,a,b,o,f);Tri(c,a,b,d);Tri(c-1,b,d,o);
            Stroke(c+1,a,b);Stroke(c+1,b,d);Stroke(1,g,f);Stroke(1,f,e);
            Stroke(c-2,b+P(3,2),o);Stroke(c-2,o,o+P(-3,4));
        }
        void Wing(V root,float open,float beat,bool far){
            int c=far?3:5;
            V elbow=root+P(far?-23:19,-46-open*36+beat*8);
            V tip=elbow+P(far?43:53+29*open,32-17*open+beat*13);
            V end=root+P(far?32:75+25*open,23+beat*8);
            V last=root+P(20,18);
            for(int i=0;i<5;i++){
                float k=(i+1)*.2f;
                V q=V.Lerp(end,tip,k)+P(18*Sin(k*PI),0);
                if(i==0)q=V.Lerp(last,end,.84f);
                V fold=(last+q)*.5f;
                V notch=V.Lerp(fold,elbow,.24f);
                Tri(1,elbow,last,notch);Tri(1,elbow,notch,q);
                V heart=V.Lerp(notch,elbow,.20f);
                Tri(far?2:8,elbow,V.Lerp(last,elbow,.18f),heart);
                Tri(far?2:9,elbow,heart,V.Lerp(q,elbow,.17f));
                V mid=V.Lerp(elbow,q,.55f)+P(5,-3);
                Bone(elbow,mid,3,2,c-1);Bone(mid,q,2,0,c-1);
                if(!far){
                    V tear=V.Lerp(elbow,notch,.59f);
                    Tri(1,tear,tear+P(-2,4),tear+P(2,7));
                    Stroke(10,V.Lerp(elbow,q,.31f),V.Lerp(elbow,q,.5f));
                }
                last=q;
            }
            Tri(2,root,elbow,end);
            Bone(root,elbow,7,5,c);
            Bone(elbow,tip,6,1,c);
            Horn(elbow,elbow+P(-7,-8),elbow+P(-6,-19),5,c);
            Horn(elbow+P(10,4),elbow+P(12,-5),elbow+P(17,-12),4,c);
            Plate(elbow,6,c);
            for(int i=1;i<4;i++){
                V pos=V.Lerp(root,elbow,i*.21f);
                Horn(pos,pos+P(11,-9),pos+P(15,-16),5,c-1);
            }
        }
        void Talons(V wrist,bool air,int c){
            Plate(wrist,9,c);
            for(int j=0;j<3;j++){
                V a=wrist+P(5*j-6,1),b=a+P(-8+j,air?j*4-7:3);
                V end=b+(air?P(-8,6+j):P(-4,4));
                Bone(a,b,3,2,c);Tri(1,b+P(-3,-1),b+P(1,2),end);
                Stroke(c+1,b+P(-2,-1),end);
            }
        }
        void Bell(V neck,float time,float drive){
            float angle=Sin(time*4)*.11f+drive*.57f;
            V down=P(-Sin(angle),Cos(angle)),right=P(down.y,-down.x);
            V top=neck+down*10,mid=top+down*10,lip=top+down*15;
            Stroke(14,neck,top,1);
            Facet(13,top-right*4,top+right*4,mid+right*7,mid-right*7);
            Facet(14,mid-right*7,mid+right*7,lip+right*11,lip-right*11);
            Stroke(15,top-right*4,mid-right*7);Stroke(16,lip-right*11,lip+right*10);
            Stroke(1,mid+right*2,lip);Stroke(1,mid+right*2,top+down*6);
            Stroke(14,lip,lip+down*5,1);Stroke(15,lip+down*5,lip+down*6,2);
        }
        void Mask(V o,float jaw,float awake,float beat){
            // A broken votive nimbus with missing spokes behind the carved face.
            for(int i=0;i<85;i++){
                float th=3.12f+.046f*i;
                if(i>21&&i<28||i>64&&i<68)continue;
                V ray=Polar(th,1);
                Stroke(13,o+ray*31,o+ray*33);
                Stroke(15,o+ray*32,o+Polar(th+.047f,32));
                if(i%7==0)Stroke(15,o+ray*29,o+ray*(i%14==0?40:35));
            }
            V chin=o+P(-26,12+jaw*14);
            V baseJaw=o+P(-2,6);
            Tri(1,baseJaw,chin,o+P(-30,4));
            Bone(baseJaw,chin,7,3,4);
            for(int i=0;i<5;i++){
                V root=V.Lerp(baseJaw,chin,.28f+i*.155f);
                Tri(7,root,root+P(-2,0),root+P(-2,-3-i%2*2));
            }
            Plate(o,19,5);
            // Back-swept ridges and two horns of the crown.
            Horn(o+P(2,-13),o+P(15,-25),o+P(21,-47),8,5);
            Horn(o+P(-12,-10),o+P(-9,-27),o+P(-17,-44),6,6);
            Horn(o+P(8,-2),o+P(23,-5),o+P(36,-17),8,4);
            for(int i=0;i<3;i++){
                V a=o+P(9,1+i*5);
                Horn(a,a+P(12,4),a+P(18-i*3,11),5,4);
            }
            V snout=o+P(-34,6),brow=o+P(-17,-7);
            Facet(5,brow,o+P(-3,-14),o+P(-10,6),snout);
            Tri(6,brow,o+P(-10,-13),snout);Stroke(7,brow,snout);
            Tri(4,snout,o+P(-23,4),snout+P(0,8));
            Stroke(1,snout+P(4,0),snout+P(8,-2),1);
            for(int i=0;i<5;i++){
                V a=o+P(-26+i*3,5);
                Tri(7,a,a+P(3,-1),a+P(1,i==0?7:3+i%2));
            }
            Facet(1,o+P(-20,-3),o+P(7,-14),o+P(-6,2),o+P(-14,4));
            Stroke(6,o+P(-19,-5),o+P(6,-15));
            V socket=o+P(-14,0);
            eye=socket;
            if(awake>.08f){
                int spark=awake>.59f?11:10;
                Stroke(spark,socket+P(-3,1),socket+P(8,-4),1);
                Stroke(12,socket+P(-1,1),socket+P(2,-1));
                if(awake>.85f)Stroke(11,socket+P(-13,0),socket+P(3,0));
            }
            Stroke(1,o+P(-7,1),o+P(-8,6));Stroke(1,o+P(-8,6),o+P(-3,10));
        }
        public void Draw(float time,float wake,float spread,float strike,float recoil,float lift,float stride){
            int frame=FloorToInt(time*36);
            if(frame==sample&&lastWake==wake&&lastStrike==strike&&lastSpread==spread&&
               lastRecoil==recoil&&lastLift==lift&&lastStride==stride)return;
            lastWake=wake;lastStrike=strike;lastSpread=spread;
            lastRecoil=recoil;lastLift=lift;lastStride=stride;
            sample=frame;
            System.Array.Clear(index,0,index.Length);
            float beat=Sin(time*4.6f)*wake,air=lift;
            V hip=P(19,-38-4*wake+3*beat);
            V chest=P(-13-15*strike+recoil*14,-50-17*wake+beat*2+9*strike+recoil*7);
            V head=chest+P(-21-5*strike,-10+15*(1-wake)-7*spread+beat);
            V tail=hip;
            for(int i=1;i<=17;i++){
                float k=i/17f;
                V next=hip+P(k*88,30*Sin(k*PI)-k*20+7*Sin(k*6+time*3)*wake);
                Bone(tail,next,6-4*k,6-4*k,3);
                tail=next;
            }
            Horn(tail,tail+P(3,-7),tail+P(-2,-19),5,5);
            Wing(chest+P(11,-5),spread,-beat,true);
            V farElbow=chest+P(-22,18);
            Bone(chest,farElbow,10,7,3);
            V farFoot=P(-37+stride*9,-9-air*14-6*Max(0,stride));
            Bone(farElbow,farFoot,8,5,3);Talons(farFoot,false,3);
            Wing(chest+P(14,-7),spread,beat,false);
            Bone(hip,chest,18,23,4);
            for(int i=0;i<4;i++){
                V rib=V.Lerp(hip,chest,i*.25f);
                Horn(rib,rib+P(18,-13),rib+P(20,-26),9,4);
                Bone(rib+P(7,-9),rib+P(0,12),6,3,4);
            }
            V knee=hip+P(-4,15+air*5),heel=hip+P(30,18-air*8);
            Bone(hip,knee,15,12,4);Plate(knee,12,4);
            Bone(knee,heel,10,6,4);
            V foot=P(39+stride*10,-9-air*18-6*Max(0,-stride));
            Bone(heel,foot,6,5,4);Talons(foot,false,4);
            Bone(chest,head,21,14,4);
            Bell(chest+P(-13,13),time,strike);
            // The front wrist traces a low arc from the floor into an outward rake.
            V elbow=chest+P(29-28*strike,23-spread*13);
            hand=V.Lerp(P(-3-stride*11,-9-air*21-7*Max(0,-stride)),chest+P(-63,10),strike);
            hand+=P(9,-27)*spread*(1-strike);
            Bone(chest,elbow,14,9,5);Plate(chest,16,5);
            Bone(elbow,hand,11,6,5);Plate(elbow,10,4);
            Horn(elbow,elbow+P(11,-5),elbow+P(22,-12),6,5);
            Talons(hand,strike>.3f,5);
            Mask(head,Clamp01(.11f+spread*.65f+strike*.71f+beat*.1f),wake,beat);
            for(int j=0;j<index.Length;j++){
                int c=index[j];
                if(c==0&&j>=W&&j<index.Length-W&&(index[j-1]+index[j+1]+index[j-W]+index[j+W])!=0)c=1;
                if(c>=3&&c<=6&&((j*397^j>>5)&31)==0)c--;
                pixels[j]=colors[c];
            }
            sheet.SetPixels32(pixels);sheet.Apply(false,false);
        }
    }

    void Guardian(float a,float b,float zoom,float time,float wake,float spread,float strike,float recoil,
                  float lift=0,float stride=0,bool flip=false,float alpha=1){
        keeper.Draw(time,wake,spread,strike,recoil,lift,stride);
        Pic(keeper.sheet,a-StoneKeeper.X*zoom,b-StoneKeeper.Y*zoom,StoneKeeper.W*zoom,StoneKeeper.H*zoom,A(Color.white,alpha),flip);
        if(wake>0)Halo(a+keeper.eye.x*zoom*(flip?-1:1),b+keeper.eye.y*zoom,36*zoom,A(red,.47f*wake));
    }
}