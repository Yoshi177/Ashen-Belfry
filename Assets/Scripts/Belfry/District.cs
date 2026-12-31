using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public partial class Belfry
{
    // Room and passage indices are persistent in the Castle save slots.
    const int Sewer=0, Ascent=1, Surface=2, Gardens=3, Entrance=4, Reception=5,
        Cellar=6, Dungeon=7, Pantry=8, Kitchen=9, Hall=10, Gallery=11,
        Refuge=12, Lounge=13, Balcony=14, Attic=15, Roof=16, Cistern=17, Glasshouse=18, Ossuary=19, Forge=20, Archive=21, Orrery=22;
    readonly string[] names={
        "Канализация",
        "Путь на поверхность",
        "Поверхность",
        "Сады перед замком",
        "Вход в замок",
        "Приёмная в замке",
        "Подвалы с бочками вина",
        "Жуткая темница",
        "Кладовка с едой",
        "Кухня",
        "Большой зал",
        "Галерея",
        "Убежище",
        "Гостиная",
        "Балкон",
        "Чердак",
        "Крыша с боссом",
        "Затопленная цистерна","Лунная оранжерея","Костница","Литейная","Запретный архив","Обсерватория",
    };
    readonly string[] plates={
        "Sewer", "Ascent", "Surface", "Gardens", "Entrance", "Reception", "Cellar", "Dungeon",
        "Pantry", "Kitchen", "Hall", "Gallery", "Refuge", "Lounge", "Balcony", "Attic", "Roof",
        "Cistern","Glasshouse","Ossuary","Forge","Archive","Orrery"
    };
    // The first 960 units use the illustrated core of each room.
    static readonly int[] core={1760,1800,2040,1900,1730,1660,1820,1980,1750,1740,2080,1960,1480,1650,1800,1920,1280,0,0,0,0,0,0};
    const int Section=1080;
    // Left-to-right challenge order. Indices persist in patrol and discovery saves.
    static readonly string[] paths={"gsrct","tpcgr","rgacpt","psgctra","atcgp","pgcar","gavctr","gsacvpt","tratc","vsgcpat","aspcbgv","pgtcva","h","avcgt","tsgcpbv","vpctga","","rtz","pgz","tgz","vgz","apz","tvz"};
    static int Span(int room)=>core[room]+Section*paths[room].Length;
    static float Centre(int room,char kind)=>core[room]+Section*(paths[room].IndexOf(kind)+.5f);
    static readonly int[] vaultParents={Sewer,Gardens,Dungeon,Kitchen,Hall,Balcony};
    const int VaultStart=22;
    float width=>Span(R);
    int FlaskLimit=>Has(Glasshouse)?3:2;
    bool Dead(int id)=>id>=64?(data.patrols[R]&(1<<(id-64)))!=0:id<32?(data.killed&(1<<id))!=0:(data.upperKills&(1<<(id-32)))!=0;
    void MarkDead(int id){
        if(id>=64)data.patrols[R]|=1<<(id-64);
        else if(id<32)data.killed|=1<<id;
        else data.upperKills|=1<<(id-32);
    }

    enum ExitSide { Left, Right, Up, Down }
    enum Gate { Free, Bolt, Key, Lift, Secret }
    readonly struct Passage
    {
        public readonly int a,b,ax,bx;
        public readonly ExitSide sideA,sideB;
        public readonly Gate gate;
        public Passage(int a,int b,ExitSide sideA=ExitSide.Right,ExitSide sideB=ExitSide.Left,
                       int ax=0,int bx=0,Gate gate=Gate.Free){
            this.a=a;this.b=b;this.sideA=sideA;this.sideB=sideB;
            this.ax=ax;this.bx=bx;this.gate=gate;
        }
        public bool At(int r)=>r==a||r==b;
        public int Other(int r)=>r==a?b:a;
        public ExitSide Side(int r)=>r==a?sideA:sideB;
        public float X(int r){
            switch(Side(r)){
                case ExitSide.Left:return 0;
                case ExitSide.Right:return Span(r);
                default:return r==a?ax:bx;
            }
        }
    }

    // Bolts always open from a (black) toward b (red). Parallel shafts have separate arrivals.
    static Passage Shaft(int lower,int upper,int x,int landing,Gate gate=Gate.Free)=>
        new Passage(lower,upper,ExitSide.Up,ExitSide.Down,x,landing,gate);
    static Passage Vault(int vault)=>Shaft(vault,vaultParents[vault-Cistern],125,
        (int)Centre(vaultParents[vault-Cistern],'s'),Gate.Secret);
    readonly Passage[] passages={
        new Passage(Sewer,Ascent),
        Shaft(Ascent,Surface,Span(Ascent)-135,112),
        new Passage(Surface,Gardens),
        new Passage(Gardens,Entrance),
        new Passage(Entrance,Reception),
        Shaft(Cellar,Reception,152,Span(Reception)-180),
        Shaft(Dungeon,Cellar,245,Span(Cellar)-160),
        Shaft(Dungeon,Pantry,Span(Dungeon)-165,220),
        new Passage(Pantry,Cellar,ExitSide.Left,ExitSide.Right,gate:Gate.Bolt),
        new Passage(Pantry,Kitchen,ExitSide.Right,ExitSide.Down,bx:270),
        Shaft(Kitchen,Lounge,Span(Kitchen)-150,Span(Lounge)-180),
        new Passage(Gallery,Lounge),
        Shaft(Hall,Gallery,205,205),
        Shaft(Hall,Gallery,Span(Hall)-150,Span(Gallery)-190),
        new Passage(Hall,Kitchen,gate:Gate.Bolt),
        new Passage(Hall,Reception,ExitSide.Left,ExitSide.Right,gate:Gate.Bolt),
        new Passage(Refuge,Gallery),
        new Passage(Refuge,Reception,ExitSide.Down,ExitSide.Up,Span(Refuge)-175,670,Gate.Bolt),
        Shaft(Gallery,Attic,1000,Span(Attic)-290,Gate.Key),
        new Passage(Attic,Balcony),
        new Passage(Balcony,Lounge,ExitSide.Down,ExitSide.Up,Span(Balcony)-160,259,Gate.Bolt),
        new Passage(Attic,Roof,ExitSide.Up,ExitSide.Left,250,0,Gate.Lift),
        Vault(Cistern),Vault(Glasshouse),Vault(Ossuary),Vault(Forge),Vault(Archive),Vault(Orrery)
    };
    bool Opened(int i)=>passages[i].gate==Gate.Secret?Discovered(passages[i].a):passages[i].gate!=Gate.Bolt||(data.openDoors&(1<<i))!=0;
    bool Blocked(int i,int room){
        var p=passages[i];
        if(room==Roof&&!data.finished)return true;
        if(p.gate==Gate.Secret)return !Discovered(p.a)&&room!=p.a;
        if(p.gate==Gate.Lift&&room==Attic)return data.bells!=3&&!data.finished;
        if(p.gate==Gate.Key)return !Has(Refuge);
        return !Opened(i)&&room==p.b;
    }
    string Destination(Passage p)=>p.gate==Gate.Lift&&R==Attic?"Лифт на крышу":names[p.Other(R)];
    int NearbyExit(){
        for(int i=0;i<passages.Length;i++){
            var p=passages[i];
            if(p.gate==Gate.Secret&&!Opened(i))continue;
            if(!p.At(R)||Abs(p.X(R)-x)>=(Vertical(p.Side(R))?46:110))continue;
            if(Abs(y-ExitY(p,R))<(Vertical(p.Side(R))?25:EdgeTolerance))return i;
        }
        return -1;
    }
    float EdgeTolerance=>R==Ascent||R==Sewer?72:105;
    float ExitY(Passage link,int room){
        var side=link.Side(room);
        int target=room==Sewer?270:room==Ascent?(side==ExitSide.Right?259:464):442;
        // Jump from the highest ledge at a rising draft. Drop from the floor at a vent.
        if(side==ExitSide.Up||link.gate==Gate.Secret)target=0;
        return FloorNear(link.X(room),target);
    }
    static bool Vertical(ExitSide side)=>side==ExitSide.Up||side==ExitSide.Down;
    int crossing=-1;
    float travelTime,departureX,departureY,landingY;
    bool arrived;
    float FadeLength=>passages[crossing].gate==Gate.Lift?.65f:.33f;
    float Darkness=>SmoothStep(0,1,arrived?1-travelTime/.4f:travelTime/FadeLength);

    bool StartCrossing(int i){
        var p=passages[i];
        if(crossing>=0||!p.At(R)||Blocked(i,R))return false;
        crossing=i;travelTime=0;arrived=false;
        departureX=x;departureY=y;
        if(!Opened(i)||p.gate==Gate.Lift)Sound(Fx.Stone);
        return true;
    }
    void TickCrossing(float dt){
        travelTime+=dt;
        if(!arrived){
            var p=passages[crossing];
            float progress=SmoothStep(0,1,travelTime/FadeLength);
            var side=p.Side(R);
            if(Vertical(side)){
                if(Abs(departureX-p.X(R))<100)x=Lerp(departureX,p.X(R),progress);
                y=Lerp(departureY,side==ExitSide.Up?-25:646,progress);
            }else x=Lerp(departureX,p.X(R)+(side==ExitSide.Left?-32:32),progress);
            if(travelTime<FadeLength)return;
            if(p.gate==Gate.Bolt)data.openDoors|=1<<crossing;
            data.atShrine=false;
            Enter(p.Other(R),crossing+1);
            arrived=true;travelTime=0;landingY=y;
        }
        if(arrived){
            var side=passages[crossing].Side(R);
            if(Vertical(side)){
                float q=Clamp01(travelTime/.4f);
                y=Lerp(side==ExitSide.Up?-10:625,landingY,1-(1-q)*(1-q));
            }
            if(travelTime>=.4f){y=landingY;crossing=-1;}
        }
    }
    void Arrive(int entry){
        x=63;dir=1;y=FloorNear(x,R==Sewer?365:442);
        if(entry<=0||entry>passages.Length)return;
        var p=passages[entry-1];
        if(!p.At(R))return;
        x=Clamp(p.X(R),76,width-76);
        y=FloorNear(x,ExitY(p,R));
        dir=x>width*.5f?-1:1;
    }
    bool UseShaft(bool jump,bool down){
        if(!grounded||roll>0||stun>0)return false;
        int i=NearbyExit();
        if(i<0)return false;
        var side=passages[i].Side(R);
        if(side==ExitSide.Up&&jump&&!down||side==ExitSide.Down&&down){
            if(!StartCrossing(i))return false;
            Sound(side==ExitSide.Up?Fx.Leap:Fx.Boot);
            return true;
        }
        return false;
    }
}
