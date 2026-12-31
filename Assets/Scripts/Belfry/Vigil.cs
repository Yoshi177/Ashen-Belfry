using UnityEngine;
using static UnityEngine.Mathf;

// Separate scenery planes, painted at half the virtual screen resolution.
public partial class Belfry {
    Texture2D transept, viaduct, censer;
    readonly Texture2D[] streamers=new Texture2D[8];

    void PaintVigil(){
        transept=Print(267,320,CarveTransept);
        viaduct=Print(760,204,CarveBridge);
        censer=Print(27,128,HangLamp);
        for(int i=0;i<streamers.Length;i++){
            float phase=i*PI/4;
            streamers[i]=Print(55,129,(u,v)=>Pennon(u,v,phase));
        }
    }
    void ReleaseVigil(){
        if(transept)Destroy(transept);
        if(viaduct)Destroy(viaduct);
        if(censer)Destroy(censer);
        foreach(var img in streamers)if(img)Destroy(img);
    }
    static int Chip(int x,int y){
        int hash=unchecked((x*15485863)^(y*32452843));
        hash=unchecked((hash^(hash>>13))*49999);
        return (hash^(hash>>15))&31;
    }
    static Color Ashlar(int x,int y,int hue){
        int r=Chip(x,y);
        float k=.93f+.012f*(Chip((x+7*(y/6%2))/14,y/6)%12);
        if(y%6==0||(x+7*(y/6%2))%14==0)k*=.82f;
        if(r<3)k*=.72f;
        if(r==9)k*=1.24f;
        Color c=Dye(hue)*k;c.a=1;return c;
    }
    // A pointed central gable, concentric mouldings, twelve petals, six lancets.
    Color CarveTransept(int u,int v){
        int x=Abs(u-133),y=v-143;
        int r=Chip(u,v);
        if(x>91){
            int d=Abs(x-111);
            if(d>20)return v<118||d>21+(v-118)/15?Color.clear:Ashlar(u,v,0x29232a);
            int tip=18+d*6;
            if(v<tip&&v<99+2*d)return Color.clear;
            if(v<103)return Ashlar(u,v,d<2||d%5==1?0x4a4247:0x28242b);
            if(v==105||v%65==47)return Dye(0x675357);
            if(v%65>47)return Ashlar(u,v,d==18||d==11?0x42343b:0x211c23);
            if(d>13||d<3)return Ashlar(u,v,d==15||d==1?0x59494d:0x352f37);
            if(v%65<10+Abs(d-8)*2)return Ashlar(u,v,0x332d35);
            return Dye(d==7||d==8?0x73383b:0x231e27);
        }
        int gable=v-12-x*6/5;
        if(gable<0&&x>1&&!(v==7&&x<=5))return Color.clear;
        if(gable<17||x>=82)
            return Ashlar(u,v,gable==2||gable==10||x==86?0x69575b:gable<7||x>87?0x26232a:0x3e373e);
        float radius=Sqrt(x*x+y*y);
        if(radius<=78){
            int ring=FloorToInt(radius);
            if(ring>66)return Ashlar(u,v,ring==72||ring==77?0x615059:ring%4==0?0x1e1b21:0x37313b);
            float a=Atan2(y,u-133);
            float sector=Repeat(a+PI/12,PI/6)-PI/12;
            float w=Abs(radius*Sin(sector)),h=radius*Cos(sector);
            float leaf=Pow((h-41)/23f,2)+Pow(w/9.3f,2);
            bool lead=ring<4||ring==11||ring==12||ring==16||ring==17||
                (ring>17&&(leaf>.84f&&leaf<1.28f||w<1.5f||w>h*.25f-1.1f));
            if(lead)return Dye(r<3?0x56434a:0x231e27);
            if(ring>17&&leaf>=1.28f&&ring<53)return Dye(0x392932);
            if(ring<12)return Dye(ring>5?0xc17657:0x57272c);
            if(ring==37||ring==57||w<.8f)return Dye(0x532c36);
            float light=PerlinNoise(u*.14f,v*.14f);
            return Dye(leaf<.46f?(light>.58f?0xc87861:0xa9474a):
                leaf<1.28f?(light>.45f?0x964147:0x79363f):0x66323c);
        }
        if(y>70){
            int dx=Abs(x%27-13);
            int baseY=y-68-(x/27)*3;
            if(baseY>=dx*2&&dx<=10){
                if(dx==10||dx==1||baseY==dx*2||y%21==0)return Dye(0x251f29);
                return Ashlar(u,v,y<130?0x864044:0x562e36);
            }
            if(dx==12)return Dye(0x52444e);
        }
        return Ashlar(u,v,0x342e36);
    }

    Color CarveBridge(int x,int y){
        int span=(x+26)/95,dx=Abs((x+26)%95-47);
        int p=47-dx;
        int v=y-39;
        if(p<7&&(span==1||span==3||span==6)){
            if(v<0&&v>=-38+p*4)return Ashlar(x,y,p==2?0x514550:0x302b33);
            if(v==0||v==5)return Dye(0x5b4c4e);
        }
        if(v<0){
            if(p<3&&v>=-17+p*2)return Dye(0x343039);
            if(v==-9||v==-8||v==-2)return Ashlar(x,y,0x504851);
            if(v>=-8&&x%5<2)return Dye(0x413b44);
            return Color.clear;
        }
        if(v<9)return Ashlar(x,y,v==0||v==6?0x65595b:0x3a343d);
        if(p<7){
            if(v==19||v==55||v==58)return Dye(0x54474f);
            if((span==1||span==4||span==6)&&p<5&&v<62-p*3-Chip(x,1)%7)
                return Dye(p==3?0x683339:0x492830);
            return Ashlar(x,y,p<4?0x39333b:0x302b33);
        }
        float cut=18+.43f*dx+dx*dx*.013f+Pow(dx*.025f,10)*20;
        if(v>cut)return Color.clear;
        if(v>cut-5)return Dye(0x2a262e);
        if(v>cut-7)return Dye(0x534a50);
        if(dx>29&&v<22&&(dx-38)*(dx-38)+(v-16)*(v-16)<20)return Dye(0x2d252e);
        return Ashlar(x,y,dx>22?0x3c343f:0x403943);
    }
    Color Pennon(int x,int y,float phase){
        if(y<8)return Abs(x-16)<=y/2?Dye(0x756455):Color.clear;
        if(y<12&&x<34)return Dye(y==8?0x756357:0x262128);
        float t=(y-12)/117f;
        int u=x-RoundToInt(t*(12+6*Sin(phase-5*t))+5*t*t*Sin(phase-10*t));
        if(u<4||u>28||y<12)return Color.clear;
        int edge=Abs(u-16);
        int rip=118-edge*2-Chip(u,5)%11-(u==12||u==22?29:0);
        if(y>rip||y>52&&Chip(u,y/5)==0)return Color.clear;
        float crease=Sin(u*.63f+2*t*Sin(phase-6*t));
        int hue=edge==10||y==16||edge+Abs(y-42)==7?0x90614f:
            crease>.37f?0x6e3038:crease<-.24f?0x43222c:0x562732;
        return Chip(u,y)<2?Dye(0x37212a):Dye(hue);
    }
    Color HangLamp(int x,int y){
        int d=Abs(x-13);
        if(y<89){
            if(d>1||d==0&&y%5<3)return Color.clear;
            return Dye(d==1&&x<13&&y%5==2?0x605258:0x201e24);
        }
        if(y<100){
            if(d>y-89&&!(y==98&&d<=12))return Color.clear;
            return Dye(y==98?0x77574a:d%5==1?0x4c3b39:0x211e24);
        }
        if(y>=118)return d<=127-y?Dye(y==119||d==1?0x66544c:0x211c21):Color.clear;
        if(d>8-(y-100)/6)return Color.clear;
        if(d>=6-(y-100)/6||d==3||y<102||y==116||d==Abs(y-109)/2)return Dye(x<13&&d==5?0x6e5144:0x2e2527);
        return Dye(d<2&&y>107?0xffdda1:y>105?0xd08958:0x874c3a);
    }
    void Drapery(float cam){
        float u=Round(cam*.58f),v=Round(camRise*.62f);
        void Flag(int pos,int top,float scale){
            float a=pos-u;
            if(a>960||a+110*scale<0)return;
            if(top+v>0)Box(a+32*scale-2,0,4,top+v+5,Dye(0x211e24));
            int frame=(int)(clock*6+pos)%8;
            Pic(streamers[frame],a,top+v,110*scale,258*scale,Color.white);
        }
        void Light(int pos,int drop){
            float a=pos-u,b=drop+v;
            if(a< -80||a>1040)return;
            if(b>170)Box(a-1,0,2,b-167,Dye(0x211e24));
            Pic(censer,a-21,b-171,42,200,Color.white);
            Halo(a,b,95+7*Sin(clock*4+pos),A(gold,.52f));
        }
        switch(R){
            case 0:Light(239,109);break;
            case 1:Light(172,174);Light(994,100);break;
            case 3:Flag(84,-42,.86f);Light(536,98);break;
            case 4:Flag(171,-45,1.03f);Flag(1142,-34,1.22f);break;
            case 5:Flag(271,-49,1.1f);Flag(1001,-40,1.1f);break;
            case 6:case 10:case 26:Light(736,144);break;
            case 7:case 11:case 27:Light(244,86);Light(1112,133);break;
            case 9:case 14:case 24:case 25:Flag(109,-68,1.18f);Light(868,101);break;
            case 12:case 13:case 16:Flag(302,-86,.92f);break;
            case 17:case 18:case 19:Light(368,146);Light(1269,175);break;
            case 20:case 22:case 23:Flag(63,-18,.9f);break;
        }
    }
}