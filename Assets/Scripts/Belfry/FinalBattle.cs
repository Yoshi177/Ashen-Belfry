using UnityEngine;
using static UnityEngine.Mathf;

// Timings, ground markings and collision checks share the same attack coordinates.
public partial class Belfry {
    readonly Move[] stoneCycle={Move.Claw,Move.Dive,Move.Roar,Move.Rocks};
    readonly Move[] veilCycle={Move.Sweep,Move.Cyclones,Move.Meteors};
    const int StoneHP=52,VeilHP=48;
    const float sweepRange=222,clawRange=174,diveRadius=102,roarRange=355;
    const float rockRadius=38,rainRadius=182;
    float RockX(Mob m,int n)=>84+n*158+m.band;
    float WindX(Mob m,int n)=>m.sign>0?-70+(m.age-n*1.35f)*535:width+70-(m.age-n*1.35f)*535;
    bool InBattle=>R==Roof&&!data.finished;
    AudioClip beastRoar;

    void PrepareAttack(Mob m,Move move){
        m.move=move;m.sign=Sign(x-m.x);m.origin=m.x;m.target=x;m.hits=0;
        float warn=.72f;
        switch(move){
            case Move.Dive:m.target=Clamp(x,80,width-80);warn=1.05f;break;
            case Move.Roar:warn=.85f;break;
            case Move.Rocks:m.band=Clamp(Repeat(x-5,158)-79,-38,38);warn=1.05f;break;
            case Move.Sweep:warn=.85f;break;
            case Move.Cyclones:
                m.sign=x>width/2?-1:1;
                m.target=m.sign>0?90:width-90;warn=1.3f;break;
            case Move.Meteors:m.target=Clamp(x,190,width-190);warn=1.1f;break;
        }
        m.Set(Intent.Wind,warn);
        Sound(move==Move.Cyclones||move==Move.Sweep?Fx.Rise:Fx.Stone,.68f);
    }

    void TickBoss(Mob m,float dt){
        float q=m.Progress;
        if(m.state==Intent.Transform){
            if(q>=.47f&&!m.connected){
                m.connected=true;shake=7;Sound(Fx.Quake);
                Impact(m.x,m.level-70,1,2,false);
            }
            if(q>=1){m.human=true;m.sign=Sign(x-m.x);m.Set(Intent.Rest,.58f);}
            return;
        }
        if(m.state==Intent.Rest){
            if(q>=1)m.Set(Intent.Follow,0);
            return;
        }
        if(m.state==Intent.Follow){
            var moves=m.human?veilCycle:stoneCycle;
            var move=moves[m.turn%moves.Length];
            bool approach=move==Move.Claw||move==Move.Sweep||move==Move.Roar;
            if(approach&&Abs(x-m.x)>(move==Move.Roar?265:128)&&m.age<4.4f){
                m.sign=Sign(x-m.x);
                float pace=m.human?314:255;
                m.x=Clamp(m.x+m.sign*pace*dt,77,width-77);m.pace+=dt*8;
            }else PrepareAttack(m,move);
            return;
        }
        if(m.state==Intent.Wind){
            if(m.move==Move.Dive){
                m.lift=555*Cue(q,0,.53f);
                m.x=Lerp(m.origin,m.target,Cue(q,.46f,.87f));
            }
            if(m.move==Move.Cyclones){
                m.x=SmoothStep(m.origin,m.target,Clamp01(q*1.45f));
                // The second form rises above ground combos, still in reach of a jumping cut.
                m.lift=134*Cue(q,0,.68f);
            }
            if(q<1)return;
            float duration=m.move switch {
                Move.Claw=>.39f,Move.Dive=>.34f,Move.Roar=>.66f,Move.Rocks=>.55f,
                Move.Sweep=>.46f,Move.Cyclones=>4.12f,_=>1.82f
            };
            m.Set(Intent.Attack,duration);
            if(m.move==Move.Roar&&beastRoar)effects.PlayOneShot(beastRoar,.8f);
            else Sound(m.move==Move.Sweep?Fx.Cleave:m.human?Fx.Rise:Fx.Claw);
            return;
        }

        float along=(x-m.x)*m.sign;
        switch(m.move){
            case Move.Claw:
                if(q>=.38f&&!m.connected){
                    m.connected=true;
                    if(along>=-25&&along<=clawRange&&m.level-y<114){
                        if(Invulnerable&&immune<=0){counterWindow=ReplyTime;counterTarget=m;}
                        else Damage(1,m.sign);
                    }
                }
                break;
            case Move.Dive:
                m.lift=555*(1-q*q);
                if(q>=1){
                    Dust(m.x,m.level,0,23);Sound(Fx.Quake);shake=8;
                    if(Abs(x-m.target)<=diveRadius)Damage(2,Sign(x-m.target));
                }
                break;
            case Move.Roar:
                if(!m.connected&&q>.08f){
                    m.connected=true;shake=5;
                    if(along>=-12&&along<=roarRange&&!Invulnerable){
                        Damage(1,m.sign);
                        if(page!=Page.Game)return;
                        vx=m.sign*850;vy=-285;stun=.34f;grounded=false;
                    }
                }
                break;
            case Move.Rocks:
                if(q>=1){
                    for(int i=0;i<8;i++){
                        float a=RockX(m,i);Dust(a,m.level,0,7);
                        if(Abs(x-a)<=rockRadius)Damage(1,Sign(x-a));
                    }
                    shake=5;Sound(Fx.Quake);
                }
                break;
            case Move.Sweep:
                if(!m.connected&&q>=.48f){
                    m.connected=true;
                    if(Abs(x-m.x)<=sweepRange&&m.level-y<66)Damage(2,Sign(x-m.x),true);
                }
                break;
            case Move.Cyclones:
                m.lift=134*(1-Cue(q,.84f,1));
                for(int i=0;i<2;i++){
                    int bit=1<<i;
                    if((m.hits&bit)!=0||Abs(x-WindX(m,i))>34)continue;
                    m.hits|=bit;
                    // A wall of wind spans the arena height. The dodge must go into the wind.
                    if(roll>.04f&&dir*m.sign<0){Sound(Fx.Roll);Dust(x,y,dir,6);}
                    else Damage(1,m.sign,true);
                }
                break;
            case Move.Meteors:
                // Three waves hit the same locked area. The other side stays safe throughout.
                for(int i=0;i<3;i++){
                    int bit=1<<i;
                    if((m.hits&bit)!=0||m.age<.5f+i*.54f)continue;
                    m.hits|=bit;
                    for(int j=0;j<5;j++)Dust(m.target+(j-2)*72,m.level,0,6);
                    Sound(Fx.Quake,.76f);shake=4;
                    if(Abs(x-m.target)<=rainRadius)Damage(1,Sign(x-m.target));
                }
                break;
        }
        if(q>=1){
            m.turn++;m.lift=0;
            m.Set(Intent.Rest,m.move==Move.Dive?1.38f:m.move==Move.Cyclones?1.25f:.95f);
        }
    }
}
