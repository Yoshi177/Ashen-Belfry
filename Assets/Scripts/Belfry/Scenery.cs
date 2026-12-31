using UnityEngine;
using static UnityEngine.Mathf;

public partial class Belfry
{
    Texture2D[] citizens,props,views,spires;
    float camRise=0,worldOffset=0;
    readonly Color mint=Dye(0x9ebfb3);
    void LoadTown(){
        PaintVigil();
        var c=Resources.Load<Texture2D>("Citizens");
        var p=Resources.Load<Texture2D>("Gates");
        var v=Resources.Load<Texture2D>("Districts");
        var s=Resources.Load<Texture2D>("Steeples");
        spires=new[]{Slice(s,166,0,350,616),Slice(s,669,0,500,614),
            Slice(s,66,619,529,635),Slice(s,698,618,425,636)};
        citizens=new[]{Slice(c,12,136,353,766),Slice(c,370,135,390,766,actor:1),
            Slice(c,714,140,402,762,actor:2),Slice(c,1090,140,446,762,actor:3)};
        props=new[]{Slice(p,99,1,266,395),Slice(p,490,0,269,397),Slice(p,880,0,269,407),
            Slice(p,170,412,120,408),Slice(p,416,436,371,370),Slice(p,840,495,390,301),
            Slice(p,54,906,358,274),Slice(p,489,826,300,415),Slice(p,882,834,291,416)};
        views=new[]{Slice(v,1,1,833,467),Slice(v,838,1,833,467),Slice(v,1,473,833,467),Slice(v,838,473,833,467)};
    }
    void ReleaseTown(){
        ReleaseVigil();
        foreach(var group in new[]{citizens,props,views,spires})
            if(group!=null)foreach(var img in group)if(img)Destroy(img);
    }
    Texture2D castlePlate;
    void Backdrop(){
        DrawArchitecture();
        float saved=pan;pan=0;
        if(R==Gardens||R==Entrance||R==Balcony||R==Roof)Rain();
        else Motes(40,70,880,335,19,A(gold,.6f));
        pan=saved;
    }

    void DrawRelic(){
        float a=lootX,b=lootY-49+4*Sin(clock*3);
        Color light=R==Dungeon?mint:gold;
        Halo(a,b,116,light);
        Motes(a-16,b-29,33,60,8,light);
        if(R==Dungeon)Cutout(fittings,new Rect(480,452,360,422),a-18,b-21,36,42,Color.white);
        else Cutout(fittings,new Rect(990,449,235,427),a-12,b-21,24,42,Color.white);
    }

    void DrawExits(){
        for(int i=0;i<passages.Length;i++){
            var p=passages[i];if(!p.At(R))continue;
            var side=p.Side(R);
            if(InBattle||p.gate==Gate.Secret&&!Opened(i))continue;
            float ground=ExitY(p,R);
            float a=Clamp(p.X(R),25,width-25);
            bool up=side==ExitSide.Up,down=side==ExitSide.Down;
            bool shut=Blocked(i,R);
            Color tint=shut&&p.gate!=Gate.Key?Dye(0xf45442):gold;
            if(up||down){
                DrawDraft(a,ground,up,shut,tint);
            }
            float b=up?Max(93,ground-148):down?ground-117:ground-64;
            if(shut||!Opened(i)){
                float gateX=up||down?a:side==ExitSide.Left?12:width-12;
                float baseY=down?ground+44:ground;
                float height=down?44:104;
                Color ironwork=shut&&p.gate!=Gate.Key?Dye(0xff554b):Color.white;
                Cutout(fittings,new Rect(533,5,264,422),gateX-29,baseY-height,58,height,ironwork);
            }
            Gem(a,b,24,tint);Gem(a,b,21,soot);
            if(shut){
                Cutout(fittings,new Rect(1382,462,338,413),a-12,b-15,24,30,tint);
            }else{
                float d=up||side==ExitSide.Left?-1:1;
                for(int j=-7;j<=7;j++){
                    float k=(4-Abs(j))*d;
                    if(up||down)Box(a+j,b+k-2,2,4,ivory);
                    else Box(a+k-2,b+j,4,2,ivory);
                }
            }
        }
    }
}
