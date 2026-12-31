using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class Belfry {
    // All geometry is plotted on the target grid. World points can move by fractions
    // of a pixel, but the rasterizer snaps only after applying the camera transform.
    Pix p;
    sealed class Pix {
        public const int W=768,H=432;
        public readonly int[] ink=new int[W*H];
        readonly int[] page=new int[W*H];
        readonly V[] stroke=new V[4];
        readonly float[] intersections=new float[192];
        public readonly Texture2D texture=new Texture2D(W,H,TextureFormat.RGBA32,false){
            wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Point,name="Звонница • 768"
        };
        public float scale=1,tx,ty;
        public void Camera(float x=192,float y=108,float zoom=1){
            scale=zoom;tx=192-x*zoom;ty=108-y*zoom;
        }
        public void Begin(){Camera();System.Array.Clear(ink,0,ink.Length);}
        // Gameplay overlay has transparent margins, unlike the film's opaque matte.
        public Texture2D Overlay(){
            for(int y=0;y<H;y++){
                int k=(H-1-y)*W;
                for(int x=0;x<W;x++){
                    int c=ink[y*W+x];
                    page[k+x]=c==0?0:unchecked((int)0xff000000)|(c>>16)|(c&0xff00)|(c<<16&0xff0000);
                }
            }
            texture.SetPixelData(page,0);texture.Apply(false,false);
            return texture;
        }
        public Texture2D Print(){
            // The matte covers the first 43 and last 52 rows. Pack the rest
            // once into straight RGBA for a single upload to the film texture.
            for(int y=42;y<380;y++){
                int source=y*W,k=(H-1-y)*W;
                for(int x=0;x<W;x++){
                    int c=ink[source+x];
                    page[k+x]=unchecked((int)0xff000000)|(c>>16)|(c&0xff00)|(c<<16&0xff0000);
                }
            }
            texture.SetPixelData(page,0);texture.Apply(false,false);
            return texture;
        }
        public int Mix(int a,int b,float f){
            int v=(int)(256*f);
            if(v<=0)return a;if(v>=256)return b;
            return unchecked(((((a&0xff00ff)*(256-v)+(b&0xff00ff)*v)>>8)&0xff00ff)
                |((((a&0xff00)*(256-v)+(b&0xff00)*v)>>8)&0xff00));
        }
        public void Veil(int c,float intensity){
            if(intensity<=0)return;
            for(int i=0;i<ink.Length;i++)ink[i]=Mix(ink[i],c,intensity);
        }
        void Mark(int x,int y,int c){if((uint)x<W&&(uint)y<H)ink[y*W+x]=c;}
        float zoom=>scale*2;
        float offsetX=>tx*2;
        float offsetY=>ty*2;
        public void Dot(float x,float y,int rgb)=>Mark(RoundToInt(x*zoom+offsetX),RoundToInt(y*zoom+offsetY),rgb);
        void Row(int l,int r,int y,int c){
            if((uint)y>=H)return;
            int k=y*W; l=Max(0,l); r=Min(W-1,r);
            for(int x=l;x<=r;x++)ink[k+x]=c;
        }
        public void Rect(float x,float y,float width,float height,int rgb){
            if(width<=0||height<=0)return;
            int a=RoundToInt(x*zoom+offsetX),b=RoundToInt(y*zoom+offsetY);
            int r=Max(a,RoundToInt((x+width)*zoom+offsetX)-1);
            int end=Min(H,Max(b+1,RoundToInt((y+height)*zoom+offsetY)));
            for(int j=Max(0,b);j<end;j++)Row(a,r,j,rgb);
        }
        void Ellipse(int x,int y,float rx,float ry,int c){
            if(rx<.5f&&ry<.5f){Mark(x,y,c);return;}
            int v=RoundToInt(ry);
            float inv=1/Max(.01f,ry*ry);
            for(int j=Max(-y,-v);j<=Min(H-1-y,v);j++){
                int d=RoundToInt(rx*Sqrt(Max(0,1-j*j*inv)));
                Row(x-d,x+d,y+j,c);
            }
        }
        public void Oval(float centerX,float centerY,float radiusX,float radiusY,int rgb){
            Ellipse(RoundToInt(centerX*zoom+offsetX),RoundToInt(centerY*zoom+offsetY),Max(0,radiusX*zoom),Max(0,radiusY*zoom),rgb);
        }
        public void Line(V a,V b,int rgb,float width=1)=>Line(a.x,a.y,b.x,b.y,rgb,width);
        public void Line(float x,float y,float x2,float y2,int rgb,float width=1){
            int a=RoundToInt(x*zoom+offsetX),b=RoundToInt(y*zoom+offsetY);
            int c=RoundToInt(x2*zoom+offsetX),d=RoundToInt(y2*zoom+offsetY);
            int r=Max(0,RoundToInt(width*zoom)-1),up=r/2,dn=r-up;
            if(Max(a,c)<-dn||Min(a,c)>=W+up||Max(b,d)<-dn||Min(b,d)>=H+up)return;
            if(r>=5){
                // Rasterise the shaft once. A chain of overlapping filled circles
                // becomes expensive for the large sleeves in a close shot.
                float radius=r*.5f;
                float px=x2-x,py=y2-y;
                float beam=radius/(zoom*Sqrt(Max(.000001f,px*px+py*py)));
                var side=new V(-py*beam,px*beam);
                var from=new V(x,y);
                var to=new V(x2,y2);
                stroke[0]=from+side;stroke[1]=to+side;
                stroke[2]=to-side;stroke[3]=from-side;
                Poly(rgb,stroke);
                Ellipse(a,b,radius,radius,rgb);
                Ellipse(c,d,radius,radius,rgb);
                return;
            }
            int dx=Abs(c-a),dy=-Abs(d-b),sx=c>a?1:-1,sy=d>b?1:-1,e=dx+dy;
            for(;;){
                if(r==0)Mark(a,b,rgb);
                else if(r<=2)for(int j=b-up;j<=b+dn;j++)Row(a-up,a+dn,j,rgb);
                else Ellipse(a,b,r*.5f,r*.5f,rgb);
                if(a==c&&b==d)break;
                int e2=2*e;
                if(e2>=dy){e+=dy;a+=sx;}
                if(e2<=dx){e+=dx;b+=sy;}
            }
        }
        public void Poly(int rgb,params V[] points){
            int n=points.Length;
            if(n<3)return;
            float top=points[0].y,bottom=top;
            for(int i=1;i<n;i++){top=Min(top,points[i].y);bottom=Max(bottom,points[i].y);}
            int first=Max(0,CeilToInt(top*zoom+offsetY)),last=Min(H-1,FloorToInt(bottom*zoom+offsetY));
            for(int y=first;y<=last;y++){
                float h=(y-offsetY)/zoom;
                V prev=points[n-1];int count=0;
                for(int i=0;i<n;i++){
                    V v=points[i];
                    if((v.y>h)!=(prev.y>h)&&count<intersections.Length){
                        float x=(prev.x+(v.x-prev.x)*(h-prev.y)/(v.y-prev.y))*zoom+offsetX;
                        int k=count++;
                        while(k>0&&intersections[k-1]>x){intersections[k]=intersections[k-1];k--;}
                        intersections[k]=x;
                    }
                    prev=v;
                }
                for(int i=0;i+1<count;i+=2)
                    Row(RoundToInt(intersections[i]),RoundToInt(intersections[i+1]),y,rgb);
            }
        }
        public void Glow(float centerX,float centerY,float radiusX,float radiusY,int rgb,float strength){
            if(strength<=0||radiusX<=0||radiusY<=0)return;
            float X=centerX*zoom+offsetX,Y=centerY*zoom+offsetY,rx=radiusX*zoom,ry=radiusY*zoom;
            if(X+rx<0||X-rx>=W||Y+ry<0||Y-ry>=H)return;
            int red=rgb>>16,green=(rgb>>8)&255,blue=rgb&255;
            float peak=strength*Max(red,Max(green,blue));
            if(peak<1)return;
            // Where every channel rounds down to zero, the halo cannot
            // change a pixel. Include a safety texel at each end of the run.
            float threshold=.9999f/Sqrt(peak);
            int bot=Min(H-1,CeilToInt(Y+ry));
            for(int y=Max(0,FloorToInt(Y-ry));y<=bot;y++){
                float dy=(y-Y)/ry,h=1-dy*dy;
                if(h<threshold)continue;
                float span=rx*Sqrt(h-threshold);
                int left=Max(0,FloorToInt(X-span)),right=Min(W-1,CeilToInt(X+span));
                int pos=y*W+left;
                for(int x=left;x<=right;x++,pos++){
                    float dx=(x-X)/rx,k=h-dx*dx;
                    if(k<=0)continue;
                    float a=strength*k*k;
                    int c=ink[pos];
                    int r=(c>>16)+(int)(red*a),g=((c>>8)&255)+(int)(green*a),b=(c&255)+(int)(blue*a);
                    ink[pos]=((r>255?255:r)<<16)|((g>255?255:g)<<8)|(b>255?255:b);
                }
            }
        }
    }
}
