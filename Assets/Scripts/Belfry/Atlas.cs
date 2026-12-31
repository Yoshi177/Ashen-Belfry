using UnityEngine;
using static UnityEngine.Mathf;

public partial class Belfry
{
    bool Seen(int n)=>n>=0&&(data.seen&(1<<n))!=0;
    readonly string[] mapLabels={
        "Канализация", "Подъём", "Поверхность", "Сады", "Вход", "Приёмная", "Винные подвалы", "Жуткая темница",
        "Кладовая", "Кухня", "Большой зал", "Галерея", "Убежище", "Гостиная", "Балкон", "Чердак", "Крыша с боссом"
    };
    readonly Rect[] mapRooms={
        new Rect(26,313,105,38), // Канализация
        new Rect(147,313,93,38), // Подъём
        new Rect(141,250,105,38), // Поверхность
        new Rect(261,250,82,38), // Сады
        new Rect(359,250,77,38), // Вход
        new Rect(452,250,106,38), // Приёмная
        new Rect(432,313,137,38), // Винные подвалы
        new Rect(501,377,163,38), // Жуткая темница
        new Rect(589,313,140,38), // Кладовая
        new Rect(805,250,117,38), // Кухня
        new Rect(577,250,209,38), // Большой зал
        new Rect(577,187,209,38), // Галерея
        new Rect(452,187,106,38), // Убежище
        new Rect(805,187,117,38), // Гостиная
        new Rect(805,125,117,38), // Балкон
        new Rect(577,125,209,38), // Чердак
        new Rect(805,63,117,38), // Крыша с боссом
    };
    Vector2 Port(Passage p,int room){
        var box=mapRooms[room];
        if(p.a==Ascent&&p.b==Surface)return new Vector2(192,room==Ascent?box.y:box.yMax);
        var side=p.Side(room);
        float a=box.center.x;
        if(Vertical(side)){
            var other=mapRooms[p.Other(room)];
            if(Vertical(p.Side(p.Other(room)))){
                float lo=Max(box.x,other.x)+10,hi=Min(box.xMax,other.xMax)-10;
                a=Lerp(lo,hi,p.X(p.a)/Span(p.a));
            }else a=Lerp(box.x,box.xMax,p.X(room)/Span(room));
            return new Vector2(Round(a),side==ExitSide.Up?box.y:box.yMax);
        }
        return new Vector2(side==ExitSide.Left?box.x:box.xMax,box.center.y);
    }
    void DrawConnection(int i){
        var p=passages[i];
        var u=Port(p,p.a);var v=Port(p,p.b);
        Color c=Seen(p.a)||Seen(p.b)?umber:A(umber,.56f);
        float elbow=Vertical(p.sideA)?v.y:u.y;
        Box(Min(u.x,v.x)-1,elbow-1,Abs(u.x-v.x)+2,3,c);
        if(u.y!=v.y)Box((Vertical(p.sideA)?u.x:v.x)-1,Min(u.y,v.y),3,Abs(u.y-v.y)+1,c);
        if(p.gate==Gate.Lift)Word("Лифт",662,56,108,14,rust,true);
    }
    void DrawLock(Vector2 at,Color tint){
        float a=at.x,b=at.y;
        Box(a-6,b-7,12,15,vellum);Box(a-4,b-6,8,7,tint);Box(a-2,b-4,4,5,vellum);
        Box(a-6,b-1,12,8,tint);Box(a-1,b+1,2,4,ivory);
    }
    void Map(){
        Pic(city,0,0,960,540,iron);
        Sheet(6,1,948,537,true);
        Type("Карта мира",480,22,2,soot);
        Etch(50,53,861,ruleInk);ReturnMark(893,20);
        for(int i=0;i<VaultStart;i++)DrawConnection(i);
        int count=0;
        for(int n=0;n<mapRooms.Length;n++){
            Rect r=mapRooms[n];
            bool here=n==R;
            if(Seen(n))count++;
            Color frame=here?rust:Seen(n)?soot:ruleInk;
            Box(r.x,r.y,r.width,r.height,frame);
            Box(r.x+2,r.y+2,r.width-4,r.height-4,here?rust:vellum);
            if(here)Box(r.x+5,r.yMax-5,r.width-10,1,gold);
            Word(mapLabels[n],r.x+7,r.y+6,r.width-14,15,here?ivory:Seen(n)?soot:umber,true);
            if(here)Seal(r.x+5,r.y-5,18);
            if(n<Roof&&n!=Refuge&&Seen(n)){
                Gem(r.center.x,r.yMax,9,soot);
                Gem(r.center.x,r.yMax,6,HasGlass(n)?Dye(0x409195):vellum);
            }
        }
        for(int i=0;i<VaultStart;i++){
            var p=passages[i];
            if(!Opened(i)){
                DrawLock(Port(p,p.b),Dye(0xb3221d));
                DrawLock(Port(p,p.a),soot);
            }
            if(p.gate==Gate.Key&&!Has(Refuge)){
                var at=Port(p,p.a);
                Gem(at.x,at.y,12,soot);Gem(at.x,at.y,9,gold);
                Box(at.x-2,at.y-5,5,5,soot);Box(at.x,at.y,2,6,soot);
            }
        }
        int secrets=0;
        for(int j=0;j<6;j++){
            int room=Cistern+j;
            bool known=Discovered(room);
            if(Seen(room))count++;
            if(Has(room))secrets++;
            float u=43+172*(j%3),v=89+38*(j/3);
            Box(u,v,161,32,room==R?rust:umber);
            Box(u+2,v+2,157,28,room==R?soot:vellum);
            Gem(u+13,v+16,8,Has(room)?rust:umber);
            Word(known?names[room]:"?   "+mapLabels[vaultParents[j]],u+22,v+3,134,15,room==R?ivory:soot);
            if(known){
                var r=mapRooms[vaultParents[j]];
                Gem(r.xMax-9,r.y+4,11,Has(room)?rust:umber);
            }
        }
        Word("Посещено   "+count+" / "+names.Length+"     Ларцы   "+secrets+" / 6",54,18,282,16,umber);
        Word(names[R],654,18,224,16,rust,true);
        Word("Витраж   "+GlassCount+" / 15     ·     Бонусы в журнале",722,370,191,15,umber,true);
        Word("Перо   ·   "+(Has(Dungeon)?"получено":"Жуткая темница"),60,168,325,16,soot);
        Word("Ключ   ·   "+(Has(Refuge)?"получен":"Убежище"),60,194,325,16,soot);
        Word( "Колокола   ·   "+((data.bells&1)!=0?"Зал звенит":"Большой зал")+"   /   "+((data.bells&2)!=0?"Балкон звенит":"Балкон"),60,219,375,15,rust);
        Etch(50,427,861,ruleInk);
        Mid("Для лифта нужны два колокола. Разбей треснувшие печати мечом и нажми S.",440,17,umber);
        FolioLinks();
    }
}
