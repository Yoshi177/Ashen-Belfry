using UnityEngine;
using static UnityEngine.Mathf;

public partial class Belfry
{
    Texture2D lettering,edge,plank,shroud,pier;
    static Color Dye(int rgb)=>new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f);
    void NightPrint(){
        var plate=new Material(Resources.Load<Shader>("NightPrint"));
        Texture2D Expose(Texture src,int stone,int sky,float fire,int w=624){
            int h=w*9/16;
            plate.SetVector("_Stone",(Vector4)Dye(stone));
            plate.SetVector("_Sky",(Vector4)Dye(sky));
            plate.SetFloat("_Fire",fire);
            // Centre and radius in the source plates. Thresholding inside the circle
            // keeps clouds, spires and rooks silhouetted against the disc.
            plate.SetVector("_Eclipse",src==city?new Vector4(.765f,.81f,.104f,1):
                src==views[1]?new Vector4(.361f,.81f,.098f,1):Vector4.zero);
            var prior=RenderTexture.active;
            var target=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            bool srgb=GL.sRGBWrite;
            try{
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                Graphics.Blit(src,target,plate);
                RenderTexture.active=target;
                var print=new Texture2D(w,h,TextureFormat.RGBA32,false);
                print.ReadPixels(new Rect(0,0,w,h),0,0,false);
                print.filterMode=FilterMode.Point;print.Apply(false,true);
                return print;
            }finally{
                RenderTexture.active=prior;GL.sRGBWrite=srgb;RenderTexture.ReleaseTemporary(target);
            }
        }
        city=Expose(city,0x57535a,0xd1a1a0,.67f);
        street=Expose(street,0x59535a,0xbb9996,.85f);
        sewer=Expose(sewer,0x424149,0x96939a,.78f);
        int[] stone={0x4e505a,0x524e57,0x503b3c,0x493f46};
        int[] light={0xb29da0,0xab9190,0xe29263,0xbf6663};
        for(int i=0;i<views.Length;i++){
            var source=views[i];
            views[i]=Expose(source,stone[i],light[i],i==1?.14f:i==2?.91f:.8f);
            Destroy(source);
        }
        Destroy(plate);
        lettering=CutTitle();
        shroud=new Texture2D(192,108,TextureFormat.RGBA32,false);
        for(int j=0;j<108;j++)for(int i=0;i<192;i++){
            float u=(i-96)/96f,v=(j-56)/56f;
            float opacity=.64f*Pow(Clamp01((u*u+v*v-.49f)*.71f),1.42f);
            shroud.SetPixel(i,j,A(Color.white,opacity));
        }
        shroud.wrapMode=TextureWrapMode.Clamp;shroud.Apply(false,true);
        edge=Relief(false);plank=Relief(true);pier=Pier();
    }

    // Carved lettering. The tail of З and the stem of Н extend beyond the baseline.
    Texture2D CutTitle(){
        const int W=298,H=125;
        bool[,] mask=new bool[W,H];
        void Shape(bool add,params int[] pts){
            for(int j=0;j<H;j++)for(int i=0;i<W;i++){
                bool inside=false;
                for(int p=0,k=pts.Length-2;p<pts.Length;k=p,p+=2){
                    int ax=pts[p],ay=pts[p+1],bx=pts[k],by=pts[k+1];
                    if((ay>j)!=(by>j)&&i<(bx-ax)*(j-ay)/(float)(by-ay)+ax)inside=!inside;
                }
                if(inside)mask[i,j]=add;
            }
        }
        Shape(true,7,10,14,16,42,11,57,20,61,36,52,48,40,52,56,57,65,71,63,90,51,104,28,110,9,106,3,92,9,81,18,85,18,95,13,97,24,105,40,101,49,89,48,71,40,59,24,55,18,61,19,46,26,50,37,47,45,36,43,23,34,17,18,21,9,36);
        Shape(true,15,104,41,108,79,111,101,119,76,115,41,113);
        Shape(true,69,12,100,14,121,11,133,20,136,35,130,47,118,54,132,58,140,69,139,87,128,100,109,105,91,102,69,106,78,97,78,21);
        Shape(false,94,18,110,17,118,24,120,38,116,48,104,53,94,53);
        Shape(false,94,58,108,58,119,64,123,76,121,91,111,99,94,98);
        Shape(true,68,53,107,53,94,58,63,58);
        Shape(true,147,35,154,21,180,8,207,21,215,36,214,78,207,94,179,108,154,95,147,81);
        Shape(false,164,29,170,19,179,15,192,22,198,33,198,86,191,96,182,101,169,94,164,82);
        Shape(true,221,11,237,14,255,11,246,21,246,95,255,104,238,102,222,107,230,97,230,20);
        Shape(true,259,12,277,14,295,8,285,22,285,97,291,106,278,102,271,122,269,95,269,21);
        Shape(true,218,58,228,52,288,52,295,48,285,59,231,59,219,64);
        var tex=new Texture2D(W,H,TextureFormat.RGBA32,false);
        var random=new System.Random(1789);
        for(int j=0;j<H;j++)for(int i=0;i<W;i++){
            Color c=Color.clear;
            if(mask[i,j]){
                float grain=(float)random.NextDouble();
                float tone=.87f+.1f*Cos(j*.029f)+grain*.1f;
                if(!mask[i-1,j]||!mask[i,j-1])tone=1.09f;
                else if(!mask[i+1,j])tone=.59f;
                if(grain<.047f)tone*=.53f;
                c=Dye(0xe4dec8)*tone;c.a=1;
            }
            tex.SetPixel(i,H-1-j,c);
        }
        tex.filterMode=FilterMode.Point;tex.Apply(false,true);return tex;
    }

    // A lip of broken limestone or a wooden beam. Surface is always at y = 0.
    Texture2D Relief(bool wood){
        const int W=384,H=24;
        var tex=new Texture2D(W,H,TextureFormat.RGBA32,false);
        var r=new System.Random(wood?712:78);
        var pixels=new Color32[W*H];
        for(int start=0;start<W;){
            int span=r.Next(wood?47:17,wood?91:39);
            int depth=wood?r.Next(8,10):r.Next(9,15);
            float light=r.Next(73,121)/100f;
            for(int k=0;k<span&&start+k<W;k++){
                float shadeK=light*r.Next(84,111)/100f;
                for(int j=0;j<depth;j++){
                    int gap=Min(k,span-1-k);
                    float value=j==0?1.91f:j<3?1.15f:j==3?.56f:j<depth-2?.84f:.44f;
                    if(wood&&(j==4||j==7))value=.48f;
                    if(gap==0||j>depth-3&&gap<3)value=.27f;
                    if(j==0&&r.Next(12)==0)value=.82f;
                    if(j>2)value*=1-.54f*Pow(j/(float)depth,1.3f);
                    if(!wood&&j>3&&gap<3&&r.Next(3)==0)value*=.28f;
                    if(r.Next(13)==0)value*=.52f;
                    if(!wood&&j<3&&k%14<5&&r.Next(3)!=0)value*=.69f;
                    var c=Dye(wood?0x624938:0x585754)*(value*shadeK);
                    c.a=1;pixels[(H-1-j)*W+start+k]=c;
                }
            }
            start+=span;
        }
        tex.SetPixels32(pixels);tex.filterMode=FilterMode.Point;tex.Apply(false,true);return tex;
    }

    Texture2D Pier(){
        const int W=62,H=324;
        var px=new Color32[W*H];
        var r=new System.Random(214);
        void Dot(int x,int y,Color c){
            if(x<0||x>=W||y<0||y>=H)return;
            c.a=1;px[(H-1-y)*W+x]=c;
        }
        for(int j=0;j<H;j++){
            int step=j%23;
            int width=j<12?28:j<15?24:j<29?21-(j-15)*4/5:step<3?12:10;
            for(int i=-width;i<=width;i++){
                float shade=.74f-.27f*i/width;
                if(j<12||step==0||j==14)shade*=.38f;
                else if(step==1||j==12)shade*=1.35f;
                else if(j>25&&step>3&&i%5==1)shade*=.46f;
                if(i==width||i==-width)shade*=.35f;
                if(r.Next(13)==0)shade*=.47f;
                Dot(31+i,j,Dye(0x474348)*(shade*r.Next(80,115)/100f));
            }
        }
        for(int j=0;j<7;j++){
            int x=r.Next(4,58),length=r.Next(9,65);
            for(int i=4;i<length;i++){
                Dot(x,i,Dye(0x181d19));
                if(r.Next(4)==0)x+=r.Next(-1,2);
                if(r.Next(5)==0){
                    int side=i%2==0?1:-1;
                    for(int t=0;t<3;t++){
                        Dot(x+t*side,i+t,Dye(0x4c5133));
                        Dot(x+(t+1)*side,i+t,Dye(0x2d3522));
                    }
                }
            }
        }
        var tex=new Texture2D(W,H,TextureFormat.RGBA32,false);
        tex.SetPixels32(px);tex.filterMode=FilterMode.Point;tex.Apply(false,true);return tex;
    }
}