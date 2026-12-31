using UnityEngine;
using static UnityEngine.Mathf;

public partial class Belfry {
    // All atlas windows are measured in source pixels from the top left.
    Texture2D vaultStone,vaultWood,capAtlas,supportAtlas,treasures,accents,fittings;
    static readonly int[] materialsByRoom={0,0,2,5,2,1,3,2,3,4,1,1,1,1,5,3,2,0,5,2,4,1,4};
    int Style=>materialsByRoom[R];
    static readonly int[] vaultY={1,313,627,1,295,590},vaultHeight={310,311,312,292,291,295};
    static readonly int[] stoneJoins={54,371,685,1001,1316,1630},woodJoins={45,393,722,1053,1360,1734};
    static readonly int[] capY={51,222,390,552,706,873},capEnd={193,342,505,664,823,1011};
    static readonly Rect[] ornament={
        new Rect(139,0,170,438),new Rect(495,0,330,447),new Rect(967,0,270,445),new Rect(1418,0,262,440),
        new Rect(70,490,300,355),new Rect(433,551,445,284),new Rect(908,496,422,355),new Rect(1450,450,204,417)
    };
    void LoadReliefs(){
        vaultStone=Resources.Load<Texture2D>("Reliefs/Vaults");
        vaultWood=Resources.Load<Texture2D>("Reliefs/Workshops");
        capAtlas=Resources.Load<Texture2D>("Reliefs/Ledges");
        supportAtlas=Resources.Load<Texture2D>("Reliefs/Pillars");
        treasures=Resources.Load<Texture2D>("Reliefs/Treasures");
        accents=Resources.Load<Texture2D>("Reliefs/Accents");
        fittings=Resources.Load<Texture2D>("Reliefs/Fittings");
        var shader=Resources.Load<Shader>("Reliefs/StoneLight");
        if(shader&&shader.isSupported&&SystemInfo.maxTextureSize>=2048)
            stoneLight=new Material(shader);
    }
    void Cutout(Texture source,Rect src,float a,float b,float w,float h,Color tint,bool mirror=false){
        if(a+w<pan-215||a>pan+1175||w<=0||h<=0)return;
        GUI.color=tint;
        GUI.DrawTextureWithTexCoords(new Rect(Round(a)-pan,Round(b),Round(a+w)-Round(a),Round(b+h)-Round(b)),
            source,new Rect((mirror?src.xMax:src.x)/source.width,1-src.yMax/source.height,
            (mirror?-src.width:src.width)/source.width,src.height/source.height));
    }
    void Ornament(int id,float centre,float top,float h,bool mirror=false){
        var src=ornament[id];
        float w=h*src.width/src.height;
        if(centre+w<pan||centre-w>pan+960)return;
        Cutout(accents,src,centre-w/2,top,w,h,id==0||id==7?Color.white:Dye(0xc9c6c7),mirror);
        if(id==0||id==7||id==4)
            Halo(centre,top+h*(id==0?.79f:.24f),h*(id==0?.78f:1.55f)+6*Sin(clock*5+centre),gold);
    }
    void Cornice(float l,float r,float y,int k=-1){
        if(k<0)k=Style;
        float w=r-l,h=(capEnd[k]-capY[k])/4.55f,lip=Min(21,w*.23f);
        void SliceCap(float a,float span,float x0,float sw){
            Cutout(capAtlas,new Rect(x0,capY[k],sw,capEnd[k]-capY[k]),a,y,span,h,Color.white);
        }
        SliceCap(l,lip,9,101);
        int pieces=Max(1,RoundToInt((w-lip*2)/258));
        float part=(w-2*lip)/pieces,cut=Min(1310,part*4.8f);
        for(int i=0;i<pieces;i++)SliceCap(l+lip+i*part,part,766-cut*.5f,cut);
        SliceCap(r-lip,lip,1420,107);
    }
    void Foundation(float l,float r,float y){
        int k=Style;
        var joints=k<3?stoneJoins:woodJoins;
        int n=Clamp(RoundToInt((r-l)/172),1,10);
        float span=(r-l)/n;
        for(int i=0;i<n;){
            int count=Min(5,n-i);
            int start=(FloorToInt(l/41)+i+R)%(6-count);
            Rect src=new Rect(joints[start],vaultY[k],joints[start+count]-joints[start],vaultHeight[k]);
            Cutout(k<3?vaultStone:vaultWood,src,l+span*i,y,span*count,Max(540-y,span),Dye(0xc4c5d0));
            i+=count;
        }
        Cornice(l,r,y);
    }
    void Support(float a,float y,float end,float w,Color tint){
        float h=end-y;
        int k=Style;
        // Crop short shafts at the foot instead of squeezing the capitals.
        float sample=Min(995,995*h/(w*3.65f));
        Cutout(supportAtlas,new Rect(3+256*k,14,250,sample),a-w/2,y,w,h,tint);
    }
    void Column(float a,float b,float end){
        if(a<pan-70||a>pan+1030)return;
        bool seam=b==0;
        Box(a-16,b,32,end-b,Dye(0x12141d));
        Support(a,b,end,seam?119:84,seam?Dye(0x858796):Color.white);
        if(!seam)Cornice(a-38,a+38,b);
    }
    void HangTrim(float a,int i){
        int motif=Style==0?2:Style==5?3:Style==1?1:0;
        if((R+i)%3==0)motif=0;
        Ornament(motif,a,-7,motif==1?163:141+((i+R)*29)%47,i%2==1);
    }
    void DrawMasonry(){
        // Deep platforms are painted first. All walkable top edges stay at collision height.
        for(int pass=0;pass<2;pass++)for(int i=firstWing;i<floors.Count;i++){
            var f=floors[i];
            float l=f.l,r=f.r,h=f.top,w=r-l;
            if(r<pan-8||l>pan+968||R==Ascent&&l==392&&r==562)continue;
            if(w<=10){
                if(pass==0){
                    // The fourteen treads together reveal a single arch.
                    int k=Style;
                    var joins=k<3?stoneJoins:woodJoins;
                    float t=(l-core[R])/140f,du=w/140f,span=joins[2]-joins[1];
                    float baseLine=Min(400,floors[i-RoundToInt(t*14)].top);
                    float scale=vaultHeight[k]/(540-baseLine);
                    var wall=new Rect(joins[1]+t*span,vaultY[k]+(h-baseLine)*scale,du*span,(540-h)*scale);
                    Cutout(k<3?vaultStone:vaultWood,wall,l,h,w+1,540-h,Dye(0xb8b8c2));
                    Cutout(capAtlas,new Rect(430+t*658,capY[k],du*658,89),l,h,w,19,Color.white);
                }
                continue;
            }
            float mid=(l+r)*.5f,next=555;
            for(int j=firstWing;j<floors.Count;j++){
                var below=floors[j];
                if(below.top>h&&below.Covers(mid))next=Min(next,below.top);
            }
            bool baseFloor=next>=540&&h>=270;
            if(baseFloor!=(pass==0))continue;
            if(baseFloor){
                Foundation(l,r,h);
                if(w>310&&l>=core[R]){
                    int seed=(int)(l/13)+R;
                    int item=Style==3?6:Style==2?5:4;
                    float size=item==6?51:item==5?33:34;
                    if(seed%3!=1)Ornament(item,seed%2==0?l+49:r-49,h-size+1,size,seed%2==0);
                }
            }else{
                Support(mid,h+4,next,Min(82,w*.53f),Dye(0xb0afbf));
                Cornice(l,r,h);
            }
        }
    }
}
