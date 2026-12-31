using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public partial class Belfry
{
    // Each pose has a hand-aligned root so the feet stay planted as the cape and sword move.
    Texture2D[] blade,body;
    void LoadPoses(){
        var b=Resources.Load<Texture2D>("Blade");
        var r=Resources.Load<Texture2D>("Motion");
        blade=new Texture2D[16];body=new Texture2D[16];
        int[] bx={171,478,787,1100,157,470,790,1088,136,446,759,1090,157,469,758,1073};
        int[] by={286,282,281,283,583,583,589,584,900,896,896,898,1215,1213,1213,1213};
        int[] rx={200,504,809,1116,202,507,810,1119,184,488,792,1102,177,478,788,1097};
        int[] ry={291,293,289,290,600,601,601,599,899,885,829,895,1214,1216,1216,1215};
        for(int i=0;i<16;i++){
            int top=i/4*310;
            int a=i%4*313;
            blade[i]=Slice(b,a,top,313,by[i]-top);
            body[i]=Slice(r,a,top,313,ry[i]-top);
            bladePivot[i]=bx[i]-a;
            bodyPivot[i]=rx[i]-a;
        }
    }
    readonly int[] bladePivot=new int[16],bodyPivot=new int[16];

    void Pose(bool weapon,int i,float a,float b,float zoom,float alpha){
        Texture2D tex=weapon?blade[i]:body[i];
        float anchor=weapon?bladePivot[i]:bodyPivot[i];
        Pic(tex,a-(dir>0?anchor:tex.width-anchor)*zoom,b-tex.height*zoom,
            tex.width*zoom,tex.height*zoom,A(Color.white,alpha),dir<0);
    }
    void DrawHero(float cam){
        float a=x-cam;
        float alpha=immune>0&&titleTimer<1?.83f+.16f*Sin(sim*35):1;
        if(grounded)Pic(glow,a-47,y-7,94,15,A(Color.black,.9f));
        if(stun>0){
            Pose(false,stun>.145f?12:stun>.055f?13:14,a,y,.324f,alpha);return;
        }
        if(roll>0){
            float p=1-roll/RollTime;
            int i=Clamp((int)(p*8),0,7);
            float lift=airRoll?10:0;
            if(counterWindow>0)Halo(a,y-28,106,A(gold,.84f));
            if(i>0&&i<7)Pose(true,i-1,a-19*dir,y-lift,.33f,.18f);
            Pose(true,i,a,y-lift,.33f,alpha);
            return;
        }
        if(strike>0){
            var s=swings[cut];
            float p=(strike-s.start)/(s.end-s.start);
            if(cut==0){
                if(p<-.38f)Hero(a,y,7,88,dir,alpha);
                else if(p<.44f)Hero(a,y,8,88,dir,alpha);
                else if(p<1.38f)Hero(a,y,9,88,dir,alpha);
                else Pose(true,8,a,y,.39f,alpha);
            }else if(cut==1){
                int f=p<-.42f?8:p<.23f?9:p<.66f?10:11;
                Pose(true,f,a,y,.419f,alpha);
            }else{
                int f=p<-.88f?12:p<-.48f?13:p<-.025f?11:p<.52f?14:15;
                if(p>1.82f)f=8;
                Pose(true,f,a,y,.393f,alpha);
            }
            if(p>-.26f&&p<1.36f)SwordTrail(a,y,p);
            return;
        }
        if(!grounded){
            int f=vy<-144?9:vy<115?10:11;
            Pose(false,f,a,y,.344f,alpha);
        }else if(land>0)Pose(false,8,a,y,.34f,alpha);
        else if(Abs(vx)>18)Pose(false,(int)(runPhase*8),a,y,.33f,alpha);
        else Hero(a,y,1-RoundToInt(Cos(sim*5)),87+Sin(sim*4),dir,alpha);
    }

    void SwordTrail(float a,float b,float phase){
        float progress=Clamp01((phase+.38f)/.8f);
        float fade=Clamp01((1.36f-phase)*2.65f);
        bool finisher=cut==2||counterCut;
        float radius=swings[cut].reach;
        for(int i=0;i<38;i++){
            float q=i/37f, u=progress-q*.64f;
            if(u<0)break;
            float angle=cut==1?Lerp(1.09f,-1.23f,u):Lerp(finisher?-1.63f:-1.22f,finisher?.62f:.78f,u);
            float px=a+dir*(9+(radius-9)*Cos(angle));
            float py=b-42+(finisher?70:54)*Sin(angle);
            float power=(1-q)*fade;
            Box(px-4,py-4,8,9,A(finisher&&!counterCut?red:gold,.34f*power));
            float h=2+power*(finisher?6:3);
            Box(px-2,py-h*.5f,5,h,A(ivory,power));
        }
    }

    struct Spark {
        public float x,y,dx,dy,time,life;
        public Color tint;
        public bool dust;
    }
    readonly List<Spark> sparks=new List<Spark>(96);
    float flashX,flashY,flashEnd;
    readonly System.Random scatter=new System.Random(77);
    float Rand(float low,float high)=>Lerp(low,high,(float)scatter.NextDouble());
    void Dust(float a,float b,float side,int count){
        for(int i=0;i<count;i++)
            sparks.Add(new Spark{x=a+Rand(-9,9),y=b-3,dx=side*81+Rand(-80,80),dy=Rand(-86,-35),
                time=sim,life=Rand(.125f,.29f),tint=silver,dust=true});
    }
    void Impact(float a,float b,float side,int intensity,bool pain){
        freeze=Max(freeze,intensity==2?.061f:.031f);
        shake=Max(shake,intensity==2?4.7f:2.1f);
        flashX=a;flashY=b;flashEnd=sim+.115f;
        for(int j=0;j<12+intensity*6;j++){
            float theta=Rand(-2.2f,1.6f),speed=Rand(72,322);
            sparks.Add(new Spark{x=a+Cos(theta)*side*speed*.048f,y=b+Sin(theta)*speed*.048f,dx=Cos(theta)*side*speed,dy=Sin(theta)*speed,
                time=sim,life=Rand(.12f,.33f),tint=pain||j%3==0?red:j%2==0?ivory:gold});
        }
    }
    void DrawEffects(float cam){
        if(flashEnd>sim){
            float k=(flashEnd-sim)/.115f;
            Halo(flashX-cam,flashY,118*k,A(gold,k));
            Box(flashX-cam-42*k,flashY,84*k,2,A(ivory,k));
            Gem(flashX-cam,flashY,19*k,A(ivory,k));
            Box(flashX-cam,flashY-20*k,2,40*k,A(ivory,k));
        }
        foreach(var s in sparks){
            float time=sim-s.time;
            float a=s.x-cam+s.dx*time,b=s.y+s.dy*time+time*time*270;
            float alpha=1-time/s.life;
            if(s.dust)Halo(a,b,13+time*75,A(s.tint,alpha*.45f));
            else{
                Box(a,b,3,3,A(s.tint,alpha));
                Box(a-s.dx*.012f,b-s.dy*.012f,2,2,A(s.tint,.6f*alpha));
            }
        }
    }

    void DrawEnemy(Mob m,float cam){
        if(m.Boss){if(m.hp>0)DrawBoss(m);return;}
        float ground=m.level;
        float a=m.x-cam;
        if(m.hp<=0){
            if(m.hurt>0)Halo(a,ground-29,128,A(red,m.hurt*4));
            return;
        }
        float h=m.type==0?49:86;
        bool wind=m.state==Intent.Wind;
        float b=ground-m.lift;
        Pic(glow,a-h*.65f,ground-10,h*1.3f,20,A(Color.black,.91f));
        if(wind){
            float p=m.Progress;
            Gem(a,b-h-33,11+4*p,ink);
            Word("!",a-30,b-h-51,60,24,ivory,true);
            float tip=Clamp(m.x+m.sign*m.travel,m.leftLimit,m.rightLimit)-cam;
            float range=m.type==0?38:68;
            float start=Min(a,tip+m.sign*range),len=Abs(tip-a)+range;
            Box(start,ground-5,len,4,A(red,.52f));
            Box(m.sign>0?start:start+len*(1-p),ground-5,len*p,2,gold);
            a-=m.sign*12*p;
        }
        float bounce=m.state==Intent.Follow?Abs(Sin(m.pace))*4:0;
        float showH=h*(wind?1-.12f*m.Progress:1)+Sin(sim*5+m.id)*1.5f;
        if(m.state==Intent.Stagger)showH-=9*(1-m.Progress);
        Sprite(foe[1-m.type],a,b-bounce,showH,m.sign>0,m.hurt>0?.68f:1);
        if(m.hurt>0)Halo(a,b-h/2,80,A(ivory,m.hurt*5));
        if(m.hp==m.max||Abs(m.x-x)>300)return;
        float bar=46;
        float bx=a-bar/2,by=b-h-12;
        Box(bx-1,by-1,bar+2,6,ink);Box(bx,by,bar*m.hp/m.max,4,red);
    }
}
