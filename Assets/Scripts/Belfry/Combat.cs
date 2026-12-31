using UnityEngine;
using static UnityEngine.Mathf;

public partial class Belfry
{
    readonly struct Swing
    {
        public readonly float start, end, link, duration, reach, travel;
        public readonly int damage;
        public Swing(float start,float end,float link,float duration,float reach,float travel,int damage){
            this.start=start;this.end=end;this.link=link;this.duration=duration;
            this.reach=reach;this.travel=travel;this.damage=damage;
        }
    }

    // Times in seconds. "link" opens the transition before full recovery.
    readonly Swing[] swings={
        new Swing(.074f,.176f,.244f,.345f, 90,21,1),
        new Swing(.092f,.205f,.277f,.390f,101,28,2),
        new Swing(.164f,.295f,.535f,.535f,118,39,3)
    };
    float sim,freeze,shake,stun,strike,chain,roll,bladeRequest,rollRequest,runPhase,land;
    float counterWindow;
    bool counterCut;
    Mob counterTarget;
    int cut;
    bool airRoll;
    const float RollTime=.37f;
    float RollCooldown=>Has(Ossuary)?.56f:.72f;
    float ReplyTime=>Has(Archive)?1.18f:.84f;
    bool Invulnerable=>immune>0||roll>0&&roll<RollTime-.016f&&roll>.064f;
    bool ActiveCut=>strike>0&&strike>=swings[cut].start&&strike<=swings[cut].end;

    void ResetCombat(){
        flashEnd=sim=freeze=shake=stun=strike=chain=roll=bladeRequest=rollRequest=runPhase=land=0;
        cut=0;airRoll=false;
        counterTarget=null;counterWindow=0;counterCut=false;
        sparks.Clear();
    }

    void QueueBlade(){
        // One queued action per swing, including presses made during impact stop.
        bladeRequest=strike>0&&cut<2?.30f:.17f;
    }

    void BeginSwing(int axis){
        cut=chain>0?(cut+1)%3:0;
        counterCut=counterWindow>0&&counterTarget!=null&&counterTarget.hp>0;
        if(counterCut){
            dir=counterTarget.x<x?-1:1;
            counterWindow=0;
        }else if(axis!=0)dir=axis;
        strike=.0001f;chain=swings[cut].duration+.17f;bladeRequest=0;
        foreach(var m in mobs)m.struck=false;
        Sound(cut==0?Fx.Cut:cut==1?Fx.Rise:Fx.Cleave);
    }

    void Damage(int amount,float away,bool bypassRoll=false){
        if(immune>0||(!bypassRoll&&Invulnerable))return;
        data.health-=amount;immune=1.05f;vx=away*390;stun=.195f;
        roll=chain=strike=bladeRequest=rollRequest=counterWindow=0;
        Sound(Fx.Wound);Impact(x,y-48,away,2,true);
        if(data.health>0)return;
        if(InBattle)data.bestRoofDamage=Max(data.bestRoofDamage,RoofDamage());
        data.health=Hearts;data.flasks=FlaskLimit;Save();Go(Page.Lost);
    }

    void TickHero(float dt,int axis,bool drop){
        stun-=dt;land-=dt;chain-=dt;counterWindow-=dt;
        if(strike>0){
            strike+=dt;
            if(strike>=swings[cut].duration)strike=0;
        }
        if(rollRequest>0&&stun<=0&&cool<=0&&(strike<=0||strike>swings[cut].end)){
            if(axis!=0)dir=axis;
            roll=RollTime;cool=RollCooldown;airRoll=!grounded;
            chain=strike=rollRequest=bladeRequest=0;
            vx=0;Sound(Fx.Roll);
            if(grounded)Dust(x,y,-dir,7);
        }
        if(roll<=0&&stun<=0){
            if(bladeRequest>0&&(strike<=0||strike>=swings[cut].link))BeginSwing(axis);
            if(axis!=0&&strike<=0)dir=axis;
        }
        bladeRequest-=dt;rollRequest-=dt;
        if(grounded)grace=.10f;else grace-=dt;
        if(buffer>0&&stun<=0&&roll<=0&&(strike<=0||strike>swings[cut].end)){
            if(grounded&&drop){if(CanDrop){y+=15;grounded=false;vy=70;}grace=buffer=0;}
            else if(grace>0||Has(Dungeon)&&extra){
                if(grace<=0)extra=false;
                vy=-595;buffer=grace=0;Sound(Fx.Leap);
                Dust(x,y,0,5);
            }
        }
        buffer-=dt;
        float oldX=x;
        if(roll>0){
            float p=1-roll/RollTime;
            // Exact distance, independent of render rate.
            x+=dir*182*(SmoothStep(0,1,p+dt/RollTime)-SmoothStep(0,1,p));
            roll=Max(0,roll-dt);
            if(roll<=0&&grounded)Dust(x,y,-dir,4);
        }else if(stun>0){
            x+=vx*dt;vx=MoveTowards(vx,0,1900*dt);
        }else{
            float control=strike<=0?1:grounded?.12f:.55f;
            vx=MoveTowards(vx,axis*285*control,dt*(grounded?3000:1900));
            x+=vx*dt;
            if(strike>0){
                var move=swings[cut];
                float start=move.start*.45f;
                x+=dir*(move.travel+(counterCut?42:0))*(SmoothStep(0,1,(strike-start)/(move.end-start))-
                                    SmoothStep(0,1,(strike-dt-start)/(move.end-start)));
                // Keep a close-range combo on the front side of its target.
                foreach(var enemy in mobs){
                    float gap=(enemy.x-oldX)*dir;
                    if(enemy.hp>0&&gap>=0&&Abs(enemy.level-enemy.lift-y)<68&&enemy.state!=Intent.Attack)
                        x=oldX+dir*Min((x-oldX)*dir,Max(0,gap-(enemy.Boss?65:32)));
                }
            }
        }
        float prev=y;
        bool wasGrounded=grounded;
        if(airRoll&&roll>.18f)vy=0;
        else vy=Min(850,vy+dt*1440);
        y+=dt*vy;
        if(y<82&&vy<0){y=82;vy=0;}
        LandOnStage(prev,wasGrounded);
        if(!grounded)return;
        if(!wasGrounded&&vy>290){land=.085f;Dust(x,y,0,7);Sound(Fx.Land);}
        vy=0;extra=true;
        if(roll<=0&&strike<=0&&stun<=0){
            float last=runPhase;
            runPhase=Repeat(runPhase+Abs(x-oldX)/126,1);
            if((int)(last*2)!=(int)(runPhase*2)&&Abs(vx)>135){
                Sound(Fx.Boot);Dust(x,y,-dir,2);
            }
        }
    }

    enum Intent { Follow, Wind, Attack, Rest, Stagger, Transform }
    enum Move { Pounce, Knife, Return, Claw, Dive, Roar, Rocks, Sweep, Cyclones, Meteors }
    class Mob
    {
        public float x,home,hurt,sign,age,duration,travel,knock,lift,pace;
        public int type,hp,max,id,turn;
        public bool struck,connected;
        public Intent state;
        public Move move;
        public bool Boss=>type==2;
        public float level,leftLimit,rightLimit,target,origin,band;
        public bool human;
        public int hits;
        public float Progress=>duration<=0?0:Clamp01(age/duration);
        public void Set(Intent next,float seconds){
            state=next;duration=seconds;age=0;connected=false;
        }
    }


    void Wound(Mob m){
        // Boss armour absorbs part of a combo during committed attacks.
        // A timed riposte and the whole recovery window always deal full damage.
        int damage=swings[cut].damage+(counterCut?(Has(Archive)?3:2):0)+(cut==2&&Has(Forge)?1:0);
        if(m.Boss&&!counterCut&&(m.state==Intent.Wind||m.state==Intent.Attack))
            damage=Max(1,damage-1);
        m.struck=true;m.hp=Max(0,m.hp-damage);m.hurt=.145f;
        m.knock=dir*(m.Boss?0:cut==2?445:143);
        float contact=m.x-dir*Min(Abs(m.x-x)*.45f,m.Boss?46:17);
        Impact(contact,m.level-m.lift-(m.Boss?63:m.type==0?24:48),dir,counterCut?2:cut,false);
        Sound(cut==2||counterCut?Fx.Break:m.Boss?Fx.Stone:Fx.Flesh);
        if(m.hp<=0){
            if(m.Boss&&!m.human){
                if(GlassCount==15)data.health=Min(Hearts,data.health+2);
                m.hp=m.max=VeilHP;m.lift=m.knock=0;m.turn=0;
                m.Set(Intent.Transform,1.85f);Sound(Fx.Break);shake=7;return;
            }
            MarkDead(m.id);
            if(m.Boss){data.finished=true;Go(Page.End);}
            Save();return;
        }
        // A committed boss attack cannot be interrupted. A finisher breaks a knife rush.
        bool braced=m.type==1&&R>=Cellar&&m.state==Intent.Wind;
        if(!m.Boss&&(m.state!=Intent.Attack&&!braced||cut==2||counterCut)){
            m.Set(Intent.Stagger,cut==2?.43f:.21f);
        }
    }

    void Wind(Mob m,Move move,float seconds,float distance){
        m.sign=Sign(x-m.x);m.move=move;m.travel=distance;
        m.Set(Intent.Wind,seconds);
    }

    void Follow(Mob m,float dt){
        float dist=Abs(x-m.x);
        if(dist>410||Abs(m.level-y)>72){
            m.sign=Sign(m.home+Sin(sim*1.25f+m.id)*74-m.x);
            m.x+=m.sign*dt*42;return;
        }
        m.sign=Sign(x-m.x);
        if(m.type==0&&dist<162)Wind(m,Move.Pounce,.40f,Clamp(dist+25,68,181));
        else if(m.type==1&&dist<118)Wind(m,Move.Knife,R>=Cellar?.57f:.44f,Min(dist*.65f,64));
        else m.x+=m.sign*dt*(m.type==0?126:92);
    }

    void EnemyAttack(Mob m,float dt){
        float p=m.Progress;
        m.x+=m.sign*m.travel*(SmoothStep(0,1,p)-SmoothStep(0,1,(m.age-dt)/m.duration));
        if(m.move==Move.Pounce)m.lift=31*Sin(PI*p);
        m.x=Clamp(m.x,m.leftLimit,m.rightLimit);
        m.level=FloorNear(m.x,m.level);
        float offset=(x-m.x)*m.sign;
        float reach=m.type==0?38:68;
        if(!m.connected&&p>=.24f&&offset>=-22&&offset<reach&&
           Abs(m.level-m.lift-y)<58){
            m.connected=true;
            if(immune<=0&&Invulnerable&&roll>RollTime-.15f){
                counterWindow=ReplyTime;counterTarget=m;
                Sound(Fx.Stone,.46f);
            }else Damage(1,Sign(x-m.x));
        }
        if(p<1)return;
        m.lift=0;
        if(m.move==Move.Knife&&m.turn++%2==0&&Abs(x-m.x)<144)
            Wind(m,Move.Return,.38f,44);
        else{
            m.Set(Intent.Rest,m.type==0?.62f:.67f);
        }
    }

    void TickEnemies(float dt){
        foreach(var m in mobs){
            m.hurt-=dt;
            if(m.hp<=0||!m.Boss&&Abs(m.x-x)>1020)continue;
            float offset=(m.x-x)*dir;
            if(m.state!=Intent.Transform&&ActiveCut&&!m.struck&&offset>=-23&&offset<swings[cut].reach+(m.Boss?54:15)
                &&y>=m.level-m.lift-(m.Boss?149:m.type==0?55:82)&&y-m.level+m.lift<79){
                Wound(m);
                if(page!=Page.Game)return;
                if(m.hp<=0)continue;
            }
            float previous=m.x;
            m.x+=m.knock*dt;m.knock*=Exp(-12*dt);
            m.age+=dt;
            if(m.Boss){TickBoss(m,dt);continue;}
            switch(m.state){
                case Intent.Follow:Follow(m,dt);break;
                case Intent.Wind:
                    if(m.age>=m.duration){
                        m.Set(Intent.Attack,m.type==0?.29f:.19f);
                        Sound(Fx.Claw,.74f);
                    }
                    break;
                case Intent.Attack:EnemyAttack(m,dt);break;
                case Intent.Rest:
                    if(m.age<.33f)m.x+=Sign(m.x-x)*dt*(m.type==0?185:87);
                    if(m.age>=m.duration)m.Set(Intent.Follow,0);
                    break;
                case Intent.Stagger:
                    m.lift=MoveTowards(m.lift,0,dt*480);
                    if(m.age>=m.duration)m.Set(Intent.Follow,0);
                    break;
            }
            if(page!=Page.Game)return;
            m.x=Clamp(m.x,m.leftLimit,m.rightLimit);m.level=FloorNear(m.x,m.level);
            m.pace+=Abs(m.x-previous)*.094f;
        }
    }
}
