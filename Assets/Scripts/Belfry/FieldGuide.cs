using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public partial class Belfry
{
    // One source of bindings and explanations for context cards and the field guide.
    enum Lesson { Walk, Jump, Drop, Wings, Attack, Roll, Counter, Flask, Use, Passage, Map, Log, Pause, Skip, Menu, Help }
    readonly struct Entry {
        public readonly string title,key,description,extra;
        public Entry(string title,string key,string text,string more){
            this.title=title;this.key=key;description=text;extra=more;
        }
    }
    readonly Entry[] book={
        new Entry("Шаг","A   D","A — влево, D — вправо.","Можно идти стрелками. Удерживай клавишу, чтобы бежать."),
        new Entry("Прыжок","Space","Разбегись и прыгни на выступ.","В воздухе можно менять направление. Также работают W и ↑."),
        new Entry("Спуск","S + Space","Зажми S и нажми пробел на уступе.","Сквозь сплошной пол спуститься нельзя. Вместо S можно зажать ↓."),
        new Entry("Двойной прыжок","Space × 2","Найди перо в Жуткой темнице.","После этого нажми пробел ещё раз в воздухе."),
        new Entry("Удар мечом","ПКМ","Нажми правую кнопку мыши рядом с врагом.","Три нажатия подряд дают серию ударов. Также работают J и ЛКМ."),
        new Entry("Уклонение","Shift","Укажи направление и нажми Shift.","Перекат работает и в воздухе. Следи за полоской под здоровьем."),
        new Entry("Контрудар","Shift  ›  ПКМ","Уклонись в момент вражеского удара.","Когда загорится золотая метка, нажми ПКМ для ответа."),
        new Entry("Лечение","Q","Выпей зелье, если потеряла здоровье.","Каждая красная полоска во флаконе — одна доза."),
        new Entry("Взаимодействие","E","Подойди к находке и нажми E.","Нажми E у рычага, пера или ключа."),
        new Entry("Переходы","Space  /  S","У стрелки нажми пробел для подъёма или S для спуска.","Красную решётку можно открыть только с другой стороны."),
        new Entry("Карта","M  /  Tab","Осмотри комнаты и отмеченные находки.","Закрой карту той же клавишей или нажми Esc."),
        new Entry("Проходы","L","Открой список решёток замка.","Указано, с какой стороны снимается каждый засов."),
        new Entry("Пауза","Esc","Приостанови игру или вернись назад.","В меню паузы можно сохранить игру и выйти."),
        new Entry("Пролог","Esc","Пропусти вступление в любой момент.","Повтор из главного меню не меняет сохранения."),
        new Entry("Меню и диалоги","Enter","Выбирай пункты стрелками или мышью.","Enter и пробел подтверждают выбор и продолжают диалог."),
        new Entry("Справочник","F1","Открой эту книгу во время игры.","Стрелки и A / D листают главы. Esc возвращает в игру.")
    };
    readonly string[] chapters={"Движение","Бой","Исследование","Меню"};
    Lesson lesson;
    int chapter;
    float lessonDelay;
    bool SwingPressed=>Hit(Key.J)||Mouse.current!=null&&
        (Mouse.current.rightButton.wasPressedThisFrame||Mouse.current.leftButton.wasPressedThisFrame);
    bool JumpPressed=>Hit(Key.Space)||Hit(Key.W)||Hit(Key.UpArrow);
    bool DodgePressed=>Hit(Key.LeftShift)||Hit(Key.RightShift);
    bool MapPressed=>Hit(Key.M)||Hit(Key.Tab);
    void OfferLesson(float dt){
        lessonDelay-=dt;
        if(page!=Page.Game||data.noTips||lessonDelay>0||stun>0||roll>0||strike>0)return;
        bool Offer(Lesson which,bool when){
            if(!when||(data.tips&(1<<(int)which))!=0)return false;
            lesson=which;Go(Page.Lesson);return true;
        }
        if(R<2){
            float distance=float.MaxValue;
            foreach(var m in mobs)if(m.hp>0)distance=Min(distance,Abs(m.x-x));
            if(Offer(Lesson.Counter,counterWindow>0))return;
            if(Offer(Lesson.Attack,distance<210&&grounded))return;
            if(Offer(Lesson.Roll,distance<142&&cool<=0))return;
        }
        if(Offer(Lesson.Flask,data.health<Hearts&&data.flasks>0&&R<2))return;
        if(Offer(Lesson.Wings,Has(Dungeon)&&R==Dungeon&&notice<1))return;
        if(R>1)return;
        if(Offer(Lesson.Walk,R==0&&x<220&&data.seconds>.38f))return;
        if(Offer(Lesson.Use,NearLoot||AtLever))return;
        if(Offer(Lesson.Passage,R==Ascent&&grounded&&NearbyExit()==1))return;
        if(Offer(Lesson.Drop,grounded&&CanDrop&&NearbyExit()<0))return;
        Offer(Lesson.Map,R==1&&titleTimer<2);
    }
    void OpenBook(){
        parent=page;chapter=page==Page.Lesson?(int)lesson/4:0;Go(Page.Keys);
    }
    bool Inside(float a,float b,float w,float h)=>new Rect(a,b,w,h).Contains(Pointer);
    void ReadBook(bool click,bool esc){
        if(esc||Hit(Key.F1)||Hit(Key.Enter)||click&&(Inside(676,444,175,46)||Inside(811,59,30,30))){Go(parent);return;}
        if(Hit(Key.LeftArrow)||Hit(Key.A))chapter=(chapter+3)%4;
        if(Hit(Key.RightArrow)||Hit(Key.D))chapter=(chapter+1)%4;
        if(click)for(int j=0;j<4;j++)if(Inside(124+178*j,105,178,38))chapter=j;
        if(parent!=Page.Title&&(Hit(Key.H)||click&&Inside(120,446,329,46))){
            data.noTips=!data.noTips;
            if(!data.noTips)data.tips=0;
            else if(parent==Page.Lesson)parent=Page.Game;
            Save();
        }
    }
    void Learn(float dt,bool esc,bool click){
        if(Hit(Key.F1)||click&&Inside(365,318,230,51)){OpenBook();return;}
        bool off=Hit(Key.H)||click&&Inside(509,252,234,50);
        bool close=esc||Hit(Key.Enter)||click&&Inside(220,252,243,50);
        bool act=false;
        if(!off&&!close)switch(lesson){
            case Lesson.Walk:act=Hit(Key.A)||Hit(Key.D)||Hit(Key.LeftArrow)||Hit(Key.RightArrow)||t>.35f&&(Hold(Key.A)||Hold(Key.D)||Hold(Key.LeftArrow)||Hold(Key.RightArrow));break;
            case Lesson.Jump:case Lesson.Wings:act=JumpPressed;break;
            case Lesson.Drop:act=JumpPressed&&(Hold(Key.S)||Hold(Key.DownArrow));break;
            case Lesson.Attack:case Lesson.Counter:act=SwingPressed;break;
            case Lesson.Roll:act=DodgePressed;break;
            case Lesson.Use:act=Hit(Key.E);break;
            case Lesson.Passage:act=Hit(Key.Space)||Hit(Key.S)||Hit(Key.DownArrow);break;
            case Lesson.Flask:act=Hit(Key.Q);break;
            case Lesson.Map:act=MapPressed;break;
            case Lesson.Log:act=Hit(Key.L)||Hit(Key.E);break;
        }
        if(!act&&!off&&!close)return;
        data.tips|=1<<(int)lesson;
        if(off)data.noTips=true;
        lessonDelay=.4f;
        Go(Page.Game);Save();
        if(!act)return;
        if(MapPressed)Go(Page.Map);
        else if(Hit(Key.L))Go(Page.Journal);
        else Step(dt);
    }
    void LessonPanel(){
        var e=Controls((int)lesson);
        Box(0,0,960,540,A(ink,.35f));
        Sheet(167,51,626,262);
        Bookmark(202,49,55);Seal(215,89,37);
        Word(e.title,254,78,294,25,soot);
        Word(e.key,525,78,218,23,rust,true);
        Etch(213,124,534,ruleInk);
        Word(e.description,211,139,544,21,soot);
        Word(e.extra,211,181,544,17,umber);
        Etch(213,237,534,ruleInk);
        Word(Bind("Enter    Продолжить","Menu    Продолжить"),222,253,222,17,Inside(220,252,243,50)?rust:soot);
        Word(Bind("H    Отключить подсказки","L3    Отключить подсказки"),518,253,232,16,Inside(509,252,234,50)?rust:umber);
        Mid(Bind("F1    Все приёмы","R3    Все приёмы"),330,17,ivory);
    }
    void GuideBook(){
        if(parent==Page.Title)Terrace(false);else World();
        Box(0,0,960,540,A(ink,.51f));
        Sheet(70,23,820,494);
        Bookmark(125,19,64);Seal(138,66,40);
        Type("Путеводитель",480,62,3,soot);ReturnMark(811,59);
        for(int i=0;i<4;i++){
            float a=124+178*i;
            bool selected=i==chapter;
            Word(chapters[i],a,108,177,18,selected||Inside(a,105,178,38)?rust:umber,true);
            if(selected)Box(a+21,139,135,2,rust);
            var e=Controls(chapter*4+i);float b=156+i*71;
            Word(e.key,110,b+15,146,19,rust,true);
            Word(e.title,271,b,188,19,soot);
            Word(e.description,460,b+1,388,17,soot);
            Word(e.extra,271,b+30,586,16,umber);
            if(i<3)Box(125,b+66,708,1,A(ruleInk,.67f));
        }
        Etch(122,442,713,ruleInk);
        if(parent!=Page.Title)Word(Bind("H    Подсказки    ","L3    Подсказки    ")+(data.noTips?"Выкл.":"Вкл."),129,452,246,16,Inside(120,446,329,46)?rust:umber);
        Word(Bind("A / D    Листать","‹    Главы    ›"),411,452,165,16,umber);
        Word(Bind("Esc    Назад","B    Назад"),727,452,114,16,Inside(676,444,175,46)?rust:umber);
    }
}
