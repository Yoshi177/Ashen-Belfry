using UnityEngine;

public partial class Belfry {
    // At most three panels can be in view (core, annex and adjacent hall).
    // Only resample when the panel changes, never once per frame.
    Material stoneLight;
    class Panel {
        public Texture2D original;
        public RenderTexture texture;
        public int used;
    }
    readonly Panel[] panels={new Panel(),new Panel(),new Panel()};
    int panelStamp;
    Texture Detailed(Texture2D src){
        if(!stoneLight||!src||Event.current.type!=EventType.Repaint)return src;
        Panel target=panels[0];
        foreach(var p in panels){
            if(p.original==src&&p.texture&&p.texture.IsCreated()){
                p.used=++panelStamp;
                return p.texture;
            }
            if(p.used<target.used)target=p;
        }
        bool enlarge=SystemInfo.maxTextureSize>=3072&&SystemInfo.graphicsMemorySize>=2048;
        int w=enlarge?2508:1672,h=enlarge?1412:941;
        if(!target.texture){
            target.texture=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){
                name="Belfry wall",useMipMap=true,autoGenerateMips=true,
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,mipMapBias=-.52f
            };
        }
        if(!target.texture.IsCreated()&&!target.texture.Create())return src;
        var active=RenderTexture.active;
        var mode=src.filterMode;
        bool srgb=GL.sRGBWrite;
        try{
            src.filterMode=FilterMode.Bilinear;
            GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
            Graphics.Blit(src,target.texture,stoneLight);
            target.original=src;
            target.used=++panelStamp;
            return target.texture;
        }finally{
            RenderTexture.active=active;
            GL.sRGBWrite=srgb;
            src.filterMode=mode;
        }
    }
    void ReleaseReliefs(){
        if(stoneLight)Destroy(stoneLight);
        foreach(var p in panels)if(p.texture){
            p.texture.Release();
            Destroy(p.texture);
        }
    }
}
