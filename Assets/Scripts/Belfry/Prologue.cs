using UnityEngine;
using static UnityEngine.Mathf;

// All shots share one clock. Art uses 768 x 432. Captions share the game's 960 x 540 canvas.
public partial class Belfry
{
    const float ClawTime=18.8f, Splash=23.29f, FilmLength=98f;
    const float Deck=176;
    AudioSource storm, canticle;
    bool replay;
    double filmStart;
    AudioSource FilmTrack(string name){
        var source=gameObject.AddComponent<AudioSource>();
        source.playOnAwake=false;
        source.clip=Resources.Load<AudioClip>(name);
        return source;
    }
    void PreparePrologue(){
        keeper=new StoneKeeper(); // Also used by the boss in the playable district.
        storm=FilmTrack("Prologue/WetStone");canticle=FilmTrack("RoofSong");
    }
    void OpenFilm(){
        if(p!=null)return;
        p=new Pix();
        PrepareBackdrops();
        PrepareCostumes();
        PrepareFilmProps();
        cathedralBeast=new CathedralBeast();
    }
    void CloseFilm(){
        if(p==null)return;
        knightRig=bardRig=null;
        cathedralBeast=null;
        ClearBackdrops();
        ClearFilmProps();
        Destroy(p.texture);p=null;
    }
    void ReleasePrologue(){
        CloseFilm();
        if(keeper!=null)Destroy(keeper.sheet);
    }
    void StartPrologue(bool repeat){
#if UNITY_EDITOR
        previewTime=-1;
#endif
        OpenFilm();
        replay=repeat;Go(Page.Intro);
        audioOut.Pause();
        storm.volume=effectLevel;canticle.volume=vol;
        // Asset preparation can take longer than a frame. Only count
        // time after the first frame and the tracks have been scheduled.
        filmStart=Time.realtimeSinceStartupAsDouble+.045;
        double start=AudioSettings.dspTime+.045;
        storm.PlayScheduled(start);canticle.PlayScheduled(start);
        t=-.045f;
    }
    void UpdatePrologue(float dt,bool esc){
#if UNITY_EDITOR
        if(previewTime>=0&&!esc){t=previewTime;return;}
#endif
        t+=Time.unscaledDeltaTime-dt;
        double elapsed=Time.realtimeSinceStartupAsDouble-filmStart;
        if(elapsed<.35)t=(float)elapsed;
        // Use the mixer cursor to correct startup latency and drift after long frames.
        // Free-run on machines without an active audio device.
        // The score resolves while they are still talking. The longer
        // room track also covers their goodbye and the walk into the drains.
        AudioSource clockTrack=storm.isPlaying?storm:canticle;
        if(clockTrack.isPlaying&&clockTrack.timeSamples>0){
            float audioTime=(float)clockTrack.timeSamples/clockTrack.clip.frequency;
            float drift=audioTime-t;
            t+=drift*(Abs(drift)>.06f?1:Min(1,Time.unscaledDeltaTime*8));
        }
        if(!esc&&t<FilmLength)return;
        storm.Stop();canticle.Stop();audioOut.UnPause();CloseFilm();
        if(replay){Go(Page.Title);index=3;}
        else{Enter(0,0);Go(Page.Game);}
    }
    static float Cue(float q,float start,float end)=>SmoothStep(0,1,InverseLerp(start,end,q));
    static float Pulse(float q,float start,float end)=>Sin(PI*InverseLerp(start,end,q));
    static float Tail(float q,float start,float delay)=>q<start?0:1-Cue(q,start,start+delay);

    void Intro(){
        p.Begin();
        if(t<19.13f)RoofSequence();
        else if(t<32)Plunge();
        else RescueSequence();
        Texture frame=p.Print();
        GUI.color=Color.white;
        GUI.DrawTexture(new Rect(0,0,960,540),frame,ScaleMode.StretchToFill,false);
        Box(0,0,960,54,Color.black);Box(0,474,960,66,Color.black);
        if(t<3.96f){
            float f=Cue(t,.5f,1.3f)*(1-Cue(t,2.9f,3.87f));
            Word("Кровля собора",727,400,220,20,A(ivory,f));
            Box(729,438,111,1,A(gold,.84f*f));
        }
#if UNITY_EDITOR
        if(previewTime<0)
#endif
            Word(Bind("Esc   Пропустить","Menu   Пропустить"),801,15,151,13,A(silver,.69f));
        Captions();
    }
    void Line(string words,float start,float end,bool knightSpeaking=false){
        if(t<start||t>end)return;
        float fade=Cue(t,start,start+.1f)*(1-Cue(t,end-.12f,end));
        Color name=A(knightSpeaking?Dye(0xb1c4cb):gold,fade);
        Mid(knightSpeaking?"Рыцарница":"Бард",476,13,name);
        float margin=knightSpeaking?53:29;
        Box(480-margin-31,488,30,1,A(name,fade*.56f));
        Box(480+margin+1,488,30,1,A(name,fade*.56f));
        Mid(words,496,22,A(ivory,fade));
    }
#if UNITY_EDITOR
    // Scrub and capture the actual Game view without touching any save slot.
    [System.NonSerialized] float previewTime=-1;
    public void ScrubPrologue(float seconds){
        OpenFilm();
        replay=true;page=Page.Intro;t=previewTime=seconds;
    }
    public System.Collections.IEnumerator CapturePrologue(int fps){
        var eof=new WaitForEndOfFrame();
        int w=Min(Screen.width/16,Screen.height/9)/2*2;
        var source=new Rect((Screen.width-16*w)/2,(Screen.height-9*w)/2,16*w,9*w);
        var buffer=new Texture2D(16*w,9*w,TextureFormat.RGB24,false);
        System.IO.Directory.CreateDirectory("Temp/Preview");
        for(int i=0;i<FilmLength*fps;i++){
            ScrubPrologue((float)i/fps);
            yield return eof;
            buffer.ReadPixels(source,0,0,false);
            System.IO.File.WriteAllBytes("Temp/Preview/"+i.ToString("D4")+".jpg",buffer.EncodeToJPG(96));
        }
        Destroy(buffer);
        previewTime=-1;
        CloseFilm();Go(Page.Title);
    }
#endif
}
