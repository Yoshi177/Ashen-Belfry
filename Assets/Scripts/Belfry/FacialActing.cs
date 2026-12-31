using UnityEngine;
using static UnityEngine.Mathf;

public partial class Belfry {
    struct Expression {
        public float look,rise,blink,smile,voice;
    }

    Expression PortraitExpression(Actor a){
        // Offsets are measured in original atlas texels. The same pose
        // is used at every camera distance, including memories and inserts.
        float dose=Pulse(t,45.66f,48.95f);
        float hands=Pulse(t,86.33f,88.36f)+.6f*Pulse(t,94.42f,95.76f);
        float alarm=Pulse(t,54.89f,57.48f);
        float glance=Pulse(t,67.48f,69.17f)+.65f*Pulse(t,71.57f,73.87f);
        float ring=Pulse(t,74.18f,77.4f);
        float up=Pulse(t,12.76f,13.76f)+Pulse(t,17.92f,18.43f);
        float blink=Clamp01(a.blink);
        return new Expression{
            look=a.bard?.71f*dose+.48f*hands-.43f*ring:
                .94f*alarm-.46f*up+.65f*ring+.45f*glance,
            rise=a.bard?1.12f*dose+1.18f*hands-.8f*ring:
                .68f*dose+1.16f*hands+.94f*glance-1.11f*up-.74f*ring,
            blink=blink,smile=Clamp01(a.smile),
            voice=Clamp01(Max(a.mouth,t>=32?LipMovement(t,a.bard):0))
        };
    }

    sealed partial class Pattern {
        // Only the two busts have an animation buffer. Sample the untouched
        // artwork every time, never the result of the previous frame.
        int[] resting;
        int Original(int x,int y)=>resting[(y-y0)*stride[0]+x-x0];
        int Sample(Pix p,float x,float y){
            int i=FloorToInt(x),j=FloorToInt(y);
            int top=p.Mix(Original(i,j),Original(i+1,j),x-i);
            int bottom=p.Mix(Original(i,j+1),Original(i+1,j+1),x-i);
            return p.Mix(top,bottom,y-j);
        }

        public void PoseFace(Pix p,bool bard,Expression e){
            if(resting==null)resting=(int[])colour[0].Clone();
            int ex=bard?224:190,ey=bard?162:135;
            int mx=bard?218:192,my=bard?192:166;
            int w=stride[0];
            float slope=bard?.36f:.49f;
            // Shift just the ink inside the lids. Preserve the painted brow,
            // lashes, fringe, cheek, jaw and shadow beneath the hat.
            for(int y=ey-11;y<=ey+11;y++)for(int x=ex-13;x<=ex+13;x++){
                float u=x-ex,v=y-ey+slope*u;
                float arch=Clamp01(1-u*u/90);
                float low=(bard?4.7f:4.25f)*arch-.24f;
                float high=-1.05f-(bard?3.5f:2.82f)*arch;
                int col=Original(x,y);
                if(arch>0){
                    float move=Cue(v,high-1,high+2)*(1-Cue(v,low-1,low+1))
                        *(1-Cue(Abs(u),3.7f,7.4f));
                    if(move>0&&(e.look!=0||e.rise!=0))
                        col=Sample(p,x-e.look*move,y-e.rise*move);
                    if(e.blink>0){
                        float fold=Lerp(high,low,e.blink);
                        float lid=Cue(e.blink,0,.32f)*Cue(v,high-3,high-1.7f)
                            *(1-Cue(v,fold+1.2f,fold+3))*Cue(arch,0,.31f);
                        int skin=p.Mix(bard?0x825c57:0x906e64,bard?0xb68e85:0xc39f97,
                            Clamp01(.37f+.44f*arch+.037f*v));
                        col=p.Mix(col,skin,lid);
                        // A fine closed lash follows the curvature of the
                        // existing eye. No new iris or outline at high zoom.
                        float line=1-Cue(Abs(v-fold),.51f,1.57f);
                        col=p.Mix(col,0x2a1921,line*Cue(e.blink,0,.29f)*Cue(arch,0,.28f));
                    }
                }
                colour[0][(y-y0)*w+x-x0]=col;
            }
            // The smile lifts only the corner. Part the existing lips for a
            // vowel; the upper lip stays registered to the spoon contact.
            for(int y=my-8;y<=my+8;y++)for(int x=mx-8;x<=mx+12;x++){
                float u=x-mx,v=y-my;
                float width=Clamp01(1-(u-.35f)*(u-.35f)/(bard?29:36));
                float line=-.31f*u+(bard?.06f:0);
                float lift=e.smile*(bard?3.9f:2.55f)*Cue(u,-3,bard?4:6)*(1-Cue(u,6,12))*(1-Cue(Abs(v-line),2,7));
                float part=width*e.voice*(bard?3.3f:2.45f);
                float depth=v+lift-line;
                int col=Original(x,y);
                if(lift>0||part>0){
                    float shift=part*Cue(depth,-.2f,part+1)*(1-Cue(depth,2.1f,5.75f));
                    col=Sample(p,x,y+lift-shift);
                    float opening=Cue(depth,-.78f,.51f)*(1-Cue(depth,part-.4f,part+.61f));
                    col=p.Mix(col,0x411f28,opening*Clamp01(part));
                }
                colour[0][(y-y0)*w+x-x0]=col;
            }
            // The two reduced levels used by the wide shots are derived from
            // the same painted features, including during a blink.
            for(int level=1;level<=2;level++){
                int sourceWidth=stride[level-1];
                var src=colour[level-1];
                for(int y=(ey-11-y0)>>level;y<=(my+8-y0)>>level;y++)
                for(int x=(ex-17-x0)>>level;x<=(ex+15-x0)>>level;x++){
                    int k=2*(y*sourceWidth+x);
                    int a=src[k],b=src[k+1],c=src[k+sourceWidth],d=src[k+sourceWidth+1];
                    if(a==0||b==0||c==0||d==0)continue;
                    colour[level][y*stride[level]+x]=((a&0xfcfcfc)+(b&0xfcfcfc)+(c&0xfcfcfc)+(d&0xfcfcfc))>>2;
                }
            }
        }
    }
}
