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
    void Move(float u,float v){Set(game,"x",u);Set(game,"y",v);}
    void Reload(){
        data=JsonUtility.FromJson(PlayerPrefs.GetString(tempKey),journey);
        Set(game,"data",data);
    }
    int HP()=>(int)Field(data,"health");
    Place(0);
    float shrine=(float)Field(game,"shrineX");
    Move(shrine,400);Set(data,"health",1);
    Check((bool)Call("InteractDepths")&&HP()==6,"Shrine heal");
    Set(game,"immune",0f);Call("Damage",6,1f,true);
    Check(Field(game,"page").ToString()=="Lost","Defeat");
    Reload();Page("Game");Place(0);
    Check((float)Field(game,"x")==shrine&&HP()==6,"Checkpoint lost after reload");
    Set(data,"health",3);Call("InteractDepths");Check(HP()==3,"Repeat healing");
    Set(data,"atShrine",false);
    Set(data,"health",6);
    foreach(var r in new[]{17,18,19,20,21,22}){
        Place(r);Move(2980,218);
        Check((bool)Call("InteractDepths"),"Chest "+r);
        Reload();Check((bool)Call("Has",r),"Gift lost "+r);
    }
    Check((int)Prop("Hearts")==8&&(int)Prop("FlaskLimit")==3&&(float)Prop("RollCooldown")<.6f&&(float)Prop("ReplyTime")>1,"Bonuses");
    Set(data,"glass",1023);Place(0);
    var trap=((System.Collections.IList)Field(game,"hazards"))[0];
    Move((float)Field(trap,"centre"),400);
    Set(game,"sim",2.3f-(float)Field(trap,"offset")+3f);Set(game,"immune",0f);
    Call("TickDepths");Check(HP()==8&&(bool)Field(game,"wardUsed"),"First trap");
    Set(game,"immune",0f);Call("TickDepths");Check(HP()==7,"Ward used twice");
    Set(data,"glass",65535^(1<<12));Place(16);Set(data,"health",3);
    var beast=((System.Collections.IList)Field(game,"mobs"))[0];
    Set(beast,"hp",1);Call("Wound",beast);Check(HP()==5,"Full window bonus");
    return "Checkpoint, limited heal, saved gifts, 8 hearts, 3 doses, dash, riposte, ward and phase healing passed";
}finally{
    Set(game,"crossing",-1);Set(game,"page",oldPage);Set(game,"slot",oldSlot);Set(game,"saves",original);Set(game,"data",oldData);
    PlayerPrefs.DeleteKey(tempKey);PlayerPrefs.Save();
}
