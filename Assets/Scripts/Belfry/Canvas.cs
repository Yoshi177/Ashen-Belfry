using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;

public partial class Belfry
{
    Texture2D city,sewer,street,vigil,portrait,bardPortrait,bard,healing,glow,shade;
    Texture2D[] knight,foe;
    Font face;
    Texture2D diamond, masonry;
    GUIStyle pen;
    readonly GUIContent proof=new GUIContent();
    Color ink=Dye(0x171812),ivory=Dye(0xf0dfbb),gold=Dye(0xd0a76c),red=Dye(0xbd4933),silver=Dye(0xbab59f);
    float scale=1;
    Vector2 offset;
    Color A(Color c,float a){c.a=Clamp01(a);return c;}
    Texture2D Slice(Texture2D src,int x0,int y0,int w,int h,bool key=false,int actor=-1){
        var result=new Texture2D(w,h,TextureFormat.RGBA32,false);
        var px=src.GetPixels(x0,src.height-y0-h,w,h);
        // The hammer head and the courier's cape cross the atlas column boundary.
        if(actor>0){
            for(int j=0;j<h;j++){
                int row=y0+h-1-j;
                int edge=row<337?759:714;
                int boundary=row<454?1113:1090;
                for(int i=0;i<w;i++){
                    int column=x0+i;
                    if(actor==1&&column>=edge||actor==2&&(column<edge||column>=boundary)||actor==3&&column<boundary)
                        px[j*w+i]=Color.clear;
                }
            }
        }
        // Keep the dark interior of the bard's cloak. Only key pixels connected to the outside.
        if(key){
            Queue<int> q=new Queue<int>();
            void Check(int i){
                var c=px[i];
                if(c.a==0||c.r>.115f||c.g>.098f||c.b>.14f)return;
                px[i]=Color.clear;q.Enqueue(i);
            }
            for(int i=0;i<w;i++){Check(i);Check(w*(h-1)+i);}
            for(int j=0;j<h;j++){Check(j*w);Check(j*w+w-1);}
            while(q.Count>0){int i=q.Dequeue();
                if(i%w!=0)Check(i-1);if(i%w!=w-1)Check(i+1);
                if(i>=w)Check(i-w);if(i<px.Length-w)Check(i+w);
            }
        }
        bool scenery=src.name=="Gates"||src.name=="Steeples";
        bool town=scenery||src.name=="Citizens";
        if(src.name!="Districts")for(int i=0;i<px.Length;i++){
            var c=px[i];
            if(c.a<.34f){px[i]=Color.clear;continue;}
            float l=c.r*.28f+c.g*.59f+c.b*.13f;
            float warmth=Clamp01((c.r-c.b)*2)*SmoothStep(0,1,(l-.31f)*2);
            float k=scenery?.53f+warmth*.36f:town?.87f:1;
            float value=scenery?.75f+warmth*.18f:town?.96f:1;
            float light=Clamp01(l*value);
            Color toned=light<.38f?Color.Lerp(Dye(0x100f10),Dye(0x646157),light/.38f):
                Color.Lerp(Dye(0x646157),Dye(0xf3e3c2),(light-.38f)/.62f);
            float blood=Clamp01((c.r-Max(c.g,c.b)) * 4);
            var col=Color.Lerp(toned,c,Min(.72f,(town?.16f:.3f)+blood*.48f)*k);
            const float levels=24;
            col.r=Round(col.r*levels)/levels;col.g=Round(col.g*levels)/levels;col.b=Round(col.b*levels)/levels;
            col.a=c.a;px[i]=col;
        }
        result.SetPixels(px);result.filterMode=FilterMode.Point;result.Apply(false,true);return result;
    }
    void PrepareArt(){
        LoadReliefs();LoadTown();LoadPoses();
        diamond=new Texture2D(32,32,TextureFormat.RGBA32,false);
        for(int i=0;i<32;i++)for(int j=0;j<32;j++)
            diamond.SetPixel(i,j,Abs(i-15.5f)+Abs(j-15.5f)<16?Color.white:Color.clear);
        diamond.filterMode=FilterMode.Point;diamond.wrapMode=TextureWrapMode.Clamp;diamond.Apply();
        masonry=new Texture2D(256,56,TextureFormat.RGBA32,false);
        var noise=new System.Random(33);
        for(int j=0;j<56;j++)for(int i=0;i<256;i++){
            int row=j/8, col=(i+12*(row%2))%32;
            float value=(j%8==0||col==0?.23f:j%8==1?1.38f:col==1?1.1f:.78f);
            value*=1-j/70f;
            value*=.65f+(float)noise.NextDouble()*.45f+.21f*Sin(i*.28f+row);
            if(j==0)value=2.2f;
            if(j>2&&noise.Next(33)==0)value*=.18f;
            Color stone=Dye(0x33302b);
            if(j<5+4*Sin(i*.1f)&&noise.Next(3)==0)stone=new Color(.22f,.207f,.15f);
            masonry.SetPixel(i,55-j,new Color(stone.r*value,stone.g*value,stone.b*value));
        }
        masonry.filterMode=FilterMode.Point;masonry.Apply();
        face=Resources.Load<Font>("Alegreya");CutPaper();
        city=Resources.Load<Texture2D>("City");street=Resources.Load<Texture2D>("Street");sewer=Resources.Load<Texture2D>("Sewer");
        var k=Resources.Load<Texture2D>("Knight");var b=Resources.Load<Texture2D>("Bard");var f=Resources.Load<Texture2D>("Foes");
        vigil=Resources.Load<Texture2D>("RedVigil");portrait=Slice(k,425,36,256,263);
        bardPortrait=Slice(b,410,40,278,272);bard=Slice(b,976,54,119,262,true);healing=Slice(b,407,796,260,242,true);
        knight=new[]{Slice(k,418,375,103,177),Slice(k,531,375,103,177),Slice(k,644,375,105,177),
            Slice(k,386,608,114,169),Slice(k,502,608,114,169),Slice(k,618,608,115,169),Slice(k,734,608,120,169),
            Slice(k,866,603,153,174),Slice(k,1026,600,198,177),Slice(k,1226,620,176,160),
            Slice(k,32,858,164,179),Slice(k,221,887,190,146),Slice(k,466,846,182,201)};
        foe=new[]{Slice(f,0,512,768,512),Slice(f,768,584,768,400)};
        glow=new Texture2D(96,96);shade=new Texture2D(128,1);
        for(int i=0;i<96;i++)for(int j=0;j<96;j++)glow.SetPixel(i,j,A(Color.white,Pow(Clamp01(1-Vector2.Distance(new Vector2(i,j),new Vector2(48,48))/48),2)));
        for(int i=0;i<128;i++)shade.SetPixel(i,0,A(Color.white,1-SmoothStep(0,1,i/127f)));
        shade.wrapMode=TextureWrapMode.Clamp;glow.Apply();shade.Apply();NightPrint();
    }
    void Pic(Texture tex,float a,float b,float w,float h,Color c,bool flip=false){
        GUI.color=c;GUI.DrawTextureWithTexCoords(new Rect(Round(a)-pan,Round(b+worldOffset),Round(w),Round(h)),tex,flip?new Rect(1,0,-1,1):new Rect(0,0,1,1));
    }
    void Box(float a,float b,float w,float h,Color c)=>Pic(Texture2D.whiteTexture,a,b,w,h,c);
    void Halo(float a,float b,float size,Color c){
        c.a*=page==Page.Intro?.58f:.36f;
        Pic(glow,a-size/2,b-size/2,size,size,c);
    }
    void Sprite(Texture tex,float a,float b,float h,bool flip=false,float alpha=1){
        float w=h*tex.width/tex.height;Pic(tex,a-w/2,b-h,w,h,A(Color.white,alpha),flip);
    }
    void Word(string text,float a,float b,float w,int size,Color c,bool center=false){
        a-=pan;b+=worldOffset;
        pen.fontSize=size+(size<=16?2:1);pen.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        // Keep long Cyrillic place names and controller bindings inside their column.
        if(text.Length*pen.fontSize>w){
            proof.text=text;
            float needed=pen.CalcSize(proof).x;
            if(needed>w)pen.fontSize=Max(12,FloorToInt(pen.fontSize*w/needed));
        }
        GUI.color=Color.white;pen.normal.textColor=A(Color.black,c.a*.92f);
        if(c.maxColorComponent>.56f&&page!=Page.Keys&&page!=Page.Map&&page!=Page.Journal)GUI.Label(new Rect(a+1,b+2,w,size+10),text,pen);
        pen.normal.textColor=c;GUI.Label(new Rect(a,b,w,size+10),text,pen);
    }
    void Mid(string text,float b,int size,Color c)=>Word(text,0,b,960,size,c,true);
    void Gem(float a,float b,float r,Color c){
        float side=2*Round(r*.7f);
        Pic(diamond,a-side/2,b-side/2,side,side,c);
    }

    void Rain(){
        for(int i=0;i<65;i++){
            float v=clock*(1+i%3*.15f);
            float a=Repeat(i*137-v*110,970),b=Repeat(i*89+v*570,560)-15;
            Box(a,b,1,6,A(silver,.2f));Box(a-1,b+6,1,6,A(silver,.13f));
        }
    }
    void Motes(float a,float b,float w,float h,int count,Color c){
        for(int i=0;i<count;i++){
            float u=a+Repeat(i*79+14*Sin(clock+i),w),v=b+h-Repeat(i*71+clock*(12+i%13),h);
            Box(u,v,2,2,A(c,.5f+.45f*Sin(i+clock*2)));
        }
    }
    void Hero(float a,float b,int frame,float h,int facing=1,float alpha=1){
        if(frame==8)a+=facing*h*.19f;
        if(frame==9){a+=facing*h*.23f;h*=.9f;}
        if(frame==11)h*=.71f;
        Sprite(knight[frame],a,b,h,facing<0,alpha);
    }
    int Idle=>(int)(clock*4)%3;
    int Run=>3+(int)(clock*11)%4;
    void OnGUI(){
        if(Event.current.type!=EventType.Repaint)return;
        if(pen==null)pen=new GUIStyle{font=face,clipping=TextClipping.Overflow};
        scale=Min(Screen.width/960f,Screen.height/540f);
        offset=new Vector2((Screen.width-960*scale)/2,(Screen.height-540*scale)/2);
        var old=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(offset,Quaternion.identity,new Vector3(scale,scale,1));
        GUI.BeginGroup(new Rect(0,0,960,540));
        Box(0,0,960,540,ink);
        switch(page){
            case Page.Logo:Logo();break;
            case Page.Intro:Intro();break;
            case Page.Map:Map();break;
            case Page.Talk:World();DialogueBox();break;
            case Page.Journal:Journal();break;
            case Page.Game:
                World();
                if(crossing>=0)Box(0,0,960,540,A(Color.black,Darkness));
                break;
            case Page.Lesson:World();LessonPanel();break;
            case Page.Keys:GuideBook();break;
            default:Menu();break;
        }
        GUI.EndGroup();GUI.matrix=old;GUI.color=Color.white;
    }
    void Logo(){
        float unfurl=Cue(t,.07f,.91f), mark=Cue(t,.76f,1.08f);
        Pic(hem,-76,0,1410,540,Color.white);
        Pic(shroud,0,0,960,540,ink);
        float b=Round(-292+292*unfurl);
        Pic(pennant,419,b+5,132,292,A(ink,.7f));
        Pic(pennant,414,b,132,292,Color.white);
        float blink=Cue(t,2.1f,2.19f)-Cue(t,2.21f,2.36f);
        var crest=iris[RoundToInt(10*mark*(1-blink))];
        Pic(crest,427,b+102,110,150,A(soot,.75f));
        Pic(crest,425,b+100,110,150,Color.white);
        float spread=Round(113*Cue(t,1.02f,1.65f));
        if(spread>0){
            Box(480-spread,373,spread*2,1,gold);
            Gem(480,373,10,ink);Gem(480,373,7,red);
        }
        Mid("Yoshi Games",318,32,A(ivory,(t-.95f)*2));
        Box(0,0,960,540,A(ink,Max(1-t*2,(t-3)*1.5f)));
    }
}
