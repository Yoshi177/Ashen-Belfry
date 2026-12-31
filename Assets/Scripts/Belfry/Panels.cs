using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public partial class Belfry {
    float focusAge,pressedTime;
    readonly int[] caps={30,60,120,-1};
    readonly string[] capNames={"30","60","120","Без лимита"};
    int cap,sliding=-1;
    void LimitFrames(int value){
        cap=Clamp(value,0,3);
        QualitySettings.vSyncCount=0;Application.targetFrameRate=caps[cap];
    }

    Rect PanelBounds(){
        if(page==Page.Title)return new Rect(0,0,410,540);
        if(page==Page.Options)return new Rect(211,15,538,510);
        if(page==Page.Slots)return new Rect(202,48,556,444);
        if(page==Page.End||page==Page.Lost)return new Rect(211,104,538,332);
        return new Rect(240,48,480,444);
    }
    Rect RowRect(int i){
        var box=PanelBounds();
        float a=box.x+49,w=box.width-98;
        if(page==Page.Title)return new Rect(29,291+i*44,224,43);
        if(page==Page.Slots)return new Rect(a,i==3?401:153+i*77,w,i==3?48:72);
        if(page==Page.Options)return new Rect(a,i<2?110+i*63:i==5?437:243+(i-2)*59,w,i<2?59:49);
        if(page==Page.Pause)return new Rect(a,160+55*i,w,51);
        return new Rect(a,275+60*i,w,52);
    }
    bool MenuCloseHit(){
        var r=PanelBounds();
        return page!=Page.Title&&Inside(r.xMax-74,r.y+32,30,30);
    }
    bool AdjustSetting(bool ok,bool click,int delta){
        if(sliding>=0&&(Mouse.current==null||!Mouse.current.leftButton.isPressed)){
            sliding=-1;PlayerPrefs.Save();
        }
        if(click&&index<2&&RowRect(index).Contains(Pointer))sliding=index;
        if(sliding>=0)index=sliding;
        if(index==5)return false;
        if(!ok&&delta==0&&sliding<0)return true;
        Rect r=RowRect(index);
        if(index<2){
            float next=sliding>=0?Round(100*Clamp01((Pointer.x-r.x-12)/(r.width-24)))/100:
                Clamp01((index==0?vol:effectLevel)+(delta==0?1:delta)*.05f);
            if(index==0){vol=next;audioOut.volume=vol;}
            else {effectLevel=next;effects.volume=next;}
            PlayerPrefs.SetFloat(index==0?"bell.volume":"bell.effects",next);
        }else if(index==2){
            int pos=click&&Pointer.x>r.x+160?Clamp((int)((Pointer.x-r.x-160)/70),0,3):(cap+(delta==0?1:delta)+4)%4;
            LimitFrames(pos);PlayerPrefs.SetInt("bell.frames",pos);
        }else if(index==3)Screen.fullScreen=!Screen.fullScreen;
        else{motion=!motion;PlayerPrefs.SetInt("bell.motion",motion?1:0);}
        if(sliding<0){Chime(2);PlayerPrefs.Save();}
        return true;
    }


    // A forged pointer. A single wax-red ribbon and a change of position indicate focus.
    void Quill(float a,float b,float z,Color bladeColor){
        void Line(int x,int y,int w,int h,Color c)=>Box(a+x*z,b+y*z,w*z,h*z,c);
        Line(1,-2,18,5,ink);Line(4,-1,14,2,bladeColor);
        Line(0,-2,6,4,iron);Line(5,-6,3,13,ink);
        Line(6,-5,1,11,gold);Line(0,-1,4,2,gold);
        Line(8,-1,13,1,ivory);Line(8,0,13,1,bladeColor);Line(21,-1,2,1,bladeColor);
        Gem(a+6*z,b,3*z,red);
    }
    void Banner(Rect row,float drop){
        float width=row.width*(.91f+.09f*Cue(focusAge,0,.13f));
        Pic(rag,row.center.x-width*.5f+2,row.y+4+drop,width,row.height,A(ink,.84f));
        Pic(rag,row.center.x-width*.5f,row.y+drop,width,row.height,Color.white);
        Quill(row.x-14+6*Cue(focusAge,0,.14f),row.center.y+drop,1.7f,gold);
    }
    void Setting(Rect r,int i,bool on,float press,string label){
        float a=r.x,b=r.y+press;
        Color pigment=on?rust:soot;
        if(on)Gem(a-17,b+21,9,rust);
        Word(label,a,b+3,230,20,pigment);
        if(i<2){
            float v=i==0?vol:effectLevel;
            Word(RoundToInt(v*100)+"%",r.xMax-60,b+3,60,18,pigment,true);
            float pos=a+12+(r.width-24)*v;
            Box(a+12,b+43,r.width-24,2,ruleInk);
            if(v>0)Box(a+12,b+42,pos-a-12,3,pigment);
            for(int j=0;j<=10;j++)Box(a+12+(r.width-24)*j*.1f,b+40,1,8,umber);
            Gem(pos,b+43,16,pigment);Gem(pos,b+43,6,vellum);
        }else if(i==2){
            for(int j=0;j<4;j++){
                float u=a+160+j*70;
                Word(capNames[j],u,b+5,70,16,j==cap?rust:umber,true);
                if(j==cap)Box(u+9,b+36,52,2,rust);
            }
        }else{
            bool yes=i==3?Screen.fullScreen:motion;
            Word(yes?"Вкл.":"Выкл.",r.xMax-97,b+4,74,19,pigment,true);
            if(on)Word("‹                  ›",r.xMax-107,b+2,94,20,pigment,true);
        }
    }
    void DrawMenuRow(string text,int i){
        Rect r=RowRect(i);
        bool on=i==index;
        float push=on?Round(3*Sin(PI*pressedTime/.13f)+3*(1-Cue(t,0,.13f))):0;
        if(page==Page.Options&&i<5){Setting(r,i,on,push,text);return;}
        if(page==Page.Slots&&i<3){
            var record=saves[i];
            Color c=on?rust:soot;
            if(on)Seal(r.x+18,r.center.y,42+4*Cue(focusAge,0,.16f));
            else Word(i==0?"I":i==1?"II":"III",r.x,r.y+20,36,21,umber,true);
            Word(record==null?"Новая игра":record.finished?"Финал":names[record.room],r.x+61,r.y+6,r.width-65,22,c);
            Word(record==null?"Чистый лист":FloorToInt(record.seconds/60)+" мин   /   Здоровье  "+record.health,r.x+62,r.y+36,r.width-106,16,umber);
            if(on)Word(i==0?"I":i==1?"II":"III",r.xMax-54,r.y+18,51,21,c,true);
            Etch(r.x,r.yMax,r.width,ruleInk);return;
        }
        if(on)Banner(r,push);
        float shift=on?Round(4*Cue(focusAge,0,.12f)):0;
        Word(text,r.x+shift,r.center.y-17+push,r.width,on?24:22,on?ivory:page==Page.Title?vellum:soot,true);
    }
    // The painting is 2:1. Trim the margins, keeping the cathedral, votive candles and moon.
    void Terrace(bool occupied){
        Pic(vigil,-92,0,1080,540,Color.white);
        void Wick(float x,float y,float phase){
            float q=Sin(clock*5+phase)*.5f+.5f*Sin(clock*9+phase*2);
            Halo(x,y,38+q*7,A(gold,.51f+.19f*q));
            Box(x,y+q,1,3,A(ivory,.80f+.2f*q));
        }
        Wick(865,354,2);Wick(836,410,1);Wick(810,425,5);Wick(207,263,3);
        Halo(207,263,67+Sin(clock*5)*4,A(gold,.6f));
        if(occupied){
            Pic(glow,355,488,118,20,A(ink,.98f));
            Hero(419,499,Idle,101);
        }
        // Groups of rooks drift beyond the first row of roofs.
        for(int i=0;i<5;i++){
            float u=640-Repeat(clock*15+i*19,740);
            float v=92+i*9+Sin(clock*.81f+i)*11;
            if(u>299)for(int j=-3;j<=3;j++)
                Box(u+j*1.5f,v+Abs(j)*Sin(clock*4+i),2,Abs(j)==3?1:2,A(ink,.74f));
        }
        Pic(shroud,0,0,960,540,A(ink,.48f));
    }
    void Frontispiece(){
        Terrace(true);
        Pic(shade,0,0,388,540,A(Dye(0x100f14),.86f));
        Type("Пепельный",139,75,2,gold);
        Pic(lettering,15,108,262,107,ink);
        Pic(lettering,12,104,262,107,Color.white);
    }
    int RoofDamage(){
        var m=mobs[0];
        return (m.human||m.state==Intent.Transform?StoneHP+VeilHP:StoneHP)-m.hp;
    }
    void Defeat(){
        if(!InBattle){Mid("Огонь ещё теплится в пепле.",221,22,umber);return;}
        var m=mobs[0];
        int dealt=RoofDamage();
        Mid((m.human?"Дама в трауре":"Горгулья")+"   ·   Осталось "+m.hp+" из "+m.max,194,18,soot);
        Box(310,229,340,9,umber);
        float unit=340f/(StoneHP+VeilHP);
        Box(310,229,unit*dealt,9,rust);
        Box(309+unit*data.bestRoofDamage,225,2,17,gold);
        Mid("Лучшая попытка   ·   "+data.bestRoofDamage+" из "+(StoneHP+VeilHP)+" урона",242,15,umber);
    }
    void Menu(){
        if(page==Page.Title)Frontispiece();
        else{
            if(page==Page.Pause||page==Page.Options&&parent==Page.Pause)World();
            else Terrace(false);
            Box(0,0,960,540,A(ink,.55f));
            var r=PanelBounds();
            Sheet(r.x,r.y,r.width,r.height);
            Bookmark(r.x+51,r.y-4,56);Seal(r.x+64,r.y+39,36);
            ReturnMark(r.xMax-74,r.y+32);
            string title=page==Page.Pause?"Пауза":page==Page.Options?"Настройки":page==Page.Lost?"Вы пали":
                page==Page.End?"И стихнул звон":"Сохранения";
            Type(title,480,r.y+39,title.Length>10?2:3,soot);
            Etch(r.x+54,r.y+83,r.width-108,ruleInk);
            if(page==Page.Pause)Mid(names[R]+"   ·   "+FloorToInt(data.seconds/60)+" мин",429,17,umber);
            if(page==Page.Lost)Defeat();
            if(page==Page.End){
                Mid("Камень расколот. Коса умолкла.",201,21,soot);
                Mid(GlassCount==15?"Витраж восстановлен   ·   Рассвет над замком":"Конец первой главы",235,18,rust);
            }
        }
        var rows=Labels();for(int i=0;i<rows.Length;i++)DrawMenuRow(rows[i],i);
        if(page==Page.Title&&t<.22f)Box(0,0,960,540,A(ink,1-t/.22f));
    }
}
