using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class Belfry {
    // All coordinates in a pattern are in the original illustration, from its top left.
    // Cut each piece only once. The movement vectors stay in world units until the last step.
    sealed partial class Pattern {
        readonly int x0,y0;
        readonly int[] stride = new int[4], rows = new int[4];
        readonly int[][] colour = new int[4][];
        public Pattern(Color32[] raw,int width,params int[] contour){
            x0=y0=int.MaxValue;
            int x1=0,y1=0;
            for(int i=0;i<contour.Length;i+=2){
                x0=Min(x0,contour[i]);x1=Max(x1,contour[i]);
                y0=Min(y0,contour[i+1]);y1=Max(y1,contour[i+1]);
            }
            int w=stride[0]=x1-x0+1,h=rows[0]=y1-y0+1;
            var pixels=colour[0]=new int[w*h];
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                var c=raw[raw.Length-width*(y+1)+x];
                if(c.a<145)continue;
                bool inside=false;
                for(int i=0,j=contour.Length-2;i<contour.Length;j=i,i+=2){
                    int a=contour[i+1],b=contour[j+1];
                    if((a>y)!=(b>y)&&x<contour[i]+(contour[j]-contour[i])*(float)(y-a)/(b-a))inside=!inside;
                }
                if(!inside)continue;
                int l=(c.r*71+c.g*150+c.b*35)>>8;
                // The same ivory / charcoal ramp used by the actors in Canvas.Slice.
                float keep=.44f+.32f*Clamp01((c.r-Max(c.g,c.b))*.018f);
                float mid=Min(1,l/97f),high=Max(0,(l-97)/158f);
                int r=(int)Lerp(13+84*mid+153*high,c.r,keep);
                int g=(int)Lerp(13+82*mid+140*high,c.g,keep);
                int b1=(int)Lerp(18+74*mid+127*high,c.b,keep);
                pixels[(y-y0)*w+x-x0]=(r<<16)|(g<<8)|b1;
            }
            // Area reduction for distant figures prevents bare single-pixel metal edges
            // and pupils from disappearing as the camera travels past them.
            for(int lv=1;lv<4;lv++){
                int sw=stride[lv-1],sh=rows[lv-1];
                var src=colour[lv-1];
                w=stride[lv]=(sw+1)/2;h=rows[lv]=(sh+1)/2;
                var dst=colour[lv]=new int[w*h];
                for(int y=0;y<sh-1;y+=2)for(int x=0;x<sw-1;x+=2){
                    int j=y*sw+x;
                    int a=src[j],b=src[j+1],c=src[j+sw],d=src[j+sw+1];
                    int count=(a!=0?1:0)+(b!=0?1:0)+(c!=0?1:0)+(d!=0?1:0);
                    if(count<2)continue;
                    int sum=(a&0xfcfcfc)+(b&0xfcfcfc)+(c&0xfcfcfc)+(d&0xfcfcfc);
                    dst[y/2*w+x/2]=count==4?sum>>2:count==2?sum>>1:(sum>>2)+0x080808;
                }
            }
        }
        // u, v are the world displacement of one texel. Keep absolute pivots,
        // so the separated shoulder and collar meet even during foreshortening.
        public void Place(Pix p,V pivot,float sx,float sy,V u,V v,float light=1,float wave=0,float phase=0,float clipY=float.PositiveInfinity){
            float det=u.x*v.y-u.y*v.x;
            if(Abs(det)<.00001f)return;
            V start=(pivot+(x0-sx)*u+(y0-sy)*v)*p.scale*2+new V(p.tx*2,p.ty*2);
            float pixel=Min(u.magnitude,v.magnitude)*p.scale*2;
            int level=pixel<.165f?3:pixel<.33f?2:pixel<.65f?1:0;
            float size=2*p.scale*(1<<level);
            u*=size;v*=size;
            int w=stride[level],h=rows[level];
            var tex=colour[level];
            // The scabbard masks the blade below its mouth. Clip in source
            // coordinates so the engraved guard stays identical during the draw.
            float visible=Min(h,(clipY-y0)/(1<<level));
            V endX=w*u,endY=visible*v;
            float mx=Abs(wave)*2*p.scale;
            int xl=Max(0,FloorToInt(start.x+Min(0,endX.x)+Min(0,endY.x)-mx));
            int xr=Min(Pix.W,CeilToInt(start.x+Max(0,endX.x)+Max(0,endY.x)+mx));
            int yt=Max(42,FloorToInt(start.y+Min(0,endX.y)+Min(0,endY.y)-mx));
            int yb=Min(380,CeilToInt(start.y+Max(0,endX.y)+Max(0,endY.y)+mx));
            if(xr<=xl||yb<=yt)return;
            float inv=1/(det*size*size);
            float du=v.y*inv,dv=-u.y*inv;
            int gain=Clamp((int)(light*256),0,256);
            if(wave!=0){
                float shift=wave*2*p.scale/u.magnitude;
                for(int j=0;j<h;j++){
                    float a=(float)j/h;
                    folds[j]=shift*a*(Sin(a*7-phase)+.21f*Sin(a*12-phase*1.6f));
                }
            }
            int[] screen=p.ink;
            for(int y=yt;y<yb;y++){
                float dx=xl+.5f-start.x,dy=y+.5f-start.y;
                float px=dx*du-dy*v.x*inv,py=dx*dv+dy*u.x*inv;
                int pos=y*Pix.W+xl;
                for(int x=xl;x<xr;x++,px+=du,py+=dv,pos++){
                    if(py<0||py>=visible)continue;
                    float xx=wave==0?px:px+folds[(int)py];
                    if(xx<0||xx>=w)continue;
                    int c=tex[(int)py*w+(int)xx];
                    if(c==0)continue;
                    if(gain!=256)c=unchecked(((((c&0xff00ff)*gain)>>8)&0xff00ff)|((((c&0x00ff00)*gain)>>8)&0x00ff00));
                    screen[pos]=c;
                }
            }
        }
        static readonly float[] folds=new float[1024];

        // Map a drawn joint and its endpoint to two moving bones. The width
        // is independent of reach so a flexed elbow does not shrink the arm.
        public void Link(Pix p,V a,V b,float x,float y,float endX,float endY,float width,float light=1){
            V axis=new V(endX-x,endY-y);
            float length=axis.magnitude;
            axis/=length;
            V along=(b-a)/length;
            V across=LimbSide(along.normalized,width);
            Place(p,a,x,y,along*axis.x+across*axis.y,along*axis.y-across*axis.x,light);
        }
    }
}
