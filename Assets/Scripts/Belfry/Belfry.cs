using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public partial class Belfry : MonoBehaviour
{
    enum Page { Logo, Title, Slots, Options, Keys, Intro, Game, Map, Talk, Journal, Pause, Lost, End, Lesson }
    Page page, parent;
    float t, clock, vol;
    bool motion;
    int index, slot;
    Keyboard kb => Keyboard.current;
    [System.Serializable] class Journey
    {
        public int room, seen, taken, found, killed, entry, health=6, flasks=2;
        public int openDoors, upperKills, accepted, completed, met, lamps, letterChoice;
        public float seconds;
        public bool finished,noTips,bridge;
        public int tips,bestRoofDamage,bells,cracks,shrines,glass;
        public bool atShrine;
        public int[] patrols;
    }
    Journey data;
    Journey[] saves=new Journey[3];
    string FileKey(int i)=> "Belfry.Castle.v1."+i;
    void Save()
    {
        saves[slot]=data;
        PlayerPrefs.SetString(FileKey(slot),JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }
    void Awake()
    {
        LimitFrames(PlayerPrefs.GetInt("bell.frames",2));
        for(int i=0;i<3;i++) if(PlayerPrefs.HasKey(FileKey(i)))
            saves[i]=JsonUtility.FromJson<Journey>(PlayerPrefs.GetString(FileKey(i)));
        vol=PlayerPrefs.GetFloat("bell.volume",.55f);
        motion=PlayerPrefs.GetInt("bell.motion",1)==1;
        PrepareArt(); PrepareSound(); PrepareFoley(); PreparePrologue();
    }
    void Go(Page p){page=p;t=0;index=0;focusAge=0;pressedTime=0;}
    void Options(){sliding=-1;parent=page;Go(Page.Options);}
    string[] Labels()
    {
        switch(page){
            case Page.Title:return new[]{"Начать игру","Настройки","Управление","Пролог","Выход"};
            case Page.Slots:
                return new[]{"","","","Назад"};
            case Page.Options:return new[]{"Музыка","Эффекты","Лимит FPS","Полный экран","Дрожание камеры","Готово"};
            case Page.Pause:return new[]{"Продолжить","Карта","Настройки","Управление","Сохранить и выйти"};
            case Page.Lost:return new[]{InBattle?"Повторить бой":data.atShrine?"К огню":"Вернуться к входу","В главное меню"};
            case Page.End:return new[]{"Вернуться на крышу","В главное меню"};
        }return null;
    }
    Vector2 Pointer=>(Mouse.current==null?Vector2.zero:(new Vector2(Mouse.current.position.x.ReadValue(),Screen.height-Mouse.current.position.y.ReadValue())-offset)/scale);
    void Update()
    {
        PollPad();
        focusAge+=Time.unscaledDeltaTime;
        pressedTime=Max(0,pressedTime-Time.unscaledDeltaTime);
        float dt=Min(Time.unscaledDeltaTime,.05f);clock+=dt;t+=dt;
        bool click=Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame;
        bool ok=Hit(Key.Enter)||Hit(Key.Space);
        bool esc=Hit(Key.Escape);
        switch(page){
            case Page.Logo:if(t>3.7f||ok||click||esc)Go(Page.Title);return;
            case Page.Intro: UpdatePrologue(dt,esc);return;
            case Page.Lesson:Learn(dt,esc,click);return;
            case Page.Keys:ReadBook(click,esc);return;
            case Page.Game:
                if(crossing>=0){TickCrossing(dt);return;}
                if(Hit(Key.F1)){OpenBook();return;}
                if(esc){Save();Go(Page.Pause);}
                else if(MapPressed)Go(Page.Map);
                else if(Hit(Key.L))Go(Page.Journal);
                else {Step(dt);if(crossing<0)OfferLesson(dt);}
                return;
            case Page.Talk:Conversation(esc||click&&Inside(879,335,30,30),ok||Hit(Key.E)||click);return;
            case Page.Journal:
                if(esc||Hit(Key.L)||click&&(Inside(828,27,30,30)||ReturnHit))Go(Page.Game);
                else if(MapPressed||click&&TurnLeafHit)Go(Page.Map);
                return;
            case Page.Map:
                if(Hit(Key.L)||click&&TurnLeafHit)Go(Page.Journal);
                else if(esc||MapPressed||click&&(Inside(893,20,30,30)||ReturnHit))Go(Page.Game);
                return;
        }
        if(esc||click&&MenuCloseHit()){
            if(page==Page.Title&&esc)index=4;
            if(page==Page.Options)Go(parent);
            else if(page==Page.Pause)Go(Page.Game);
            else if(page==Page.Slots||page==Page.Lost||page==Page.End)Go(Page.Title);
            return;
        }
        var rows=Labels();int old=index;
        if(Hit(Key.DownArrow)||Hit(Key.S))index=(index+1)%rows.Length;
        if(Hit(Key.UpArrow)||Hit(Key.W))index=(index+rows.Length-1)%rows.Length;
        int delta=(Hit(Key.RightArrow)||Hit(Key.D)?1:0)-(Hit(Key.LeftArrow)||Hit(Key.A)?1:0);
        if(page==Page.Pause&&delta!=0)index=(index+delta+rows.Length)%rows.Length;
        if(!padMode&&Mouse.current!=null&&(click||Mouse.current.delta.ReadValue().sqrMagnitude>0)){
            for(int i=0;i<rows.Length;i++)if(RowRect(i).Contains(Pointer)){
                index=i;ok|=click;break;
            }
        }
        if(index!=old){focusAge=0;Chime(2);}
        if(ok||delta!=0)pressedTime=.13f;
        if(page==Page.Options&&AdjustSetting(ok,click,delta))return;
        if(!ok)return;
        Chime(0);
        switch(page){
            case Page.Title:
                if(index==0)Go(Page.Slots);
                else if(index==1)Options();
                else if(index==2)OpenBook();
                else if(index==3)StartPrologue(true);
                else QuitGame();
                break;
            case Page.Slots:
                if(index==3){Go(Page.Title);break;}
                slot=index;data=saves[slot];
                if(data==null){data=new Journey();StartPrologue(false);}
                else {Enter(data.room,data.entry);Go(Page.Game);}
                break;
            case Page.Options:Go(parent);break;
            case Page.Pause:
                if(index==0)Go(Page.Game);
                else if(index==1)Go(Page.Map);
                else if(index==2)Options();
                else if(index==3)OpenBook();
                else {Save();Go(Page.Title);}
                break;
            case Page.Lost:
                if(index==0){Enter(data.room,data.entry);Go(Page.Game);}else Go(Page.Title);
                break;
            case Page.End:Go(index==0?Page.Game:Page.Title);break;
        }
    }
    void QuitGame(){
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
    void OnApplicationQuit(){if(page==Page.Game||page==Page.Lesson)Save();}
    void OnDestroy(){
        ReleaseReliefs();ReleaseTown();ReleasePrologue();ReleaseBossArt();
        FreePrint();
        if(audioOut!=null&&audioOut.clip!=null)Destroy(audioOut.clip);
        foreach(var s in sounds)if(s!=null)Destroy(s);
        if(body!=null)foreach(var img in body)Destroy(img);
        if(blade!=null)foreach(var img in blade)Destroy(img);
        if(knight!=null)foreach(var img in knight)Destroy(img);
        if(foe!=null)foreach(var img in foe)Destroy(img);
        foreach(var img in new[]{portrait,bardPortrait,bard,healing,glow,shade,diamond,masonry,lettering,edge,shroud,plank,pier,city,street,sewer})
            if(img!=null)Destroy(img);
    }
    AudioSource audioOut;
    AudioClip[] sounds=new AudioClip[6];
    void PrepareSound(){
        audioOut=gameObject.AddComponent<AudioSource>();audioOut.volume=vol;
        for(int i=0;i<=6;i++){
            int rate=22050,n=rate*(i==6?32:1);float[] a=new float[n];
            var rng=new System.Random(223);
            float[] seq={146.83f,220,293.66f,349.23f,130.81f,196,293.66f,261.63f,116.54f,174.61f,220,293.66f,110,164.81f,277.18f,220};
            for(int j=0;j<n;j++){
                float s=j/(float)rate;
                if(i==6){
                    int beat=(int)(s*2);
                    for(int l=0;l<6&&l<=beat;l++){
                        int b=beat-l;float q=s-b*.5f;
                        float hz=seq[b%16]*(b%4==0?.5f:b>=32?2:1);
                        a[j]+=.095f*Min(q*35,1)*Exp(-q*1.65f)*(Sin(6.283f*hz*q)+.28f*Sin(12.58f*hz*q));
                    }
                    a[j]*=Min(1,(32-s)*2);
                }else{
                    float wave=i==1||i==3?(float)rng.NextDouble()*2-1:Sin((i==0?2764:i==2?4147:i==4?1500+s*3500:550)*s);
                    a[j]=wave*Min(1,s*140)*Exp(-s*(i==3?24:i==1?14:6))*.3f;
                }
            }
            var clip=AudioClip.Create("Vespers"+i,n,1,rate,false);clip.SetData(a,0);
            if(i==6){audioOut.loop=true;audioOut.clip=clip;audioOut.Play();}else sounds[i]=clip;
        }
    }
    void Chime(int id){
        if(id==1)Sound(Fx.Cut);
        else if(id==3)Sound(Fx.Stone);
        else if(id==5)Sound(Fx.Wound);
        else effects.PlayOneShot(sounds[id],id==4?.55f:.30f);
    }

    enum Fx { Cut,Rise,Cleave,Flesh,Stone,Break,Roll,Boot,Land,Leap,Claw,Quake,Wound }
    AudioSource effects;
    float effectLevel;
    AudioClip[,] foley;
    int[] last;
    double[] audible;
    readonly System.Random soundRandom=new System.Random(101);
    void PrepareFoley(){
        effects=gameObject.AddComponent<AudioSource>();
        effectLevel=PlayerPrefs.GetFloat("bell.effects",vol);
        effects.volume=effectLevel;
        var ids=System.Enum.GetNames(typeof(Fx));
        foley=new AudioClip[ids.Length,4];
        last=new int[ids.Length];audible=new double[ids.Length];
        for(int i=0;i<ids.Length;i++)
            for(int j=0;j<4;j++)foley[i,j]=Resources.Load<AudioClip>("Foley/"+ids[i]+j);
    }
    void Sound(Fx sound,float strength=1){
        int i=(int)sound;
        double now=AudioSettings.dspTime;
        if(now<audible[i])return;
        audible[i]=now+(sound==Fx.Boot?.135:.066);
        last[i]=(last[i]+soundRandom.Next(1,4))%4;
        effects.PlayOneShot(foley[i,last[i]],strength*.77f);
    }
}
