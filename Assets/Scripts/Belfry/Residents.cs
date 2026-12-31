using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public partial class Belfry
{
    readonly string[] people={"Сестра Агата","Торн, кузнец","Сойка, курьер","Ив, фонарщик"};
    readonly int[] homes={14,18,3,12}, wants={21,17,24,16}, locals={720,770,311,960};
    readonly int[] lanternX={265,1190,1850};
    readonly string[] tasks={"Сон без колоколов","Плата за переправу","Письмо без печати","Три огня в тумане"};
    readonly string[] reward={"Ещё одно сердце","Третье зелье и проход в Цистерну","Почтовый ход в Костницу","Подъёмник до Маяка"};
    readonly string[] greeting={
        "Потише, милая. Маленький у окна только задремал.\nДо рассвета всё считал удары колокола.",
        "Видишь клеймо на решётке? Моё.\nПо ту сторону уже третий день сидит мой брат.",
        "Вчера у моста меня обыскали. Сумку вернули.\nВот только одного письма недостаёт.",
        "У третьей сваи опять треснуло весло. Слышала?\nТам мелко. Лодочники в тумане сбиваются с пути."
    };
    readonly string[] request={
        "Принеси лунный мак из Висячего сада. Ищи подъём\nна Акведуке. Без ангельского пера туда не попасть.",
        "Достань латунь со Склада и очисти Литейную от тварей.\nЯ починю подъёмник в Цистерну.",
        "Верни донесение из Архива над Часовней.\nКлюч спрятан в Голубятне, вход с Крыш.",
        "В Маяке остался длинный фитиль. Достань его и зажги\nтри фонаря на Пристани. К Маяку иди через Акведук."
    };
    readonly string[] grateful={
        "Я оставила тебе одну склянку. Пей, пока тёплая.\nА мальчишка наш до утра проспал.",
        "Готово. Теперь из Литейной можно выйти в Цистерну.\nПришил тебе на пояс петлю. Под третью склянку.",
        "Спрячу письмо под подкладкой. Спускайся в Костницу\nчерез почтовый ход. Там тебя искать не станут.",
        "Слышишь? У причала швартуется лодка. Впервые за зиму.\nДержи ключ от подъёмника. Он идёт прямо к Маяку."
    };
    int Resident=>System.Array.IndexOf(homes,R);
    bool NearResident=>Resident>=0&&Abs(x-locals[Resident])<64&&Abs(y-ground)<22;
    bool Accepted(int n)=>(data.accepted&(1<<n))!=0;
    bool Done(int n)=>(data.completed&(1<<n))!=0;
    bool Ready(int n)=>Has(wants[n])&&(n!=1||Dead(38)&&Dead(39))&&(n!=3||data.lamps==7);
    int NearLamp(){
        if(R==12&&grounded&&y==ground&&Has(16))
            for(int i=0;i<3;i++)if(Abs(x-lanternX[i])<53&&(data.lamps&(1<<i))==0)return i;
        return -1;
    }
    void Ignite(int i){
        data.lamps|=1<<i;
        Tell(data.lamps==7?"Все огни горят   ·   Вернитесь к Иву":"Фонарь зажжён   ·   "+LampCount+" / 3");
        Chime(4);Save();
    }
    int LampCount=>(data.lamps&1)+((data.lamps>>1)&1)+((data.lamps>>2)&1);
    string Objective(int n){
        if(Done(n))return "Получено   ·   "+reward[n];
        if(Ready(n))return "Вернуться к заказчику   ·   "+names[homes[n]];
        switch(n){
            case 0:return "Найти лунный мак в Висячем саду над Акведуком";
            case 1:return !Has(17)?(Has(13)?"Зайти на Склад с Пристани за латунью":"Взять ключ склада на Канале, найти латунь на Складе"):
                "Победить врагов в Литейной   ·   "+((Dead(38)?1:0)+(Dead(39)?1:0))+" / 2";
            case 2:return Has(23)?"Взять донесение в Архиве над Часовней":"Подняться с Крыш в Голубятню за ключом Архива";
            default:return Has(16)?"Зажечь фонари на Пристани   "+Bind("E","Y")+"   ·   "+LampCount+" / 3":"Достать фитиль наверху Маяка, к западу от Акведука";
        }
    }
    int ObjectiveRoom(int n){
        if(Ready(n))return homes[n];
        if(n==1)return Has(17)?19:Has(13)?17:13;
        if(n==2&&!Has(23))return 23;
        if(n==3&&Has(16))return 12;
        return wants[n];
    }
    enum Speech { Greeting, Offer, Reminder, TurnIn, Thanks }
    Speech speech;
    int speaker;
    void Talk(){
        speaker=Resident;
        data.met|=1<<speaker;
        speech=Done(speaker)?Speech.Thanks:!Accepted(speaker)?Speech.Greeting:Ready(speaker)?Speech.TurnIn:Speech.Reminder;
        Save();Go(Page.Talk);
    }
    void CloseTalk(){
        Go(Page.Game);immune=Max(immune,.55f);notice=0;
    }
    void Conversation(bool cancel,bool confirm){
        if(cancel){CloseTalk();return;}
        bool choice=speech==Speech.TurnIn&&speaker==2;
        if(choice&&(Hit(Key.A)||Hit(Key.D)||Hit(Key.LeftArrow)||Hit(Key.RightArrow)))index=1-index;
        if(choice&&!padMode&&Mouse.current!=null&&Mouse.current.delta.ReadValue().sqrMagnitude>0){
            if(Inside(198,450,229,49))index=0;
            if(Inside(575,450,303,49))index=1;
        }
        if(!confirm)return;
        if(choice&&Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame){
            if(Inside(198,450,229,49))index=0;
            else if(Inside(575,450,303,49))index=1;
            else return;
        }
        switch(speech){
            case Speech.Greeting:speech=Speech.Offer;break;
            case Speech.Offer:
                data.accepted|=1<<speaker;Save();
                if(Ready(speaker))speech=Speech.TurnIn;
                else {CloseTalk();Tell("Задание принято   ·   "+tasks[speaker]+Bind("   [ L ]","   [ RB ]"));}
                break;
            case Speech.TurnIn:
                if(!Ready(speaker)||Done(speaker)){CloseTalk();break;}
                if(choice)data.letterChoice=index+1;
                data.completed|=1<<speaker;
                data.health=Hearts;data.flasks=FlaskLimit;
                speech=Speech.Thanks;Chime(4);Save();break;
            default:CloseTalk();break;
        }
    }
    void DialogueBox(){
        int n=speaker;
        Box(0,0,960,540,A(ink,.16f));
        Sheet(26,305,908,224);
        ReturnMark(879,335);
        Sprite(citizens[n],121,492,147);
        Word(people[n],208,331,380,23,rust);
        Word(tasks[n],552,336,314,17,umber,true);
        Etch(208,373,654,ruleInk);
        string line=speech==Speech.Greeting?greeting[n]:speech==Speech.Offer?request[n]:
            speech==Speech.Reminder?Objective(n)+"\nЯ буду ждать здесь.":
            speech==Speech.TurnIn?(n==2?"Здесь имена тех, кто открыл ворота страже.\nОтдать список людям или спрятать до суда?":n==0?"Мак… Даже лепестки целы. Дашь мне его?":n==1?"И латунь нашлась? Давай сюда. Примерим втулку.":"Все три горят? Слышу, кто-то уже тянет канат.") :
            n==2&&data.letterChoice==2?"Утром имена будут на каждой двери. Если станет жарко,\nуходи почтовым ходом в Костницу.":grateful[n];
        Word(line,208,397,700,19,soot);
        if(n==2&&speech==Speech.TurnIn){
            Gem(index==0?194:575,475,7,rust);
            Word("‹   Спрятать до суда",208,461,334,17,index==0?rust:umber);
            Word("Огласить имена   ›",590,461,285,17,index==1?rust:umber);
            Word(Bind("← / →     E","‹  /  ›    A"),432,463,140,16,soot,true);
        }else{
            Word(speech==Speech.Offer?"Награда   ·   "+reward[n]:speech==Speech.Thanks?reward[n]:Bind("Esc   Уйти","B   Уйти"),208,463,486,16,umber);
            Word(Bind("E    ","A    ")+(speech==Speech.Offer?"Принять":speech==Speech.TurnIn?"Завершить":speech==Speech.Greeting?"Далее":"До встречи"),720,461,186,18,rust);
        }
    }
    void Journal(){
        Pic(street,0,0,960,540,Dye(0x685e4a));
        Sheet(54,0,852,539);
        Bookmark(118,0,56);Seal(131,44,37);
        Type("Проходы замка",480,29,3,soot);ReturnMark(828,27);
        Etch(111,75,728,ruleInk);
        int row=0;
        for(int i=0;i<passages.Length;i++){
            var p=passages[i];if(p.gate!=Gate.Bolt)continue;
            float b=86+row++*58;
            if(Opened(i))Seal(134,b+19,27);
            Word(names[p.a]+"   —   "+names[p.b],168,b,638,21,soot);
            Word(Opened(i)?"Открыто в обе стороны":"Снять засов   ·   "+names[p.a],168,b+26,618,17,Opened(i)?umber:rust);
        }
        Etch(111,378,728,ruleInk);
        Word("Осколки витража    "+GlassCount+" / 15",124,382,712,17,soot);
        Word("5   ·   Тайные печати на шкале пути      10   ·   Защита от первой ловушки в комнате",124,407,712,15,umber);
        Word("15   ·   Верни два сердца при превращении Горгульи",124,429,712,15,umber);
        FolioLinks();
    }
}
