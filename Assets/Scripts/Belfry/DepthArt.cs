using UnityEngine;
using static UnityEngine.Mathf;

public partial class Belfry {
    readonly Texture2D[] distant=new Texture2D[8];
    // Adjacent architecture seen through openings in the castle.
    readonly int[][] viewsByRoom={
        new[]{1,0,7,1,0},new[]{0,1,3,1,2},new[]{3,2,4,3,2,4},new[]{2,3,14,3,4,2,3},
        new[]{3,4,2,4,5},new[]{4,5,11,5,6},new[]{8,6,9,6,7,6},new[]{6,7,0,7,6,7,8},
        new[]{6,8,9,8,9},new[]{8,9,6,9,8,9,13},new[]{5,10,11,10,4,10,11},new[]{13,11,10,11,12,11},
        new[]{12},new[]{11,13,12,13,14},new[]{3,14,2,14,4,14,15},new[]{14,15,4,15,14,15}
    };
    void PrepareDepths(){
        System.Array.Clear(distant,0,distant.Length);
        if(R>=Roof)return;
        for(int i=0;i<paths[R].Length;i++)
            distant[i]=Resources.Load<Texture2D>("Castle/"+plates[viewsByRoom[R][i]]);
    }
    void DepthWalls(){
        for(int i=0;i<paths[R].Length;i++){
            int a=core[R]+Section*i;
            if(a>pan+996||a+Section<pan-36)continue;
            bool flip=i%2==1;
            float drift=Clamp01((pan-a+960)/(Section+960))*.13f;
            GUI.color=Color.white;
            GUI.DrawTextureWithTexCoords(new Rect(a-pan,0,Section,540),Detailed(R>=Cistern?castlePlate:distant[i]),
                new Rect(flip?1-drift:drift,0,flip?-.87f:.87f,1));
            Box(a,0,Section,540,A(Dye(0x080a15),R>=Cistern?.10f:.21f));
            for(int j=0;j<9;j++)Box(a,310+j*26,Section,26,A(soot,j*.062f));
            if(i!=0||R<Cistern){
                Column(a,0,540);
                HangTrim(a,i);
            }
        }
    }
    void DrawHazard(Trap hazard){
        float u=hazard.centre;
        if(Abs(u-pan-480)>800)return;
        float t=hazard.Phase(sim);
        if(hazard.kind=='p'){
            var b=hazard.Blade(sim);
            var chainMatrix=GUI.matrix;
            GUIUtility.RotateAroundPivot(-Atan2(b.x-u,b.y+8)*Rad2Deg,new Vector2(u-pan,-8));
            for(int j=0;j<6;j++)
                Cutout(fittings,new Rect(182,0,80,427),u-5,-8+j*61,10,63,Dye(0xbcbcc6));
            GUI.matrix=chainMatrix;
            Halo(b.x,b.y,93,red);
            var saved=GUI.matrix;
            GUIUtility.RotateAroundPivot(sim*220,new Vector2(b.x-pan,b.y));
            Cutout(treasures,new Rect(1042,502,460,455),b.x-33,b.y-33,66,66,Color.white);
            GUI.matrix=saved;
            return;
        }
        bool fire=hazard.kind=='v';
        float end=fire?3.14f:2.68f;
        float size=fire?36:60;
        Box(u-size-6,396,2*size+12,13,soot);
        if(t>1&&t<end){
            float q=Clamp01((t-1)/.92f);
            Box(u-size,394,2*size,4,rust);Box(u-size,394,q*size*2,3,ember);
            Halo(u,386,156,A(warning,q));
            if(t<1.92f){Gem(u,354,22,soot);Word("!",u-16,337,32,21,ember,true);}
        }
        bool active=t>1.92f&&t<end;
        if(fire){
            for(int i=-1;i<=1;i++){
                float h=active?(i==0?163:140)+7*Sin(sim*15+i):10+4*Sin(sim*13+i);
                Cutout(fittings,new Rect(1412,0,285,442),u+i*21-25,399-h,50,h,Color.white,i<0);
            }
        }else{
            float h=active?48:13;
            for(int i=0;i<2;i++)
                Cutout(fittings,new Rect(932,195,350,145),u-60+i*60,409-h,60,h,Color.white);
        }
    }
    void DrawDepths(){
        if(R==Roof)return;
        foreach(var trap in hazards)DrawHazard(trap);
        if(glassX>0&&!HasGlass(R)){
            float a=glassX,b=glassY-43+4*Sin(clock*4);
            Halo(a,b,116,ice);
            Motes(a-21,b-25,42,52,10,ice);
            Cutout(fittings,new Rect(84,448,270,430),a-12,b-18,24,36,Color.white);
        }
        if(vault>=0&&!Discovered(vault)){
            float a=sealX;
            Cutout(treasures,new Rect(552,467,412,529),a-35,120,70,90,Color.white);
            Halo(a,169,123+32*Sin(clock*3),mint);Motes(a-30,134,60,90,9,mint);
        }
        if(shrineX>0){
            float a=shrineX;
            bool lit=(data.shrines&(1<<R))!=0;
            Cutout(treasures,new Rect(87,456,356,542),a-44,266,88,134,lit?Dye(0x9ffffa):Color.white);
            Halo(a,305,lit?215:132,lit?mint:gold);
            if(lit)Gem(a,356,13,mint);
            Motes(a-28,240,54,93,10,lit?mint:gold);
        }
        if(bellX>0){
            float a=bellX;
            bool rung=(data.bells&BellBit)!=0;
            for(int i=0;i<2;i++)Cutout(fittings,new Rect(182,0,80,427),a-5,i*47,10,49,Color.white);
            Halo(a,145,rung?213:98,rung?mint:gold);
            Cutout(treasures,new Rect(1076,8,399,451),a-47,86,94,106,rung?Dye(0xabfff7):Color.white);
            if(rung)Motes(a-48,116,96,79,12,mint);
        }
        if(R>=Cistern){
            bool open=Has(R);
            float a=ChestX;
            Halo(a,180,158,open?mint:gold);
            if(open){
                for(int j=0;j<56;j++)Gem(a+34*Cos(j*PI/28),145+56*Sin(j*PI/28),6,j%4==0?gold:mint);
                Motes(a-31,95,64,100,24,mint);
            }
            if(open)Cutout(treasures,new Rect(560,27,415,391),a-43,137,86,81,Color.white);
            else Cutout(treasures,new Rect(60,121,411,296),a-43,156,86,62,Color.white);
        }
    }
    void Survey(){
        if(R==Roof)return;
        const int l=751,w=167;
        Box(l-10,23,w+20,26,A(soot,.77f));
        Box(l,35,w,2,umber);
        foreach(var path in passages)if(path.At(R)&&(path.gate!=Gate.Secret||Opened(VaultStart+path.a-Cistern)))
            Gem(l+w*path.X(R)/width,36,6,gold);
        if(shrineX>0)Gem(l+w*shrineX/width,36,6,mint);
        if(bellX>0)Gem(l+w*bellX/width,36,10,(data.bells&BellBit)!=0?mint:ember);
        if(sealX>0&&GlassCount>=5&&!Discovered(vault))Gem(l+w*sealX/width,36,9,ice);
        if(glassX>0){
            Gem(l-30,36,16,soot);Gem(l-30,36,12,HasGlass(R)?ice:iron);
            if(!HasGlass(R))Gem(l-30,36,8,soot);
        }
        Gem(l+w*x/width,36,9,ivory);
    }
}
