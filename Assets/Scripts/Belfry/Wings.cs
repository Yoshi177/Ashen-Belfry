using UnityEngine;
using static UnityEngine.Mathf;

public partial class Belfry {
    float scroll,pan;
    Texture2D wingPlate;
    int firstWing;
    void AddWing(){
        firstWing=floors.Count;
        switch(R){
            case Sewer:
                Flat(960,1120,270);Flat(1230,1440,331);Flat(1535,core[R],270);
                Guard(1320,0,1247,1420,331);break;
            case Ascent:
                Flat(960,1120,259);Flat(1120,core[R],353);
                Flat(1270,1410,269);Flat(1520,core[R],202);
                Guard(1360,0,1170,1680,353);break;
            case Surface:
                Flat(960,1230,445);Flat(1350,1640,445);Flat(1750,core[R],445);
                Flat(1170,1350,354);Flat(1450,1560,278);
                Guard(1480,1,1370,1620,445);break;
            case Gardens:
                Flat(960,core[R],413);Flat(1050,1240,335);Flat(1300,1500,255);Flat(1570,1790,331);
                Guard(1440,1,1120,1810,413);break;
            case Entrance:
                Flat(960,1170,448);Flat(1270,1470,370);Flat(1560,core[R],448);
                Guard(1390,0,1290,1450,370);break;
            case Reception:
                Flat(960,core[R],449);Flat(1050,1220,371);Flat(1380,1570,363);
                Guard(1430,1,1080,1570,449);break;
            case Cellar:
                Flat(960,core[R],479);Flat(960,1150,284);Flat(1190,1380,366);Flat(1410,1530,428);
                Guard(1360,1,1020,1500,479);break;
            case Dungeon:
                Flat(960,1210,465);Flat(960,1090,325);Flat(1320,1520,414);
                Flat(1630,core[R],465);Flat(1590,core[R],273);
                Guard(1810,1,1650,1930,465);break;
            case Pantry:
                Flat(960,core[R],426);Flat(995,1170,335);Flat(1230,1450,259);Flat(1490,1680,342);
                Guard(1390,0,1090,1630,426);break;
            case Kitchen:
                Flat(960,core[R],456);Flat(1060,1255,365);Flat(1340,1650,275);
                Guard(1280,1,1040,1650,456);break;
            case Hall:
                Flat(960,core[R],454);Flat(1100,1320,357);Flat(1390,1620,267);Flat(1710,1960,356);
                Guard(1540,1,1050,1930,454);break;
            case Gallery:
                Flat(960,core[R],482);Flat(912,1088,305);Flat(1180,1380,359);Flat(1450,1580,278);
                Guard(1430,1,1120,1830,482);break;
            case Refuge:
                Flat(960,core[R],466);Flat(1220,1420,387);break;
            case Lounge:
                Flat(960,core[R],450);Flat(960,1110,346);Flat(1370,1550,363);
                Guard(1140,1,997,1530,450);break;
            case Balcony:
                Flat(960,1140,348);Flat(1240,1430,281);Flat(1480,core[R],374);
                Guard(1330,0,1260,1410,281);break;
            case Attic:
                Flat(960,core[R],440);Flat(1000,1175,351);Flat(1230,1390,265);Flat(1440,1540,354);
                Guard(1190,0,1020,1430,440);break;
        }
    }

    // Fixed frame for the HUD. Only the far wall of the annex has parallax.
    void DrawArchitecture(){
        if(R==Roof){
            Pic(Detailed(castlePlate),0,439-439*width/960,core[R],width*540/960,Color.white);
            Foundation(0,width,439);
            Ornament(7,44,337,102);
            Ornament(7,width-44,337,102,true);
            return;
        }
        if(R<Cistern&&pan<960)Pic(Detailed(castlePlate),0,0,960,540,Color.white);
        if(R==Sewer||R==Ascent){
            float a=R==Sewer?182:90,b=R==Sewer?266:332;
            Column(a,b,R==Sewer?365:464);
            Ornament(4,a,b-34,35);
            if(R==Ascent)Cornice(67,123,398);
        }
        if(pan<=0&&R!=Gallery&&R<Cistern)return;
        float w=core[R]-960;
        if(R<Cistern&&pan<core[R]+48){
            GUI.color=Color.white;
            GUI.DrawTextureWithTexCoords(new Rect(960-pan,0,w,540),Detailed(wingPlate),
                new Rect(.02f+ .13f*Clamp01(pan/w),0,.84f,1));
            Box(960,0,w,540,A(ink,.13f));
            Column(960,0,540);
        }
        DepthWalls();
        if(R<Cistern&&pan<core[R])HangTrim(960+w*.45f,2);
        DrawMasonry();
    }
    void DrawDraft(float a,float floor,bool up,bool locked,Color tint){
        if(!up){
            // A recessed, framed shaft beneath the walkable threshold.
            float depth=540-floor;
            Cutout(vaultStone,new Rect(371,2,314,307),a-44,floor,88,Max(110,depth),Dye(0x69637a));
            for(int d=-1;d<=1;d+=2)
                Support(a+d*42,floor,540,32,Dye(0xb3a99b));
        }
        for(int i=0;i<10;i++){
            float k=Repeat(clock*.68f+i*.173f,1);
            float h=up?floor-7-k*Min(184,floor):floor+2+k*(540-floor);
            Box(a+Sin(i*23+clock)*32,h,2,7,A(tint,.6f*Sin(k*PI)));
        }
        for(int d=-1;d<=1;d+=2){
            Gem(a+d*41,floor,9,tint);
            Box(a+(d<0?-40:8),floor-2,32,3,tint);
        }
        if(!locked){
            Halo(a,floor,86+9*Sin(4*clock),tint);
            if(!up)for(int j=-7;j<=7;j++)
                Box(a+j,floor+12-Abs(j)+3*Sin(clock*4),2,3,ivory);
        }
    }
}
