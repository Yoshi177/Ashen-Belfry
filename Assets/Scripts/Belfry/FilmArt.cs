using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class Belfry {
    static V Polar(float degrees,float length){
        float r=degrees*Deg2Rad;return new V(Cos(r),Sin(r))*length;
    }
    static V BentKnee(V hip,V sole,float face,float length=19){
        V d=sole-hip;
        float reach=d.magnitude;
        V along=d.normalized;
        float bend=Flex(length,reach*.5f);
        return hip+d*.5f+face*bend*new V(along.y,-along.x);
    }
    static Actor Figure(float hipX,float hipY,float lean=0,float face=1,bool bard=false){
        var a=new Actor{hip=new V(hipX,hipY),face=face,scale=1,bard=bard};
        a.neck=a.hip+Polar(lean-90,24);
        a.head=a.neck+Polar(lean*.53f-90,7.8f)+new V(face,0);
        a.tilt=lean*.36f;
        a.hand=a.neck+new V(-6*face,27);a.farHand=a.neck+new V(9*face,25);
        return a;
    }
    static void Plant(ref Actor a,V foot,V far){
        a.foot=foot;a.farFoot=far;
        a.knee=BentKnee(a.hip,foot,a.face);a.farKnee=BentKnee(a.hip,far,a.face);
    }
    // Step length is world speed times the time between heel strikes. During
    // stance each sole stays on one particular stone until the toe rolls off.
    Actor WalkAt(float x,float floor,float phase,float distance,bool running,bool isBard){
        float cycle=Repeat(phase,1);
        float swing=Sin(PI*phase);
        float bob=Cos(2*PI*cycle);
        float y=floor-(running?32:34)+(running?3.4f:1.55f)*bob;
        var a=Figure(x,y,(running?25:9)+2*bob,1,isBard);
        V Foot(float u){
            u=Repeat(u,2);
            float contact=running?.67f:1.02f;
            float f=InverseLerp(contact,2,u),arc=Sin(f*PI);
            float dx=distance*(.5f*contact-u+2*SmoothStep(0,1,f));
            return new V(x+dx-(running?6:1)*arc,floor-(running?16:6)*arc*(1+.38f*Cos(PI*f)));
        }
        Plant(ref a,Foot(phase),Foot(phase+1));
        float w=Cos(PI*phase);
        a.hand=a.neck+new V(-18*w,16-5*w);
        a.farHand=a.neck+new V(18*w,16+5*w);
        a.wind=running?-.95f:-.41f;
        a.head+=new V(.8f*swing,-.67f*bob);
        return a;
    }
    static Actor Between(Actor a,Actor b,float f){
        if(f<=0)return a;if(f>=1)return b;
        if(a.elbow!=V.zero||b.elbow!=V.zero)a.elbow=V.Lerp(Elbow(a),Elbow(b),f);
        if(a.farElbow!=V.zero||b.farElbow!=V.zero)a.farElbow=V.Lerp(Elbow(a,true),Elbow(b,true),f);
        a.hip=V.Lerp(a.hip,b.hip,f);a.neck=V.Lerp(a.neck,b.neck,f);
        a.head=V.Lerp(a.head,b.head,f);a.hand=V.Lerp(a.hand,b.hand,f);
        a.farHand=V.Lerp(a.farHand,b.farHand,f);a.foot=V.Lerp(a.foot,b.foot,f);
        a.farFoot=V.Lerp(a.farFoot,b.farFoot,f);a.knee=V.Lerp(a.knee,b.knee,f);
        a.farKnee=V.Lerp(a.farKnee,b.farKnee,f);a.tilt=LerpAngle(a.tilt,b.tilt,f);
        a.blink=Lerp(a.blink,b.blink,f);a.mouth=Lerp(a.mouth,b.mouth,f);
        a.soleRoll=Lerp(a.soleRoll,b.soleRoll,f);a.farSoleRoll=Lerp(a.farSoleRoll,b.farSoleRoll,f);
        a.twist=Lerp(a.twist,b.twist,f);a.trail=Lerp(a.trail,b.trail,f);
        a.drape=Lerp(a.drape,b.drape,f);a.wind=Lerp(a.wind,b.wind,f);
        a.wound=Lerp(a.wound,b.wound,f);a.bandage=Lerp(a.bandage,b.bandage,f);
        return a;
    }
    void SwordAt(V grip,float angle,float reveal=Extracted){
        V d=Polar(angle,1),n=new V(-d.y,d.x);
        V hilt=grip+4*d;
        // Leave the pommel beyond the second gauntlet. Both hands
        // close on the same straight leather grip in every orientation.
        V pommel=grip-d*9.7f;
        p.Line(pommel,hilt,0x15141c,2.1f);
        p.Line(pommel,hilt,0x874c39,1);
        for(int i=1;i<10;i++)p.Line(grip-d*i-n*.63f,grip-d*(i-.46f)+n*.65f,0x331e22,.37f);
        p.Oval(pommel.x,pommel.y,1.56f,1.49f,0x21161f);
        p.Oval(pommel.x,pommel.y,1.14f,1.06f,0x875332);
        p.Line(pommel-.71f*n,pommel+.22f*n,0xf3cb87,.51f);
        float steel=Min(44,reveal-.25f);
        V end=grip+steel*d;
        if(steel>7)p.Poly(0x171727,hilt-n*1.54f,hilt+1.54f*n,end);
        knightRig.blade.Place(p,hilt,137,297,-n*.102f,d*.081f,
            clipY:297+(steel-4)/.081f);
        p.Line(hilt-4.9f*n,hilt+4.35f*n,0x785337,.71f);
        p.Line(hilt-4.75f*n+.21f*d,hilt-1.36f*n+.46f*d,0xe3b87c,.41f);
        p.Oval(hilt.x,hilt.y,1.26f,1.26f,0x391922);
        p.Dot(hilt.x-.35f,hilt.y-.5f,0xdf9460);
        if(steel>8)p.Line(hilt+4*d-n*.76f,end,0xcdc0b4,.42f);
        if(reveal<Extracted){
            V light=V.Lerp(end,hilt,Cue(reveal,20,43));
            p.Glow(light.x,light.y,4,4,0xffedb9,.65f*Pulse(reveal,18,44));
            return;
        }
        float glint=Pulse(t,8.29f,8.92f)+Pulse(t,12.81f,13.43f)+Pulse(t,16.14f,16.5f);
        V catchLight=hilt+(.56f*glint+.16f)*(end-hilt);
        p.Glow(catchLight.x,catchLight.y,6,6,0xffdb9a,glint*.56f);
    }
    void Weather(float weight,float speed=0){
        for(int i=0;i<145*weight;i++){
            int h=Chip(i,17);
            float z=.48f+.023f*h;
            float y=Repeat(23*i+t*z*264,215)-6;
            float x=Repeat(61*i-(speed+54*t)*z,395)-4;
            p.Line(x,y,x-1.5f*z,y+7*z,i%4==0?0x8795a7:0x546074,.7f);
        }
    }
    void Burst(V at,float age,int color,float speed=88,int count=38,bool water=false){
        if(age<0||age>1.3f)return;
        for(int i=0;i<count;i++){
            float s=age-(i%7)*.006f;
            float life=.22f+.015f*Chip(9,i);
            if(s<0||s>=life)continue;
            V d=Polar(i*137.5f,speed*(.35f+.022f*Chip(i,1)));
            if(water)d.y=-Abs(d.y)-speed*.26f;else d.y-=speed*.26f;
            V q=at+s*d+new V(0,169*s*s);
            if(water&&q.y>at.y)continue;
            int c=p.Mix(color,water?0x33475e:0x9e3430,s/life);
            p.Line(q,q-new V(d.x,d.y+338*s)*.032f,c,.94f);
        }
        if(!water)p.Glow(at.x,at.y,30,24,color,.52f*Tail(age,0,.185f));
    }
    void Flicker(V pos,float s){
        for(int i=0;i<4;i++){
            float a=Sin(s*14+i*2);
            p.Line(pos+new V(i-2,0),pos+new V(a*2,-4-i+a),0xcc4c25);
        }
        p.Oval(pos.x,pos.y-2,1.35f,3,0xffd480);
        p.Glow(pos.x,pos.y,29,36,0xff893e,.24f+.04f*Sin(s*13));
    }
    static float MouthShape(float q,float from,float to){
        if(q<from||q>to)return 0;
        return (.22f+.78f*Abs(Sin(13*q)*Cos(6*q)))*Cue(q,from,from+.12f)*(1-Cue(q,to-.1f,to));
    }
}
