using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public partial class Belfry {
    Gamepad pad;
    bool padMode,axisDownPressed;
    int padX,padY,tapX,tapY;
    float repeatX,repeatY;
    int StickDirection(float v,int last){
        if(Abs(v)<(last==0?.53f:.31f))return 0;
        return v>0?1:-1;
    }
    int Navigate(int dir,int last,ref float delay){
        if(dir==0){delay=0;return 0;}
        if(dir!=last){delay=.41f;return dir;}
        delay-=Time.unscaledDeltaTime;
        if(delay>0)return 0;
        delay=.14f;return dir;
    }
    void PollPad(){
        var device=Gamepad.current;
        if(device!=pad){pad=device;padX=padY=0;padMode=pad!=null;}
        tapX=tapY=0;axisDownPressed=false;
        if(pad==null){padMode=false;return;}
        var stick=pad.leftStick.ReadValue();
        var cross=pad.dpad.ReadValue();
        int horizontal=StickDirection(Abs(cross.x)>.1f?cross.x:stick.x,padX);
        int vertical=StickDirection(Abs(cross.y)>.1f?cross.y:stick.y,padY);
        axisDownPressed=vertical<0&&padY>=0;
        tapX=Navigate(horizontal,padX,ref repeatX);
        tapY=Navigate(vertical,padY,ref repeatY);
        padX=horizontal;padY=vertical;
        if(tapX!=0||tapY!=0||pad.buttonSouth.wasPressedThisFrame||pad.buttonEast.wasPressedThisFrame||
            pad.buttonWest.wasPressedThisFrame||pad.buttonNorth.wasPressedThisFrame||
            pad.leftShoulder.wasPressedThisFrame||pad.rightShoulder.wasPressedThisFrame||
            pad.leftStickButton.wasPressedThisFrame||pad.rightStickButton.wasPressedThisFrame||
            pad.startButton.wasPressedThisFrame||pad.selectButton.wasPressedThisFrame)padMode=true;
        var mouse=Mouse.current;
        if(kb!=null&&kb.anyKey.wasPressedThisFrame||mouse!=null&&
           (mouse.leftButton.wasPressedThisFrame||mouse.rightButton.wasPressedThisFrame||mouse.delta.ReadValue().sqrMagnitude>9))padMode=false;
    }
    bool Hit(Key k){
        if(kb!=null&&kb[k].wasPressedThisFrame)return true;
        if(pad==null)return false;
        switch(k){
            case Key.LeftArrow:return tapX<0;
            case Key.RightArrow:return tapX>0;
            case Key.DownArrow:return tapY<0;
            case Key.UpArrow:return page!=Page.Game&&page!=Page.Lesson&&tapY>0;
            case Key.Enter:return (page!=Page.Lesson||lesson!=Lesson.Jump&&lesson!=Lesson.Drop&&lesson!=Lesson.Wings)&&pad.buttonSouth.wasPressedThisFrame;
            case Key.Space:return pad.buttonSouth.wasPressedThisFrame;
            case Key.Escape:return pad.startButton.wasPressedThisFrame||
                (page!=Page.Game&&(page!=Page.Lesson||lesson!=Lesson.Roll)&&pad.buttonEast.wasPressedThisFrame);
            case Key.J:return pad.buttonWest.wasPressedThisFrame;
            case Key.LeftShift:return pad.buttonEast.wasPressedThisFrame;
            case Key.E:return pad.buttonNorth.wasPressedThisFrame;
            case Key.Q:return pad.leftShoulder.wasPressedThisFrame;
            case Key.L:return pad.rightShoulder.wasPressedThisFrame;
            case Key.M:return pad.selectButton.wasPressedThisFrame;
            case Key.F1:return pad.rightStickButton.wasPressedThisFrame;
            case Key.H:return pad.leftStickButton.wasPressedThisFrame;
            default:return false;
        }
    }
    bool Hold(Key k)=>(kb!=null&&kb[k].isPressed)||k==Key.LeftArrow&&padX<0||
        k==Key.RightArrow&&padX>0||k==Key.DownArrow&&padY<0;
    string Bind(string keyboard,string gamepad)=>padMode?gamepad:keyboard;
    readonly string[] padKeys={"Стик / D-pad","A","↓ + A","A  ×  2","X","B","B  ›  X","LB","Y","A / ↓","View","RB","Menu","Menu","A","R3"};
    Entry Controls(int i){
        var e=book[i];
        if(!padMode)return e;
        string first=e.description,last=e.extra;
        switch((Lesson)i){
            case Lesson.Walk:first="Левый стик или крестовина.";last="Наклони стик влево или вправо, чтобы бежать.";break;
            case Lesson.Jump:last="Нажми A. Стиком можно менять направление в воздухе.";break;
            case Lesson.Drop:first="Удерживай вниз и нажми A на уступе.";last="Спуститься можно только с тонкой платформы.";break;
            case Lesson.Wings:last="Получив перо, нажми A ещё раз в воздухе.";break;
            case Lesson.Attack:first="Нажми X рядом с врагом.";last="Нажми X три раза подряд, чтобы провести серию.";break;
            case Lesson.Roll:first="Выбери направление и нажми B.";break;
            case Lesson.Counter:last="Когда загорится золотая метка, нажми X.";break;
            case Lesson.Use:first="Подойди к находке и нажми Y.";break;
            case Lesson.Passage:first="У стрелки нажми A для подъёма или вниз для спуска.";break;
            case Lesson.Map:last="Нажми View ещё раз или вернись кнопкой B.";break;
            case Lesson.Log:first="Нажми RB, чтобы проверить решётки замка.";break;
            case Lesson.Menu:first="Выбор — левый стик или крестовина.";last="A подтверждает выбор, B возвращает назад.";break;
            case Lesson.Help:last="Влево и вправо — главы. B — назад. L3 — подсказки.";break;
        }
        return new Entry(e.title,padKeys[i],first,last);
    }
}
