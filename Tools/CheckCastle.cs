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
    Place(0);
    void AirJump(bool allowed){
        Set(game,"grounded",false);Set(game,"y",350f);Set(game,"vy",0f);Set(game,"grace",0f);Set(game,"buffer",.11f);
        Call("TickHero",.008f,0,false);
        Check(((float)Field(game,"vy")<0)==allowed,"Air jump "+allowed);
    }
    AirJump(false);
    Place(7);Set(game,"x",480f);Set(game,"y",Field(game,"lootY"));Check((bool)Prop("NearLoot"),"Feather");
    Call("Pickup");AirJump(true);AirJump(false);
    var paths=(Array)Field(game,"passages");
    int bolts=0;
    for(int i=0;i<paths.Length;i++){
        var p=paths.GetValue(i);
        int a=(int)Field(p,"a"),b=(int)Field(p,"b");
        string gate=Field(p,"gate").ToString();
        if(gate=="Bolt"){
            bolts++;Place(b);
            Check(!(bool)Call("StartCrossing",i),"Red side "+i);
        }
        if(gate=="Key"){
            Place(a);Check(!(bool)Call("StartCrossing",i),"Missing key");
            Place(12);Set(game,"x",480f);Set(game,"y",Field(game,"lootY"));Check((bool)Prop("NearLoot"),"Key");Call("Pickup");
        }
        if(gate=="Lift"){
            Place(a);Check(!(bool)Call("StartCrossing",i),"Lift without bells");
            Set(data,"bells",3);
        }
        if(gate=="Secret"){
            Place(b);Check(!(bool)Call("StartCrossing",i),"Hidden entrance");
            Set(data,"cracks",(int)Field(data,"cracks")|1<<a);
        }
        Place(a);
        for(int d=0;d<2;d++){
            int next=d==0?b:a;
            float xx=(float)p.GetType().GetMethod("X").Invoke(p,new object[]{room()});
            Set(game,"x",xx);Set(game,"y",Call("ExitY",p,room()));
            Check((float)Field(game,"y")<=500,"Missing exit floor "+i);
            if(room()==16){
                Check(!(bool)Call("StartCrossing",i),"Roof must remain sealed");
                Set(data,"finished",true);
            }
            Check((int)Call("NearbyExit")==i,"Overlapping exit "+i);
            if(xx==0||xx==(float)Prop("width"))Call("ResolveRoom");else {
                bool up=p.GetType().GetMethod("Side").Invoke(p,new object[]{room()}).ToString()=="Up";
                Call("PlayFrame",.016f,0,up,!up,!up,false,false,false,false);
            }
            Check((int)Field(game,"crossing")==i,"No departure "+i);
            float duration=(float)Prop("FadeLength");
            Call("TickCrossing",duration*.5f);
            Check(Mathf.Abs((float)Prop("Darkness")-.5f)<.01f&&room()!=next,"Fade out");
            Call("TickCrossing",duration*.5f);
            Check((float)Prop("Darkness")==1&&room()==next,"Full black "+i);
            Call("TickCrossing",.2f);
            Check(Mathf.Abs((float)Prop("Darkness")-.5f)<.01f,"Fade in");
            Call("TickCrossing",.21f);
            Check((int)Field(game,"crossing")==-1,"Stuck");
            Check((Texture2D)Field(game,"castlePlate")!=null,"Missing texture");
            float dest=(float)p.GetType().GetMethod("X").Invoke(p,new object[]{room()});
            Check((float)Field(game,"x")==Mathf.Clamp(dest,76,(float)Prop("width")-76)&& (float)Field(game,"y")<500,"Wrong end");
            data=JsonUtility.FromJson(PlayerPrefs.GetString(tempKey),journey);
            Set(game,"data",data);
            Check((int)Field(data,"entry")==i+1&&room()==next,"Save");
            visits++;
        }
    }
    Check((int)Field(data,"seen")==8388607,"Missing room");
    return "23 rooms, "+visits+" crossings, "+bolts+" bolts, key, feather, jumps and fade passed";
}finally{
    Set(game,"crossing",-1);Set(game,"page",oldPage);Set(game,"slot",oldSlot);Set(game,"saves",original);Set(game,"data",oldData);
    PlayerPrefs.DeleteKey(tempKey);PlayerPrefs.Save();
}
