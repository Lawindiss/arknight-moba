#if UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using static UnityEngine.Mathf;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        internal sealed partial class CrystalFinale
        {
            static Color Hex(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            static Color A(Color c,float alpha){c.a=Clamp01(alpha);return c;}
            static float Ease(float a,float b,float x){float t=Clamp01((x-a)/(b-a));return t*t*(3-2*t);}
            static float Flux(float x,float begin,float top,float hold,float end)=>
                Ease(begin,top,x)*(1-Ease(hold,end,x));
            static float Unit(int i)
            {
                uint h=unchecked((uint)i*747796405u+2891336453u);
                h=unchecked(((h>>(int)((h>>28)+4))^h)*277803737u);
                return ((h^(h>>22))&0xffffff)/16777216f;
            }
            static Vector2 Dir(float a,float squash=1)=>new Vector2(Cos(a),Sin(a)*squash);
            static readonly Vector2 X=Vector2.right,Y=Vector2.up;
            static void V(Vector2 p,Color c){GL.Color(c);GL.Vertex3(p.x,p.y,0);}
            static void Tri(Vector2 a,Vector2 b,Vector2 c,Color ca,Color cb,Color cc)
            { V(a,ca);V(b,cb);V(c,cc); }
            static void Face(Vector2 a,Vector2 b,Vector2 c,Color color)
            { Tri(a,b,c,color,color,color); }
            static void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color top,Color bottom)
            {
                Tri(a,b,c,top,top,bottom);
                Tri(a,c,d,top,bottom,bottom);
            }
            float pixel;
            void Stroke(Vector2 from,Vector2 to,float w,Color c)
            {
                if(c.a<.002f)return;
                Vector2 d=(to-from).normalized;
                Vector2 n=new Vector2(-d.y,d.x);
                float inner=Max(0,(w-pixel)*.5f);
                var core=n*inner;
                var edge=n*(inner+pixel);
                var clear=A(c,0);
                c.a*=Min(w/pixel,1);
                if(inner>0)Quad(from+core,to+core,to-core,from-core,c,c);
                Quad(from+core,to+core,to+edge,from+edge,c,clear);
                Quad(from-core,to-core,to-edge,from-edge,c,clear);
            }
            static void Ray(Vector2 p,Vector2 axis,float radius,Color c)
            {
                var n=new Vector2(-axis.y,axis.x).normalized*radius;
                var clear=A(c,0);
                Tri(p,p+axis,p+n,c,clear,clear);
                Tri(p,p-n,p+axis,c,clear,clear);
            }
            static void Dot(Vector2 p,float r,Color c,float v=1)
            {
                Vector2 a=X*r,b=Y*(r*v);
                Quad(p+a,p+b,p-a,p-b,c,c);
            }
            static void Haze(Vector2 p,float w,float h,Color c,int steps=28)
            {
                if(c.a<.002f || w<=0 || h<=0)return;
                var clear=A(c,0);
                Vector2 last=p+X*w;
                for(int i=1;i<=steps;i++)
                {
                    float a=2*PI*i/steps;
                    var next=p+new Vector2(w*Cos(a),h*Sin(a));
                    Tri(p,last,next,c,clear,clear);
                    last=next;
                }
            }
            static void Glow(Vector2 p,float r,Color c,float amount,float v=1)
            {
                Haze(p,r,r*v,A(c,amount*.34f));
                Haze(p,r*.54f,r*.54f*v,A(c,amount*.46f));
                Haze(p,r*.21f,r*.21f*v,A(c,amount*.66f));
            }
            void Arc(Vector2 p,float radius,float thickness,Color c,float v=1,float start=0,float len=PI*2,
                float outer=-1)
            {
                if(c.a<.002f || radius<=0 || len<=0)return;
                int n=Max(3,CeilToInt(18*len));
                float half=Min(thickness,pixel)*.5f;
                float r1=radius-half,r0=Max(0,radius-thickness+half);
                var clear=A(c,0);
                c.a*=Min(thickness/pixel,1);
                var edge=outer>=0?A(c,outer):c;
                var last=Dir(start,v);
                for(int i=1;i<=n;i++)
                {
                    var next=Dir(start+len*i/n,v);
                    Vector2 x=p+r1*last,y=p+r1*next;
                    Quad(x,y,y+pixel*next,x+pixel*last,c,clear);
                    if(r1-r0>.0001f)Quad(x,y,p+r0*next,p+r0*last,c,edge);
                    if(edge.a>0 && r0>pixel)Quad(p+r0*last,p+r0*next,p+(r0-pixel)*next,p+(r0-pixel)*last,edge,clear);
                    last=next;
                }
            }
            static void Flare(Vector2 p,float w,float h,Color c,float opacity)
            {
                if(opacity<.001f)return;
                Haze(p,w*.9f,h*.085f,A(c,.48f*opacity));
                Haze(p,w*.14f,h*.85f,A(c,.5f*opacity));
                var white=A(Color.white,opacity);
                Ray(p,X*w,h*.035f,white);Ray(p,-X*w,h*.035f,white);
                Ray(p,Y*h,h*.047f,white);Ray(p,-Y*h,h*.047f,white);
                Haze(p,h*.095f,h*.095f,white,12);
            }
            void Fade(Color c)
            {
                Vector2 a=new Vector2(wide,span),b=new Vector2(-wide,span);
                Quad(a,b,-a,-b,c,c);
            }
            void Backdrop()
            {
                float inOut=Ease(0,.39f,time);
                float d=time-Impact;
                float title=Ease(Result-.37f,Result+.24f,time);
                Color dark=Hex(0x040a15);
                float dim=(.26f+.19f*Ease(.45f,1.23f,time)+.31f*title-.19f*Flux(d,0,.05f,.09f,.68f))*inOut;
                Fade(A(dark,dim));
                // A soft iris leaves the existing terrain and unit colours at the edge.
                var rays=48;
                Vector2 last=X*wide;
                for(int i=1;i<=rays;i++)
                {
                    float a=2*PI*i/rays;
                    var next=new Vector2(wide*Cos(a),span*Sin(a));
                    Quad(last*1.52f,next*1.52f,next*.17f,last*.17f,A(dark,.97f*inOut),A(dark,0));
                    last=next;
                }
                float obscured=far?Flux(time,0,.167f,.201f,.51f):Flux(time,0,.194f,.204f,.40f)*.56f;
                if(obscured>.001f)Fade(A(dark,obscured));
            }
            internal void Paint(Font font,bool captions=true)
            {
                if(!draw || span<=0 || wide<=0)return;
                pixel=2.45f*span/Max(1,Screen.height);
                if(!draw.SetPass(0))return;
                GL.PushMatrix();
                GL.LoadPixelMatrix(-wide,wide,-span,span);
                GL.Begin(GL.TRIANGLES);
                try
                {
                    Backdrop();
                    float d=time-Impact;
                    if(d<0)Charge();else Burst(d);
                    Letterbox();
                    if(time>Result-.18f)Insignia();
                }
                finally { GL.End();GL.PopMatrix(); }
                if(captions)Captions(font);
            }
        }
    }
}
#endif
