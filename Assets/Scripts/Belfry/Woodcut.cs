using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// Printing blocks, rag paper and the small votive bell shared by the folios.
public partial class Belfry {
    readonly Color vellum=Dye(0xdbc69e), soot=Dye(0x251f19), umber=Dye(0x574534),
        rust=Dye(0x852d23), ruleInk=Dye(0x9e825d), iron=Dye(0x434842);
    Texture2D leaf,rag,seal,hem,pennant;
    readonly Dictionary<string,Texture2D> blocks=new Dictionary<string,Texture2D>();
    // The rays stay stitched to the cloth while the eyelids open one row at a time.
    readonly Texture2D[] iris=new Texture2D[11];
    Texture2D Embroider(int aperture){
        return Print(55,75,(i,j)=>{
            int dx=i-27,dy=j-37,x=Abs(dx),y=Abs(dy);
            int lid=RoundToInt(aperture*(1-x*x/529f));
            Color thread=(i+j)%4==0?vellum:gold;
            if(x<=23&&y<=lid+2){
                if(y==lid+2||x==23)return soot;
                if(y>=lid)return dy>0?gold:ivory;
                int r=x*x+y*y;
                if(dx>=-4&&dx<=-2&&dy>=-4&&dy<=-2)return ivory;
                if(r<27||r>=96)return soot;
                if(r<60)return dy>0?red:rust;
                return dy>0?gold:thread;
            }
            if(x<=25&&y==14-x*x/52)return gold;
            if(x<2&&y>16&&y<37)return x==0?ivory:gold;
            if(Abs(y-28)+x*2<=5)return thread;
            if(y>=15&&y<=25&&x==y/3)return thread;
            if(y>=12&&y<=22&&x==y*2/3)return gold;
            if(y>=9&&y<=16&&x==y+7)return thread;
            if(x>23&&y==0)return ivory;
            if(x+y==27&&x>21)return gold;
            return Color.clear;
        });
    }
    void FreePrint(){
        foreach(var frame in iris)if(frame)Destroy(frame);
        foreach(var img in blocks.Values)Destroy(img);
        blocks.Clear();
        foreach(var tex in new[]{leaf,rag,seal,hem,pennant})if(tex)Destroy(tex);
    }
    Texture2D Print(int w,int h,System.Func<int,int,Color> paint){
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        var dots=new Color32[w*h];
        for(int j=0;j<h;j++)for(int i=0;i<w;i++)dots[(h-1-j)*w+i]=paint(i,j);
        tex.SetPixels32(dots);tex.Apply(false,true);return tex;
    }
    void CutPaper(){
        for(int i=0;i<iris.Length;i++)iris[i]=Embroider(i);
        var rng=new System.Random(720);
        float Rough(int p,int k)=>1+Floor(2.4f*PerlinNoise(p*.125f,k)+1.4f*PerlinNoise(p*.58f,k+2));
        leaf=Print(464,262,(i,j)=>{
            float edgeX=Min(i-Rough(j,13),463-i-Rough(j,17));
            float edgeY=Min(j-Rough(i,4),261-j-Rough(i,7));
            float d=Min(edgeX,edgeY);
            if(d<0||edgeX+edgeY<4||i>444&&j>240&&i+j>706)return Color.clear;
            float blot=PerlinNoise(i*.035f,j*.04f);
            float fibre=PerlinNoise(i*.13f,j*.78f);
            float k=.93f+.1f*blot+.054f*fibre+.066f*((float)rng.NextDouble()-.5f);
            if(rng.Next(90)==0)k-=.09f;
            k-=.19f*Max(0,1-d/17f)*(.52f+blot);
            if(d==0)k=.52f;
            if(d==1)k=1.07f;
            if(i+j>690&&i>424)k*=.79f;
            Color c=vellum*k;c.a=1;return c;
        });
        rag=Print(182,26,(i,j)=>{
            int dx=Min(i,181-i);
            int notch=i>90?12-Abs(j-12):Abs(j-12)/3;
            if(dx<notch+rng.Next(3)||j==0||j==25)return Color.clear;
            float k=.8f+.17f*(float)rng.NextDouble()+.06f*Sin(.32f*i);
            if(j==1||j==23)k=1.18f;
            if(j==24)k=.52f;
            Color c=Dye(0xa33b2c)*k;c.a=1;return c;
        });
        seal=Print(32,34,(i,j)=>{
            float x=i-15.5f,y=j-15.5f,d=Sqrt(x*x+y*y),wave=Sin(6*Atan2(y,x))*.83f;
            if(d+wave>15.1f)return (i-20)*(i-20)+(j-30)*(j-30)<10?rust:Color.clear;
            bool light=x+y<0;
            if(d+wave>13.3f)return light?Dye(0xc15a37):Dye(0x54211b);
            if(d>=11&&d<12.5f)return light?Dye(0x562018):Dye(0xd26b47);
            if(d<10&&(Abs(x)<1.7f&&j>6&&j<24||j==20&&Abs(x)<8||j>9&&j<20&&Abs(x)<3+.31f*(j-10)))
                return j==20||x< -2?Dye(0xd77145):Dye(0x5c211e);
            return rng.Next(8)==0?Dye(0x97392a):rust;
        });
        pennant=Print(66,146,(i,j)=>{
            int dx=Min(i,65-i);
            int slit=145-dx/2;
            if(j>slit)return Color.clear;
            if(j==slit||dx==2)return gold;
            float weave=.9f+Sin(i*.3f+j*.013f)*.1f+.1f*(float)rng.NextDouble();
            if(dx<2||j==slit-1)weave*=.62f;
            Color c=rust*weave;c.a=1;return c;
        });
        hem=Print(225,270,(i,j)=>{
            // Hanging cloth on the left of the title illustration.
            float edge=203+6*Sin(j*.04f)+4*Sin(j*.1f)-Max(0,j-201)*.23f;
            float distance=edge-i+rng.Next(4);
            if(distance<0)return Color.clear;
            if(distance<2)return Dye(0x151713);
            if(distance>5&&distance<7)return j%11<8?Dye(0x766345):Dye(0x453924);
            float weave=.85f+.2f*Sin(i*.096f+Sin(j*.03f))+.11f*Sin(i*.31f)+rng.Next(4)*.03f;
            if((i+j)%4==0)weave+=.08f;
            if(i<10||distance<12)weave*=.69f;
            var c=Dye(0x22241f)*weave;c.a=1;return c;
        });
    }
    void Sheet(float a,float b,float w,float h,bool fold=false){
        Pic(leaf,a+5,b+7,w,h,Dye(0x171710));
        Pic(leaf,a,b,w,h,Color.white);
        if(fold){
            Box(a+w*.5f-3,b+9,3,h-19,A(umber,.18f));
            Box(a+w*.5f,b+9,2,h-19,A(ivory,.32f));
        }
    }
    void Bookmark(float a,float b,float length){
        Box(a+3,b,27,length,A(soot,.41f));Box(a,b,26,length,rust);
        Box(a+4,b,1,length,Dye(0xbc6745));Box(a+21,b,1,length,Dye(0xba6746));
        for(int j=0;j<6;j++){
            Box(a,b+length+2*j,13-2*j,2,rust);
            Box(a+13+2*j,b+length+2*j,13-2*j,2,rust);
        }
    }
    void Seal(float a,float b,float d){
        Pic(seal,a-d*.5f+2,b-d*.5f+3,d,d,A(soot,.7f));
        Pic(seal,a-d*.5f,b-d*.5f,d,d,Color.white);
    }
    void Etch(float a,float b,float w,Color tint){
        Box(a,b,w,1,tint);
        for(int j=0;j<6;j++){
            Box(a+j*5,b+2,4,1,A(tint,.55f));Box(a+w-j*5-4,b+2,4,1,A(tint,.55f));
        }
    }
    bool TurnLeafHit=>Inside(270,476,198,41);
    bool ReturnHit=>Inside(481,476,208,41);
    void FolioLinks(){
        bool map=page==Page.Map;
        Word(map?Bind("L    Проходы","RB    Проходы"):Bind("M    Карта","View    Карта"),270,484,198,17,TurnLeafHit?rust:soot,true);
        Word(Bind(map?"M   /   Esc    Вернуться":"L   /   Esc    Вернуться","B    Вернуться"),481,484,208,17,ReturnHit?rust:soot,true);
        if(TurnLeafHit||ReturnHit)Box(TurnLeafHit?318:517,513,TurnLeafHit?102:136,2,rust);
    }
    void ReturnMark(float a,float b){
        Color c=Inside(a,b,30,30)?rust:umber;
        Box(a+5,b+14,22,2,c);
        for(int j=0;j<5;j++){
            Box(a+5+2*j,b+13-2*j,3,2,c);Box(a+5+2*j,b+15+2*j,3,2,c);
        }
    }
    // Eight-column relief alphabet. One row of the punch is stored in each byte.
    readonly string[] punches={
        "18383c3466667ec3c3c3e7","ff636260607c66636366fc","fc666363667c66636366fc","ff636260606060606060f0",
        "3e1616161616363666ffc3","ff636260647c64606263ff","db5a5a3c18183c5a5a5adb","7cce86060c380c0686ce7c",
        "e76363676f6b7b736363e7","5a18e763676f6b7b7363e7","e7666c6870786c666663e7","3f131313133333336363c7",
        "c3e7e7dbdbdbc3c3c3c3e7","e7636363637f63636363e7","3c66c3c3c3c3c3c3c3663c","ff636363636363636363e7",
        "fc666363637e60606060f0","3e63c1c0c0c0c0c0c1633e","ffdb99181818181818183c","e763636336361c0c183070",
        "187edbdbdbdbdb7e18183c","e763663c18183c6663c3e7","e66363636363636363ff03","e763636363633f03030307",
        "dbdbdbdbdbdbdbdbdbdbff","dbdbdbdbdbdbdbdbdbff03","f0303030303e333333337e","e3636363637965656565fb",
        "f0606060607e63636366fc","7cce8606063e060686ce7c","ee5b5b5b7b5b5b5b5b5bee","3f666363633f1b336363e7"
    };
    void Type(string text,float x0,float y0,int step,Color tint,bool centered=true){
        if(!blocks.TryGetValue(text,out var tex)){
            string line=text.ToUpperInvariant().Replace('Ё','Е');
            tex=Print(line.Length*10-2,11,(i,j)=>{
                int n=line[i/10]-'А';
                if(n<0||n>31||i%10>=8)return Color.clear;
                var rows=punches[n];
                int Hex(char ch)=>ch>='a'?ch-'a'+10:ch-'0';
                int bits=Hex(rows[j*2])*16+Hex(rows[j*2+1]);
                return (bits&(128>>(i%10)))!=0?Color.white:Color.clear;
            });
            blocks.Add(text,tex);
        }
        Pic(tex,x0-(centered?tex.width*step/2:0),y0,tex.width*step,tex.height*step,tint);
    }
}
