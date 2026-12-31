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
int visits=0;
try{
    Page("Game");
    var moves=typeof(Belfry).GetNestedType("Move",flags);
    object Boss()=>((System.Collections.IList)Field(game,"mobs"))[0];
    int Life()=>(int)Field(data,"health");
    string State(object mob)=>Field(mob,"state").ToString();
    void Tick(object mob,float time){
        Set(mob,"age",time);Call("TickBoss",mob,.008f);
    }
    object Begin(string move){
        Place(16);
        Set(game,"x",360f);Set(game,"immune",0f);
        var m=Boss();Set(m,"x",480f);
        Set(m,"human",move=="Sweep"||move=="Meteors"||move=="Cyclones");
        Call("PrepareAttack",m,Enum.Parse(moves,move));
        Check(State(m)=="Wind"&&(string)Call("Hint")!="","No telegraph "+move);
        Tick(m,(float)Field(m,"duration")*.75f);Check(Life()==6,"Hit too early "+move);
        if(move=="Dive")Check((float)Field(m,"lift")>500,"Not airborne");
        Tick(m,(float)Field(m,"duration"));
        Check(State(m)=="Attack","No attack "+move);return m;
    }
    foreach(string move in new[]{"Claw","Dive","Roar","Rocks","Sweep","Cyclones","Meteors"}){
        for(int pass=0;pass<2;pass++){
            var m=Begin(move);
            bool dodge=pass==1;
            float duration=(float)Field(m,"duration");
            switch(move){
                case "Claw":if(dodge)Set(game,"roll",.22f);break;
                case "Dive":if(dodge)Set(game,"x",578f);break;
                case "Roar":if(dodge)Set(game,"x",569f);break;
                case "Rocks":
                    float rock=(float)Call("RockX",m,2);
                    Set(game,"x",rock+(dodge?79:0));break;
                case "Sweep":
                    if(dodge)Set(game,"y",312f);else Set(game,"roll",.22f);
                    break;
                case "Cyclones":
                    Set(game,"roll",.22f);Set(game,"dir",dodge? -1:1);
                    Tick(m,430f/535f);
                    if(dodge)Tick(m,430f/535f+1.35f);
                    break;
                case "Meteors":if(dodge)Set(game,"x",755f);break;
            }
            if(move!="Cyclones")Tick(m,duration);
            Check((Life()==6)==dodge,move+" damage/dodge "+pass);
            if(move=="Roar"&&!dodge)Check((float)Field(game,"vx")< -700,"No knockback");
        }
    }
    Place(16);
    Check(Field(game,"beastRoar")!=null&&Field(game,"widowSheet")!=null,"Missing asset");
    var boss=Boss();
    Set(boss,"hp",1);Call("Wound",boss);
    Check(State(boss)=="Transform"&&!(bool)Field(data,"finished"),"Phase 1 ended game");
    Tick(boss,1.87f);Check((bool)Field(boss,"human"),"No human form");
    Set(boss,"hp",1);Call("Wound",boss);
    Check((bool)Field(data,"finished")&&Field(game,"page").ToString()=="End","No victory");
    Page("Game");Place(16);Check((int)Field(Boss(),"hp")==0,"Boss respawn");
    int total=0;
    for(int r=0;r<23;r++){
        if(r==16)continue;
        Place(r);
        var list=(System.Collections.IList)Field(game,"mobs");
        foreach(var m in list){
            total++;
            Check((float)Field(m,"level")<513,"Floating "+r);
        }
        Set(game,"immune",15f);
        for(int i=0;i<240;i++)Call("TickEnemies",.016f);
        foreach(var m in list)Check((float)Field(m,"level")<513,"Patrol fell "+r);
    }
    Place(1);
    Set(game,"x",390f);Set(game,"y",349f);Check((bool)Prop("AtLever"),"Lever");Call("PullLever");
    Place(1);Check((float)Call("FloorNear",485f,451f)==451,"No bridge");
    return total+" enemies. 7 damage + 7 evasion tests, transformation, victory, persistent kill, patrols and bridge passed.";
}finally{
    Set(game,"crossing",-1);Set(game,"page",oldPage);Set(game,"slot",oldSlot);Set(game,"saves",original);Set(game,"data",oldData);
    PlayerPrefs.DeleteKey(tempKey);PlayerPrefs.Save();
}
