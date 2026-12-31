using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class Belfry {
    // Each transverse edge is shared by the two adjacent sections of the
    // garment. Interpolate texture coordinates, never two images of a joint.
    sealed partial class Pattern {
        readonly struct Edge {
            public readonly V left,right,uvL,uvR;
            public Edge(V center,V half,V uv,V extent){
                left=center-half;right=center+half;uvL=uv-extent;uvR=uv+extent;
            }
        }
        readonly struct Surface {
            readonly int[] ink,tex;
            readonly int w,h,gain;
            readonly V offset,origin;
            readonly float zoom,res;
            public Surface(Pattern source,Pix p,float scale,float light,bool portrait=false){
                zoom=p.scale*2;
                offset=new V(p.tx*2,p.ty*2)-new V(.5f,.5f);
                float rate=zoom*scale;
                int level=rate<.165f?3:rate<.33f?2:rate<.65f?1:0;
                // Preserve fine hair and the jaw at the wide-shot scale.
                if(portrait&&rate>=.245f)level=rate<.59f?1:0;
                res=1f/(1<<level);
                w=source.stride[level];h=source.rows[level];
                tex=source.colour[level];ink=p.ink;
                origin=new V(source.x0,source.y0);
                gain=Clamp(RoundToInt(256*light),0,256);
            }
            public void Panel(Edge start,Edge end,int divisions){
                V a=start.left*zoom+offset,b=end.left*zoom+offset;
                V r=start.right*zoom+offset,s=end.right*zoom+offset;
                if((a.x<0&&b.x<0&&r.x<0&&s.x<0)||(a.x>=Pix.W&&b.x>=Pix.W&&r.x>=Pix.W&&s.x>=Pix.W)
                    ||(a.y<42&&b.y<42&&r.y<42&&s.y<42)||(a.y>=380&&b.y>=380&&r.y>=380&&s.y>=380))return;
                V i=(start.uvL-origin)*res,j=(end.uvL-origin)*res;
                for(int n=1;n<=divisions;n++){
                    float f=(float)n/divisions;
                    V c=V.Lerp(start.left,start.right,f)*zoom+offset,d=V.Lerp(end.left,end.right,f)*zoom+offset;
                    V k=(V.Lerp(start.uvL,start.uvR,f)-origin)*res,l=(V.Lerp(end.uvL,end.uvR,f)-origin)*res;
                    Scan(a,c,b,i,k,j);Scan(b,c,d,j,k,l);
                    a=c;b=d;i=k;j=l;
                }
            }
            public void Stitch(Edge start,Edge end){
                V a=start.left*zoom+offset,b=start.right*zoom+offset;
                V c=end.left*zoom+offset,d=end.right*zoom+offset;
                V i=(start.uvL-origin)*res,j=(start.uvR-origin)*res;
                V k=(end.uvL-origin)*res,l=(end.uvR-origin)*res;
                Scan(a,b,c,i,j,k);Scan(c,b,d,k,j,l);
            }
            void Scan(V a,V b,V c,V l,V m,V n){
                if((a.x<0&&b.x<0&&c.x<0)||(a.x>=Pix.W&&b.x>=Pix.W&&c.x>=Pix.W))return;
                if(a.y>b.y){(a,b)=(b,a);(l,m)=(m,l);}
                if(b.y>c.y){(b,c)=(c,b);(m,n)=(n,m);}
                if(a.y>b.y){(a,b)=(b,a);(l,m)=(m,l);}
                int y0=Max(42,CeilToInt(a.y)),y1=Min(380,CeilToInt(c.y));
                if(y0>=y1)return;
                V ab=b-a,ac=c-a,bc=c-b;
                float det=ab.x*ac.y-ab.y*ac.x;
                if(Abs(det)<.001f)return;
                V du=((m-l)*ac.y-(n-l)*ab.y)/det;
                V dv=((n-l)*ab.x-(m-l)*ac.x)/det;
                float outer=ac.x/ac.y,above=ab.y>0?ab.x/ab.y:0,below=bc.y>0?bc.x/bc.y:0;
                for(int y=y0;y<y1;y++){
                    float e=a.x+(y-a.y)*outer;
                    float f=y<b.y?a.x+(y-a.y)*above:b.x+(y-b.y)*below;
                    // A sub-pixel overlap protects the common diagonal from
                    // differences in rounding on mirrored poses.
                    int from=Max(0,CeilToInt(Min(e,f)-.002f));
                    int to=Min(Pix.W,CeilToInt(Max(e,f)+.002f));
                    if(from>=to)continue;
                    V uv=l+(from-a.x)*du+(y-a.y)*dv;
                    int at=y*Pix.W+from;
                    for(int x=from;x<to;x++,at++,uv.x+=du.x,uv.y+=du.y){
                        if(uv.x<0||uv.y<0||uv.x>=w||uv.y>=h)continue;
                        int color=tex[(int)uv.y*w+(int)uv.x];
                        if(color==0)continue;
                        if(gain<256)color=unchecked(((((color&0xff00ff)*gain)>>8)&0xff00ff)|
                            ((((color&0xff00)*gain)>>8)&0xff00));
                        ink[at]=color;
                    }
                }
            }
        }

        // Original sheet from crown to shoulder hem. Neckline and scarf share
        // their vertices with the base of the skull and the chest respectively.
        public void Bust(Pix p,V socket,V headDown,V bodyDown,float face,V pin,float scale,bool portrait){
            Surface surface=new Surface(this,p,scale,1,portrait);
            V headRight=-LimbSide(headDown,face),bodyRight=-LimbSide(bodyDown,face);
            float width=Max(pin.x-x0,stride[0]+x0-pin.x)+2;
            Edge Row(float y,float weight){
                V down=V.Lerp(headDown,bodyDown,weight);
                V right=V.Lerp(headRight,bodyRight,weight);
                return new Edge(socket+y*scale*down,right*(width*scale),pin+V.up*y,V.right*width);
            }
            Edge a=Row(y0-pin.y,0),b=Row(-16,0),c=Row(0,.35f);
            Edge d=Row(24,.81f),e=Row(46,1),f=Row(y0+rows[0]-pin.y,1);
            surface.Stitch(a,b);surface.Panel(b,c,8);surface.Panel(c,d,8);
            surface.Panel(d,e,6);surface.Stitch(e,f);
        }

        // One piece of the original sleeve or greave runs through the bend.
        // The middle ring turns only halfway, retaining its width on flexion.
        public void Limb(Pix p,V root,V bend,V end,V at,V joint,V tip,float size,float radius,float light){
            var surface=new Surface(this,p,Abs(size),light);
            V first=(bend-root).normalized,second=(end-bend).normalized;
            V mid=(first+second).normalized;
            if(mid.sqrMagnitude<.25f)mid=first;
            V u=(joint-at).normalized,v=(tip-joint).normalized;
            V normal=(u+v).normalized;
            Edge Cross(V pt,V dir,V source,V axis,float width=1){
                return new Edge(pt,LimbSide(dir,size*radius*width),source,LimbSide(axis,radius));
            }
            Edge a=Cross(root-Abs(size)*radius*first,first,at-u*radius,u);
            Edge b=Cross(root,first,at,u);
            Edge c=Cross(bend,mid,joint,normal,1+.12f*(1-V.Dot(first,second)));
            Edge d=Cross(end,second,tip,v);
            Edge e=Cross(end+Abs(size)*radius*second,second,tip+v*radius,v);
            surface.Stitch(a,b);surface.Panel(b,c,4);surface.Panel(c,d,4);surface.Stitch(d,e);
        }
    }

    // Only the rotation target comes from the pose. The position is a
    // consequence of the spine and the actual neck landmark on each sheet.
    readonly struct HeadFrame {
        public readonly V down,right,basePoint,anchor;
        public readonly float scale;
        public HeadFrame(Actor a){
            V spine=CastVertical(a);
            float torso=Atan2(-spine.x,spine.y)*Rad2Deg;
            V follow=a.neck-a.head;
            float intent=Atan2(-follow.x,follow.y)*Rad2Deg;
            float look=LerpAngle(a.tilt,intent,.14f);
            float relative=DeltaAngle(torso,look);
            float limit=Abs(relative);
            if(limit>26)limit=26+14*(1-Exp(-(limit-26)/14));
            float angle=torso+Sign(relative)*limit;
            down=Polar(90+angle,1);right=-LimbSide(down,a.face);
            scale=a.bard?.137f:.143f;
            anchor=a.bard?new V(246,215):new V(228,181);
            basePoint=a.neck;
        }
        public V At(float x,float y)=>basePoint+scale*((x-anchor.x)*right+(y-anchor.y)*down);
    }
}
