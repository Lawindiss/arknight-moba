using UnityEngine;
using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        // Two dynamic meshes share a small atlas, one underfoot and one above the
        // bodies. No per-particle objects, material clones or rig frame textures.
        sealed class NorthBatch : IDisposable
        {
            readonly Mesh mesh;
            readonly MeshRenderer renderer;
            readonly Rect[] uv;
            readonly List<Vector3> points=new List<Vector3>(6100);
            readonly List<int> tris=new List<int>(9500);
            readonly List<Color32> colors=new List<Color32>(6100);
            readonly List<Vector2> tex=new List<Vector2>(6100);
            readonly ArenaRelief terrain;
            internal NorthBatch(Transform parent,Material material,Rect[] rects,int order,ArenaRelief terrain=null)
            {
                this.terrain=terrain;
                uv=rects;
                var root=new GameObject("Northern front "+order);
                root.transform.SetParent(parent,false);
                mesh=new Mesh();mesh.MarkDynamic();
                root.AddComponent<MeshFilter>().sharedMesh=mesh;
                renderer=root.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=material;renderer.sortingOrder=order;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
                renderer.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
                renderer.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }
            public void Dispose(){if(mesh)UnityEngine.Object.Destroy(mesh);}
            public void Send()
            {
                if(points.Count==0){if(renderer.enabled)renderer.enabled=false;return;}
                renderer.enabled=true;
                mesh.Clear();mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetUVs(0,tex);mesh.SetTriangles(tris,0,true);
                points.Clear();tris.Clear();colors.Clear();tex.Clear();
            }
            Vector3 OnGround(Vector3 p)
            {
                p.y=terrain.Height(p.x,p.z)+.36f;
                return p;
            }
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color ca,Color cb,Color cc,Color cd,int icon=0,bool ground=false)
            {
                int k=points.Count;if(k>65000)return;
                if(ground && terrain!=null)
                {
                    a=OnGround(a);b=OnGround(b);c=OnGround(c);d=OnGround(d);
                }
                points.Add(a);points.Add(b);points.Add(c);points.Add(d);
                colors.Add(ca);colors.Add(cb);colors.Add(cc);colors.Add(cd);
                Rect r=uv[icon];tex.Add(new Vector2(r.xMin,r.yMin));tex.Add(new Vector2(r.xMax,r.yMin));
                tex.Add(new Vector2(r.xMax,r.yMax));tex.Add(new Vector2(r.xMin,r.yMax));
                tris.Add(k);tris.Add(k+1);tris.Add(k+2);tris.Add(k);tris.Add(k+2);tris.Add(k+3);
            }
            internal void Strip(Vector3 a,Vector3 b,Vector3 side,float u,float v,Color head,Color tail)
            {Quad(a-side*u,a+side*u,b+side*v,b-side*v,head,head,tail,tail);}
            internal void Band(Vector3 a,Vector3 b,Vector3 l,Vector3 r,Color ink)
            {Quad(a-l,a+l,b+r,b-r,ink,ink,ink,ink);}
            internal void Facet(Vector3 a,Vector3 b,Vector3 c,Color x,Color y,Color z)
            {Quad(a,b,c,a,x,y,z,x);}
            internal void Stamp(int icon,Vector3 p,Vector3 x,Vector3 y,Color c)
            {
                if(c.a<.006f)return;x*=.5f;y*=.5f;
                Quad(p-x-y,p+x-y,p+x+y,p-x+y,c,c,c,c,icon,x.y==0 && y.y==0);
            }
            internal void Span(Vector3 a,Vector3 b,float thin,float thick,Color l,Color r,bool ground=true)
            {
                var v=(b-a);float mag=Mathf.Sqrt(v.x*v.x+v.z*v.z);if(mag<.0001f)return;
                var p=new Vector3(v.z,0,-v.x)*(.5f/mag);
                // Subdivide long charge strips so the middle follows the slope too.
                int steps=ground && terrain!=null?Mathf.Clamp(Mathf.CeilToInt(mag/1.5f),1,48):1;
                var start=a;var width=p*thin;var color=l;
                for(int i=1;i<=steps;i++)
                {
                    float t=(float)i/steps;
                    var end=Vector3.Lerp(a,b,t);var next=p*Mathf.Lerp(thin,thick,t);
                    var tint=Color.Lerp(l,r,t);
                    Quad(start-width,end-next,end+next,start+width,color,tint,tint,color,ground:ground);
                    start=end;width=next;color=tint;
                }
            }
            internal void Edge(Vector3 p,Vector3 q,float width,Color tint)
            {
                Span(p,q,width,width,tint,tint);
            }
            internal void Diamond(Vector3 p,Vector3 x,Vector3 y,Color c)
            {Quad(p-x,p-y,p+x,p+y,c,c,c,c,ground:x.y==0 && y.y==0);}
            internal void Arc(Vector3 p,float r,float width,float angle,float span,Color tint,bool feather=false,bool taper=false)
            {
                if(tint.a<.004f||r<.01f)return;
                int n=Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(span)*Mathf.Sqrt(r)*7),3,132);
                float step=span/n,cs=Mathf.Cos(step),sn=Mathf.Sin(step);
                var v=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                float w=taper?0:width*.5f;
                for(int i=1;i<=n;i++)
                {
                    var b=new Vector3(v.x*cs-v.z*sn,0,v.x*sn+v.z*cs);
                    float u=taper?width*.5f*Mathf.Sin(Mathf.PI*i/n):width*.5f;
                    Quad(p+v*(r-w),p+b*(r-u),p+b*(r+u),p+v*(r+w),
                        feather?EdgeZero(tint):tint,feather?EdgeZero(tint):tint,tint,tint,ground:true);
                    v=b;w=u;
                }
            }
        }

        static Color EdgeZero(Color c){c.a=0;return c;}
        static Color NScale(Color c,float a){c.a*=Mathf.Clamp01(a);return c;}
        static Vector3 RadialN(float r)=>new Vector3(Mathf.Cos(r),0,Mathf.Sin(r));
        static Vector3 PerpN(Vector3 d)=>new Vector3(d.z,0,-d.x);
        const float PiN=Mathf.PI*2;
        static readonly Color RedN=new Color32(251,62,14,255),InkN=new Color32(44,16,15,255),
            HotN=new Color32(255,136,28,255),PaleN=new Color32(255,239,175,255),
            ColdN=new Color32(100,221,255,255),IronN=new Color32(23,45,53,255);
        static Texture2D northAtlas;
        static Rect[] emblems;
        static void NorthAtlas()
        {
            if(northAtlas!=null)return;
            // Samples use untouched alpha from the supplied lance, insignia, rifts,
            // edge light, fire and impact masks. Source images remain unmodified.
            var pics=new Texture2D[22];
            for(int i=0;i<pics.Length;i++){
                if(i==18)continue;
                if(i==0||i==6){pics[i]=Texture2D.whiteTexture;continue;}
                var mask=new Texture2D(2,2,TextureFormat.RGBA32,false);
                if(!ImageConversion.LoadImage(mask,NorthAssets.ReadAsset(i==5?"North/fx18.png":$"North/fx{i:00}.png")))
                    throw new System.IO.IOException("North mask "+i);
                pics[i]=mask;
            }
            var bloom=pics[18]=new Texture2D(64,64,TextureFormat.RGBA32,false);
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {
                float a=(x-31.5f)/32,b=(y-31.5f)/32,g=Mathf.Max(0,1-Mathf.Sqrt(a*a+b*b));
                bloom.SetPixel(x,y,new Color(1,1,1,g*g));
            }
            bloom.Apply();
            var atlas=northAtlas=new Texture2D(2,2,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            emblems=atlas.PackTextures(pics,10,2048,true);
            Rect white=emblems[0];emblems[0]=new Rect(white.center.x,white.center.y,0,0);
            foreach(var p in pics)if(p!=Texture2D.whiteTexture)UnityEngine.Object.Destroy(p);
        }
        internal static void WarmNorthEffects()=>NorthAtlas();
        internal JArray NorthSkills { private get; set; }
        JToken NorthSkill(int slot)=>NorthSkills?.Count>slot?NorthSkills[slot]:null;
        JToken NorthSpear=>NorthSkill(2)?["spear"];
        JToken NorthOrder=>NorthSkill(2)?["order"];

        // Match dashPath: sample the full corridor, measuring a blocked
        // stretch through its first clear sample. Never snap to the side.
        Vector2 NorthDashLanding(Vector2 origin,Vector2 end,float maxWallThickness)
        {
            const float step=.2f;
            float length=end.magnitude;
            if(length<=0)return Vector2.zero;
            var dir=end/length;
            float blockedAt=-1,last=0;
            int clearSamples=0,steps=Mathf.CeilToInt(length/step-.00001f);
            for(int i=1;i<=steps;i++)
            {
                float distance=Mathf.Min(i*step,length);
                var point=origin+dir*distance;
                if(Mathf.Abs(point.x)>halfX-.5f || Mathf.Abs(point.y)>halfZ-.5f)break;
                if(blockedAt>=0 && distance-blockedAt>maxWallThickness+.00001f)break;
                if(!SkillClear(point))
                {
                    if(blockedAt<0)blockedAt=distance;
                    continue;
                }
                blockedAt=-1;
                clearSamples++;
                last=distance;
            }
            return clearSamples>=2?dir*last:Vector2.zero;
        }
        NorthBatch under,above;
        Material northern;
        int northId;
        readonly List<CombatEvent> historyN=new List<CombatEvent>(64);
        void ReleaseNorthEffects()
        {
            under?.Dispose();above?.Dispose();if(northern)UnityEngine.Object.Destroy(northern);
            under=null;above=null;historyN.Clear();
        }
        void BeginNorthEffects()
        {
            NorthAtlas();
            northern=new Material(Shader.Find("Sprites/Default")){mainTexture=northAtlas,name="Northern front"};
            under=new NorthBatch(scene.transform,northern,emblems,3150,relief);
            above=new NorthBatch(scene.transform,northern,emblems,7300);
        }
        Vector3 NP(float x,float z)=>new Vector3(x,Height(x,z)+.38f,z);
        Vector3 NE(CombatEvent e)=>NP(e.x,e.z);
        Vector3 NF(Vector3 position,float height)=>position+viewAngle*Vector3.up*height;
        void NMark(Vector3 p,Vector3 d,float scale,float alpha,Color hue)
        {
            Vector3 x=PerpN(d);
            under.Diamond(p,x*.40f*scale,d*.82f*scale,NScale(InkN,alpha));
            under.Diamond(p,x*.30f*scale,d*.67f*scale,NScale(hue,alpha));
            under.Diamond(p,x*.11f*scale,d*.34f*scale,NScale(PaleN,alpha));
        }
        void NFlare(Vector3 p,float radius,float t,Color hue)
        {
            Vector3 right=viewAngle*Vector3.right,up=viewAngle*Vector3.up;
            above.Stamp(18,p,right*radius*2.2f,up*radius*1.48f,NScale(hue,.85f*t));
            var bright=NScale(PaleN,t);
            above.Diamond(p,right*radius*.72f,up*radius*.045f,bright);
            above.Diamond(p,right*radius*.065f,up*radius*.45f,bright);
            above.Stamp(18,p,right*radius*.62f,up*radius*.62f,NScale(Color.white,.97f*t));
        }
        void NSparks(Vector3 p,int key,float t,int count,float distance,Color color)
        {
            var up=viewAngle*Vector3.up;
            for(int i=0;i<count;i++)
            {
                float k=key+i*3.58f;
                var d=RadialN(k);
                float a=Mathf.Repeat(i*.618f+.15f,.97f),f=Mathf.Clamp01((t-a*.18f)*1.3f);
                var m=p+d*(distance*(.45f+.65f*a)*f*(1.9f-.9f*f))+up*(distance*(.18f+a*.65f)*4*f*(1-f));
                Vector3 dir=d*.71f+up*((.18f+a*1.2f)*(1.5f-3*f));
                above.Diamond(m,dir*(.18f+distance*.12f*(1-f)),PerpN(d)*(.04f+.085f*a),
                    NScale(i%4==0?PaleN:color,1-f*f));
            }
        }
        void MarchZone(Vector3 p,float left,float now)
        {
            var aura=NorthSkill(0);
            float age=((float?)aura?["duration"]??5)-left,f=Mathf.Clamp01(age*4),fade=Mathf.Clamp01(left*3.8f),spin=now*.126f;
            float r=((float?)aura?["radius"]??11)*(1-Mathf.Pow(1-f,3));
            if(r<=0)return;
            under.Arc(p,r-1.36f,2.73f,0,PiN,NScale(InkN,.27f*fade),true);
            under.Arc(p,r,.22f,0,PiN,NScale(InkN,.78f*fade));
            under.Arc(p,r,.10f,0,PiN,NScale(PaleN,fade));
            under.Arc(p,r-.34f,.056f,0,PiN,NScale(HotN,.92f*fade));
            for(int j=0;j<6;j++)
            {
                float a=j*PiN/6+spin;
                var d=RadialN(a);
                under.Arc(p,r-.67f,.16f,a+.12f,.81f,NScale(HotN,.95f*fade),false,true);
                NMark(p+d*(r-.20f),d,1.16f,fade,RedN);
                for(int k=1;k<8;k++)
                {
                    var tip=RadialN(a+k*PiN/48);
                    under.Edge(p+tip*(r-.93f),p+tip*(r-(k==4?1.49f:1.10f)),.07f,NScale(PaleN,.88f*fade));
                }
                var c=p+d*(r-1.8f+Mathf.Cos(now*4)*.29f);
                under.Stamp(7,c,d*1.34f,PerpN(d)*1.84f,NScale(PaleN,.88f*fade));
            }
            float pulse=age%1.25f/1.25f;
            under.Arc(p,r*(.32f+.65f*pulse),.5f,0,PiN,NScale(HotN,.4f*(1-pulse)*fade),true);
            var icon=p+RadialN(-Mathf.PI*.45f)*6.54f;
            under.Stamp(1,icon,Vector3.right*3.7f,Vector3.forward*3.7f,NScale(InkN,.54f*fade));
            under.Stamp(2,icon,Vector3.right*3.26f,Vector3.forward*3.26f,NScale(PaleN,.9f*fade));
        }
        void NBarrier(Vector3 p,float t,bool rage)
        {
            float k=Mathf.Clamp01(t*5),a=1-Mathf.Clamp01((2.5f-t)*4);
            float r=3.32f+(1-a)*.26f;
            Color c=rage?HotN:ColdN;
            under.Arc(p,r,.24f,0,PiN,NScale(IronN,.9f*k));
            under.Arc(p,r,.105f,0,PiN,NScale(c,k));
            for(int i=0;i<8;i++)
            {
                float angle=i*(PiN/8)+t*.64f;
                var d=RadialN(angle);
                Vector3 q=p+d*r,dx=PerpN(d);
                float fade=k*(d.z>0?.83f:.45f),h=1.55f+1.45f*a;
                var layer=d.z>0?under:above;
                layer.Stamp(4,q+viewAngle*Vector3.up*(h*.49f+.44f),dx*2.48f,viewAngle*Vector3.up*h,NScale(c,fade));
                layer.Diamond(q+viewAngle*Vector3.up*.48f,dx*.43f,viewAngle*Vector3.up*.24f,NScale(PaleN,.95f*fade));
            }
        }
        void NEpisode(CombatEvent e,float elapsed)
        {
            var p=NE(e);
            Vector3 d=new Vector3(e.dirX,0,e.dirZ);
            if(d.sqrMagnitude<.06f)d=Vector3.right;
            Vector3 x=PerpN(d),up=viewAngle*Vector3.up,right=viewAngle*Vector3.right;
            float t=elapsed;
            if(e.type=="attack")
            {
                // Start and contact are authoritative even when a hit kills the target.
                if(e.northSwing)NBasic(e,p,t);
                else if(actors.TryGetValue(e.from,out var a) && a.north!=null && t<.39f)
                    NStroke(a.root.transform.position,p,t,a.unit.PatriotState?.destroy==true,false,e.id);
                return;
            }
            switch(e.phase)
            {
                case "aura":
                case "order":
                case "guards":
                case "stack":
                case "refund":
                {
                    float f=Mathf.Clamp01(t/.72f);if(f>=1)break;
                    float radius=e.phase=="aura"?(float?)NorthSkill(0)?["radius"]??11:
                        e.phase=="guards"?(float?)NorthOrder?["effectRadius"]??6:3.8f;
                    float r=radius*(1-(1-f)*(1-f));
                    under.Arc(p,r,.82f*(1-f),0,PiN,NScale(HotN,1-f),true);
                    under.Arc(p,r,.076f,0,PiN,NScale(PaleN,1-f));
                    if(e.phase=="guards"||e.phase=="aura")NSparks(p,e.id,f,21,r+.2f,RedN);
                    else if(e.phase=="stack"||e.phase=="refund")NFlare(NF(p,5),4,1-f,HotN);
                    break;
                }
                case "rush":
                {
                    float frac=Mathf.Clamp01(t/Mathf.Max(.11f,e.n)),fade=Mathf.Clamp01(1-(t-e.n)*3.9f);
                    if(fade<=0)break;
                    var front=p+d*(e.radius*frac);var end=p+d*e.radius;
                    float width=(float?)NorthSkill(1)?["width"]??4.8f;
                    float edge=Mathf.Max(0,width*.5f-.03f);
                    under.Span(p,end,width,width,NScale(IronN,.03f*fade),NScale(IronN,.31f*fade));
                    for(int k=-1;k<2;k+=2){
                        under.Span(p+x*k*edge,end+x*k*edge,.054f,.23f,NScale(PaleN,.2f),NScale(HotN,fade));
                        for(int j=0;j<4;j++){
                            float yy=.6f+.81f*j;float offset=k*(1.42f+.31f*j);
                            var back=p-d*j*.55f+x*offset;
                            under.Span(NF(back,yy),NF(front+x*offset,yy),.04f,.35f-.044f*j,
                                EdgeZero(HotN),NScale(j%2==0?HotN:PaleN,fade),ground:false);
                        }
                    }
                    above.Stamp(7,NF(front+d*3.1f,1.7f),-d*2.8f,x*5.3f,NScale(PaleN,fade));
                    under.Arc(front,3.35f,.4f,Mathf.Atan2(d.z,d.x)-1.22f,2.44f,NScale(RedN,fade),false,true);
                    break;
                }
                case "offense":case "defense":case "cancel":
                {
                    if(t>=.64f)break;float f=t/.64f;
                    Color edge=e.phase=="defense"?ColdN:HotN;
                    float r=2.55f+f*3.23f;
                    under.Arc(p,r,.78f*(1-f),0,PiN,NScale(edge,1-f),true);
                    under.Arc(p,r,.108f,0,PiN,NScale(PaleN,1-f));
                    NSparks(p,e.id,f,14,5,edge);
                    break;
                }
                case "thrust":
                {
                    var thrust=NorthSkill(0)?["thrust"];
                    float windup=(float?)thrust?["windup"]??.15f;
                    if(t>windup+.4f)break;
                    // The event carries cast range. Highlight only the segment
                    // that can stun, starting at the configured tip threshold.
                    float reach=e.radius>0?e.radius:(float?)thrust?["range"]??15;
                    float width=(float?)thrust?["width"]??4.2f,half=width*.5f;
                    float inner=Mathf.Max(0,half-.08f);
                    float tipStart=Mathf.Clamp((float?)thrust?["tipDistance"]??10,0,reach);
                    float f=1-Mathf.SmoothStep(0,1,(t-windup)/.40f);
                    Vector3 far=p+d*reach;
                    under.Span(p,far,width,width,NScale(CCoal,f*.11f),NScale(CWine,f*.46f));
                    if(tipStart<reach)
                    {
                        float band=Mathf.Max(0,width-.01f);
                        under.Span(p+d*tipStart,far,band,band,NScale(CRed,f*.05f),NScale(CRed,f*.36f));
                        for(int k=0;k<3;k++)NMark(p+d*Mathf.Lerp(tipStart,reach,.354f*k),d,.71f,f,CRed);
                    }
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        var edge=x*sign;
                        under.Edge(p+edge*half,far+edge*half,.14f,NScale(CBlood,f));
                        under.Edge(p+edge*inner,far+edge*inner,.071f,NScale(CScar,f));
                        under.Span(far+edge*half,far-edge*.03f,.13f,.07f,NScale(CRed,f),NScale(CLight,f));
                    }
                    float drive=windup>0?Mathf.InverseLerp(.293333f*windup,windup,t):1;
                    float travel=Mathf.Lerp(Mathf.Min(2.1f,reach),reach,drive);
                    Vector3 tip=NF(p+d*travel,2.38f);
                    NScreen(d,out var axis,out var side);
                    if(drive<=0){NRedStar(tip,axis,side,1.48f,f*.72f);break;}
                    float tail=Mathf.Clamp01((t-windup-.01f)/.37f);
                    Vector3 start=NF(p+d*Mathf.Lerp(2.1f,travel,tail*tail),2.38f);
                    Vector3 ribbon=tip-start;
                    above.Stamp(18,start+ribbon*.55f,x*(3.55f*f),ribbon*1.08f,NScale(CWine,.91f*f));
                    above.Strip(start,tip,side,1.02f*f,.11f,NScale(CBlood,.14f*f),NScale(CRed,f));
                    above.Strip(start,tip,side,.37f*f,.07f,NScale(CRed,.62f*f),NScale(CLight,f));
                    above.Strip(start+.15f*ribbon,tip,side,.073f,.021f,NScale(CLight,.11f*f),NScale(CIce,f));
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        var crest=side*(sign*drive*f);
                        above.Strip(start+.1f*ribbon+crest*.92f,tip-.19f*ribbon+crest*.26f,side,.017f,.106f,NScale(CWine,0),NScale(CScar,.95f*f));
                        above.Facet(tip,tip-.26f*ribbon+crest*.91f,tip-.18f*ribbon+crest*.06f,NScale(CLight,f),NScale(CRed,.49f*f),NScale(CBlood,.8f*f));
                    }
                    above.Stamp(16,start+ribbon*.52f,x*7.6f,ribbon,NScale(CRed,.87f*f));
                    above.Stamp(17,start+ribbon*.55f,x*6.3f,ribbon*.9f,NScale(CScar,.95f*f));
                    NRedStar(tip,axis,side,2.23f,f);
                    break;
                }
                case "throw":
                    NJavelin(p,d,e.radius,t,e.n);break;
                case "pierce":
                    if(e.n<0){
                        if(t<.24f) {
                            var hit=NF(p,1.42f);
                            above.Stamp(18,hit,right*3.3f,up*2.59f,NScale(CScar,1-t/.24f));
                            above.Diamond(hit,d*1.7f,x*.14f,NScale(CLight,1-t/.24f));
                        }
                    }else NPierce(p,d,t,e.id);
                    break;
                case "guerrilla":break; // consumed by the matching basic swing, no second flash
                case "point":case "haft":case "crash":case "bash":
                {
                    bool large=e.phase=="point",small=e.phase=="bash";
                    float life=large?.64f:small?.24f:.4f,scale=large?7.1f:small?2.9f:4.95f;
                    if(t>=life)break;float f=t/life;
                    Vector3 m=NF(p,small?1.7f:2.18f);
                    float a=1-f*f;
                    if(large || e.phase=="haft")
                    {
                        NScreen(d,out var shaft,out var across);
                        float kick=1-Mathf.Clamp01(t/(large?.29f:.17f));
                        above.Stamp(15,m,across*scale,shaft*scale,NScale(CWine,.81f*a));
                        above.Stamp(13,m,across*(scale*.80f),shaft*scale,NScale(CScar,a));
                        if(large)
                        {
                            under.Stamp(9,p,x*7.2f,d*7.9f,NScale(CBlood,.77f*a));
                            under.Stamp(10,p,x*6.8f,d*7.5f,NScale(CRed,a));
                            under.Arc(p,1.2f+f*3.4f,.13f,0,PiN,NScale(CScar,a));
                        }
                        NRedStar(m,shaft,across,large?3.5f:1.68f,kick);
                        NSparks(m,e.id,f,large?13:5,scale*.65f,CScar);
                        break;
                    }
                    above.Stamp(15,m,right*scale,up*scale,NScale(HotN,.82f*a));
                    above.Stamp(13,m,right*(scale*.82f),up*(scale*1.08f),NScale(Color.white,a));
                    NFlare(m,scale*.83f,Mathf.Max(0,1-f*2),RedN);
                    NSparks(m,e.id,f,small?4:10,scale*.77f,HotN);break;
                }
            }
        }
        void DrawNorthEffects(float now)
        {
            if(current?.units==null)return;
            if(under==null)BeginNorthEffects();
            if(current.events!=null)foreach(var e in current.events){
                if(e.id<=northId)continue;
                northId=e.id;
                if(e.type=="north" || (e.type=="attack"&&!e.silent&&(e.northSwing||(!string.IsNullOrEmpty(e.from)&&actors.TryGetValue(e.from,out var src)&&src.unit?.PatriotState!=null))))
                    historyN.Add(e);
            }
            foreach(var a in actors.Values)
            {
                Unit u=a.unit;
                if(u==null||!u.alive||!a.root.activeSelf)continue;
                if(!u.northGuard && u.northFracture<=0 && u.PatriotState==null)continue;
                var p=a.root.transform.position;p.y+=.36f;
                var s=u.PatriotState;
                if(u.northFracture>0){
                    for(int j=0;j<2;j++)under.Arc(p,1.58f,.16f,j*Mathf.PI+now*1.32f,1.95f,RedN,false,true);
                    under.Stamp(1,p,Vector3.right*2.8f,Vector3.forward*2.8f,NScale(InkN,.74f));
                }
                if(u.northGuard){
                    float alpha=Mathf.Clamp01((u.guardEnd-now)*2);
                    under.Arc(p,1.72f,.176f,0,PiN,NScale(IronN,.9f*alpha));
                    under.Arc(p,1.73f,.072f,0,PiN,NScale(PaleN,alpha));
                    float entrance=((float?)NorthOrder?["duration"]??10)-.6f;
                    if(u.guardEnd-now>entrance){
                        float t=(u.guardEnd-now-entrance)/.6f;
                        above.Stamp(12,NF(p,3),viewAngle*Vector3.right*5,viewAngle*Vector3.up*7,NScale(PaleN,t));
                        // Uploaded shield-leader buff sigil rises briefly over each summoned guard.
                        above.Stamp(5,NF(p,3.5f+(1-t)*1.45f),viewAngle*Vector3.right*3.2f,viewAngle*Vector3.up*3.2f,NScale(PaleN,Mathf.Sin(t*Mathf.PI)));
                    }
                }
                if(s==null)continue;
                float power=s.channel=="throw"?s.Power(now,NorthSpear):0;
                if(s.destroy)DestructionMantle(p,now,power);
                if(a.north!=null&&a.north.swingLight>0)NPrime(a.north.weaponPoint,a.north.swingLight,s.destroy,s.charges>0);
                if(s.aura>now)MarchZone(p,s.aura-now,now);
                if(s.plate>0)NBarrier(p,s.plateEnd-now,s.destroy);
                if(s.channel=="throw")NSight(p,new Vector3(s.dx,0,s.dz),power,u.team=="E",a.north);
                if(s.channel=="order"){
                    var order=NorthOrder;
                    float windup=(float?)order?["windup"]??.6f;
                    float f=windup>0?Mathf.Clamp01((now-s.begin)/windup):1;
                    float radius=(float?)order?["formationRadius"]??5.35f;
                    int count=(int?)order?["guardCount"]??4;
                    under.Arc(p,radius,.24f,0,PiN,NScale(InkN,.87f));
                    under.Arc(p,radius,.13f,0,PiN*f,PaleN);
                    for(int i=0;i<count;i++)
                    {
                        var d=RadialN((u.team=="A"?.25f:1.25f)*Mathf.PI+PiN*i/count);
                        NMark(p+d*radius,d,1.52f,1,HotN);
                    }
                }
                if(s.charges>0)
                {
                    for(int i=0;i<s.charges;i++){
                        float r=-Mathf.PI*.5f+(i-(s.charges-1)*.5f)*.35f;
                        var d=RadialN(r);
                        NMark(p+d*(2.42f+Mathf.Sin(now*4)*.12f),d,.62f,.96f,HotN);
                    }
                }
            }
            for(int i=historyN.Count-1;i>=0;i--){
                var e=historyN[i];float age=now-e.time;
                float lifetime=e.type=="attack"?.46f:.98f;
                if(e.phase=="throw")lifetime=Mathf.Max(1.22f,e.radius/NorthSpearSpeed+.4f);
                if(e.phase=="thrust")lifetime=Mathf.Max(lifetime,((float?)NorthSkill(0)?["thrust"]?["windup"]??.15f)+.4f);
                if(age>lifetime){historyN.RemoveAt(i);continue;}
                if(age>=-.001f)NEpisode(e,Mathf.Max(0,age));
            }
            under.Send();above.Send();
        }
    }
}
