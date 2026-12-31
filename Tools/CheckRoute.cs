using UnityEngine;
using System;
using System.Reflection;
var game=UnityEngine.Object.FindAnyObjectByType<Belfry>();
if(!game||!Application.isPlaying)throw new Exception("Open Belfry in Play Mode");
const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
object Field(object o,string n)=>o.GetType().GetField(n,flags).GetValue(o);
void Set(object o,string n,object v)=>o.GetType().GetField(n,flags).SetValue(o,v);
object Call(string n,params object[] args)=>game.GetType().GetMethod(n,flags).Invoke(game,args);
object Prop(string n)=>game.GetType().GetProperty(n,flags).GetValue(game);
void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
var pages=typeof(Belfry).GetNestedType("Page",flags);
void Page(string name)=>Call("Go",Enum.Parse(pages,name));
var journey=typeof(Belfry).GetNestedType("Journey",flags);
string tempKey=(string)Call("FileKey",3);
Check(!PlayerPrefs.HasKey(tempKey),"Test save already exists");
var original=Field(game,"saves");
var oldData=Field(game,"data");
var oldSlot=Field(game,"slot");
var oldPage=Field(game,"page");
Check(oldPage.ToString()=="Title","Use from title screen");
var data=Activator.CreateInstance(journey);
Set(game,"saves",Array.CreateInstance(journey,4));Set(game,"slot",3);
Set(game,"data",data);
Set(data,"noTips",true);
int room()=> (int)Field(data,"room");
void Place(int r){Call("Enter",r,0);Check((Texture2D)Field(game,"castlePlate")!=null,"Missing background "+r);}
// No teleports, stat overrides or scripted hits after the new game starts.
try{
    Page("Game");
    Place(0);
    float X()=>(float)Field(game,"x");
    float Y()=>(float)Field(game,"y");
    bool On()=> (bool)Field(game,"grounded");
    string Where()=>room()+" @ "+X()+", "+Y();

    // Drive the same actions as Step at 50 Hz. The prologue and help cards are skipped.
    const float dt=.02f;
    var log=new System.Text.StringBuilder();
    int hits=0,used=0,dead=0,frames=0;
    int HP()=> (int)Field(data,"health");
    int Pots()=> (int)Field(data,"flasks");
    float F(string name)=>(float)Field(game,name);
    float V(object o,string name)=>(float)Field(o,name);
    string PageNow()=>Field(game,"page").ToString();
    System.Collections.IList Enemies()=>(System.Collections.IList)Field(game,"mobs");
    bool Transit()=>(int)Field(game,"crossing")>=0;
    void Info(string what)=>log.AppendLine($"{frames*dt:F1}s {what} HP={HP()} flasks={Pots()} losses={hits} used={used} kills={dead}");
    void Frame(int axis=0,bool jump=false,bool down=false,bool use=false,bool dodge=false,bool attack=false,bool heals=true){
        int hp=HP(),pots=Pots();
        bool healing=heals&&hp<=2&&pots>0;
        int n=room(),before=0;
        foreach(var m in Enemies())if((int)Field(m,"hp")>0)before++;
        Call("PlayFrame",dt,axis,jump,down,down,use,healing,dodge,attack);
        frames++;
        if(room()!=n)return;
        if(pots>Pots()){used++;hp=Math.Min((int)Prop("Hearts"),hp+4);}
        if(PageNow()=="Lost"){Info("DEATH at "+Where());throw new Exception("Death "+Where()+" after "+frames*dt);}
        if(HP()<hp){hits+=hp-HP();Info("Hit "+Where());}
        foreach(var m in Enemies())if((int)Field(m,"hp")>0)before--;
        dead+=before;
    }
    void Travel(float dest,bool jump=false,bool twice=false,bool fight=true){
        int air=0;
        for(int i=0;i<1000;i++){
            float d=dest-X(),speed=F("vx");
            int axis=Math.Abs(d)<6||d*speed>0&&Math.Abs(d)<speed*speed/5500?0:Math.Sign(d);
            bool swing=false,evade=false;
            bool leap=jump&&i==0||twice&&air==18;
            if(fight&&On()&&!leap){
                float best=120;
                foreach(var m in Enemies()){
                    float gap=V(m,"x")-X();
                    if((int)Field(m,"hp")<=0||Math.Abs(V(m,"level")-Y())>52||Math.Abs(gap)>best)continue;
                    best=Math.Abs(gap);axis=Math.Sign(gap);swing=true;
                    // Intentionally miss every other guard's windup to exercise flask use.
                    if((int)Field(m,"type")==1&&room()>=6&&((int)Field(m,"id")%2==0||(int)Field(m,"id")>=64)&&Field(m,"state").ToString()=="Wind"&&V(m,"age")>.23f&&V(m,"duration")-V(m,"age")<.14f&&F("cool")<=0)evade=true;
                }
            }
            if(!swing&&i>3&&On()&&Math.Abs(dest-X())<8&&Math.Abs(speed)<6&&F("strike")<=0&&F("stun")<=0&&F("roll")<=0&&F("freeze")<=0)return;
            Frame(axis,leap,dodge:evade,attack:!evade&&swing&&i%8==0);
            if(!On())air++;
            if(Transit())throw new Exception("Unexpected edge at "+Where());
        }
        throw new Exception(" Missed "+dest+" in "+Where());
    }
    void Edge(int next,int side=0){
        if(side==0){
            bool up=room()==1||room()==7||room()==9||room()==10||room()==11&&next==15||room()==15;
            Frame(jump:up,down:!up);
        }
        else for(int i=0;i<105&&!Transit();i++)Frame(side);
        for(int i=0;i<80&&Transit();i++)Frame();
        if(room()!=next)throw new Exception(" No exit to "+next+" in "+Where());
        Info("Enter "+room());
    }
    void Take(){
        Check((bool)Prop("NearLoot"),"Loot "+Where());
        Frame(use:true);
    }
    // Set to false to skip the six vaults and deliberate shard detours.
    bool explore=true;
    float Width()=>(float)Prop("width");
    void Cross(){
        for(int i=0;i<80&&Transit();i++)Frame();
    }
    void Sections(bool reverse=false){
        int r=room();
        int start=((int[])Field(game,"core"))[r];
        var order=((string[])Field(game,"paths"))[r];
        for(int j=0;j<order.Length;j++){
            int i=reverse?order.Length-1-j:j;
            int a=start+i*1080;
            void Walk(int u,bool jump=false,bool doubleJump=false)=>Travel(a+(reverse?1080-u:u),jump,doubleJump);
            char k=order[i];
            bool collect=explore&&r<16&&k==((string)Field(game,"glassRoutes"))[r]&&!(bool)Call("HasGlass",r);
            if(collect&&(k=='a'||k=='g'||k=='r'||k=='v')){
                bool wings=(bool)Call("Has",7);
                if(wings){
                    if(k=='g'){Walk(296);Walk(434,true,true);}
                    else {Walk(334);Walk(540,true,true);}
                }else if(k=='v'){
                    Walk(317);Walk(390,true);Walk(540,true);
                }else if(k=='a'){
                    Walk(244);Walk(287,true);Walk(462,true);Walk(540);
                }else if(k=='r'){
                    Walk(240);Walk(321,true);Walk(484,true);Walk(540);
                }else if(k=='g'){
                    Walk(224);Walk(284,true);Walk(432,true);
                }
                Check((bool)Call("HasGlass",r),"No glass "+Where());
                Walk(672,true);
            }else if(k=='t'){
                Walk(294);Walk(485,true);if(collect){Walk(540,true);Check((bool)Call("HasGlass",r),"No glass "+Where());}Walk(629);Walk(842,true);
            }else if(k=='g'){
                Walk(reverse?490:405); Walk(reverse?681:605,true);
            }else if(k=='r'||k=='p'||k=='v'){
                Walk(k=='p'?260:397);
                if(k=='p')Walk(509,true);
                else if(k=='v'){
                    Walk(398,true);Walk(531,true);Walk(748,true);
                }else Walk(606,true);
            }else if(k=='c'){
                Walk(540);Frame(use:true);
            }else if(k=='b'){
                Walk(540);Walk(540,true,true);Frame(use:true);Info("Bell "+r);
            }else if(k=='s'&&explore){
                if(r==0||r==3){Walk(325);Walk(366,true);Walk(488,true);}
                else {Walk(483);Walk(483,true,true);}
                Check(Math.Abs(Y()-210)<10,"Missed seal "+Where());
                Frame(1,attack:true);
                for(int f=0;f<27;f++)Frame();
                Walk(540);Frame(down:true);Cross();
                Check(room()>=17,"No hidden passage "+Where());
                Info("Discovered "+room());Sections();
                Check(room()==r,"No mirror "+Where());
            }else if(k=='z'){
                Walk(368);Walk(369,true);Walk(411);Walk(551,true);Walk(630);Walk(820,true);
                Check(Math.Abs(Y()-218)<10,"Missed chest "+Where());
                Frame(use:true);Check((bool)Call("Has",r),"Gift "+r);
                Info("Treasure "+r);
                for(int f=0;f<44;f++)Frame();
                Frame(use:true);Cross();return;
            }
            Walk(937);
        }
    }
    Travel(182);Travel(210,true);Travel(413);Travel(575,true);Travel(1060);Travel(1310,true);Travel(1410);Travel(1610,true);Sections();Edge(1,1);
    Travel(90);Travel(90,true);Travel(90,true);Travel(1060);Travel(1320,true);Travel(1390);Travel(1610,true);Travel(1670);Sections();Edge(2);
    Travel(1180);Travel(1390,true);Travel(1610);Travel(1800,true);Sections();Edge(3,1);
    Travel(1810);Sections();Edge(4,1);Travel(1140);Travel(1320,true);Travel(1440);Travel(1650,true);Sections();Edge(5,1);
    Travel(1290);Sections();Travel(Width()-180);Edge(6);
    Travel(1620);Sections();Edge(7);
    Travel(295);Travel(474,true);Take();Travel(1170);Travel(1410,true,true);Travel(1490);Travel(1710,true,true);Travel(1750);Sections();Travel(Width()-174,true);Edge(8);
    Travel(1660);Sections();Edge(9,1);
    Travel(1185);Travel(1230,true);Travel(1460,true,true);Travel(1510);Sections();Travel(Width()-170,true);Edge(13);
    Sections(true);Travel(96);Edge(11,-1);
    Sections(true);Travel(205);Edge(10);Travel(1730);Sections();Edge(11);
    Sections(true);Travel(94);Edge(12,-1);Travel(617);Travel(481,true);Take();
    Travel(1395);Sections();Edge(11,1);Travel(1000);Travel(1000,true,true);Edge(15);
    Travel(Width()-112);Edge(14,1);Travel(1100);Travel(1310,true,true);Travel(1410);Travel(1560,true);Sections();Edge(13);
    Travel(97);Edge(11,-1);Sections(true);Travel(1000);Travel(1000,true,true);Edge(15);
    Sections(true);Travel(634);Travel(633,true);Travel(491,true);Travel(327,true);Travel(249);Edge(16);
    var boss=Enemies()[0];bool phase=false;
    string prior="";
    int cues=0;
    for(int k=0;k<6000&&PageNow()=="Game";k++){
        float bx=V(boss,"x"),gap=bx-X(),age=V(boss,"age"),sign=V(boss,"sign");
        string state=Field(boss,"state").ToString(),move=Field(boss,"move").ToString();
        if((bool)Field(boss,"human")&&!phase){phase=true;Info("Phase II");}
        if(state=="Wind"&&prior!=state){Info(move+" "+Field(boss,"hp"));cues++;}
        prior=state;
        bool wind=state=="Wind",active=state=="Attack";
        int dir=Math.Sign(gap);
        bool jump=false,roll=false,swing=state!="Transform"&&Math.Abs(gap)<133&&k%9==0;
        if(wind&&age>.20f||active){
            float remaining=wind?V(boss,"duration")-age:-age;
            swing=false;
            if(move=="Claw"||move=="Roar"){
                dir=-(int)sign;
                if((X()-bx)*sign> -32&&remaining<.14f&&remaining>-.06f)roll=true;
                if((X()-bx)*sign< -45){dir=Math.Sign(gap);swing=k%9==0;}
            }else if(move=="Dive"||move=="Meteors"){
                float target=V(boss,"target");
                int step=target>640?-1:1;
                float dist=move=="Dive"?148:229;
                dir=(X()-target)*step<dist?step:0;
                if(move=="Meteors"&&dir==0&&Math.Abs(gap)<122){swing=k%9==0;dir=Math.Sign(gap);}
            }else if(move=="Rocks"){
                float safe=9999;
                for(int i=0;i<7;i++){
                    float spot=(float)Call("RockX",boss,i)+79;
                    if(Math.Abs(spot-X())<Math.Abs(safe-X()))safe=spot;
                }
                dir=Math.Abs(X()-safe)<19?0:Math.Sign(safe-X());
            }else if(move=="Sweep"){
                dir=Math.Abs(gap)<88?0:Math.Sign(gap);
                jump=remaining<.20f&&remaining>0&&On();
                swing=active&&age>.24f&&k%9==0;
            }else if(move=="Cyclones"){
                dir=0;
                if(active)for(int j=0;j<2;j++){
                    float dist=(X()-(float)Call("WindX",boss,j))*sign;
                    if(dist>5&&dist<145){dir=-(int)sign;roll=true;}
                }
            }
        }
        Frame(dir,jump,dodge:roll,attack:swing);
    }
    Info(PageNow()+" boss hp "+Field(boss,"hp")+" telegraphs "+cues);
    Check(phase&&PageNow()=="End"&&(bool)Field(data,"finished")&&(int)Field(data,"seen")==(explore?8388607:131071),"Incomplete: "+log);
    Check(cues>=7&&dead>20&&hits>0,"Combat regression: "+log);
    var saved=JsonUtility.FromJson(PlayerPrefs.GetString(tempKey),journey);
    Check((bool)Field(saved,"finished"),"Victory was not saved");
    return log.ToString();
}finally{
    Set(game,"crossing",-1);Set(game,"page",oldPage);Set(game,"slot",oldSlot);Set(game,"saves",original);Set(game,"data",oldData);
    PlayerPrefs.DeleteKey(tempKey);PlayerPrefs.Save();
}
