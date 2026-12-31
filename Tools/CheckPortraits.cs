// Run from the project root in Play Mode.
// unity command script eval --file Tools/CheckPortraits.cs --result-only
using UnityEngine;
using System;
using System.Reflection;
using System.Linq;
var game=UnityEngine.Object.FindAnyObjectByType<Belfry>();
if(!game||!Application.isPlaying)throw new InvalidOperationException("Run the Belfry scene in Play Mode.");
const BindingFlags all=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
object Field(object x,string key)=>x.GetType().GetField(key,all).GetValue(x);
if(Field(game,"knightRig")==null)game.ScrubPrologue(93.61f);
var grid=Field(game,"p");
var kind=typeof(Belfry).GetNestedType("Expression",all);
foreach(bool bard in new[]{false,true}){
    string actor=bard?"bardRig":"knightRig";
    var pattern=Field(Field(game,actor),"bust");
    void Paint(float blink,float look,float voice,float smile){
        var e=Activator.CreateInstance(kind);
        kind.GetField("blink",all).SetValue(e,blink);
        kind.GetField("look",all).SetValue(e,look);
        kind.GetField("voice",all).SetValue(e,voice);
        kind.GetField("smile",all).SetValue(e,smile);
        pattern.GetType().GetMethod("PoseFace",all).Invoke(pattern,new object[]{grid,bard,e});
    }
    Paint(0,0,0,0);
    var levels=(int[][])Field(pattern,"colour");
    var original=(int[])Field(pattern,"resting");
    var saved=levels.Select(l=>l.ToArray()).ToArray();
    void Check(bool ok,string msg){if(!ok)throw new Exception(actor+" "+msg);}
    Check(saved[0].SequenceEqual(original),"neutral face differs from original");
    int w=((int[])Field(pattern,"stride"))[0],x0=(int)Field(pattern,"x0"),y0=(int)Field(pattern,"y0");
    try{
        for(int i=0;i<4;i++){
            Paint(i==0?1:0,i==1?.9f:0,i==2?1:0,i==3?1:0);
            for(int j=0;j<=2;j++)Check(!levels[j].SequenceEqual(saved[j]),"missing movement "+i+" at level "+j);
            for(int k=0;k<original.Length;k++){
                if(original[k]==levels[0][k])continue;
                int x=k%w+x0,y=k/w+y0;
                Check(original[k]!=0 && levels[0][k]!=0,"silhouette changed at "+x+","+y);
                Check(i<2?Math.Abs(x-(bard?224:190))<=13&&Math.Abs(y-(bard?162:135))<=11:
                    Math.Abs(x-(bard?218:192))<=12&&Math.Abs(y-(bard?192:166))<=8,"unexpected detail outside features");
            }
        }
        Paint(1,.8f,1,1);
        Paint(0,0,0,0);
        for(int j=0;j<levels.Length;j++)Check(levels[j].SequenceEqual(saved[j]),"residual pixels at level "+j);
    }finally{Paint(0,0,0,0);}
}
return "PASS - both original portraits, eyelids, gaze, speech, smile, contours and neutral restoration";
