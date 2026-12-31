using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class Belfry {
    // All sets use the same stone, sky and window colours as the walkable district.
    // Read the scenery once at the size needed for the tracking shot, before the
    // audio clock starts. The atlas and the game's own sprites stay untouched.
    sealed class FilmPlane {
        public readonly int width,height;
        public readonly int[] ink;
        public FilmPlane(Texture source,int w,int h,Material grade=null,RectInt area=default){
            if(area.width==0)area=new RectInt(0,0,w,h);
            width=area.width;height=area.height;
            ink=new int[width*height];
            var prior=RenderTexture.active;
            bool srgb=GL.sRGBWrite;
            var target=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var view=new Texture2D(width,height,TextureFormat.RGBA32,false);
            try{
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                if(grade)Graphics.Blit(source,target,grade);else Graphics.Blit(source,target);
                RenderTexture.active=target;
                view.ReadPixels(new Rect(area.x,h-area.yMax,width,height),0,0,false);
                var pixels=view.GetPixels32();
                for(int y=0;y<height;y++){
                    int src=(height-y-1)*width;
                    for(int x=0;x<width;x++){
                        Color32 c=pixels[src+x];
                        if(c.a>88)ink[y*width+x]=(c.r<<16)|(c.g<<8)|c.b;
                    }
                }
            }finally{
                RenderTexture.active=prior;GL.sRGBWrite=srgb;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(view);
            }
        }
        // The bottom of the frame is masked by the dialogue matte.
        public void Track(Pix grid,int x,int y){
            x=Clamp(x,0,width-768);y=Clamp(y,0,height-380);
            for(int j=42;j<380;j++)
                System.Array.Copy(ink,(y+j)*width+x,grid.ink,j*768,768);
        }
    }

    FilmPlane northSpire, watchWall, wetRoofs, sewerArch, refuge, stormLamp;
    int[] daybreak;
    void ClearBackdrops(){
        northSpire=watchWall=wetRoofs=sewerArch=refuge=stormLamp=null;
        daybreak=null;
    }
    void PrepareBackdrops(){
        if(wetRoofs!=null)return;
        var plate=new Material(Resources.Load<Shader>("NightPrint"));
        FilmPlane Set(string name,int width,int height,int stone,int sky,float fire,RectInt crop=default){
            plate.SetVector("_Stone",(Vector4)Dye(stone));
            plate.SetVector("_Sky",(Vector4)Dye(sky));
            plate.SetFloat("_Fire",fire);
            plate.SetVector("_Eclipse",name=="City"?new Vector4(.765f,.81f,.104f,1):Vector4.zero);
            return new FilmPlane(Resources.Load<Texture2D>(name),width,height,plate,crop);
        }
        try{
            wetRoofs=Set("City",1088,612,0x57535a,0xd1a1a0,.67f);
            watchWall=Set("Tower",1672,941,0x47424b,0x927678,.46f,new RectInt(843,0,161,468));
            sewerArch=Set("Sewer",1024,576,0x424149,0x96939a,.78f);
            refuge=Set("Tower",1672,941,0x57443f,0xe6b77d,.88f,new RectInt(837,472,834,468));
        }finally{Destroy(plate);}
        northSpire=new FilmPlane(spires[0],176,308);
        stormLamp=new FilmPlane(props[3],120,408,null,new RectInt(16,6,92,133));
        // Haze between the coping and the watchtower. Leave the lit windows warm.
        for(int i=0;i<northSpire.ink.Length;i++){
            int c=northSpire.ink[i];
            if(c==0)continue;
            bool fire=(c>>16)>((c&255)+32);
            northSpire.ink[i]=p.Mix(c,0x282731,fire?.30f:.53f);
        }
        // At dawn light comes in at an angle through the bars, skimming
        // the wool and the arch. Store the shafts in room coordinates.
        daybreak=new int[refuge.ink.Length];
        for(int y=0;y<refuge.height;y++)for(int x=0;x<refuge.width;x++){
            int i=y*refuge.width+x;
            float u=x+.87f*y;
            float f=Clamp01((u-326)/190)*Clamp01((902-u)/145);
            float ray=Clamp01((Cos(u*.098f)+.67f)*1.3f);
            float sun=f*(.09f+.083f*ray)*Clamp01(1.3f-y*.0019f);
            int c=p.Mix(refuge.ink[i],0xbcad9e,.080f);
            daybreak[i]=p.Mix(c,0xffcf89,sun);
        }
    }

    void RoofSky(float scroll){
        float fall=t>=19.13f&&t<22.79f?Cue(t,19.5f,22.94f):0;
        int x=RoundToInt(246+scroll*.78f-88*fall);
        int y=RoundToInt(6+fall*224);
        wetRoofs.Track(p,x,y);
        float light=.063f+.018f*Sin(t*3);
        p.Glow((853-x)*.5f,(219-y)*.5f,48,60,0xe54d30,light);
        // Detach the beacon from the horizon. Only the free end of the
        // pennant moves, with the wave travelling outwards from the pole.
        int towerX=RoundToInt(58-scroll*2.7f+84*fall);
        int towerY=RoundToInt(87-460*fall);
        // Continue the beacon down past its cornice during the plunge.
        int wallX=towerX+6,wallY=towerY+306;
        int left=Max(0,-wallX),right=Min(watchWall.width,768-wallX);
        if(left<right){
            for(int j=Max(0,42-wallY);j<Min(watchWall.height,380-wallY);j++)
                System.Array.Copy(watchWall.ink,j*watchWall.width+left,p.ink,
                    (j+wallY)*768+wallX+left,right-left);
        }
        for(int i=0;i<northSpire.width;i++){
            int u=towerX+i;
            if((uint)u>=768)continue;
            int sway=i<92?0:RoundToInt((i-92)*.091f*Sin(7.5f*t-i*.12f));
            for(int j=0;j<northSpire.height;j++){
                int v=towerY+j+(j<48?sway:0);
                if((uint)v>=380)continue;
                int c=northSpire.ink[j*northSpire.width+i];
                if(c!=0)p.ink[v*768+u]=c;
            }
        }
        p.Glow((towerX+89)*.5f,(towerY+80)*.5f,26,26,0xf79c4f,.12f+.03f*Sin(t*9));
        // Vapour runs in front of the houses, faster than the far skyline.
        for(int i=0;i<6;i++){
            float u=Repeat(93*i-3.8f*t-scroll,540)-72;
            p.Glow(u,137+10*Sin(i*4.4f+t*.72f),86,14,0xbfb8c8,.052f);
        }
    }

    void Aqueduct(float scroll){
        int x=RoundToInt(125+scroll*1.14f),y=138;
        sewerArch.Track(p,x,y);
        for(int i=0;i<2;i++){
            float u=((i==0?358:701)-x)*.5f;
            float wick=.82f+.11f*Sin(15*t+i)+.06f*Sin(26*t+i*7);
            p.Glow(u,80,31,34,0xf67c37,wick*.17f);
            p.Glow(u,80,9,13,0xffcc85,wick*.27f);
        }
        for(int i=0;i<5;i++){
            float u=Repeat(98*i+4.2f*t,501)-57;
            p.Glow(u,143+6*Sin(t*.7f+i*92),84,18,0x8db4c5,.11f);
        }
        // The mouths of the two drains are at different heights on the arch.
        for(int i=0;i<2;i++){
            float u=((i==0?160:918)-x)*.5f;
            if(u< -16||u>400)continue;
            for(int j=0;j<90;j++){
                float h=Repeat(j*.624f+t*(.74f+(j%8)*.015f),1);
                float origin=i==0?2:23;
                float high=origin+h*h*(171-origin);
                float pos=u+Chip(j,i)*.41f-6.2f;
                int col=j%14==1?0x90929e:j%3==0?0x565762:0x40414b;
                p.Line(pos,high,pos,Min(171,high+1+8*h),col,.44f);
            }
            p.Glow(u,171,15,7,0xb8c3d4,.13f);
            for(int j=0;j<26;j++){
                float h=Repeat(j*.15f+t*2.7f,1);
                p.Dot(u+(j%2*2-1)*(j%6+7*h),171-h*(1-h)*(j%5+1)*3,0x7d8c96);
            }
        }
    }

    // Mirror both the set and moving figures. Rows sample strictly above
    // the surface, even when the camera tracks down past the coping.
    void Canal(float y,float left){
        int line=RoundToInt(2*(y*p.scale+p.ty)),edge=Max(0,RoundToInt(2*(left*p.scale+p.tx)));
        if(edge>=768||line>=380)return;
        for(int j=Max(42,line);j<380;j++){
            int h=j-line;
            float drift=Sin(.46f*h+t*2.7f)+1.4f*Cos(.18f*h-t*4.4f);
            int dx=RoundToInt(drift*4);
            float turb=.28f+.14f*Sin(.2f*j+1.6f*t)+.06f*Sin(.99f*j-4*t);
            for(int i=edge;i<768;i++){
                int k=Chip(i/9+j*3,j);
                int sx=Clamp(i+dx+k/4-4,0,767);
                int sy=Max(0,line-1-h/2-(k%6));
                int c=p.ink[sy*768+sx];
                p.ink[j*768+i]=p.Mix(0x141723,c,turb+k*.008f);
            }
        }
        for(int i=1;i<110;i++){
            float s=Repeat(t*.71f+Chip(i,0)*.11f,1);
            int k=Chip(141,i);
            int x=edge+(int)Repeat(147*i+25*s,768-edge);
            int j=line+i*37%94;
            if((uint)j>=380)continue;
            float shine=.45f*Sin(s*PI);
            int right=Min(768,x+2+RoundToInt(k*s));
            for(int u=x;u<right;u++){
                int q=j*768+u;
                p.ink[q]=p.Mix(p.ink[q],0x8f9fac,shine);
            }
        }
    }
    // Only the crests catch the light. Leave the reflection visible through
    // the troughs and clip the near half of the ellipses against the quay.
    void Rings(float x,float y,float age,float radius=84,float shore=-200){
        if(age<0||age>1.91f)return;
        float z=2*p.scale;
        int line=RoundToInt(y*z+2*p.ty);
        for(int i=0;i<4;i++){
            float f=age-i*.174f;
            if(f<=0||f>1.37f)continue;
            float radiusX=radius*Sqrt(f);
            float strength=(1-f*.72f)*(.81f-.11f*i);
            for(int j=0;j<93;j++){
                int k=Chip(j,i);
                float a=PI*(j+.026f*k)/93;
                float px=x+Cos(a)*(radiusX+1.5f*Sin(11*a-5*f));
                if(px<shore)continue;
                int u=RoundToInt(px*z+2*p.tx);
                int v=line+RoundToInt(z*Max(0,radiusX*.12f*Sin(a)+.47f*Sin(17*a+f*7)+k*.037f));
                if((uint)v>=378)continue;
                int length=2+(k%7);
                for(int l=Max(0,u);l<Min(768,u+length);l++){
                    int index=v*768+l;
                    p.ink[index]=p.Mix(p.ink[index],0xacb8bf,strength*(.2f+.021f*k));
                    p.ink[index+768]=p.Mix(p.ink[index+768],0x101324,strength*.46f);
                }
            }
        }
    }
    void LanternAt(V h,float swing,float size=1){
        // Hinge and handle are attached to the wrist. The housing is cropped
        // from the same lantern the player passes in the old quarter.
        V d=Polar(90+swing,size),n=new V(d.y,-d.x);
        V c=h+d*11;
        for(int i=-1;i<=1;i+=2)p.Line(h,h+8*d+n*1.5f*i,0x15121c,.67f);
        float px=(c.x*p.scale+p.tx)*2,py=(c.y*p.scale+p.ty)*2;
        float r=.152f*p.scale*size;
        float cs=Cos(swing*Deg2Rad)/r,sn=Sin(swing*Deg2Rad)/r;
        int ext=CeilToInt(r*96);
        for(int j=Max(0,(int)py-ext);j<=Min(379,(int)py+ext);j++){
            for(int i=Max(0,(int)px-ext);i<=Min(767,(int)px+ext);i++){
                float sx=i-px,sy=j-py;
                int u=(int)(48+sx*cs+sy*sn),v=(int)(79+sy*cs-sx*sn);
                if((uint)u>=stormLamp.width||(uint)v>=stormLamp.height)continue;
                int color=stormLamp.ink[v*stormLamp.width+u];
                if(color!=0)p.ink[j*768+i]=color;
            }
        }
        float brightness=.92f+.08f*Sin(t*12);
        p.Glow(c.x,c.y,3*size,4*size,0xffcf6f,.63f*brightness);
        p.Glow(c.x,c.y,21*size,24*size,0xff8e37,.29f*brightness);
    }

    void Lodging(float scroll){
        bool dawn=t>=60.31f;
        int x=RoundToInt(39+scroll*1.14f),y=43;
        if(!dawn)refuge.Track(p,x,y);
        else{
            for(int j=42;j<380;j++)
                System.Array.Copy(daybreak,(y+j)*refuge.width+x,p.ink,j*768,768);
            p.Glow(305,95,162,112,0xffcc81,.04f+.06f*Cue(t,61.3f,65.8f));
        }

        // Two hanging lamps, then three candles against the vault wall.
        for(int i=0;i<5;i++){
            int u=i==0?252:i==1?649:i==2?231:i==3?388:440;
            int v=i==0?174:i==1?202:i==2?257:i==3?288:322;
            float radius=i<2?32:17;
            float strength=.13f+.033f*Sin(t*12+i)+.022f*Sin(t*31+i);
            p.Glow((u-x)*.5f,(v-y)*.5f,radius,radius*1.23f,0xff982f,strength);
        }

        float cx=(655-x)*.5f,cy=(365-y)*.5f;
        float flame=(.81f+.11f*Sin(t*8.6f)+.05f*Cos(t*21)+.04f*Sin(t*31))*(dawn?.58f:1);
        p.Glow(cx,cy-7,76,71,0xe06b31,.22f*flame);
        p.Glow(cx,cy+10,79,10,0xdc6921,.15f*flame);
        for(int i=0;i<31;i++){
            float age=Repeat(i*.3457f+t*(.56f+.012f*(i%9)),1);
            float dx=(Chip(i,0)-16)*.66f;
            float u=cx+dx+3*Sin(i+age*7)-7*age*age;
            float v=cy-age*(32+Chip(i,1));
            if(i%3==0)p.Dot(u,v,p.Mix(0xffbe63,0x754324,age));
            if(age>.61f)continue;
            p.Glow(u,v,1.8f,6,0xff922c,flame*(.61f-age));
        }
    }

    void DustMotes(float time){
        p.Camera();
        for(int i=1;i<47;i++){
            float a=Repeat(time*(5+i%6)+i*31.7f,212);
            p.Dot(Repeat(i*29-3*time+4*Cos(i+time),384),205-a,
                p.Mix(0x53404a,0xeccba2,.5f+.5f*Sin(2*time+i)));
        }
    }
}
