using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class Belfry {
    // All details stay in the coordinate system of the original character design.
    // The eyelid, loose hair and mouth have separate motion from the cranium.
    void CastPortrait(Actor a){
        HeadFrame frame=new HeadFrame(a);
        V d=frame.down;
        Wardrobe rig=a.bard?bardRig:knightRig;
        float s=frame.scale;
        V At(float x,float y)=>frame.At(x,y);
        if(a.bard){
            V pen=At(204,98);
            p.Line(At(219,91),pen,0x44333d,1.58f);
            p.Line(pen,At(213,101),0x926f65,.54f);
            float flutter=4*Sin(t*6)+13*Abs(a.wind)+3.6f*Sin(t*4.1f+.7f)+6*a.trail;
            V stem=Polar(Atan2(-d.x,d.y)*Rad2Deg+flutter*a.face,1);
            rig.hair.Place(p,pen,194,96,-stem*(s*a.face),new V(-stem.y,stem.x)*s);
        }else{
            float gust=Abs(a.wind);
            V fall=V.Lerp(d,new V(a.wind,.28f),gust);
            fall.y+=.4f*a.trail;
            fall=V.Lerp(fall,new V(.62f+.07f*Sin(t*5.4f),.35f+.05f*Cos(t*4)),Cue(a.drape,.23f,.94f));
            rig.hair.Place(p,At(259,154),261,154,-LimbSide(fall.normalized,a.face)*s,fall*s,
                .94f,.82f+gust,t*6);
        }
        var expression=PortraitExpression(a);
        rig.bust.PoseFace(p,a.bard,expression);
        rig.bust.Bust(p,frame.basePoint,d,CastVertical(a),a.face,frame.anchor,s,portrait:true);
        // Keep the same single catchlight as in the final shot in the drains.
        if(expression.blink<.3f&&p.scale>1.5f){
            V gleam=a.bard?At(222+expression.look,161.5f+expression.rise)
                :At(189+expression.look,134.5f+expression.rise);
            float close=Cue(p.scale,1.9f,3.55f);
            p.Oval(gleam.x,gleam.y,Lerp(.12f,.079f,close),Lerp(.09f,.056f,close),
                p.Mix(0xffe6c6,0xe2b89e,close));
        }
    }

    // Match-cut to the detailed portrait already used for the game's dialogue.
    void WatchfulEye(){
        float q=t-9.05f,f=Cue(q,0,.94f);
        float zoom=1.98f+.28f*f;
        V iris=new V(205-25*f,105+1.8f*Sin(q*4));
        V u=Polar(174+3*f,zoom),v=new V(u.y,-u.x);
        knightRig.eye.Place(p,iris,521,156,u,v,.89f);
        float glint=Pulse(q,.21f,.73f);
        V reflection=iris+new V(-4+14*f,-5+6*f);
        p.Glow(reflection.x,reflection.y,8,7,0xe68748,.29f+.32f*glint);
        p.Line(reflection,reflection+new V(1,-3),0xf3cb98,.93f);
        p.Line(reflection+new V(2,0),reflection+new V(3,-2),0xeda66d,.65f);
        for(int i=0;i<5;i++){
            float s=Repeat(q*.54f+i*.31f,1);
            float x=47+74*i-6*s,y=17+141*s*s;
            p.Line(x,y-2,x-1,y,0x836765,.67f);
            p.Dot(x-1,y-.5f,0xe5ccaf);
        }
        float blade=327+27*f;
        p.Line(blade-12,0,blade,216,0x28222e,17);
        p.Line(blade-12,0,blade,216,0x625e61,14);
        p.Line(blade-17,0,blade-5,216,0x999495,4);
        p.Line(blade-18,0,blade-6,216,0xdbd1bb,1);
        p.Glow(blade-10,15+194*f,50,37,0xffcb89,glint*.49f);
        Weather(.12f);
    }
}
