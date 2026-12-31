using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using System.Collections.Generic;

public partial class Belfry
{
    const float ground=442;
    int R=>data.room;
    bool Has(int n)=>(data.taken&(1<<n))!=0;
    int Hearts=>6+(Has(Cistern)?1:0)+(Has(Orrery)?1:0);
    float x,y,vx,vy,immune,cool,notice,titleTimer,grace,buffer;
    int dir; bool grounded,extra;
    float lootX,lootY;
    string note;
    readonly List<Mob> mobs=new List<Mob>();
    void Guard(float pos,int kind,float left,float right,float height=ground){
        // Preserve the two original kill bits per room for existing saves.
        int id=patrolID>=0?64+patrolID:mobs.Count<2?R*2+mobs.Count:34+R;
        int hp=kind==2?StoneHP:kind==1?(R>=Cellar?7:5):3;
        var enemy=new Mob{home=pos,x=pos,type=kind,id=id,max=hp,hp=Dead(id)?0:hp,sign=-1,
            leftLimit=left,rightLimit=right,level=FloorNear(pos,height)};
        if(enemy.Boss)enemy.Set(Intent.Rest,1.35f);
        mobs.Add(enemy);
    }
    void Enter(int room,int entry){
        data.room=room;data.entry=entry;data.seen|=1<<room;
        if(data.patrols==null||data.patrols.Length<names.Length)System.Array.Resize(ref data.patrols,names.Length);
        mobs.Clear();BuildStage();
        Arrive(entry);
        if(data.atShrine&&paths[R].Contains("c")){x=Centre(R,'c');y=400;dir=1;}
        PrepareDepths();
        scroll=Clamp(x-480,0,width-960);
        wingPlate=room>=Roof?null:Resources.Load<Texture2D>("Castle/"+plates[R]);
        grounded=extra=true;vx=vy=notice=cool=buffer=grace=0;ResetCombat();
        immune=1;titleTimer=3;
        safeX=x;safeY=y;
        if(room==Refuge){data.health=Hearts;data.flasks=FlaskLimit;}
        if(room==Roof){
            PrepareBossArt();titleTimer=0;
            if(!data.finished){data.health=Hearts;data.flasks=FlaskLimit;}
        }
        castlePlate=Resources.Load<Texture2D>("CastleStages/"+plates[R]);
        Save();
    }
    void Tell(string s){note=s;notice=3.6f;}
    bool ContainsLoot=>R==Dungeon||R==Refuge;
    bool NearLoot=>ContainsLoot&&!Has(R)&&Abs(x-lootX)<49&&Abs(y-lootY)<24;
    string Hint(){
        if(InBattle)return BossHint(mobs[0]);
        if(!grounded)return "";
        string prompt=ExploreHint();
        if(prompt!="")return prompt;
        if(AtLever)return Bind("[ E ]   Опустить мост","[ Y ]   Опустить мост");
        if(NearLoot)return Bind("[ E ]   ","[ Y ]   ")+(R==Dungeon?"Перо   ·   Двойной прыжок":"Ключ от чердака");
        int i=NearbyExit();
        if(i<0)return "";
        var p=passages[i];
        if(Blocked(i,R)&&p.gate==Gate.Lift)return BellHint();
        if(Blocked(i,R))return p.gate==Gate.Key?"Нужен ключ из Убежища":"Засов с другой стороны   ·   "+names[p.a];
        string key=p.Side(R) switch {
            ExitSide.Left=>Bind("A","Влево"),ExitSide.Right=>Bind("D","Вправо"),
            ExitSide.Up=>Bind("Пробел","A"),_=>Bind("S","Вниз")
        };
        return "[ "+key+" ]   "+(Opened(i)?"":"Открыть проход   ·   ")+Destination(p);
    }
    void Pickup(){
        data.taken|=1<<R;data.found|=1<<R;
        Chime(4);
        Tell(R==Dungeon?Bind("Двойной прыжок   ·   Нажмите пробел ещё раз в воздухе","Двойной прыжок   ·   Нажмите A в воздухе"):
            "Ключ от чердака   ·   Подъём из Галереи открыт");
        Save();
    }
    void Step(float dt){
        int axis=(Hold(Key.A)||Hold(Key.LeftArrow)?-1:0)+(Hold(Key.D)||Hold(Key.RightArrow)?1:0);
        PlayFrame(dt,axis,JumpPressed,Hit(Key.S)||Hit(Key.DownArrow)&&(!padMode||axisDownPressed),Hold(Key.S)||Hold(Key.DownArrow),
            Hit(Key.E),Hit(Key.Q),DodgePressed,SwingPressed);
    }

    // One frame of input for both the live controller and recorded test runs.
    void PlayFrame(float dt,int axis,bool jump,bool down,bool drop,bool use,bool heal,bool dodge,bool attack){
        if(crossing>=0){TickCrossing(dt);return;}
        data.seconds+=dt;
        if(UseShaft(jump&&!drop,down))return;
        if(use&&InteractDepths()&&crossing>=0)return;
        if(use&&AtLever)PullLever();
        if(use&&roll<=0&&stun<=0&&NearLoot)Pickup();
        if(heal&&stun<=0&&data.flasks>0&&data.health<Hearts){data.flasks--;data.health=Min(Hearts,data.health+4);Chime(4);Save();}
        if(dodge)rollRequest=.16f;
        if(attack)QueueBlade();
        if(jump)buffer=.13f;
        Advance(dt,axis,drop);
        // Bias the view toward a distant caster while keeping room behind the player to roll.
        float focus=InBattle?x+Clamp((mobs[0].x-x)*.44f,-270,270):x;
        scroll=Lerp(scroll,Clamp(focus-480,0,width-960),1-Exp(-dt*9));
    }

    // Substep movement and combat together, including on slow frames. Read input once per frame.
    void Advance(float dt,int axis,bool drop){
        int count=CeilToInt(dt*120);
        float h=dt/Max(1,count);
        int start=R;
        for(int i=0;i<count&&page==Page.Game&&start==R&&crossing<0;i++){
            shake=Max(0,shake-h*34);
            if(freeze>0){freeze-=h;continue;}
            sim+=h;
            for(int j=sparks.Count-1;j>=0;j--)
                if(sim-sparks[j].time>=sparks[j].life)sparks.RemoveAt(j);
            immune-=h;notice-=h;titleTimer-=h;cool-=h;
            TickHero(h,axis,drop);
            CheckFooting();
            if(page==Page.Game)TickDepths();
            if(page!=Page.Game)return;
            ResolveRoom();
            if(crossing<0&&page==Page.Game)TickEnemies(h);
        }
    }

    void ResolveRoom(){
        if(x<12||x>width-12){
            int i=NearbyExit();
            if(i>=0&&!Vertical(passages[i].Side(R))&&StartCrossing(i))return;
            x=Clamp(x,12,width-12);
        }
    }
}
