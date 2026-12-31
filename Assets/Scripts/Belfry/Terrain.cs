using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;

public partial class Belfry {
    // All coordinates are measured on the 960 x 540 game canvas, from the top left.
    readonly struct Walk {
        public readonly float l,r,top,end;
        public Walk(float l,float r,float top,float end){
            this.l=l;this.r=r;this.top=top;this.end=end;
        }
        public float At(float u)=>Lerp(top,end,InverseLerp(l,r,u));
        public bool Covers(float u)=>u>=l-5&&u<=r+5;
    }
    readonly List<Walk> floors=new List<Walk>();
    void Flat(float l,float r,float h)=>floors.Add(new Walk(l,r,h,h));
    void Stairs(float l,float r,float h,float end)=>floors.Add(new Walk(l,r,h,end));
    float FloorNear(float u,float expected){
        float best=9999,level=640;
        foreach(var f in floors){
            if(!f.Covers(u))continue;
            float v=f.At(u),d=Abs(v-expected);
            if(d<best){best=d;level=v;}
        }
        return level;
    }
    bool CanDrop{
        get{
            foreach(var f in floors)if(f.Covers(x)&&f.At(x)>y+16)return true;
            return false;
        }
    }
    void LandOnStage(float before,bool walking){
        grounded=false;
        if(vy<0)return;
        float contact=999;
        foreach(var f in floors){
            if(!f.Covers(x))continue;
            float top=f.At(x);
            // Keep the soles on short rises and descending stairs without snapping across gaps.
            if((walking&&Abs(before-top)<=12)||(before<=top+.01f&&y>=top))
                contact=Min(contact,top);
        }
        if(contact<540){y=contact;grounded=true;}
    }
    float safeX,safeY;
    bool AtLever=>R==Ascent&&!data.bridge&&Abs(x-390)<36&&Abs(y-349)<15;
    void CheckFooting(){
        bool spikes=R==Ascent&&!data.bridge&&x>397&&x<553&&y>=475;
        bool fall=y>530||R==Sewer&&x<core[Sewer]&&y>430||R==Ascent&&y>497;
        if(fall||spikes){
            if(immune<=0)Damage(1,-dir,true);
            x=safeX;y=safeY;vx=vy=stun=roll=strike=0;
            grounded=extra=true;
            Dust(x,y,0,9);return;
        }
        if(grounded&&x>39&&x<width-39&&Abs(FloorNear(x-20,y)-y)<16&&Abs(FloorNear(x+20,y)-y)<16){
            safeX=x;safeY=y;
        }
    }
    void DrawBridge(){
        if(R!=Ascent)return;
        if(data.bridge){
            Cornice(392,562,451,3);
        }else{
            Halo(390,330,48,A(gold,.85f));
            Gem(390,304+3*Sin(4*clock),6,ivory);
        }
    }
    void PullLever(){
        data.bridge=true;Flat(392,562,451);Sound(Fx.Stone);
        Tell("Мост над шипами опущен");Save();
    }
    void BuildStage(){
        floors.Clear();
        lootX=480;lootY=ground;
        switch(R){
            case Sewer:
                Flat(0,122,248);Stairs(122,145,248,266);Flat(145,232,266);Stairs(232,292,266,315);
                Flat(266,462,315);Flat(516,588,315);Stairs(588,609,315,289);Flat(598,663,289);
                Stairs(663,708,289,244);Flat(708,762,244);Flat(762,834,253);Stairs(834,854,253,270);Flat(854,960,270);
                Flat(0,274,365);Flat(298,355,396);Stairs(355,370,396,410);Flat(370,420,410);
                Flat(573,614,396);Flat(627,798,365);Stairs(798,866,365,411);Flat(866,940,410);
                Flat(246,374,226);
                Guard(359,0,295,443,315);
                break;
            case Ascent:
                Flat(0,323,464);Flat(323,395,450);Flat(555,617,461);Flat(694,767,456);
                Flat(868,960,389);Flat(497,593,401);Flat(319,496,349);Flat(719,838,367);
                Flat(23,231,332);Stairs(231,293,332,274);Flat(293,352,274);
                Stairs(352,418,274,212);Flat(418,479,212);Stairs(479,511,212,193);Flat(511,797,198);
                Flat(781,960,259);Flat(875,929,333);Flat(0,38,258);
                if(data.bridge)Flat(392,562,451);
                Guard(616,0,520,760,198);
                Flat(67,123,398);
                break;
            case Surface:
                Flat(0,141,416);Stairs(141,215,416,445);Flat(215,960,445);
                Guard(590,1,266,802);Guard(854,0,452,910);break;
            case Gardens:
                Flat(0,256,413);Stairs(256,333,413,370);Flat(333,790,370);
                Stairs(790,864,370,413);Flat(864,960,413);Flat(104,185,223);Flat(642,735,340);
                Guard(382,0,70,736);Guard(669,1,353,784);break;
            case Entrance:
                Flat(0,960,448);Flat(89,233,357);Stairs(233,350,357,448);
                Stairs(608,720,448,357);Flat(720,883,357);
                Guard(487,1,124,845);Guard(761,0,735,856,357);break;
            case Reception:
                Flat(0,199,449);Stairs(199,267,449,381);Flat(267,786,381);Stairs(786,838,381,449);Flat(838,960,449);
                Guard(512,1,310,735,381);break;
            case Cellar:
                Flat(0,960,479);Flat(0,204,341);Flat(245,719,389);Flat(770,960,284);
                Guard(398,0,57,683,479);Guard(611,1,268,702,389);break;
            case Dungeon:
                Flat(0,960,465);Flat(0,297,325);Flat(664,960,325);Flat(414,546,400);
                lootY=400;Guard(385,1,85,550,465);Guard(599,1,473,882,465);break;
            case Pantry:
                Flat(0,960,426);Flat(103,259,327);Flat(394,563,255);Flat(651,792,358);
                Guard(393,0,58,812);Guard(740,0,658,781,358);break;
            case Kitchen:
                Flat(0,960,456);Flat(299,676,362);Flat(676,940,321);Flat(817,949,264);Flat(152,294,328);
                Guard(551,1,134,865,456);Guard(423,0,323,648,362);break;
            case Hall:
                Flat(0,117,454);Flat(849,960,454);Stairs(117,275,454,355);Flat(275,685,355);
                Stairs(685,849,355,454);
                Guard(373,1,290,670,355);Guard(589,1,280,676,355);break;
            case Gallery:
                Flat(0,960,482);Flat(30,218,341);Flat(427,535,305);Flat(747,933,341);
                Guard(332,1,75,886,482);Guard(634,1,85,887,482);break;
            case Refuge:
                Flat(0,960,466);Flat(306,660,430);Flat(384,576,379);lootY=379;break;
            case Lounge:
                Flat(0,960,450);Flat(68,319,346);Flat(819,960,346);
                Guard(541,1,111,818);break;
            case Balcony:
                Flat(0,488,424);Stairs(488,675,424,348);Flat(675,960,348);Flat(52,151,358);
                Guard(724,1,244,911,348);break;
            case Attic:
                Flat(0,960,440);Flat(550,712,344);Flat(360,555,276);Flat(104,388,205);
                Guard(510,1,95,850);Guard(624,0,570,702,344);break;
            case Roof:
                Flat(0,width,439);
                Guard(805,2,78,(int)width-78);break;
        }
        AddWing();
        BuildDepths();
    }
}
