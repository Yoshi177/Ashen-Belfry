using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;

public partial class Belfry {
    int patrolID=-1;
    // Each exploration room hides one shard on an upper route.
    static readonly string glassRoutes="gratagvvrvga atv";
    int GlassCount {
        get { int n=0; for(int bits=data.glass;bits!=0;bits&=bits-1)n++;return n; }
    }
    bool HasGlass(int room)=>(data.glass&(1<<room))!=0;
    float glassX,glassY;
    bool wardUsed;
    struct Trap {
        public char kind;
        public float centre,offset;
        public float Phase(float time)=>Repeat(time+offset,kind=='v'?3.6f:3f);
        public Vector2 Blade(float time){
            float angle=.59f*Sin(Phase(time)*PI*2/3);
            return new Vector2(centre+366*Sin(angle),366*Cos(angle)-8);
        }
        public bool Touch(float u,float v,float time){
            if(kind=='p'){
                var blade=Blade(time);
                return Abs(u-blade.x)<34&&v>blade.y-24&&v<blade.y+94;
            }
            float t=Phase(time);
            return t>1.92f&&t<(kind=='v'?3.14f:2.68f)&&Abs(u-centre)<(kind=='v'?37:61)&&v>(kind=='v'?234:364);
        }
    }
    readonly List<Trap> hazards=new List<Trap>();
    readonly string[] gifts={
        "Сердце воды   ·   +1 к здоровью","Флакон розы   ·   ещё одна доза зелья",
        "Шпоры тени   ·   рывок восстанавливается быстрее","Сталь горна   ·   третий удар сильнее",
        "Трактат   ·   контрудар сильнее и доступен дольше","Сердце звезды   ·   +1 к здоровью"
    };
    float sealX,shrineX,bellX;
    int vault;
    const float ChestX=2*Section+820;
    int BellBit=>R==Hall?1:2;
    bool Discovered(int room)=>(data.cracks&(1<<room))!=0;
    bool Near(float u,float h,float dx=58)=>u>0&&Abs(x-u)<dx&&Abs(y-h)<23;
    string BellHint()=>data.bells==0?"Лифт   ·   Ударь в колокола Большого зала и Балкона":
        data.bells==1?"Нужен звон с Балкона":"Нужен звон из Большого зала";
    void BuildDepths(){
        hazards.Clear();
        vault=System.Array.IndexOf(vaultParents,R);
        if(vault>=0)vault+=Cistern;
        string order=paths[R];
        glassX=-1;wardUsed=false;
        sealX=vault<0?-1:Centre(R,'s');
        shrineX=order.Contains("c")?Centre(R,'c'):-1;
        bellX=order.Contains("b")?Centre(R,'b'):-1;
        for(int i=0;i<order.Length;i++){
            int a=core[R]+Section*i;
            char k=order[i];
            void Deck(int l,int r,int h){
                if(i==0&&l==0&&a!=0&&h==400){
                    // Bind the new stone path to the lowest playable return route.
                    float baseY=FloorNear(a-10,500);
                    if(baseY<510&&Abs(baseY-h)>10){
                        for(int j=0;j<14;j++)Flat(a+10*j,a+10*j+10,Round(Lerp(baseY,h,j/14f)));
                        l=140;
                    }
                }
                Flat(a+l,a+r,h);
            }
            void Patrol(int u,int type,int l,int r,int h=400){
                patrolID=i*2+(u>540?1:0);
                Guard(a+u,type,a+l,a+r,h);
                patrolID=-1;
            }
            if(R<Roof&&k==glassRoutes[R]&&glassX<0){
                glassX=a+(k=='g'?433:540);
                glassY=k=='g'?230:k=='t'?219:k=='a'?245:k=='v'?213:222;
                if(k=='t')Deck(452,628,219);
            }
            switch(k){
                case 'g': // broken causeway, an optional high route
                    Deck(0,435,400);Deck(565,1080,400);
                    Deck(168,312,314);Deck(351,509,230);Deck(586,743,282);
                    Patrol(844,0,752,965);
                    break;
                case 't': // raised island
                    Deck(0,320,400);Deck(425,655,326);Deck(760,1080,400);
                    Deck(168,285,308);Deck(799,929,308);
                    break;
                case 's':
                    Deck(0,1080,400);Deck(426,658,210);
                    if(R==Sewer||R==Gardens)Deck(247,402,307);
                    break;
                case 'z':
                    Deck(0,1080,400);Deck(312,466,311);Deck(508,667,228);Deck(718,980,218);
                    Patrol(508,1,274,718);
                    break;
                case 'b':
                    Deck(0,1080,400);Deck(394,686,218);Deck(130,271,309);Deck(787,949,309);
                    Patrol(514,1,262,842);
                    break;
                case 'a':
                    Deck(0,1080,400);Deck(138,328,322);Deck(423,664,245);Deck(736,914,313);
                    Patrol(342,1,95,604);Patrol(763,0,657,988);
                    break;
                case 'c':case 'h':
                    Deck(0,1080,400);Deck(112,302,325);Deck(735,950,325);
                    break;
                default:
                    Deck(0,1080,400);
                    hazards.Add(new Trap{kind=k,centre=a+540,offset=Repeat(R*.31f+i*.73f,3)});
                    if(k=='p'){Deck(130,300,314);Deck(778,957,314);}
                    if(k=='r'){Deck(200,340,306);Deck(420,650,222);Deck(732,890,309);}
                    if(k=='v'){Deck(228,410,309);Deck(450,630,213);Deck(670,852,309);}
                    break;
            }
        }
    }

    void TickDepths(){
        if(R==Roof)return;
        if(glassX>0&&!HasGlass(R)&&Abs(x-glassX)<30&&Abs(y-glassY+16)<43){
            data.glass|=1<<R;Chime(4);Impact(glassX,glassY-40,1,1,false);
            string bonus=GlassCount switch {
                5=>"   ·   видны скрытые печати",10=>"   ·   защита от первой ловушки",
                15=>"   ·   два сердца при смене формы босса",_=>""
            };
            Tell("Осколок витража   ·   "+GlassCount+" / 15"+bonus);Save();
        }
        if(vault>=0&&!Discovered(vault)&&ActiveCut&&Abs(y-210)<52&&
           (sealX-x)*dir>=-32&&(sealX-x)*dir<swings[cut].reach+19){
            data.cracks|=1<<vault;
            Impact(sealX,175,dir,2,false);Sound(Fx.Break);Tell("За печатью   ·   "+names[vault]);Save();
        }
        foreach(var trap in hazards){
            if(Abs(trap.centre-x)>270||!trap.Touch(x,y,sim))continue;
            if(Invulnerable)continue;
            if(!wardUsed&&GlassCount>=10){
                wardUsed=true;immune=1.1f;Sound(Fx.Stone);Tell("Витраж принял удар");continue;
            }
            Damage(1,Sign(x-trap.centre));
            if(page!=Page.Game)return;
        }
    }
    string ExploreHint(){
        if(Near(shrineX,400))return Bind("[ E ]   ","[ Y ]   ")+
            ((data.shrines&(1<<R))==0?"Зажечь огонь   ·   отдых и сохранение":"Сохранить у огня");
        if(Near(bellX,218))return (data.bells&BellBit)==0?Bind("[ E ]   Ударить в колокол","[ Y ]   Ударить в колокол"):"Колокол пробуждён";
        if(R>=Cistern&&Near(ChestX,218)){
            if(!Has(R))return Bind("[ E ]   Открыть ларец","[ Y ]   Открыть ларец");
            return notice>0?note:Bind("[ E ]   Вернуться через зеркало","[ Y ]   Вернуться через зеркало");
        }
        if(vault>=0&&!Discovered(vault)){
            if(Near(sealX,210,115))return Bind("Ударь мечом по трещине   ·   J","Ударь мечом по трещине   ·   X");
            if(Near(sealX,400,98))return Has(Dungeon)?"Сверху осыпается камень":"Над головой что-то мерцает";
        }
        return "";
    }
    bool InteractDepths(){
        if(!grounded||roll>0||stun>0)return false;
        if(Near(shrineX,400)){
            data.atShrine=true;
            if((data.shrines&(1<<R))==0){
                data.shrines|=1<<R;data.health=Hearts;data.flasks=Min(FlaskLimit,data.flasks+1);
            }
            Chime(4);Tell("Огонь зажжён   ·   точка возвращения");Save();return true;
        }
        if(Near(bellX,218)&&(data.bells&BellBit)==0){
            data.bells|=BellBit;shake=5;Chime(4);Sound(Fx.Quake);
            Tell(data.bells==3?"Оба колокола звучат   ·   лифт на Чердаке открыт":BellHint());
            Save();return true;
        }
        if(R<Cistern||!Near(ChestX,218))return false;
        if(Has(R))return StartCrossing(VaultStart+R-Cistern);
        data.taken|=1<<R;data.found|=1<<R;
        data.health=Hearts;data.flasks=FlaskLimit;
        Chime(4);Impact(x,y-48,1,2,false);Tell(gifts[R-Cistern]);Save();return true;
    }
}
