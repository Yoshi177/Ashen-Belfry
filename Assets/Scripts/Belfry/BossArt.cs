using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class Belfry {
    Pix fightLayer;
    CathedralBeast roofBeast;
    Texture2D widowSheet;
    void PrepareBossArt(){
        if(fightLayer!=null)return;
        fightLayer=new Pix();roofBeast=new CathedralBeast();
        widowSheet=Resources.Load<Texture2D>("Mourning");
        beastRoar=Resources.Load<AudioClip>("Foley/GargoyleRoar");
    }
    void ReleaseBossArt(){if(fightLayer!=null)Destroy(fightLayer.texture);}
    string BossHint(Mob m){
        if(m.state==Intent.Transform)return "Каменная оболочка трескается";
        if(m.state!=Intent.Wind&&m.state!=Intent.Attack)return "";
        return m.move switch {
            Move.Claw=>Bind("Удар лапой   ·   Shift  —  перекат","Удар лапой   ·   B  —  перекат"),
            Move.Dive=>"Падение   ·   Выйди из круга",
            Move.Roar=>"Рёв   ·   Зайди за спину",
            Move.Rocks=>"Камнепад   ·   Встань между отметками",
            Move.Sweep=>Bind("Коса   ·   Пробел  —  прыжок","Коса   ·   A  —  прыжок"),
            Move.Cyclones=>Bind("Смерчи   ·   Shift  —  рывок ","Смерчи   ·   B  —  рывок ")+(m.sign>0?"влево":"вправо"),
            _=>"Метеоры   ·   Покинь огненную зону"
        };
    }

    void DrawBoss(Mob m){
        bool change=m.state==Intent.Transform;
        float q=m.Progress,blend=change?Cue(q,.32f,.68f):m.human?1:0;
        float fade=m.hurt>0?.78f:1;
        float feet=m.level-m.lift;
        Pic(glow,m.x-108,m.level-13,216,25,A(Color.black,.92f));
        if(blend<1)DrawStoneForm(m,feet,fade*(1-blend));
        if(blend>0)DrawWidow(m,feet,fade*blend);
        if(m.hurt>0)Halo(m.x,feet-82,157,A(ivory,m.hurt*6));
        if(change){
            float surge=Sin(q*PI);
            Halo(m.x,feet-95,487,A(red,surge));
            Halo(m.x,feet-95,323,A(ivory,surge*surge));
            Box(m.x-25*surge,0,50*surge,feet,A(ivory,.65f*Pow(surge,12)));
            for(int j=0;j<68;j++){
                float age=Clamp01((q-.26f-.003f*j)*1.95f);
                float a=m.x+Sin(j*97)*age*(127+j%9*27),b=feet-60-j%7*17-age*(170+j%6*41)+age*age*580;
                if(b<feet&&age>0)Gem(a,b,(1-age)*9,j%4==0?gold:soot);
            }
        }else if(m.state==Intent.Wind||m.state==Intent.Attack)DrawThreats(m);
        float saved=pan;pan=0;
        float fill=m.hp/(float)m.max;
        Box(301,44,358,13,ink);Box(304,47,352,7,umber);
        Box(304,47,352*fill,7,blend>.5f?Dye(0x9d3958):red);
        Box(304,47,352*fill,1,gold);
        Gem(301,50,9,gold);Gem(659,50,9,gold);
        for(int j=1;j<10;j++)Box(304+35.2f*j,48,1,6,ink);
        Mid(blend>.5f?"II    ·    Дама в трауре":"I    ·    Горгулья звонницы",11,20,ivory);
        pan=saved;
    }
    void DrawStoneForm(Mob m,float feet,float alpha){
        bool wind=m.state==Intent.Wind,hit=m.state==Intent.Attack;
        float q=m.Progress;
        float time=8.5f+.48f*Sin(sim*2.7f);
        if(m.move==Move.Claw){
            if(wind)time=Lerp(12.07f,13.16f,q);
            if(hit)time=q<.48f?Lerp(13.16f,13.51f,q/.48f):Lerp(13.51f,14.05f,(q-.48f)/.52f);
        }
        BeastFrame frame=BeastAt(time,default,0);
        float stride=m.state==Intent.Follow?Sin(m.pace):0;
        frame.foot+=new V(12*stride,-9*Max(0,stride));
        frame.farFoot+=new V(-12*stride,-9*Max(0,-stride));
        frame.farClaw+=new V(11*stride,-8*Max(0,stride));
        frame.beat=Sin(sim*5.2f)*.38f;
        frame.swing=.16f*Sin(sim*4.5f);
        if(m.move==Move.Claw&&hit){
            frame.claw=V.Lerp(frame.chest+new V(-8,-20),frame.chest+new V(-90,52),Cue(q,.02f,.43f));
            frame.claw=V.Lerp(frame.claw,frame.chest+new V(-13,Deck-frame.chest.y),Cue(q,.58f,1));
            frame.jaw=Sin(q*PI);
        }
        if(m.move==Move.Dive&&(wind||hit)){
            frame.flap=1;frame.beat=Sin(sim*19);frame.claw.y-=28;
            frame.foot.y-=17;frame.farFoot.y-=17;
        }
        if(m.move==Move.Roar&&(wind||hit)){
            frame.jaw=wind?.6f*q:1;
            frame.nod=wind?-.45f*q:.17f;
            frame.skull.y-=wind?12*q:5;
            frame.flap=hit?1:.6f;
        }
        if(m.move==Move.Rocks&&wind){frame.flap=.55f+.45f*q;frame.claw.y-=71*q;}
        const float zoom=1.54f;
        var layer=fightLayer;
        layer.Begin();layer.Camera(frame.chest.x+10,Deck-86,1);
        roofBeast.Pose(layer,time,frame,m.lift<1);
        Pic(layer.Overlay(),m.x-192*zoom,feet-194*zoom,384*zoom,216*zoom,A(Color.white,alpha),m.sign>0);
    }

    // Sprite bounds in the transparent sheet. Hand anchors follow the four drawn poses.
    readonly Rect[] widowFrames={
        new Rect(10,32,445,673),new Rect(475,33,481,672),
        new Rect(912,112,655,593),new Rect(1573,4,595,701)
    };
    readonly V[] handOffsets={new V(27,89),new V(43,135),new V(68,90),new V(48,151)};
    void DrawWidow(Mob m,float feet,float alpha){
        bool wind=m.state==Intent.Wind,hit=m.state==Intent.Attack;
        float q=m.Progress,side=m.sign;
        int pose=wind?1:hit?(m.move==Move.Sweep?2:3):0;
        if(m.move==Move.Meteors&&wind)pose=3;
        var frame=widowFrames[pose];
        float h=pose==2?143:159,w=h*frame.width/frame.height;
        float baseY=feet-3-3*Sin(sim*3);
        float left=m.x-pan-w*.5f;
        var uv=new Rect(frame.x/widowSheet.width,1-frame.yMax/widowSheet.height,
                        frame.width/widowSheet.width,frame.height/widowSheet.height);
        if(side>0){uv.x+=uv.width;uv.width*=-1;}
        GUI.color=A(Color.white,alpha);
        // The outstretched fingers pass over the train of the preceding pose on the sheet.
        if(pose==1||pose==2){
            float cut=pose==1?.64f:.66f;
            float trim=pose==1?.09f:.075f;
            float split=Round(h*cut);
            void Strip(bool top,bool crop){
                float sy=top?0:split,sh=top?split:h-split;
                float lo=crop&&((pose==2)==(side<0))?trim:0;
                float span=crop?1-trim:1;
                GUI.DrawTextureWithTexCoords(new Rect(Round(left+lo*w),Round(baseY-h)+sy,Round(span*w),sh),widowSheet,
                    new Rect(uv.x+lo*uv.width,uv.y+uv.height*(1-(sy+sh)/h),span*uv.width,uv.height*sh/h));
            }
            Strip(true,pose==1);Strip(false,pose==2);
        }else GUI.DrawTextureWithTexCoords(new Rect(Round(left),Round(baseY-h),Round(w),h),widowSheet,uv);
        V grip=new V(m.x+side*handOffsets[pose].x,baseY-handOffsets[pose].y);
        float angle=-1.24f+.06f*Sin(3*sim);
        if(wind)angle=Lerp(-1.26f,-2.16f,q);
        if(hit&&m.move==Move.Sweep)angle=Lerp(-2.16f,.1f,Cue(q,0,.49f));
        if(m.move==Move.Cyclones&&(wind||hit))angle=sim*13;
        if(m.move==Move.Meteors&&(wind||hit))angle=-1.62f;
        DrawScythe(grip,angle,side,alpha,m.move==Move.Sweep&&hit);
    }
    void DrawScythe(V grip,float angle,float sign,float alpha,bool longReach){
        var layer=fightLayer;layer.Begin();
        V centre=new V(192,108);
        V u=new V(sign*Cos(angle),Sin(angle)),v=new V(-sign*Sin(angle),Cos(angle));
        V end=centre+u*(longReach?97:76);
        V start=centre-u*56;
        layer.Line(start,end+u*5,0x100e19,7);
        layer.Line(start,end,0x5a362d,4);
        layer.Line(start-v,end-v,0xd3985f,1);
        for(int j=0;j<6;j++){
            V s=end-u*(j*3+2);layer.Line(s-3*v,s+3*v,j%2==0?0xf9cf91:0x5d3538,2);
        }
        V last=end;
        for(int j=1;j<=40;j++){
            float z=j/40f;
            V tip=end+u*(34*Sin(PI*z)-37*z)+v*(81*z);
            layer.Line(last,tip,0x140f1b,15*(1-z)+2);
            layer.Line(last,tip,0x615870,13*(1-z)+1);
            layer.Line(last-u*(1-z)*5,tip-u*(1-z)*5,0xffefd7,2);
            last=tip;
        }
        layer.Oval(end.x,end.y,7,7,0xb47c48);
        layer.Oval(end.x,end.y,5,5,0x89152a);
        layer.Oval(end.x-1,end.y-1,2,2,0xffdf9a);
        Pic(layer.Overlay(),grip.x-192,grip.y-108,384,216,A(Color.white,alpha));
    }
}
