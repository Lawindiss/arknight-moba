#if UNITY_STANDALONE_WIN || UNITY_ANDROID
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    // Item identity is already present in the authoritative event. It selects cosmetic variants only.
    public partial class CombatEvent { public string item; }

#if !UNITY_EDITOR
    internal sealed partial class SkillPresentation
    {
        // Live combat presentation. Only accepted equipment events may spawn an effect.
        // Colours and lifetimes are taken from installEquipmentFeedback212.
        enum Mark117 { None, Heal, Lift, Haste, Crystal, Shield, Slash, Shock, Cleanse, Bolt, Bond, Target, Field, Ward }
        readonly struct Dye117
        {
            internal readonly Mark117 shape;
            internal readonly int tone;
            internal readonly float life, radius;
            internal Dye117(Mark117 s,int i,float sec,float r){shape=s;tone=i;life=sec;radius=r;}
        }
        static Dye117 GearDye117(string name)
        {
            switch(name)
            {
                case "potion":return new Dye117(Mark117.Heal,0,0.68f,3.2f);
                case "refill":return new Dye117(Mark117.Heal,0,0.68f,3.2f);
                case "ironElixir":return new Dye117(Mark117.Shield,1,0.7f,3.2f);
                case "artsElixir":return new Dye117(Mark117.Lift,2,0.6f,3.4f);
                case "wrathElixir":return new Dye117(Mark117.Lift,3,0.58f,3.4f);
                case "actualize":return new Dye117(Mark117.Lift,4,0.67f,3.8f);
                case "rally":return new Dye117(Mark117.Haste,5,0.51f,3.5f);
                case "ghostblade":return new Dye117(Mark117.Haste,5,0.51f,3.5f);
                case "stasis":return new Dye117(Mark117.Crystal,6,2.5f,3.4f);
                case "ravenous":return new Dye117(Mark117.Slash,7,0.41f,7f);
                case "tiamat":return new Dye117(Mark117.Slash,7,0.41f,7f);
                case "profane":return new Dye117(Mark117.Slash,8,0.43f,7f);
                case "stride":return new Dye117(Mark117.Slash,9,0.42f,7f);
                case "titanic":return new Dye117(Mark117.Lift,10,0.58f,3.4f);
                case "randuin":return new Dye117(Mark117.Shock,11,0.56f,12f);
                case "locket":return new Dye117(Mark117.Shield,12,0.67f,5f);
                case "cleanse":return new Dye117(Mark117.Cleanse,13,0.61f,3.1f);
                case "mikael":return new Dye117(Mark117.Cleanse,14,0.61f,3.1f);
                case "gunblade":return new Dye117(Mark117.Bolt,15,0.32f,2.2f);
                case "rocket":return new Dye117(Mark117.Haste,16,0.42f,3.4f);
                case "vow":return new Dye117(Mark117.Bond,17,0.62f,2.9f);
                case "redemption":return new Dye117(Mark117.Target,18,2.5f,8f);
                case "healArea":return new Dye117(Mark117.Field,19,0.7f,8f);
                case "supportWard":return new Dye117(Mark117.Ward,20,0.58f,2.5f);
                default:return default;
            }
        }
        struct Cue117
        {
            internal CombatEvent ev;
            internal Dye117 style;
            internal Unit source, actor;
            internal float ox,oz;
        }
        const int GearLimit117=28;
        readonly List<Cue117> live117=new List<Cue117>(GearLimit117);
        // A rolling history covers repeated snapshot windows, not just active lifetimes.
        readonly HashSet<int> seen117=new HashSet<int>(513);
        readonly Queue<int> order117=new Queue<int>(513);
        string seat117;
        internal Func<float,float,WorldEffect[],bool> ItemGroundVisible119;
        static bool Good117(float x,float z)=> Mathf.Abs(x)<512 && Mathf.Abs(z)<512;

        bool Track117(ref Cue117 row,bool first)
        {
            var e=row.ev;
            var from=string.IsNullOrEmpty(e.from)?null:Visible(e.from);
            var style=row.style.shape;
            bool field=style==Mark117.Target || style==Mark117.Field;
            if(from==null || from.kind!="hero" || !Good117(from.x,from.z) ||
               (first && !field && !from.alive))return false;
            row.source=from;
            if(field || style==Mark117.Ward)
            {
                row.actor=null;
                if(!Good117(e.x,e.z)) return false;
                if(field && from.id==seat117)return true;
                if(TerrainVisible!=null)return snapshot.vision!=null && TerrainVisible(e.x,e.z,snapshot.vision);
                foreach(var v in snapshot.vision??Array.Empty<WorldEffect>())
                {
                    if(v==null || !(v.r>=0 && v.r<1024))continue;
                    float dx=e.x-v.x,dz=e.z-v.z;
                    if(dx*dx+dz*dz<=v.r*v.r)
                        return from.team==team || (ItemGroundVisible119?.Invoke(e.x,e.z,snapshot.vision)??false);
                }
                return false;
            }
            if(style==Mark117.Bond || style==Mark117.Bolt || e.kind=="mikael")
            {
                var u=string.IsNullOrEmpty(e.to)?null:Visible(e.to);
                if(u==null || u.kind!="hero" || !Good117(u.x,u.z) ||
                   (style==Mark117.Bolt?u.team==from.team:u.team!=from.team))return false;
                row.actor=u;
            }
            else row.actor=from;
            return true;
        }
        void Receive117(bool local,Snapshot prev)
        {
            if(!local || string.IsNullOrEmpty(viewer))
            {
                if(seat117!=null)Clear117();
                return;
            }
            if(seat117!=viewer){Clear117();seat117=viewer;}
            for(int i=live117.Count-1;i>=0;i--)
            {
                var row=live117[i];
                if(snapshot.time-row.ev.time>=row.style.life || !Track117(ref row,false))live117.RemoveAt(i);
                else live117[i]=row;
            }
            foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
            {
                if(e==null || !e.equip212 || e.type!="equipment160" || e.id<=0 || e.time-snapshot.time>=.1f || !seen117.Add(e.id))continue;
                order117.Enqueue(e.id);
                if(order117.Count>512)seen117.Remove(order117.Dequeue());
                var ink=GearDye117(e.kind);
                float age=snapshot.time-e.time;
                if(ink.shape==Mark117.None || !(age>-.1f && age<.85f && age<ink.life))continue;
                var row=new Cue117{ev=e,style=ink};
                if(!Track117(ref row,true))continue;
                row.ox=row.source.x;row.oz=row.source.z;
                if(e.kind=="rocket" && prev?.units!=null && snapshot.time-prev.time<=.2f)
                {
                    foreach(var p in prev.units)
                        if(p?.id==e.from && Good117(p.x,p.z))
                        {
                            float dx=row.ox-p.x,dz=row.oz-p.z;
                            if(dx*dx+dz*dz<=36){row.ox=p.x;row.oz=p.z;}
                            break;
                        }
                }
                if(live117.Count>=GearLimit117)live117.RemoveAt(0);
                live117.Add(row);
            }
        }

        void Clear117()
        {
            live117.Clear();seen117.Clear();order117.Clear();seat117=null;
        }
        void Dispose117()
        {
            Clear117();
            bottom117?.Dispose();top117?.Dispose();
            bottom117=top117=null;
            if(ramp117)Battlefield.DestroyOwned(ramp117);
            ramp117=null;
        }

        // A shared colour ramp and two batched meshes keep rim and glyph in their correct
        // depth layers. Their UVs describe ink, bright edge, outer bloom and a dim underlay.
        static readonly uint[] Swatches117={0x87f2bdu,0xe5bc76u,0xc2adffu,0xf7b768u,0xa8b6ffu,0xa3e7efu,0xffd479u,0xfac08au,0xdd9df3u,0xffa174u,0xf5a36eu,0xa9dbeau,0xedd69bu,0xb9f1eeu,0x8cebc0u,0xffbb75u,0xffac70u,0x9ad8ffu,0x94debdu,0xacf3c5u,0x6de3ddu};
        const int Span117=96, Rows117=16, Fades117=12;
        Texture2D ramp117;
        Ribbon117 bottom117,top117;
        void Warm117()
        {
            if(ramp117!=null)return;
            int h=Swatches117.Length*Rows117;
            ramp117=new Texture2D(Span117,h*Fades117,TextureFormat.RGBA32,false,false)
            {
                name="Active equipment / edge profiles",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
            };
            var pixels=new Color32[Span117*h*Fades117];
            for(int n=0;n<Swatches117.Length;n++)
            {
                uint v=Swatches117[n];
                Color baseInk=new Color32((byte)(v>>16),(byte)(v>>8),(byte)v,255);
                Color.RGBToHSV(baseInk,out float hue,out float sat,out float lum);
                Color shade=Color.HSVToRGB(hue,.92f,.23f);
                Color edge=Color.HSVToRGB(hue,Mathf.Clamp(sat*1.56f,.66f,1f),1);
                Color core=Color.Lerp(baseInk,Color.white,.76f);
                Color ember=Color.HSVToRGB(Mathf.Repeat(hue+(hue>.40f&&hue<.62f?.058f:-.044f),1f),.94f,.75f);
                Color shine=Color.Lerp(baseInk,Color.white,.58f);
                for(int x=0;x<Span117;x++)
                {
                    float d=Mathf.Abs((x+.5f)/Span117*2-1);
                    float light=(1f-d)*(1f-d);
                    float u=(x+.5f)/Span117;
                    Color ink=Color.Lerp(edge,shade,Mathf.SmoothStep(0,1,Mathf.Clamp01((.59f-d)*12f)));
                    ink=Color.Lerp(ink,edge,Mathf.Clamp01((.32f-d)*12));
                    ink=Color.Lerp(ink,core,Mathf.Clamp01((.17f-d)*9));
                    float a=Mathf.Clamp01((.52f-d)*11)*.93f+.58f*light;
                    for(int j=0;j<Rows117;j++)
                    {
                        Color c=ink;float alpha=a;
                        switch(j)
                        {
                            case 1: c=Color.Lerp(edge,core,light);alpha=light*.79f;break;
                            case 2: c=Color.Lerp(edge,core,(1-d)*.86f);alpha=Mathf.Clamp01((1-d)*6);break;
                            case 3: c=shade;alpha=Mathf.Clamp01((1-d)*6)*.93f;break;
                            case 4: c=Color.Lerp(edge,baseInk,x/(float)Span117);alpha=.93f;break;
                            case 5: c=core;alpha=1;break;
                            case 6: c=Color.Lerp(shade,edge,.55f);alpha=.98f;break;
                            case 7: c=edge;alpha=1f-d;break;
                            case 8: c=Color.Lerp(shade,edge,.47f);alpha=.228f*Mathf.Pow(u,1.61f)*Mathf.Clamp01((1-u)*7.65f);break;
                            case 9: c=Color.Lerp(baseInk,edge,.35f);alpha=.86f*Mathf.Pow(u,2.2f);break;
                            // 10-15: halo, tinted glass, bevel, cast shadow, hot filament, blade.
                            case 10:c=Color.Lerp(edge,shine,light);alpha=light*light*.54f;break;
                            case 11:c=Color.Lerp(ember,shine,u*u);alpha=.17f+.36f*u;break;
                            case 12:c=Color.Lerp(Color.Lerp(shade,ember,.52f),baseInk,Mathf.SmoothStep(0,1,u));
                                c=Color.Lerp(c,core,Mathf.Clamp01((u-.72f)*4));alpha=.92f;break;
                            case 13:c=Color.Lerp(shade,new Color(.016f,.025f,.07f),.49f);alpha=(1-d*d)*.48f;break;
                            case 14:c=Color.Lerp(edge,core,Mathf.Clamp01(light*2.73f));alpha=Mathf.Clamp01((1-d)*3.4f)*.99f;break;
                            case 15:c=Color.Lerp(ember,edge,Mathf.Clamp01(u*2.6f));c=Color.Lerp(c,baseInk,u*u);
                                c=Color.Lerp(c,Color.white,Mathf.Clamp01((u-.76f)*5.8f));
                                alpha=Mathf.Clamp01((u-.04f)*1.73f);break;
                        }
                        // The coverage profile is identical across hues. Quantise RGB once,
                        // then copy exact 8-bit coverage from the corresponding first swatch.
                        int ix=j*Span117+x, pitch=h*Span117, offset=n*Rows117*Span117;
                        if(n==0)
                        {
                            for(int f=0;f<Fades117;f++)
                            {
                                c.a=Mathf.Clamp01(alpha)*(f+1)/Fades117;
                                pixels[ix+pitch*f]=c;
                            }
                        }
                        else
                        {
                            Color32 tone=c;
                            for(int f=0;f<Fades117;f++)
                            {
                                int k=ix+pitch*f;
                                tone.a=pixels[k].a;
                                pixels[offset+k]=tone;
                            }
                        }
                    }
                }
            }
            ramp117.SetPixels32(pixels);ramp117.Apply(false,true);
            bottom117=new Ribbon117();top117=new Ribbon117();
        }
        sealed class Ribbon117
        {
            const int Limit=62000;
            readonly Mesh mesh;
            readonly List<Vector3> v=new List<Vector3>(2048);
            readonly List<Vector2> uv=new List<Vector2>(2048);
            readonly List<int> tris=new List<int>(4608);
            internal int tone;
            internal Ribbon117()
            {
                mesh=new Mesh{name="Equipment stroke batch"};
                mesh.MarkDynamic();
            }
            internal void Begin(){v.Clear();uv.Clear();tris.Clear();}
            internal void Dispose(){Battlefield.DestroyOwned(mesh);}
            internal void Present(BattleEffectPool pool,Texture2D ramp,int order)
            {
                if(tris.Count==0)return;
                mesh.Clear();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0,true);
                pool.Draw(Vector3.zero,Quaternion.identity,Vector2.one,new Vector4(21,0,0,0),Color.white,ramp,mesh,order);
            }
            float Y(int row)=> (tone*Rows117+row+.5f)/(Rows117*Swatches117.Length*Fades117);
            internal void Line(Vector3 a,Vector3 b,Vector3 side,float start,float end,int type=0)
            {
                int n=v.Count;
                if(n>=Limit || start+end<.001f)return;
                var m=side*start;var k=side*end;
                v.Add(a-m);v.Add(a+m);v.Add(b-k);v.Add(b+k);
                float y=Y(type);
                uv.Add(new Vector2(0,y));uv.Add(new Vector2(1,y));uv.Add(new Vector2(0,y));uv.Add(new Vector2(1,y));
                tris.Add(n);tris.Add(n+1);tris.Add(n+2);tris.Add(n+1);tris.Add(n+3);tris.Add(n+2);
            }
            internal void Tri(Vector3 a,Vector3 b,Vector3 c,int type=4)
            {
                int n=v.Count;if(n>=Limit)return;
                v.Add(a);v.Add(b);v.Add(c);float y=Y(type);
                uv.Add(new Vector2(.04f,y));uv.Add(new Vector2(.96f,y));uv.Add(new Vector2(.55f,y));
                tris.Add(n);tris.Add(n+1);tris.Add(n+2);
            }
                        // Variable-width taper with a UV gradient across each asymmetric ribbon.
            // A deterministic split rim produces sparks without separate particle objects.
            internal void Blade(Vector3 p,Vector3 right,Vector3 up,float reach,float start,float sweep,
                float weight,float bend,float drift,int pen,float tooth=0,float seed=0)
            {
                int count=Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(sweep)*(5.6f+reach*1.24f)),5,56);
                if(v.Count+count*2+2>=Limit || weight<.003f || reach<=0 || Mathf.Abs(sweep)<.008f)return;
                float y=Y(pen);
                for(int k=0;k<=count;k++)
                {
                    float f=(float)k/count,a=start+sweep*f;
                    float wave=Mathf.Sin(f*3.14159265f),env=wave*(.42f+1.35f*f);
                    var dir=right*Mathf.Cos(a)+up*Mathf.Sin(a);
                    float end=reach-bend*(1f-f)*(1f-f)+drift*wave;
                    float rough=tooth>0 ? tooth*(.45f*Mathf.Sin(k*4.112f+seed)+.33f*Mathf.Sin(k*1.61f+seed)+.21f) : 0;
                    float outer=end+env*.10f*weight;
                    float inner=Mathf.Max(outer*.31f,end-(1f+rough)*weight*env);
                    int n=v.Count;
                    v.Add(p+dir*inner);v.Add(p+dir*outer);
                    uv.Add(new Vector2(.007f,y));uv.Add(new Vector2(.993f,y));
                    if(k==0)continue;
                    tris.Add(n-2);tris.Add(n-1);tris.Add(n);tris.Add(n-1);tris.Add(n+1);tris.Add(n);
                }
            }
            internal void Facet(Vector3 a,Vector3 b,Vector3 c,int pen,float ua,float ub,float uc)
            {
                int n=v.Count;if(n+3>=Limit)return;
                float y=Y(pen);
                v.Add(a);v.Add(b);v.Add(c);uv.Add(new Vector2(ua,y));uv.Add(new Vector2(ub,y));uv.Add(new Vector2(uc,y));
                tris.Add(n);tris.Add(n+1);tris.Add(n+2);
            }
            internal void Glow(Vector3 center,Vector3 a,Vector3 b,int pen=10)
            {
                if(v.Count+26>=Limit)return;
                int n=v.Count;
                float y=Y(pen);
                v.Add(center);uv.Add(new Vector2(.5f,y));
                for(int k=0;k<=12;k++)
                {
                    float rad=k*.5235988f;
                    v.Add(center+a*Mathf.Cos(rad)+b*Mathf.Sin(rad));
                    uv.Add(new Vector2(.998f,y));
                    if(k>0){tris.Add(n);tris.Add(n+k);tris.Add(n+k+1);}
                }
            }
            // The central soft surface shades towards the observer without hard rectangular caps.
            internal void Lens(Vector3 c,Vector3 a,Vector3 b,int pen=11)
            {
                if(v.Count+28>=Limit)return;
                int n=v.Count;float y=Y(pen);
                v.Add(c);uv.Add(new Vector2(.02f,y));
                for(int j=0;j<=18;j++)
                {
                    float t=j*.349066f;
                    v.Add(c+a*Mathf.Cos(t)+b*Mathf.Sin(t));uv.Add(new Vector2(.987f,y));
                    if(j!=0){tris.Add(n);tris.Add(n+j);tris.Add(n+j+1);}
                }
            }
            internal void Ring(Vector3 p,Vector3 x,Vector3 z,float r,float a,float span,float width,
                int type=0,float taper=0,float curve=0)
            {
                int steps=Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(span)*Mathf.Max(6,Mathf.Sqrt(r)*5)),2,108);
                if(v.Count+steps*2+2>=Limit || width<.002f || r<=0)return;
                float y=Y(type);
                for(int j=0;j<=steps;j++)
                {
                    float u=(float)j/steps;
                    float phase=a+span*u;
                    var normal=x*Mathf.Cos(phase)+z*Mathf.Sin(phase);
                    float w=width*(1-taper+taper*Mathf.Sin(u*Mathf.PI*.84f));
                    float rad=r+curve*u;
                    int n=v.Count;v.Add(p+normal*(rad-w));v.Add(p+normal*(rad+w));
                    uv.Add(new Vector2(0,y));uv.Add(new Vector2(1,y));
                    if(j==0)continue;
                    tris.Add(n-2);tris.Add(n-1);tris.Add(n);tris.Add(n-1);tris.Add(n+1);tris.Add(n);
                }
            }
        }


        const float Turn117=Mathf.PI*2;
        static Vector3 Rad117(float a)=>new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
        void Draw117(float now)
        {
            if(live117.Count==0)return;
            Warm117();
            bottom117.Begin();top117.Begin();
            float px=Mathf.Clamp(2*camera.orthographicSize/Mathf.Max(1,camera.pixelHeight),.03f,.19f);
            Vector3 right=camera.transform.right,up=camera.transform.up;
            for(int i=live117.Count-1;i>=0;i--)
            {
                Cue117 row=live117[i];var e=row.ev;var style=row.style;
                float t=(now-e.time)/style.life;
                // A render extrapolation is not an authoritative reason to retire an effect.
                if(t>=1)continue;
                t=Mathf.Max(t,0);
                float x=row.actor?.x??e.x,z=row.actor?.z??e.z;
                var at=Ground(new Vector2(x,z));
                float r=style.radius;
                bool link=style.shape==Mark117.Bond || style.shape==Mark117.Bolt;
                bool longLife=style.shape==Mark117.Crystal || style.shape==Mark117.Target;
                float span=e.kind=="locket"?14f:e.kind=="rally"?16f:r;
                if(!OnScreen(at,link?22:Mathf.Max(6f,span)))continue;
                float fade=style.shape==Mark117.Target ? 1 : Mathf.Clamp01((1-t)*(longLife?10f:2.55f));
                int band=Mathf.Clamp(Mathf.RoundToInt(fade*Fades117)-1,0,Fades117-1);
                bottom117.tone=top117.tone=style.tone+band*Swatches117.Length;
                float w=Mathf.Max(.215f,px*3.56f);
                float u=1-(1-t)*(1-t);
                float hit=Mathf.Sin(Mathf.PI*u);
                float flare=1-Mathf.Min(1,t*2.5f);
                var floor=bottom117;var high=top117;
                // Geometric strokes are feathered in the texture. Area contours remain clamped to the rule radius.
                void Ring(float ra,float a,float extent,float width,int pen=0,float taper=0,float curve=0)
                    =>floor.Ring(at,Vector3.right,Vector3.forward,ra,a,extent,width,pen,taper,curve);
                void Segment(Vector3 a,Vector3 b,float width,int pen=0,float taper=1)
                {
                    var d=b-a;d.y=0;
                    if(d.sqrMagnitude<.00001f)return;
                    var n=new Vector3(d.z,0,-d.x).normalized;
                    floor.Line(a,b,n,width,width*taper,pen);
                }
                void Dash(Vector3 a,Vector3 b,float width,int pen=0,float taper=1)
                {
                    var n=Vector3.Cross(camera.transform.forward,b-a);
                    if(n.sqrMagnitude<.000001f)return;
                    high.Line(a,b,n.normalized,width,width*taper,pen);
                }
                void Cross(Vector3 mid,float size)
                {
                    if(size>.48f)Dash(mid-up*size*1.26f,mid+up*size*1.26f,size*1.59f,1);
                    Dash(mid-up*size,mid+up*size,size*.59f,0);
                    Dash(mid-right*size,mid+right*size,size*.59f,0);
                    Dash(mid-up*.8f*size,mid+up*.8f*size,size*.16f,5);
                    Dash(mid-right*.8f*size,mid+right*.8f*size,size*.16f,5);
                }
                // A soft interior tint on the terrain clarifies the footprint on light stone.
                void Wash(float outer,float spread,int brush=8)
                    =>Ring(outer-spread*.5f,0,Turn117,spread*.5f,brush);
                // Unit-space layout. Two draw batches keep footprints below the operator and
                // the fastest moving highlights above the equipment. No wall-clock randomness.
                float sat119(float k)=>Mathf.Clamp01(k);
                float out119(float f){float p=1-sat119(f);return 1-p*p*p;}
                float arc119(float f)=>Mathf.Sin(Mathf.PI*sat119(f));
                float hash119(int seed)
                {
                    uint z=(uint)(seed+173)*2246822519u;
                    z^=z>>13;z*=3266489917u;z^=z>>16;
                    return (z&65535)*.000015259f;
                }
                Vector3 face119(float phase)=>right*Mathf.Cos(phase)+up*Mathf.Sin(phase);
                void tint119(Ribbon117 sheet,int tone,float alpha)
                {
                    int i1=Mathf.Clamp(Mathf.RoundToInt(sat119(alpha)*Fades117)-1,0,Fades117-1);
                    sheet.tone=tone+i1*Swatches117.Length;
                }
                void natural119(){floor.tone=high.tone=style.tone+band*Swatches117.Length;}
                void flare119(Vector3 c,float size,float turn=0,float extent=1)
                {
                    if(size<.035f)return;
                    var a=face119(turn);var b=face119(turn+1.570796f);
                    high.Glow(c,a*size*1.52f*extent,b*size*1.5f);
                    for(int k=-1;k<=1;k+=2)
                    {
                        Dash(c,c+a*(size*k*extent),size*.102f,14,.0f);
                        Dash(c,c+b*(size*k*.74f),size*.12f,14,.0f);
                    }
                    high.Glow(c,a*size*.28f,b*size*.27f,1);
                    high.Tri(c-a*.139f*size,c+b*size*.16f,c+a*.139f*size,5);
                    high.Tri(c-a*.139f*size,c-b*size*.16f,c+a*.139f*size,5);
                }
                // A bevelled prism made from three unequal facets, with no opaque fill over a face.
                void chip119(Ribbon117 surface,Vector3 p,Vector3 a,Vector3 b,bool glass=false)
                {
                    if(a.sqrMagnitude<.0005f)return;
                    var peak=p+a;
                    var foot=p-a*.86f;
                    var L=p-b-a*.12f;var R=p+b+a*.17f;
                    surface.Facet(peak,foot,L,glass?11:12,.94f,.04f,.68f);
                    surface.Facet(peak,foot,R,glass?11:12,.54f,.49f,.016f);
                    surface.Facet(peak,p+a*.1f,L,glass?11:4,.99f,.21f,.74f);
                    surface.Tri(peak,peak-a*.93f,L+a*.11f,glass?11:2);
                }
                void star119(Ribbon117 surface,Vector3 p,Vector3 x0,Vector3 y0,float size,int n,float a0,int pen=12)
                {
                    for(int k=0;k<n;k++)
                    {
                        float a=a0+k*Turn117/n;
                        var d=x0*Mathf.Cos(a)+y0*Mathf.Sin(a);
                        var tangent=x0*(-Mathf.Sin(a))+y0*Mathf.Cos(a);
                        float len=size*(k%2==0?1:.62f);
                        var head=p+d*len;
                        surface.Facet(p+d*(size*.074f)-tangent*size*.128f,head,p+d*(len*.49f),pen,.01f,.97f,.45f);
                        surface.Facet(p+d*(size*.074f)+tangent*size*.128f,head,p+d*(len*.49f),pen,.69f,.84f,.1f);
                    }
                }
                void sigil119(Vector3 o,float ra,float theta,int splits,float longSize,int ink,int major=3)
                {
                    // Fine, alternating inlaid graduation on the ground.
                    for(int i1=0;i1<splits;i1++)
                    {
                        float ph=theta+i1*Turn117/splits;
                        var v0=Rad117(ph);var side=Rad117(ph+1.570796f);
                        bool big=i1%major==0;
                        float s0=big?longSize:longSize*.37f;
                        var h0=o+v0*ra;
                        floor.Line(h0,h0-v0*s0,side,big?w*.54f:w*.21f,big?w*.18f:w*.12f,ink);
                        if(big)
                        {
                            floor.Facet(h0+side*s0*.31f,h0-side*s0*.31f,h0-v0*s0,12,.21f,.73f,.97f);
                            floor.Tri(h0-side*.057f,h0+side*.057f,h0-v0*(s0*.70f),5);
                        }
                    }
                }
                void seam119(Vector3 a,Vector3 b,float thick,float taper=1)
                {
                    Dash(a,b,thick*3.25f,10,taper);
                    Dash(a,b,thick*1.18f,13,taper);
                    Dash(a,b,thick*.72f,14,taper);
                }
                void crest119(Vector3 c,float size,float angle,float lean=0)
                {
                    var a=face119(angle);var b=face119(angle+Mathf.PI*.5f);
                    var top=c+a*size;var bottom=c-a*size;
                    for(int j=-1;j<=1;j+=2)
                    {
                        var m=c+b*size*(.61f*j)+a*size*lean;
                        seam119(m,top,size*.115f,.36f);
                        seam119(m,bottom,size*.088f,.37f);
                    }
                    chip119(high,c,a*size*.57f,b*size*.27f);
                }
                void mote119(Vector3 root,float lim,float initial,float rise,int count,float drift,bool heal=false)
                {
                    // Time-offset vertical scintillation, cropped away from the head column.
                    for(int i1=0;i1<count;i1++)
                    {
                        float h=hash119(i1+23),g=hash119(i1+112);
                        float k=(t-.33f*h)*1.47f;
                        if(k<=0||k>=1)continue;
                        float a=i1*2.399963f+drift*k;
                        float rad=lim*(.48f+.52f*g)*(1-.19f*k);
                        var p=root+Rad117(a)*rad+up*(initial+out119(k)*rise*(.41f+.6f*h));
                        if(Mathf.Abs(Vector3.Dot(p-at,right))<1.23f&&Vector3.Dot(p-at,up)>2.89f)continue;
                        float sc=(.095f+.211f*h)*arc119(k);
                        var tail=up*(.29f+h)+right*.28f*Mathf.Sin(a);
                        Dash(p,p-tail*arc119(k),sc*.27f,14,.02f);
                        if(i1%5==0 && heal)Cross(p,sc*1.28f);
                        else if(i1%3==0)flare119(p,sc*1.48f,k+.43f);
                        else chip119(high,p,up*sc,right*sc*.54f);
                    }
                }
                void jet119(Vector3 from,Vector3 to,float scale,float strength,float wobble,int side)
                {
                    // A travelling stream with taper, a white filament and a displaced tail.
                    var dir=(to-from);var norm=Vector3.Cross(camera.transform.forward,dir).normalized;
                    var prev0=from;float old=0;
                    for(int j=1;j<=14;j++)
                    {
                        float k=j/14f,env=arc119(k);
                        float gap=env*(wobble*Mathf.Sin(k*5.51f+side*.69f+t*6f)+.14f)*side;
                        var point=from+dir*k+norm*gap;
                        float size=env*(.44f+k)*scale;
                        high.Line(prev0,point,norm,old*strength*2.7f,size*strength*2.7f,10);
                        high.Line(prev0,point,norm,old*strength,size*strength,13);
                        high.Line(prev0,point,norm,old*.69f,size*.69f,14);
                        prev0=point;old=size;
                    }
                }
                void sheet119(Vector3 c,Vector3 axis,Vector3 side,float wide,float taper,int pen,bool front)
                {
                    var dst=front?high:floor;
                    dst.Line(c,c+axis,side,wide,wide*taper,pen);
                }
                float snap119=out119(t*3.55f),exit119=out119((t-.65f)*2.86f);
                float body119=(.28f+.72f*snap119)*(1f-.72f*exit119);
                float impulse119=arc119(t*.84f+.045f);
                Vector3 gx119=Vector3.right,gz119=Vector3.forward;

                switch(style.shape)
                {
                    case Mark117.Slash:
                    {
                        bool blood=e.kind=="ravenous",hunt=e.kind=="stride",pierce=e.kind=="profane";
                        int cuts=blood?2:pierce?3:hunt?4:1;
                        float sign=hunt?-1f:1f,roll=sign*(.4f+u*1.45f+t*.39f);
                        float outer=6.92f;
                        // Keep the floor read dark at the leading edge. Avoid a permanent ring around the actor.
                        tint119(floor,pierce?8:blood?3:style.tone,fade);
                        Wash(outer,4.3f);
                        for(int k=0;k<cuts;k++)
                        {
                            float a=roll+k*Turn117/cuts+.29f;
                            float length=Turn117/cuts*(hunt?.76f:blood?.98f:pierce?1.06f:.91f);
                            float start=a-sign*length;
                            float radius=outer*(.78f+.22f*out119(t*3f))-.08f*k;
                            float width=(pierce?2.07f:hunt?1.72f:1.94f)*body119;
                            float bend=pierce?3.5f:hunt?2.17f:blood?2.66f:1.37f;
                            floor.Blade(at,gx119,gz119,radius-.69f,start,sign*length,width*.78f,bend,.12f,13,.04f,k+1);
                            floor.Blade(at,gx119,gz119,radius-.27f,start,sign*length,width,bend,.12f,15,.28f,k+2);
                            floor.Blade(at,gx119,gz119,radius,start+sign*.02f,sign*length,width*.13f,bend*.87f,.051f,14);
                            floor.Blade(at,gx119,gz119,radius-.83f,start,sign*length*.91f,width*.27f,bend*.49f,-.43f,12,.21f,5);
                            floor.Blade(at,gx119,gz119,radius-.53f,start-sign*.19f,sign*length*.96f,width*.26f,bend*.65f,-1.14f,14,.14f,1);
                            // The split tip and its trailing cut move in attack order, not in lockstep with the sparks.
                            var normal=Rad117(a);var tang=Rad117(a+sign*1.57f);
                            var tip=at+normal*radius;
                            floor.Facet(tip+tang*.45f,tip-tang*1.56f-normal*.12f,tip-normal*(.83f*body119)-tang*1.97f,12,.99f,.22f,.47f);
                            if(hunt)
                            {
                                var fang=at+normal*radius;
                                Segment(fang,fang-tang*.61f-normal*2.06f,w*.74f,14,.02f);
                                Segment(fang,fang+tang*.59f-normal*1.72f,w*.76f,14,.05f);
                            }
                            for(int j=0;j<(cuts==1?16:7);j++)
                            {
                                float f=hash119(11*k+j),p=hash119(8+j);
                                float s=a-sign*(.13f+length*f);
                                float rr=radius-1.3f*t-.18f-p*1.43f;
                                float arc=sign*length*(.08f+.22f*p);
                                floor.Blade(at,gx119,gz119,rr,s-arc,arc,(.051f+f*.108f)*body119,p*.71f,.22f,j%2==0?14:2);
                            }
                            if(!hunt)flare119(tip,.39f+.57f*flare,a,1.4f);
                        }
                        if(blood)
                        {
                            // Return trails spiral inwards. The base game's healing number stays authoritative.
                            tint119(floor,3,fade);tint119(high,3,fade);
                            for(int j=0;j<4;j++)
                            {
                                float a=j*1.570796f+.42f-1.43f*t;
                                float rr=5.12f-3.64f*out119((t-.1f)*1.37f);
                                floor.Blade(at,gx119,gz119,rr,a+1,-1,.52f*body119,-1.64f,.22f,15,.63f,2);
                                flare119(at+Rad117(a)*rr+up*.14f,.39f*impulse119,.56f);
                            }
                        }
                        if(pierce)
                        {
                            tint119(floor,2,fade);
                            star119(floor,at,gx119,gz119,5.68f*body119,8,-.3f+t*.53f);
                            for(int j=0;j<6;j++)
                            {
                                var n=Rad117(j*1.047f+.16f);
                                var p=at+n*6.32f;
                                chip119(floor,p,-n*(.48f+hit*.61f),new Vector3(n.z,0,-n.x)*.29f);
                            }
                        }
                        if(hunt)sigil119(at,6.99f,.24f,24,.98f,14,3);
                        natural119();
                        for(int j=0;j<26;j++)
                        {
                            float k=hash119(j+14),ph=j*2.4f+roll*.42f;
                            var n=Rad117(ph);var a=Rad117(ph+sign*1.57f);
                            var p=at+n*(2.33f+4.6f*out119(t*(1.17f+k))*(.65f+.35f*k));
                            var b=p-a*(.51f+1.66f*k)*body119-n*(.4f+k);
                            floor.Line(p,b,n,.045f+.087f*k,.006f,j%4==0?12:14);
                            if(j%4==0)chip119(floor,p,n*(.26f+.39f*k)*body119,a*.16f);
                        }
                        break;
                    }
                    case Mark117.Target:
                    {
                        // Hinged rescue beacons and a luminous, clockwise 2.5 second fuse.
                        float phi=-1.5707963f+Turn117*t;
                        float pulse119=.5f+.5f*Mathf.Cos(10*3.14159f*t);
                        Wash(7.96f,3.7f);
                        Ring(7.62f,0,Turn117,.33f,13);
                        Ring(7.92f,0,Turn117,w*.53f,14);
                        sigil119(at,7.84f,0,48,.79f,2,6);
                        float seg=Turn117*Mathf.Max(.002f,t);
                        Ring(7.49f,-1.5707963f,seg,.30f,15);
                        Ring(7.48f,-1.5707963f,seg,.75f,10);
                        Ring(7.60f,-1.5707963f,seg,.083f,14);
                        Ring(7.39f,phi-.52f,.52f,w*1.24f,14,.92f);
                        var hand=at+Rad117(phi)*7.54f;
                        floor.Glow(hand,gx119*1.47f,gz119*1.47f);
                        floor.Line(hand-right*.71f,hand+right*.71f,up,.07f,.07f,14);
                        floor.Line(hand-up*.71f,hand+up*.71f,right,.086f,.086f,14);
                        float ra=5.45f-.66f*t-1.56f*out119((t-.80f)*5);
                        for(int j=0;j<4;j++)
                        {
                            float ang=j*1.57079633f;
                            var n=Rad117(ang);var b=Rad117(ang+1.57079633f);
                            var c=at+n*6.41f;
                            floor.Blade(at,gx119,gz119,6.91f,ang+.13f,1.3f,.45f,.38f,-.07f,11);
                            floor.Blade(at,gx119,gz119,ra,ang+.27f-t*.58f,1.11f,.21f,.26f,.12f,14);
                            chip119(floor,c,-n*.83f,b*.42f);
                            for(int d=-1;d<=1;d+=2)
                            {
                                var arm=c+b*(.48f*d)+n*.41f;
                                Segment(arm,c-n*.76f,.14f,14,.39f);
                                Segment(arm,arm+b*.59f*d,.10f,2,0);
                            }
                            // Four shafts of light compress before the detonation.
                            float hg=1.3f+.47f*Mathf.Sin(t*12+j)+3f*t*t;
                            sheet119(c,up*hg,right,.87f,0,10,false);
                            sheet119(c,up*hg*.74f,right,.118f,0,14,false);
                            for(int k=0;k<2;k++)
                            {
                                var spark=c+b*((k==0?1:-1)*.38f)+up*(.18f+hg*Mathf.Repeat(t*1.13f+.14f*j+.44f*k,1));
                                chip119(floor,spark,up*.144f,right*.08f);
                            }
                        }
                        // Center mark is a filled cross and a compass below the unit layer.
                        floor.Glow(at,gx119*5.4f,gz119*5.4f);
                        for(int j=0;j<4;j++)
                        {
                            var n=Rad117(j*1.570796f);var b=Rad117(j*1.570796f+1.570796f);
                            floor.Line(at,at+n*1.41f,b,.43f,.43f,12);
                            floor.Line(at,at+n*1.23f,b,.26f,.26f,5);
                            Segment(at+n*1.79f,at+n*(2.47f+.86f*pulse119),w*.53f,14,0);
                        }
                        Ring(1.92f+.14f*pulse119,0,Turn117,.065f,2);
                        for(int j=0;j<18;j++)
                        {
                            float amount=Mathf.Repeat(t*1.42f+hash119(j),1);
                            var c=at+Rad117(j*2.4f+.71f*t)*(2.51f+hash119(j+8)*3.21f)+up*(amount*2);
                            float h=.22f*arc119(amount);
                            chip119(floor,c,up*h,right*h*.58f);
                        }
                        break;
                    }
                    case Mark117.Field:
                    {
                        // Arrival precedes the expansion. The splash appears only on the healArea event.
                        float extent=(.14f+.85f*out119(t*1.69f))*r;
                        float flash=(1-sat119(t*2.4f));
                        Wash(r-.06f,4.8f);
                        Wash(extent,extent*.58f,9);
                        for(int j=0;j<3;j++)
                        {
                            float a=j*2.0944f+t*1.48f;
                            floor.Blade(at,gx119,gz119,extent-.02f,a,2f,1.3f*body119,-.2f,-.18f,15,.26f,3);
                            floor.Blade(at,gx119,gz119,extent*.78f,a+.12f,2f,.45f*body119,.18f,-.38f,14);
                        }
                        sigil119(at,r-.06f,0,32,.79f,14,4);Ring(r-.10f,0,Turn117,w*.68f,14);
                        floor.Glow(at,gx119*7.47f,gz119*7.47f);
                        if(flash>0)
                        {
                            sheet119(at,up*(9.91f*flash),right,4.6f*flash,1.48f,10,false);
                            sheet119(at,up*(8.98f*flash),right,1.22f*flash,.13f,14,false);
                            flare119(at,.86f*flash,.0f,4.7f);
                        }
                        for(int j=0;j<12;j++)
                        {
                            float a=j*Turn117/12+t*.38f;
                            var p=at+Rad117(a)*extent*.83f;
                            float h=hash119(j+6);
                            floor.Line(p,p+up*(1.7f+3.45f*h)*body119,right,1.22f,.017f,10);
                            floor.Line(p,p+up*(1.33f+2.95f*h)*body119,right,.11f,.009f,14);
                            if(j%2==0)chip119(floor,p+up*(1.5f+1.8f*h)*body119,up*.29f,right*.15f);
                        }
                        Vector3 cross=at+up*(.92f+1.54f*u);
                        high.Glow(cross,right*2.97f,up*2.81f);
                        Cross(cross,.88f*body119);
                        mote119(at,6.99f,0,3.12f,24,.58f,true);
                        break;
                    }
                    case Mark117.Shock:
                    {
                        // Breaking ice follows the front of the slow. Thin cracks are bounded by the gameplay radius.
                        float q=out119(t*1.37f);
                        float edge119=2f+9.8f*q;
                        float weight119=Mathf.Min(2.7f,edge119*.39f);
                        Wash(r-.1f,r*.71f);
                        Ring(edge119-weight119*.47f,0,Turn117,weight119*.51f,9);
                        Ring(edge119,0,Turn117,w*1.28f,14);
                        Ring(edge119*.79f,0,Turn117,.14f,2);
                        for(int j=0;j<6;j++)
                        {
                            float a=j*1.04719755f;
                            var d=Rad117(a);var b=Rad117(a+1.57f);
                            var end=at+d*edge119;
                            float extent=(edge119-1.09f)*.78f;
                            floor.Facet(at+d*.52f-b*.22f,end,at+d*.52f+b*.22f,11,.43f,.98f,.28f);
                            Segment(at+d*.76f,end,w*.66f,14,.14f);
                            floor.Blade(at,gx119,gz119,edge119-.21f,a,.99f,weight119*.45f,.69f,-.12f,15,.7f,j);
                            for(int k=-1;k<=1;k+=2)
                            {
                                var elbow=at+d*(extent*.86f);
                                var tip=elbow+(d+b*k)*(.27f*extent);
                                Segment(elbow,tip,w*.69f,14,.02f);
                                Segment(at+d*(extent*.38f),at+d*extent*.58f+b*(extent*.16f*k),w*.52f,2,.2f);
                            }
                            chip119(floor,at+d*edge119*.91f,d*(.52f+.28f*impulse119),b*.34f);
                            flare119(end,.39f+.43f*hit,a,1.46f);
                        }
                        for(int j=0;j<30;j++)
                        {
                            float k=hash119(j+3);float a=j*2.399963f;
                            var d=Rad117(a);var b=Rad117(a+1.570796f);
                            float rad=edge119*(.67f+.316f*k);
                            var c=at+d*rad;
                            float h=body119*(.28f+1.06f*k);
                            chip119(floor,c+up*h*.61f,(up+d*.46f)*h,right*(.092f+.21f*k));
                            if(j%2==1)floor.Line(c-d*1.65f,c,b,.006f,.13f,14);
                        }
                        for(int j=0;j<6;j++)Ring(r-.1f,j*1.04719755f+.09f,.88f,.085f,14,.61f);
                        break;
                    }
                    case Mark117.Crystal:
                    {
                        // A suspended clock cage. The back layer encloses the silhouette, the front
                        // facets enter from the flanks so the player's face remains unobstructed.
                        float close119=out119(t*9.2f);
                        float fall119=out119((t-.865f)*7.42f);
                        float locked119=close119*(1f-fall119);
                        float breath119=.059f*Mathf.Sin(15f*t);
                        float width119=2.54f+.94f*(1-close119)+.84f*fall119;
                        float phase119=-1.57079633f+t*6.2831853f;
                        Vector3 core=at+up*(2.73f+breath119);
                        var root=at-up*.22f;
                        var apex=core+up*(3.48f+breath119-.67f*fall119);
                        // A gold bloom and amber crystal wall behind the actor.
                        floor.Glow(core,right*5.02f,up*5.74f);
                        floor.Lens(core,right*width119,up*3.18f);
                        floor.Glow(at,gx119*4.1f,gz119*4.1f);
                        for(int side=-1;side<=1;side+=2)
                        {
                            var outer=right*side;
                            var shoulder=core+outer*width119+up*1.03f;
                            var knee=core+outer*width119*.82f-up*1.45f;
                            var notch=core+outer*(width119-.62f)+up*1.76f;
                            var lo=core+outer*1.79f-up*.91f;
                            floor.Facet(root,knee,apex,11,.11f,.80f,.98f);
                            floor.Facet(apex,shoulder,knee,12,.85f,.31f,.07f);
                            floor.Line(shoulder,apex,up,1.05f,.027f,10);
                            floor.Line(shoulder,apex,up,.18f,.012f,14);
                            high.Facet(shoulder,notch,knee,11,.13f,.73f,.86f);
                            high.Facet(knee,notch,lo,11,.63f,.33f,.92f);
                            high.Facet(knee,lo,root,11,.91f,.05f,.46f);
                            seam119(knee,shoulder,w*1.44f,.71f);
                            seam119(knee,root,w*1.07f,.39f);
                            seam119(shoulder,notch,w*.72f,.06f);
                            seam119(notch,lo,.107f,.44f);
                            Dash(lo,root,.087f,14,.03f);
                            var sp=Vector3.Lerp(knee,shoulder,.47f+.42f*Mathf.Sin(t*8.4f+side*1.23f));
                            flare119(sp,.58f+.17f*Mathf.Sin(t*18f),.21f*side,1.53f);
                            var clasp=core+outer*(width119+.36f+fall119*.68f)+up*breath119*side;
                            chip119(high,clasp,up*(1.3f*locked119+.28f),outer*.245f);
                            high.Tri(shoulder+outer*.48f+up*.43f,shoulder,shoulder-outer*.14f-up*.43f,12);
                            for(int i1=0;i1<3;i1++)
                            {
                                float alpha=hash119(i1+3*side+5);
                                float lift=alpha*3.8f+t*1.32f+1.75f*fall119;
                                var sh=at+outer*(width119+.76f+.31f*Mathf.Sin(t*6+i1)+1.63f*fall119)+up*lift;
                                chip119(high,sh,(up+outer*(.23f+fall119*.65f))*(.22f+.31f*alpha),outer*(.08f+.09f*alpha));
                            }
                        }
                        // Clock dial sits below the feet. Only small accents are placed over the torso.
                        Wash(3.63f,1.56f);
                        Ring(3.53f,0,Turn117,.19f,13);
                        Ring(3.48f,-1.5707963f,Turn117*Mathf.Max(.002f,1f-t),.16f,14);
                        Ring(2.56f,0,Turn117,.077f,14);
                        sigil119(at,3.42f,.0f,48,.68f,14,4);
                        Segment(at,at+Rad117(phase119)*3.39f,.12f,14,.17f);
                        flare119(at+Rad117(phase119)*3.36f,.38f,.5f);
                        // Small hourglass pin. It opens into fragments at the end of stasis.
                        var p=at+up*(1.27f+breath119*.63f);
                        float scale=.74f*(.43f+.57f*locked119);
                        var xx=right*scale;var yy=up*scale;
                        high.Glow(p,xx*2.6f,yy*2.3f,13);
                        for(int j=-1;j<=1;j+=2)
                        {
                            var c=p+yy*.93f*j;
                            var a=c-xx*.71f;var b=c+xx*.71f;
                            high.Facet(a,b,p,12,.02f,.97f,.85f);
                            seam119(a-xx*.13f,b+xx*.13f,.128f);
                            Dash(a,p,.068f,14,.18f);Dash(b,p,.068f,14,.18f);
                            var middle=p+yy*j*(j>0?t:1-t)*.86f;
                            high.Tri(middle-xx*.44f,middle+xx*.44f,c,5);
                        }
                        if(close119<1||fall119>0)
                        {
                            float strength=close119<1?1-close119:fall119;
                            for(int j=0;j<14;j++)
                            {
                                float a=j*2.4f;
                                var g=face119(a);var d=face119(a+1.57f);
                                var pp=core+g*(3f+strength*(.51f+hash119(j)*1.6f));
                                chip119(high,pp,g*.56f*strength,d*.17f*strength);
                            }
                        }
                        break;
                    }
                    case Mark117.Shield:
                    {
                        bool party=e.kind=="locket";
                        // A central heraldic shield, two unfolding metal wings and an outer pulse.
                        float scale=body119*(party?1.24f:1.04f);
                        var o=at+up*(1.61f+.27f*u);
                        var top=o+up*(scale*1.12f);
                        var foot=o-up*(scale*1.46f);
                        floor.Glow(at,gx119*4.42f,gz119*4.42f);
                        high.Glow(o,right*3.26f,up*2.23f,13);
                        floor.Lens(o,right*(3.28f*scale),up*2.34f);
                        for(int j=-1;j<=1;j+=2)
                        {
                            Vector3 x1=right*j;
                            var a=o+(x1*1.27f+up*.68f)*scale;
                            var b=o+(x1*1.04f-up*.55f)*scale;
                            high.Facet(top,foot,a,11,.76f,.08f,.59f);
                            high.Facet(a,b,foot,12,.22f,.79f,.11f);
                            seam119(a,top,w*1.16f,.68f);
                            seam119(a,b,w*1.17f,.7f);
                            seam119(b,foot,w*.94f,.46f);
                            for(int k=0;k<3;k++)
                            {
                                float p=out119((t-k*.048f)*4.85f);
                                var m=Vector3.Lerp(a,b,k*.35f);
                                var ti=m+(x1*(1.55f-k*.29f)+up*(1.25f-k*.33f))*(scale*p);
                                var joint=m+x1*(.63f*scale*p)-up*.19f;
                                high.Facet(m,ti,joint,12,.04f,.96f,.57f);
                                high.Facet(m-up*.37f*scale,ti,joint,11,.15f,.88f,.26f);
                                Dash(m,ti,.137f,14,.0f);
                                if(k==0)flare119(ti,.47f*scale,.43f*j);
                            }
                            floor.Blade(at,gx119,gz119,3.3f+.6f*u,.23f+t*.43f+(j>0?0:Mathf.PI),2.25f,.59f,.36f,.11f,15);
                        }
                        crest119(o,scale*.72f,1.570796f,-.09f);
                        if(party)
                        {
                            float radius119=2.91f+10.92f*out119(t*1.72f);
                            Wash(13.87f,6.16f);
                            Ring(radius119,0,Turn117,w*1.31f,14);
                            sigil119(at,13.93f,.1f,36,1f,14,3);
                            for(int k=0;k<12;k++)
                            {
                                float a=k*Turn117/12;
                                var p=at+Rad117(a)*radius119;
                                var b=Rad117(a+1.57f);
                                float h=1.34f*impulse119;
                                var edge=b*radius119*.187f;
                                floor.Facet(p-edge,p+edge,p+up*h,11,.14f,.57f,.82f);
                                floor.Line(p-edge,p+up*h,up,.081f,.07f,14);
                                floor.Line(p+edge,p+up*h,up,.081f,.07f,14);
                                chip119(floor,p+up*h,up*.38f,b*.17f);
                            }
                        }
                        else
                        {
                            sigil119(at,3.2f,0,24,.7f,14);
                            Ring(3.26f,0,Turn117,w*.69f,14);
                        }
                        mote119(at,4.1f,.04f,2.53f,13,.58f);
                        break;
                    }
                    case Mark117.Ward:
                    {
                        // A mechanical iris rises over the placement point and scans once.
                        // This never projects the ward beyond its initial activation.
                        float open=out119(t*3.9f)*(1f-exit119*.91f);
                        var eye=at+up*(1.15f+1.43f*out119(t*1.87f)+.48f*t);
                        Vector3 eyeX=right*1.51f*open,eyeY=up*(.82f*open);
                        floor.Glow(at,gx119*3.37f,gz119*3.37f);
                        Wash(2.62f,1.49f);
                        sigil119(at,2.35f,.0f,24,.55f,14,6);
                        for(int j=0;j<4;j++)
                        {
                            float a=j*1.570796f;
                            floor.Blade(at,gx119,gz119,2.25f,a+t*1.41f,1.23f,.51f,.41f,.17f,15);
                            floor.Blade(at,gx119,gz119,1.62f,a-t*1.18f,1.41f,.24f,.11f,-.19f,14);
                        }
                        var scan=Rad117(.94f+t*Turn117*1.23f);
                        var p=at+scan*2.42f;
                        Segment(at,p,.11f,14,.28f);
                        floor.Facet(at,p,at+Rad117(.23f+t*Turn117*1.23f)*2.4f,11,.34f,.72f,.06f);
                        Ring(1.36f+2.44f*t,0,Turn117,.081f,14);
                        floor.Line(at,eye,right,1.72f,.24f,10);
                        floor.Line(at,eye,right,.19f,.04f,14);
                        high.Glow(eye,eyeX*1.8f,eyeY*2.57f);
                        high.Lens(eye,eyeX,eyeY,13);
                        for(int side=-1;side<=1;side+=2)
                        {
                            var a=eye-eyeX;
                            for(int j=1;j<=10;j++)
                            {
                                float iris=j*.2f-1;
                                var b=eye+eyeX*iris+eyeY*(1-iris*iris)*side;
                                seam119(a,b,.139f);
                                a=b;
                            }
                            var mark=eye+eyeX*side*1.13f;
                            chip119(high,mark,up*(.35f*open),right*(.15f*open));
                            var knee=eye+eyeY*side*1.65f;
                            for(int k=-1;k<=1;k+=2)Dash(knee,knee+eyeX*k*.48f-eyeY*.42f*side,.097f,14,.13f);
                        }
                        // A tiny family-specific inlay on each probe, preserving a common iris
                        // and identical insertion timing for the entire support line.
                        int variation=e.item=="arena_3866"?1:e.item=="arena_3867"?2:e.item=="arena_3869"?3:
                                      e.item=="arena_3870"?4:e.item=="arena_3871"?5:e.item=="arena_3876"?6:e.item=="arena_3877"?7:0;
                        int tint=variation==1?17:variation==2?6:variation==3?15:variation==4?13:
                                 variation==5?8:variation==6?0:variation==7?9:6;
                        tint119(high,tint,fade);
                        var dx119=right*open;var dy119=up*open;
                        for(int side=-1;side<=1;side+=2)
                        {
                            var lateral=dx119*side;var join=eye+lateral*1.55f;
                            var upper=eye+dy119*.48f;
                            switch(variation)
                            {
                                case 1: // Friendship: interlocked loops.
                                    high.Ring(join+lateral*.34f,right,up,.62f*open,0,Turn117,.145f*open,12);
                                    high.Ring(join+lateral*.96f+dy119*.31f,right,up,.5f*open,0,Turn117,.114f*open,14);
                                    break;
                                case 2: // A faceted band and solitaire.
                                    high.Ring(eye,dx119,dy119,2.17f,side>0?.12f:Mathf.PI+.12f,2.89f,.119f,12,.17f);
                                    chip119(high,upper+dy119*1.2f+lateral*.45f,dy119*.41f,lateral*.23f);
                                    break;
                                case 3: // Folded seal.
                                    for(int k=0;k<2;k++)
                                    {
                                        var v0=join+lateral*(.27f+.54f*k);
                                        high.Facet(v0+dy119*.52f,v0-dy119*1.21f,v0+lateral*.55f+dy119*.31f,12,.98f,.11f,.76f);
                                        Dash(v0-dy119*1.21f,v0+lateral*.55f+dy119*.31f,.11f*open,14,.09f);
                                    }
                                    break;
                                case 4: // Petals around the pupil.
                                    for(int k=0;k<3;k++)
                                    {
                                        var a=upper+lateral*(1.15f+.47f*k)-dy119*(.41f*k);
                                        var petal=(lateral*(.25f+.19f*k)+dy119*(.9f-.19f*k))*.96f;
                                        chip119(high,a,petal,(lateral*.25f-dy119*.16f)*.98f);
                                    }
                                    break;
                                case 5: // A suspended bead sliding down a taut string.
                                    var hook=join+lateral*.36f+dy119*1.28f;
                                    var hanging=join+lateral*.68f-dy119*(.64f+.38f*Mathf.Sin(5f*t));
                                    Dash(hook,hanging,.091f*open,14,.56f);
                                    Dash(hook,eye+dy119*1.03f,.141f*open,12,.57f);
                                    chip119(high,hanging,dy119*.54f,lateral*.26f);
                                    break;
                                case 6:
                                    var plus=join+lateral*.68f;
                                    high.Line(plus-dy119*.63f,plus+dy119*.63f,right,.191f*open,.191f*open,12);
                                    high.Line(plus-lateral*.59f,plus+lateral*.59f,up,.19f*open,.19f*open,12);
                                    flare119(plus,.54f*open,0,1.28f);break;
                                case 7:
                                    var knot=join+lateral*.42f+dy119*.61f;
                                    star119(high,knot,lateral,dy119,1.03f,8,.37f+1.11f*t,12);
                                    flare119(knot,.34f*open,.34f,1.21f);break;
                                default:
                                    var coin=join+lateral*.62f;
                                    chip119(high,coin,dy119*.65f,lateral*.43f);
                                    flare119(coin,.37f*open,.74f,1.47f);break;
                            }
                        }
                        natural119();
                        var pupil=eye+right*(open*.23f*Mathf.Sin(8f*t));
                        high.Ring(pupil,right,up,.59f*open,0,Turn117,.112f,14);
                        chip119(high,pupil,up*.55f*open,right*.22f*open);
                        flare119(pupil,.32f*open,0,2.21f);
                        mote119(at,2.75f,.08f,2.42f,11,.53f);
                        break;
                    }
                    case Mark117.Bolt:
                    case Mark117.Bond:
                    {
                        bool gun=e.kind=="gunblade";
                        var a=Ground(new Vector2(row.source.x,row.source.z))+up*2.25f;
                        var pin=at+up*2.37f;
                        var vec=pin-a;float length=vec.magnitude;
                        var across=Vector3.Cross(camera.transform.forward,vec).normalized;
                        float scale=body119;
                        if(gun)
                        {
                            // Angular, hot tracer with asymmetrical secondary arcs and impact splinters.
                            if(length>.26f)
                            {
                                var axis=vec/length;
                                var start=a+vec*(.045f+.7f*t*t);
                                jet119(start,pin,.37f*scale,1.3f,.28f,1);
                                for(int side=-1;side<=1;side+=2)
                                {
                                    var p=start;
                                    for(int j=1;j<=10;j++)
                                    {
                                        float f=.1f*j;
                                        float g=hash119(j+42+(side+1)*6);
                                        var point=Vector3.Lerp(start,pin,f)+across*(g-.42f)*Mathf.Sin(f*Mathf.PI)*1.78f*side;
                                        Dash(p,point,w*(.85f+.12f*side)*scale,14,.55f);
                                        if(j%3==1)Dash(point,point+across*side*.72f+axis*.63f,.109f*scale,14,.04f);
                                        p=point;
                                    }
                                    var plane=a+axis*(.94f+u*.91f)+across*(side*.45f);
                                    Dash(plane,plane+vec*.31f+across*.19f*side,.17f*scale,12,.05f);
                                }
                                flare119(a+vec*.11f,.83f*scale,-.33f,1.45f);
                                flare119(start+vec*.16f,.53f*scale,.18f,2.26f);
                            }
                            high.Glow(pin,right*3.75f,up*2.16f);
                            for(int j=0;j<12;j++)
                            {
                                float angle=j*2.39996f+.27f;
                                var n=face119(angle);var side=face119(angle+1.57f);
                                float g=hash119(j+12);
                                float rad=.78f+(.84f+g*1.55f)*u;
                                var pp=pin+n*rad;
                                if(Vector3.Dot(pp-pin,up)>1.1f&&Mathf.Abs(Vector3.Dot(pp-pin,right))<1.27f)continue;
                                Dash(pin+n*.44f,pp,(.07f+g*.18f)*scale,14,.06f);
                                chip119(high,pp+n*.18f,n*(.2f+g*.31f)*scale,side*.105f*scale);
                            }
                            for(int j=0;j<4;j++)
                            {
                                float a0=j*1.5707963f+.21f;
                                floor.Blade(at,gx119,gz119,2.71f-.83f*u,a0,1.14f,.51f*scale,.43f,.09f,15);
                            }
                            flare119(pin,.82f*scale,.75f,2.34f);
                        }
                        else
                        {
                            var baseLink=a-up*.82f;var endLink=pin-up*.82f;
                            float travel=out119(t*1.33f);
                            var to=Vector3.Lerp(baseLink,endLink,travel);
                            if(length>.26f)
                            {
                                // The braid moves from the owner's hand to the ally, then locks.
                                Dash(baseLink,to,.81f,10);
                                for(int strand=-1;strand<=1;strand+=2)
                                {
                                    Vector3 p=baseLink;
                                    for(int j=1;j<=24;j++)
                                    {
                                        float f=j/24f,degree=Turn117*f*1.36f-t*5;
                                        float s=Mathf.Sin(degree)*.58f*Mathf.Sin(f*Mathf.PI);
                                        var q=Vector3.Lerp(baseLink,to,f)+across*strand*s;
                                        var k=(1+.42f*strand*Mathf.Cos(degree))*scale;
                                        Dash(p,q,.161f*k,13);Dash(p,q,.104f*k,14);
                                        p=q;
                                    }
                                }
                                tint119(high,12,fade);
                                for(int j=0;j<4;j++)
                                {
                                    float b=Mathf.Repeat(t*.81f+j*.25f,1);
                                    var c=Vector3.Lerp(baseLink,to,b);
                                    chip119(high,c,vec.normalized*.28f,across*.14f);
                                }
                                natural119();
                                flare119(to,.62f*scale,.17f,1.76f);
                            }
                            for(int j=0;j<2;j++)
                            {
                                Vector3 p=j==0?baseLink:endLink;
                                float b=j==0?scale:scale*travel;
                                var root=p-up*1.51f;
                                floor.Glow(root,gx119*2.88f,gz119*2.88f);
                                floor.Ring(root,gx119,gz119,2.24f*b,.2f+t*1.74f,5.6f,.16f,14,.68f);
                                floor.Ring(root,gx119,gz119,1.82f*b,-1.1f-t*2.42f,5.05f,.13f,12,.42f);
                                crest119(p,b*.97f,1.57f,.05f);
                                if(j!=0)
                                {
                                    tint119(high,12,fade);
                                    for(int l=-1;l<=1;l+=2)
                                    {
                                        var arm=p+right*(l*.71f*b);
                                        Dash(arm,arm+right*(l*.83f*b)+up*.58f*b,.14f,14,0);
                                        Dash(arm,arm+right*(l*.69f*b)-up*.28f*b,.1f,14,0);
                                    }
                                    natural119();
                                }
                            }
                        }
                        break;
                    }
                    case Mark117.Heal:
                    case Mark117.Cleanse:
                    {
                        bool clean=style.shape==Mark117.Cleanse;
                        bool targeted=e.kind=="mikael",refill=e.kind=="refill";
                        float r0=clean?3.23f:refill?2.42f:2.71f;
                        float exp=out119(t*1.69f);
                        float extent=r0*(.61f+.39f*exp);
                        var pin=at+up*(1.23f+u*.99f);
                        floor.Glow(at,gx119*(extent*1.3f),gz119*(extent*1.3f));
                        high.Glow(pin,right*2.3f,up*2.16f);
                        if(clean)
                        {
                            float unlock119=out119(t*2.6f);
                            // Separate the locks, then peel away their links in opposite directions.
                            for(int j=-1;j<=1;j+=2)
                            {
                                var b=right*j;
                                var joint=pin+b*(.43f+1.22f*unlock119)+up*(j*.26f*(1-unlock119));
                                float tilt119=-(.22f+.34f*unlock119)*j;
                                var axis=face119(tilt119);var edge=face119(tilt119+1.57f);
                                high.Blade(joint,axis,edge,.79f*body119,j>0?-.96f:2.18f,3.41f,.34f*body119,.23f,.05f,15);
                                for(int f=0;f<3;f++)
                                {
                                    var n=joint+b*(.35f+.51f*f)*unlock119-up*(.26f*f+u*.71f);
                                    chip119(high,n,(b+up*.61f)*(.32f-.05f*f)*body119,up*.128f*body119);
                                }
                                floor.Blade(at,gx119,gz119,extent,j>0?.22f+t*2.3f:3.36f+t*2.3f,2.68f,1.16f*body119,1.29f,.03f,15,.18f);
                                floor.Blade(at,gx119,gz119,extent-.47f,j>0?.22f+t*2.3f:3.36f+t*2.3f,2.48f,.21f,1.09f,-.45f,14);
                                // Unwinding arc by either shoulder. Do not run a line across a face.
                                var root=at+b*(.67f+.73f*u);
                                var to=at+b*(2.03f+.43f*u)+up*(1.11f+3.73f*u);
                                jet119(root,to,.27f*body119,1.24f,.41f,j);
                                flare119(to,.42f*body119,.4f*j,1.24f);
                            }
                            if(targeted)
                            {
                                // Wings open around the selected ally instead of the caster.
                                for(int j=-1;j<=1;j+=2)
                                {
                                    var away=right*j;
                                    for(int k=0;k<4;k++)
                                    {
                                        var wing=pin+away*.68f-up*(k*.25f);
                                        var tip=wing+away*(1.74f-.21f*k)*body119+up*(.91f-k*.18f)*body119;
                                        high.Facet(wing,tip,wing+away*.81f-up*.26f,12,.04f,.94f,.46f);
                                        Dash(wing,tip,.09f,14,0);
                                    }
                                }
                            }
                            else if(e.item=="arena_3139")
                            {
                                // Lifted primaries and gold tips separate this sprint from the cleanse-only chain.
                                float unfurl=out119(t*3.15f)*(1f-.68f*exit119);
                                for(int j=-1;j<=1;j+=2)
                                {
                                    var side=right*j;
                                    var hinge=pin+side*.66f-up*.51f;
                                    for(int l=0;l<4;l++)
                                    {
                                        float spread=unfurl*(1f-.083f*l);
                                        var basePoint=hinge+side*(.59f*l)-up*.36f*l;
                                        var tip=basePoint+side*((2.06f+.29f*l)*spread)+up*((2.92f-.54f*l)*spread);
                                        var shaft=Vector3.Lerp(basePoint,tip,.48f)+side*.21f*spread;
                                        var flute=(up*.48f-side*.36f)*spread;
                                        tint119(high,17,fade);
                                        high.Glow(shaft,side*1.39f,up*1.54f);
                                        high.Facet(basePoint,tip,shaft-flute,12,.08f,.97f,.47f);
                                        high.Facet(basePoint,tip,shaft+flute*.64f,15,.17f,.93f,.18f);
                                        Dash(basePoint,tip,.147f*spread,14,.08f);
                                        tint119(high,6,fade);
                                        Dash(Vector3.Lerp(basePoint,tip,.62f),tip,.107f*spread,14,.02f);
                                        if(l==0)flare119(tip,.51f*spread,.16f*j,1.33f);
                                    }
                                    natural119();
                                    for(int k=0;k<2;k++)
                                    {
                                        var q=pin+up*(k*.74f-.33f);
                                        var tail=q+side*.91f-up*.69f;
                                        high.Facet(q,tail,q-up*.52f,12,.96f,.26f,.09f);
                                        Dash(tail,q,.145f,14,.04f);
                                    }
                                }
                            }
                            else
                            {
                                // The bracelet splits into two silver half-links, releasing the centre.
                                var incline=face119(.59f);var perp=face119(.59f+Mathf.PI*.5f);
                                for(int side=-1;side<=1;side+=2)
                                {
                                    var hinge=pin+incline*side*(.31f+.78f*unlock119);
                                    float angle=side>0?-2.34f:.80159f;
                                    high.Blade(hinge,incline,perp,.96f,angle,4.91f,.51f*body119,.08f,0f,12);
                                    high.Ring(hinge,incline,perp,1.03f,angle,4.94f,.12f*body119,14,.23f);
                                    chip119(high,hinge+perp*(1.29f*side*unlock119),perp*.44f*body119,incline*.16f*body119);
                                }
                                high.Glow(pin,right*2.04f,up*1.49f);
                                var edge119=perp*(1.47f+.33f*unlock119)*body119;
                                high.Line(pin-edge119,pin,incline,.01f,.18f,14);
                                high.Line(pin,pin+edge119,incline,.18f,.01f,14);
                                flare119(pin,(.43f+1.17f*(1-unlock119))*body119,.41f,1.57f);
                            }
                            mote119(at,3.6f,.24f,3.33f,17,1.83f);
                        }
                        else
                        {
                            // Different silhouette for a dose and a refill, with the same green colour family.
                            for(int j=0;j<(refill?2:1);j++)
                            {
                                float radius=extent-.48f*j;
                                floor.Blade(at,gx119,gz119,radius,t*2.33f+j*3.14159f,5.91f,.59f*body119,1.04f,.15f,15);
                                floor.Blade(at,gx119,gz119,radius+.16f,t*2.33f+j*3.14159f,4.16f,.13f,1.12f,.13f,14);
                            }
                            for(int j=-1;j<=1;j+=2)
                            {
                                Vector3 b=right*j;
                                var root=at+b*.74f+up*.16f;
                                for(int k=0;k<3;k++)
                                {
                                    float h=out119((t-k*.052f)*2.53f)*(1-exit119*.61f);
                                    float len=refill?1.12f:.84f;
                                    var tip=root+b*((1.14f+.26f*k)*h*len)+up*((1.68f-k*.76f)*h*len);
                                    var knee=Vector3.Lerp(root,tip,.48f);
                                    var crease=up*.32f*h;
                                    high.Facet(root,tip,knee-crease,12,.08f,.92f,.44f);
                                    high.Facet(root,tip,knee+crease*.73f,11,.0f,.87f,.57f);
                                    Dash(root,tip,.099f,14,.02f);
                                }
                                high.Glow(root+up*.47f,b*1.77f,up*1.41f);
                            }
                            mote119(at,3.51f,.07f,3.47f,15,1.13f,true);
                        }
                        if(clean&&!targeted)break;
                        float badge=(targeted?.86f:clean?.63f:.68f)*body119;
                        high.Glow(pin,right*1.8f,up*1.74f,13);
                        float arm=badge*1.38f;
                        high.Line(pin-up*arm,pin+up*arm,right,badge*.43f,badge*.43f,12);
                        high.Line(pin-right*arm,pin+right*arm,up,badge*.43f,badge*.43f,12);
                        high.Line(pin-up*badge*1.18f,pin+up*badge*1.18f,right,badge*.24f,badge*.24f,5);
                        high.Line(pin-right*badge*1.18f,pin+right*badge*1.18f,up,badge*.24f,badge*.24f,5);
                        flare119(pin+right*badge*.71f,.41f*body119,.46f);
                        break;
                    }
                    case Mark117.Haste:
                    {
                        bool rocket=e.kind=="rocket",rally=e.kind=="rally";
                        if(rocket)
                        {
                            // From the visible previous position to the actual dash endpoint only.
                            // No guessed contact flash. Actual hits already carry the hit event.
                            var start=Ground(new Vector2(row.ox,row.oz));
                            var path=at-start;
                            if(path.sqrMagnitude>.021f)
                            {
                                var a=path.normalized;
                                var b=Vector3.Cross(Vector3.up,a).normalized;
                                var foot=start+path*(.64f*t);
                                for(int j=-1;j<=1;j++)
                                {
                                    var from=foot+b*j*1.13f;var to=at+b*j*.85f;
                                    floor.Line(from,to,b,.14f,1.02f,10);
                                    floor.Line(from,to,b,.03f,.47f*body119,15);
                                    floor.Line(from,to,b,.01f,.16f,14);
                                }
                                for(int j=0;j<4;j++)
                                {
                                    var c=Vector3.Lerp(start,at,.08f+.24f*j)+a*1.14f*t;
                                    float size=(.55f+.14f*j)*body119;
                                    for(int k=-1;k<=1;k+=2)
                                    {
                                        var tip=c+a*size;
                                        var side=c+b*k*size;
                                        floor.Facet(tip,side,c+a*size*.55f,12,.93f,.04f,.39f);
                                        Segment(side,tip,.102f,14,.36f);
                                    }
                                }
                                for(int j=0;j<23;j++)
                                {
                                    float rand=hash119(6+j);
                                    float dist=.71f+hash119(87+j)*1.36f+u*.39f;
                                    var n=(j%2==0?1:-1)*b;
                                    var p=start+path*rand+n*dist+up*hash119(j+97)*1.43f;
                                    var tail=p-a*((.58f+1.78f*rand)*body119);
                                    floor.Line(tail,p,b,.004f,(.048f+.091f*rand)*body119,j%3==0?12:14);
                                    if(j%5==0)flare119(p,.27f*body119,.26f);
                                }
                                for(int k=-1;k<=1;k+=2)
                                {
                                    var from=foot+b*(1.59f*k)+up*.54f;
                                    var to=at+b*(1.31f*k)+up*1.38f;
                                    jet119(from,to,.33f*body119,1.13f,.14f,k);
                                    high.Glow(to,right*1.41f,up*1.15f);
                                    var nose=to+a*.77f;
                                    high.Facet(nose,to+b*.31f,to-b*.31f,12,.99f,.07f,.38f);
                                    flare119(to,.59f*body119,.21f,1.45f);
                                }
                            }
                            float direction=Mathf.Atan2(path.z,path.x);
                            floor.Blade(at,gx119,gz119,2.13f+1.32f*u,direction-1.42f,2.84f,.51f*body119,.19f,.09f,15);
                            break;
                        }
                        float spread=rally?1.19f:.91f;
                        // Broad ripples travel to nearby allies. Personal haste leaves a pair of lean slipstreams.
                        if(rally)
                        {
                            float rr=2.38f+13.45f*out119(t*1.62f);
                            Wash(15.93f,7.01f);
                            for(int j=0;j<8;j++)
                            {
                                float angle=j*.785398f;
                                floor.Blade(at,gx119,gz119,rr,angle+t*.33f,.768f,1.1f*body119,.73f,.05f,15);
                                floor.Blade(at,gx119,gz119,rr-.76f,angle+t*.33f,.742f,.16f,.88f,.14f,14);
                                var n=Rad117(angle);var b=Rad117(angle+1.57f);
                                for(int k=0;k<2;k++)
                                {
                                    var p=at+n*(rr-1.68f-.84f*k);
                                    for(int d=-1;d<=1;d+=2)
                                    {
                                        var f0=p+b*(.72f*d);
                                        floor.Facet(f0,p+n*.72f,p+n*.37f,12,.07f,.93f,.45f);
                                        Segment(f0,p+n*.72f,.104f,14,.54f);
                                    }
                                }
                            }
                            for(int j=0;j<16;j++)Ring(15.88f,j*.3926991f,.32f,.097f,14,.21f);
                        }
                        for(int k=-1;k<=1;k+=2)
                        {
                            var b=right*k;
                            var root=at+b*.92f-up*.22f;
                            var point=at+b*2.68f*spread+up*(.28f+3.11f*u);
                            jet119(root,point,.44f*body119,1.1f,.21f,k);
                            for(int j=0;j<3;j++)
                            {
                                var a=root+b*(.31f*j)+up*(.67f*u-.2f*j);
                                var end=a+b*(1.01f+.48f*j)*body119+up*(1.26f+.36f*j)*body119;
                                high.Facet(a,end,end-b*.38f-up*.83f,12,.01f,.99f,.53f);
                                Dash(a,end,.112f,14,.08f);
                            }
                            floor.Blade(at,gx119,gz119,2.71f+.54f*u,(k==1?0:Mathf.PI)+u,2.73f,.57f*body119,.54f,.04f,15);
                        }
                        var c0=at+up*(.82f+1.32f*u);
                        high.Glow(c0,right*1.62f,up*1.27f,13);
                        for(int j=0;j<2;j++)
                        {
                            var p=c0+up*.69f*j;
                            for(int k=-1;k<=1;k+=2)
                            {
                                var point=p+right*(.81f-.12f*j)*k-up*.62f;
                                high.Facet(p,p-up*.45f,point,12,.92f,.34f,.01f);
                                Dash(point,p,.148f,14,.61f);
                            }
                        }
                        mote119(at,3.89f,.18f,2.55f,12,.33f);
                        break;
                    }
                    case Mark117.Lift:
                    {
                        bool weapon=e.kind=="titanic"||e.kind=="wrathElixir";
                        bool infusion=e.kind=="actualize";
                        var anchor=at+up*(1.61f+.46f*u);
                        float mag=body119;
                        float phase=t*2.31f;
                        floor.Glow(at,gx119*4f,gz119*4f);
                        if(weapon)
                        {
                            bool great=e.kind=="titanic";
                            for(int k=-1;k<=1;k+=2)
                            {
                                var side=right*k;
                                var point=at+side*(.72f+1.24f*mag)+up*(1.11f+.6f*mag);
                                var blade=(up+side*(.14f+.28f*u)).normalized;
                                var cross=Vector3.Cross(camera.transform.forward,blade).normalized;
                                var tip=point+blade*(2.26f*mag);
                                var tail=point-blade*(.64f*mag);
                                high.Glow(point,side*1.48f,up*3.67f);
                                var widest=tail+blade*.47f;
                                for(int d=-1;d<=1;d+=2)
                                {
                                    var wing=widest+cross*((great?.46f:.31f)*d*mag);
                                    high.Facet(tip,wing,tail,12,.96f,d>0?.14f:.61f,.02f);
                                    Dash(wing,tip,.11f,14,0);
                                }
                                seam119(tail-cross*.64f*mag,tail+cross*.64f*mag,.16f);
                                Dash(tail,tail-blade*.72f,.18f,12,.58f);
                                floor.Blade(at,gx119,gz119,3.31f,(k>0?0:Mathf.PI)+phase,2.64f,.93f*mag,1.49f,.15f,15,.58f);
                                if(great)chip119(high,at+side*2.91f+up*1.52f,(up+side*.21f)*1.69f*mag,side*.22f*mag);
                                else for(int j=0;j<3;j++)
                                {
                                    var p=at+side*(1.17f+.52f*j);
                                    var tl=p+up*(1.71f+.63f*hash119(j+1))*mag+side*.69f;
                                    floor.Line(p,tl,right,.58f,.01f,15);
                                }
                            }
                            var size=.87f*mag;
                            var mark=at+up*1.27f;
                            high.Glow(mark,right*1.73f,up*1.72f,13);
                            star119(high,mark,right,up,size,great?4:8,.7854f,12);
                            flare119(mark,.59f*mag,0,1.23f);
                        }
                        else
                        {
                            // Rotating constellations distinguish the arts elixir from stored power.
                            star119(floor,at,gx119,gz119,(infusion?3.68f:3.19f)*mag,infusion?8:6,.34f+t*.64f);
                            sigil119(at,infusion?3.84f:3.22f,phase*.24f,24,.84f,14,4);
                            for(int i1=0;i1<3;i1++)
                            {
                                float a=i1*2.0944f+phase;
                                floor.Blade(at,gx119,gz119,3.44f,a,1.97f,.41f*mag,.39f,.03f,15);
                                var p=at+Rad117(a)*3.31f;
                                chip119(floor,p+up*(.64f+.62f*u),up*.68f*mag,right*.26f*mag);
                            }
                            for(int j=-1;j<=1;j+=2)
                            {
                                Vector3 side=right*j;
                                var p=at+side*(2.51f+.37f*Mathf.Sin(4*t))+up*(1.02f+2.11f*u);
                                var tail=at+side*1.43f;
                                jet119(tail,p,.32f*mag,1f,.38f,j);
                                chip119(high,p,up*.63f*mag,side*.29f*mag);
                                flare119(p,.63f*mag,.2f*j,1.34f);
                                if(infusion)
                                {
                                    Vector3 tip=anchor+side*.84f;
                                    seam119(tip,tip+side*.69f+up*.65f,.13f,.03f);
                                    seam119(tip,tip+side*.47f-up*.41f,.12f,.01f);
                                }
                            }
                            high.Glow(anchor,right*2.91f,up*2.27f,13);
                            if(infusion)crest119(anchor,1.08f*mag,1.57f,.13f);
                            else
                            {
                                star119(high,anchor,right,up,mag*1.06f,6,.52f+t*1.51f);
                                high.Ring(anchor,right,up,1.12f*mag,phase,5.82f,.108f,14,.51f);
                            }
                            flare119(anchor,.64f*mag,.61f,1.23f);
                        }
                        mote119(at,3.96f,.12f,3.81f,19,.73f);
                        break;
                    }
                }
            }
            bottom117.Present(pool,ramp117,3120);
            top117.Present(pool,ramp117,7280);
        }
    }
#endif
}
#endif
