#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        // The same aim, width and contact used by the authoritative hit test.
        // Two dynamic meshes per battlefield, independent of shard/target count.
        sealed class EpicMesh258
        {
            readonly List<Vector3> positions=new List<Vector3>(8192);
            readonly List<Color32> colors=new List<Color32>(8192);
            readonly List<int> indices=new List<int>(12288);
            readonly Mesh mesh;
            readonly MeshRenderer renderer;
            public EpicMesh258(Transform parent,Material material,int order)
            {
                var go=new GameObject("Epic cue");
                go.transform.SetParent(parent,false);
                mesh=new Mesh{name="Epic cue"};mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                renderer=go.AddComponent<MeshRenderer>();
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;renderer.lightProbeUsage=LightProbeUsage.Off;
                renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
                renderer.sharedMaterial=material;renderer.sortingOrder=order;renderer.enabled=false;
            }
            public void Begin(){positions.Clear();uvs.Clear();colors.Clear();indices.Clear();}
            public void End()
            {
                bool any=positions.Count!=0;
                if(any)
                {
                    mesh.Clear();mesh.SetVertices(positions);mesh.SetUVs(0,uvs);mesh.SetColors(colors);mesh.SetTriangles(indices,0,true);
                }
                if(renderer.enabled!=any)renderer.enabled=any;
            }
            public void Dispose(){DestroyOwned(mesh);}
            // Four 64-square procedural alpha tiles. The white texel preserves hard art
            // edges. All soft strokes share the same atlas, material and sorting layers.
            static readonly Vector2 solid=new Vector2(.75f,.75f);
            readonly List<Vector2> uvs=new List<Vector2>(8192);
            public static Texture2D BrushSheet()
            {
                const int n=128;
                var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){
                    name="Epic brushes",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                var pixels=new Color32[n*n];
                for(int j=0;j<n;j++)for(int i=0;i<n;i++)
                {
                    float x=((i&63)-31.5f)/30,y=((j&63)-31.5f)/30;
                    float r2=x*x+y*y;
                    float opacity=1;
                    if(j<64)
                    {
                        float k=Mathf.Max(0,1-r2);
                        if(i<64)opacity=k*k*k;
                        else if(k>0)
                        {
                            float wobble=.72f*Mathf.PerlinNoise(2.7f+x*2,4.1f+y*2)
                                        +.28f*Mathf.PerlinNoise(7.3f+x*6,3.7f+y*6);
                            opacity=Mathf.SmoothStep(0,1,Mathf.Clamp01((wobble-r2*.52f-.09f)*2.05f))*k;
                        }
                        else opacity=0;
                    }
                    else if(i<64)
                    {
                        float t=Mathf.Max(0,1-y*y);
                        opacity=t*t*t*Mathf.Clamp01((1-x*x)*5);
                    }
                    pixels[i+n*j]=new Color32(255,255,255,(byte)(opacity*255+.5f));
                }
                tex.SetPixels32(pixels);tex.Apply(false,true);
                return tex;
            }
            public void Brush(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color start,Color end,int tile)
            {
                if(start.a<=.002f && end.a<=.002f)return;
                float x=(tile==1?.5f:0)+.00390625f,y=(tile==2?.5f:0)+.00390625f;
                const float w=.4921875f;
                uvs.Add(new Vector2(x,y));uvs.Add(new Vector2(x,y+w));
                uvs.Add(new Vector2(x+w,y+w));uvs.Add(new Vector2(x+w,y));
                Put(a,b,c,d,start,end);
            }
            public void Mist(Vector3 p,Vector3 side,Vector3 up,Color col,bool smoke=false)
                =>Brush(p-side-up,p-side+up,p+side+up,p+side-up,col,col,smoke?1:0);
            public void Soft(Vector3 a,Vector3 b,Vector3 axis,float wa,float wb,Color ca,Color cb)
                =>Brush(a-axis*wa,a+axis*wa,b+axis*wb,b-axis*wb,ca,cb,2);
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color start,Color end)
            {
                uvs.Add(solid);uvs.Add(solid);uvs.Add(solid);uvs.Add(solid);
                Put(a,b,c,d,start,end);
            }
            void Put(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color start,Color end)
            {
                int i=positions.Count;
                positions.Add(a);positions.Add(b);positions.Add(c);positions.Add(d);
                colors.Add(start);colors.Add(start);colors.Add(end);colors.Add(end);
                indices.Add(i);indices.Add(i+1);indices.Add(i+2);indices.Add(i);indices.Add(i+2);indices.Add(i+3);
            }
            public void Slash(Vector3 a,Vector3 b,Vector3 axis,float w,float end,Color ca,Color cb)
                =>Quad(a-axis*w,a+axis*w,b+axis*end,b-axis*end,ca,cb);
            public void Kite(Vector3 p,Vector3 axis,Vector3 up,Color tail,Color core)
            {
                Quad(p-up,p-up,p+axis,p-axis,tail,core);
                Quad(p-axis,p+axis,p+up,p+up,core,tail);
            }
            public void Ring(Vector3 center,Vector3 forward,Vector3 side,float r0,float r1,
                float start,float angle,Color c0,Color c1,int steps)
            {
                var prev=forward*Mathf.Cos(start)+side*Mathf.Sin(start);
                for(int i=1;i<=steps;++i)
                {
                    float a=start+i*angle/steps;
                    var d=forward*Mathf.Cos(a)+side*Mathf.Sin(a);
                    Quad(center+prev*r0,center+d*r0,center+d*r1,center+prev*r1,c0,c1);
                    prev=d;
                }
            }
        }
        EpicMesh258 epicFx258,epicFloor258;
        Material epicPaint258;
        int epicCount258;
        NeutralZone163 cinder258,tear258;
        readonly NeutralCast170[] epicCasts258=new NeutralCast170[2];
        readonly Unit[] epicOwners258=new Unit[2];
        static Color Alpha258(Color c,float a){c.a=Mathf.Clamp01(a);return c;}
        static readonly Color edge258=new Color(.13f,.035f,.08f);
        // World offsets in hundredths, sampled from the head attachment of
        // A_Attack and A_Skill_1. Interpolate on the same contact clock as the rig.
        static readonly short[] shootJaw258={807,53,795,50,783,46,770,43,757,39,744,36,730,33,717,30,704,28,690,25,677,23,664,21,651,18,638,17,626,15,614,14,603,12,591,11,581,10,572,10,563,9,555,9,551,9,553,12,567,19,600,35,656,63,707,96,757,134,799,173,829,210,864,253,901,302,932,351,942,368,940,362,938,353,935,343,932,329,927,313,922,294,915,272,906,247,895,218,882,187,867,155,851,123,834,94,821,73,812,59,807,53};
        static readonly short[] breathJaw258={807,53,777,45,744,37,710,29,676,23,643,18,612,14,583,11,558,9,540,8,532,8,572,41,646,122,720,250,767,418,770,608,722,800,632,968,518,1097,411,1179,355,1212,367,1207,380,1202,407,1189,451,1167,517,1130,604,1069,735,951,908,705,1014,346,1018,239,1018,242,1018,249,1018,257,1017,267,1017,278,1017,290,1016,302,1015,314,1014,326,1013,338,1012,349,1012,359,1011,368,1010,374,1010,377,1007,369,1000,353,992,331,981,306,967,278,952,249,935,220,917,191,898,163,879,137,860,112,841,90,826,73,813,59,807,53};
        Vector3 Muzzle258(Unit owner,NeutralCast170 c,float time)
        {
            var p=new Vector3(c.x,Height(c.x,c.z),c.z);
            var jaw=c.skill258=="tide"?wakeJaw258:c.skill258=="breath"?suiJaw258:c.skill258=="gift"?giftJaw258:c.action=="skill"?breathJaw258:shootJaw258;
            float phase=ContactPhase258((time-c.started)/c.duration,c.hit/c.duration,
                c.skill258=="tide"?.5f:c.skill258=="gift"?27f/85:c.skill258=="breath"?1.16f*92/107/3.25f:c.action=="skill"?29f/60:.54f);
            float f=phase*(jaw.Length/2-1);int i=Mathf.Min((int)f,jaw.Length/2-2);float t=f-i;
            float x=Mathf.Lerp(jaw[2*i],jaw[2*i+2],t)*.01f;
            float y=Mathf.Lerp(jaw[2*i+1],jaw[2*i+3],t)*.01f;
            bool left=actors.TryGetValue(owner.id,out var actor)?actor.image.flipX:c.dx<0;
            return p+Vector3.right*(left?-x:x)+viewAngle*Vector3.up*y;
        }
        void InitEpicFx258()
        {
            if(epicFx258!=null)return;
            var shader=Resources.Load<Shader>("Units/HexSummonSprite");
            if(shader==null || !shader.isSupported)return;
            epicPaint258=new Material(shader){name="Epic cue",mainTexture=EpicMesh258.BrushSheet()};
            epicFloor258=new EpicMesh258(scene.transform,epicPaint258,-17400);
            epicFx258=new EpicMesh258(scene.transform,epicPaint258,BattleEffectPool.ImpactOrder-2);
        }
        void ResetEpicFx258()
        {
            epicCount258=0;cinder258=tear258=null;
            if(epicFx258==null)return;
            epicFx258.Begin();epicFx258.End();epicFloor258.Begin();epicFloor258.End();
            epicCasts258[0]=epicCasts258[1]=null;epicOwners258[0]=epicOwners258[1]=null;
        }
        void ReleaseEpicFx258()
        {
            epicFx258?.Dispose();epicFloor258?.Dispose();
            if(epicPaint258!=null){DestroyOwned(epicPaint258.mainTexture);DestroyOwned(epicPaint258);}
        }
        void SyncEpicFx258(Snapshot view)
        {
            if(!offlinePresentation257)return;
            int n=0;
            if(hasNeutralEffects && view.jungle163!=null)
                foreach(var u in view.units)
                {
                    var c=u.nativeCast170;
                    if(!u.alive || c==null || !c.epic258 || c.seq<=0 || c.duration<=0 ||
                       c.hit<=0 || view.time<c.started || view.time>=c.end || u.leash170?.returning==true)continue;
                    epicOwners258[n]=u;epicCasts258[n++]=c;
                    if(n==epicCasts258.Length)break;
                }
            cinder258=tear258=null;
            if(view.jungle163?.zones!=null)
                foreach(var zone in view.jungle163.zones){
                    if(zone.r<=0 || view.time>=zone.end)continue;
                    if(zone.role=="cinder258")cinder258=zone;
                    else if(zone.role=="tear258")tear258=zone;
                }
            bool shot=view.jungle163?.shots?.Length>0 || cinder258!=null || tear258!=null;
            if(n==0 && !shot)
            {
                if(epicCount258>0)ResetEpicFx258();
                return;
            }
            InitEpicFx258();
            if(epicFx258==null)return;
            epicCount258=n+(shot?1:0);
            for(int i=n;i<epicCasts258.Length;i++){epicCasts258[i]=null;epicOwners258[i]=null;}
            PaintEpicFx258(view.time);
        }
        void PaintEpicFx258(float now)
        {
            epicFloor258.Begin();epicFx258.Begin();
            for(int i=0;i<epicCasts258.Length && epicCasts258[i]!=null;i++)
                DrawEpicCast258(epicOwners258[i],epicCasts258[i],now);
            if(cinder258!=null)DrawCinder258(cinder258,now);
            if(tear258!=null)DrawTear258(tear258,now);
            if(current.jungle163?.shots!=null)
                foreach(var shot in current.jungle163.shots)
                    if(shot.speed>0 && shot.id!=null)DrawEpicBolt258(shot,now);
            epicFloor258.End();epicFx258.End();
        }
        void DrawEpicBolt258(NeutralShot163 shot,float now)
        {
            float step=Mathf.Clamp((now-current.time)*shot.speed,0,Mathf.Min(2,Mathf.Max(0,shot.range-shot.traveled)));
            var d=new Vector3(shot.dx,0,shot.dz);
            var p=new Vector3(shot.x,Height(shot.x,shot.z),shot.z)+viewAngle*Vector3.up*2.5f+d*step;
            var side=new Vector3(-d.z,0,d.x);
            var tail=p-d*3.5f;
            for(int i=0;i<epicCasts258.Length && epicCasts258[i]!=null;i++)
            {
                if(epicOwners258[i].id!=shot.owner || epicCasts258[i].shape!="bolt")continue;
                var cast=epicCasts258[i];
                var tip=Muzzle258(epicOwners258[i],cast,cast.started+cast.hit);
                float flight=shot.traveled+step;
                // Anchor launch once so the recovery motion cannot pull the projectile back.
                // Rejoin the unmodified trajectory before the cast record expires.
                const float join=9;
                var aim=p+d*(join-flight);
                tail=flight>=join+3.5f?tail:Vector3.Lerp(tip,aim,(flight-3.5f)/join);
                if(flight<join)p=Vector3.Lerp(tip,aim,flight/join);
            }
            var hue=NeutralColor(shot.element);
            var up=viewAngle*Vector3.up;
            epicFx258.Slash(tail,p,side,.02f,.42f,Alpha258(hue,0),hue);
            epicFx258.Slash(tail,p,up,.01f,.19f,Alpha258(hue,0),Color.white);
            Shine258(p,hue,.77f,.95f);
        }
        void Shine258(Vector3 p,Color hue,float size,float alpha)
        {
            var up=viewAngle*Vector3.up;
            epicFx258.Kite(p,Vector3.right*size,up*size,Alpha258(hue,0),Alpha258(hue,alpha*.78f));
            epicFx258.Kite(p,Vector3.right*(size*.34f),up*(size*1.48f),Alpha258(hue,0),Alpha258(Color.white,alpha));
            epicFx258.Kite(p,Vector3.right*(size*1.48f),up*(size*.16f),Alpha258(Color.white,0),Alpha258(Color.white,alpha));
        }
        // A dark bearing face, translucent middle and a narrow white facet.
        // Use the camera-right axis for readability even on diagonal casts.
        void Spire258(Vector3 foot,Vector3 peak,float scale,Color color,Color lit,float alpha)
        {
            var h=peak-foot;
            var r=Vector3.right*scale;
            var shoulder=foot+h*.54f;
            var seam=shoulder-r*.16f;
            var dark=Alpha258(Color.Lerp(edge258,color,.28f),.94f*alpha);
            var baseTint=Alpha258(Color.Lerp(edge258,color,.72f),alpha*.45f);
            var jewel=Alpha258(color,alpha);
            var edge=Alpha258(lit,alpha);
            epicFx258.Quad(foot-r*.45f,foot+r*.37f,shoulder+r*.74f,shoulder-r,dark,jewel);
            epicFx258.Quad(foot,foot+r*.37f,shoulder+r*.74f,seam,baseTint,dark);
            epicFx258.Quad(shoulder-r,seam,peak,peak,jewel,edge);
            epicFx258.Quad(seam,shoulder+r*.74f,peak,peak,dark,jewel);
            epicFx258.Slash(shoulder-r*.93f,peak,Vector3.right,.068f,.018f,edge,Alpha258(Color.white,alpha));
        }
        static readonly short[] giftJaw258={807,53,812,54,817,55,821,56,826,58,831,60,835,62,840,65,844,67,848,70,852,74,856,77,859,80,863,84,866,87,869,91,871,94,873,97,875,99,876,101,876,102,876,101,875,100,873,96,871,92,866,84,860,73,850,56,834,32,816,7,810,-1,810,-1,810,0,811,1,812,2,813,4,815,5,816,7,817,9,818,11,820,12,821,14,822,16,824,18,825,19,826,21,827,22,828,24,829,25,829,26,830,26,830,26,829,26,828,25,827,25,826,25,825,25,823,24,821,25,818,25,816,25,813,26,810,26,807,27,803,28,800,29,797,30,794,31,792,32,790,33,789,33,790,34,793,37,797,42,800,45,802,47,803,49,804,50,805,51,806,51,806,52,807,52,807,53,807,53,807,53,807,53};
        static readonly short[] suiJaw258={273,624,274,626,275,629,276,634,277,640,278,647,279,653,280,659,282,663,283,664,284,664,286,661,289,657,291,652,294,646,297,641,300,635,303,629,305,624,307,619,307,616,308,611,308,607,309,602,309,598,309,594,309,590,308,587,308,584,308,582,308,580,308,579,307,581,304,586,301,594,297,604,292,614,286,626,281,638,274,650,269,665,264,678,258,690,251,702,245,712,240,721,239,732,239,739,240,743,239,746,237,748,234,750,230,753,226,755,221,758,217,761,213,764,209,767,205,770,202,774,201,776,235,763,322,731,404,707,463,692,471,688,465,688,458,688,451,688,445,688,443,689,443,688,444,688,444,688,444,688,444,688,445,688,445,688,445,688,445,688,446,688,446,688,446,688,446,688,446,688,447,688,447,688,447,688,446,688,446,688,446,688,446,688,445,688,445,688,445,688,445,688,444,688,444,688,444,688,444,688,443,688,443,689,443,688,444,688,444,688,444,688,444,688,444,688,445,688,445,688,445,688,445,688,446,688,446,688,446,688,446,688,446,688,447,688,447,688,446,688,446,688,446,688,446,688,445,688,445,688,445,688,445,688,444,688,444,688,444,688,444,688,443,688,443,689,443,688,444,688,444,688,444,688,444,688,444,688,445,688,445,688,445,688,445,688,446,688,446,688,446,688,446,688,446,688,447,688,447,688,446,688,446,688,446,688,446,688,446,688,445,688,445,688,445,688,444,688,444,688,444,688,444,688,443,688,443,689,439,687,438,685,441,681,446,672,449,662,447,652,439,654,421,661,400,671,377,682,356,693,341,702,337,704,333,700,327,693,320,683,311,672,303,660,294,649,286,637,278,627,271,617,265,610,263,606,263,606,264,608,266,611,267,614,269,618,271,620,273,623,273,624};
        const float circle258=Mathf.PI*2;
        static readonly Color ash258=new Color(.07f,.034f,.12f);
        static readonly Color iris258=new Color(.48f,.24f,.97f);
        static readonly Color lilac258=new Color(.81f,.66f,1);
        static readonly Color pearl258=new Color(1,.97f,1);
        static readonly Color ember258=new Color(1,.30f,.025f);
        static readonly Color saffron258=new Color(1,.68f,.035f);
        static readonly Color noon258=new Color(1,1,.76f);
        static readonly Vector3 east258=Vector3.right;
        static Vector3 Radial258(float p)=>new Vector3(Mathf.Cos(p),0,Mathf.Sin(p));
        static float Wrap258(float x)=>x-Mathf.Floor(x);
        static float Smooth258(float x){x=Mathf.Clamp01(x);return x*x*(3-2*x);}
        static float Peak258(float x)=>4*x*(1-x);
        static Vector3 Bend258(Vector3 a,Vector3 b,Vector3 offset,float x)=>Vector3.LerpUnclamped(a,b,x)+offset*Peak258(x);
        // Vary each tongue's spine and split the tip. Only the ends live in the
        // upper layer. Bodies and weapons stay readable above the ground fire.
        static void Wisp258(EpicMesh258 m,Vector3 root,Vector3 peak,Vector3 side,
            float width,float phase,Color shade,Color tint,Color core,float alpha)
        {
            if(alpha<=.007f)return;
            Vector3 h=peak-root,w=side*width;
            float turn=Mathf.Sin(phase);
            var coal=Alpha258(shade,alpha*.82f);
            m.Mist(root+h*.39f,w*2.93f,h*.88f,Alpha258(tint,.56f*alpha),true);
            m.Mist(root+h*.31f,w*1.32f,h*.49f,Alpha258(core,.77f*alpha));
            var prev=root;float before=.53f;
            var prevEdge=Alpha258(shade,.28f*alpha);var prevHot=Alpha258(core,.94f*alpha);
            for(int j=1;j<=6;j++)
            {
                float k=j/6f;
                float sway=Mathf.Sin(phase-k*6.81f);
                float size=(.53f+.67f*Peak258(k))*(1-k*k);
                var next=root+h*k+w*(sway*k*1.19f+k*k*turn*.85f);
                var edge=Alpha258(Color.Lerp(shade,tint,k*k),(.4f+.53f*Peak258(k))*(1-k*k)*alpha);
                var bright=Alpha258(Color.Lerp(core,tint,k*1.49f),(1-k*k)*alpha);
                m.Soft(prev,next,w,before*1.61f,size*1.61f,prevEdge,edge);
                m.Slash(prev-w*(before*.31f),next-w*(size*.31f),w,before*.33f,size*.33f,prevHot,bright);
                m.Slash(prev+w*(before*.68f),next+w*(size*.68f),w,before*.22f,size*.22f,prevEdge,edge);
                if(j==2)
                    m.Slash(next-w*.45f,next+h*.42f-w*(1.26f+turn*.37f),w,.34f,.012f,coal,Alpha258(tint,.03f*alpha));
                prev=next;before=size;prevEdge=edge;prevHot=bright;
            }
        }
        void DrawCinder258(NeutralZone163 c,float now)
        {
            float age=now-c.at,r=c.r;
            if(age<0||now>=c.end)return;
            var p=new Vector3(c.x,Height(c.x,c.z)+.12f,c.z);
            var up=viewAngle*Vector3.up;
            var x=east258;var z=Vector3.forward;var floor=epicFloor258;
            float a=Mathf.Clamp01((c.end-now)*5);
            float life=Wrap258(age),pulse=(1-life)*(1-life);
            float crest=(1-pulse)*r;
            floor.Ring(p,x,z,0,r,0,circle258,Alpha258(ash258,.79f*a),Alpha258(ash258,.56f*a),40);
            floor.Mist(p,x*r*1.42f,z*r*1.42f,Alpha258(iris258,(.59f+.27f*pulse)*a),true);
            floor.Ring(p,x,z,r*.7f,r,0,circle258,Alpha258(iris258,0),Alpha258(iris258,a*.75f),40);
            floor.Ring(p,x,z,r-.10f,r+.04f,0,circle258,Alpha258(lilac258,.95f*a),Alpha258(pearl258,.63f*a),44);
            if(life<.64f)floor.Ring(p,x,z,crest*.44f,crest,0,circle258,Alpha258(iris258,0),Alpha258(pearl258,pulse*.92f*a),34);
            // Separated lobes of violet flame give the flat hazard volume. One
            // envelope for the landing and each of the three existing burn ticks.
            for(int i=0;i<13;i++)
            {
                float seed=i*2.39996f,elapse=Wrap258(age*(1.04f+.16f*(i%3))+i*.351f);
                var dir=Radial258(seed);
                var baseP=p+dir*(r*(i<7?.73f:i<11?.39f:.15f));
                float flare=Peak258(elapse),height=.86f+2.04f*flare+1.29f*pulse;
                var flame=baseP+up*height+x*(.43f*Mathf.Sin(seed+elapse*4));
                floor.Mist(baseP,x*1.84f,z*.86f,Alpha258(ash258,.81f*a),true);
                Wisp258(floor,baseP,flame,x,.48f+.33f*flare,seed+age*7,ash258,iris258,pearl258,a*(.72f+.25f*flare));
                var spark=baseP+up*(.78f+elapse*4.34f)+x*Mathf.Sin(seed*7+elapse*3)*.91f;
                epicFx258.Kite(spark,x*.082f,up*(.12f+flare*.12f),Alpha258(lilac258,0),Alpha258(pearl258,a*flare));
                if(i<7)
                {
                    var curl=p+dir*(r*(.77f+.12f*elapse));
                    epicFx258.Mist(curl+up*.7f,dir*.9f+x*.67f,up*1.52f,Alpha258(iris258,.48f*a*flare),true);
                    Wisp258(epicFx258,curl,curl+up*(.3f+2.56f*flare)+x*(.48f*dir.x),x,.33f,age*9+seed,
                        new Color(.18f,.12f,.33f),lilac258,pearl258,a*flare*.86f);
                }
            }
        }
        void Gift258(Unit owner,NeutralCast170 c,float now,float age,float t,Vector3 start,Vector3 f,Vector3 s,Vector3 up)
        {
            if(age>=.49f)return;
            var to=new Vector3(c.tx,Height(c.tx,c.tz)+.14f,c.tz);
            var src=Muzzle258(owner,c,now);var m=epicFx258;
            if(age<0)
            {
                Telegraph258(c,start,to,f,s,iris258,t,age,1,true);
                float lit=Smooth258(t*3)*Mathf.Clamp01((1-t)*3);
                m.Mist(src,east258*2.72f,up*2.3f,Alpha258(iris258,.96f*lit));
                m.Mist(src,east258*1.45f,up*1.12f,Alpha258(pearl258,lit));
                for(int j=0;j<9;j++)
                {
                    float p=Wrap258(t*2.6f+j*.618f);
                    var w=Radial258(j*2.4f+t*1.1f);
                    var fire=src+(east258*w.x+up*w.z)*((1-p)*2.35f+.29f);
                    m.Slash(fire,Vector3.Lerp(fire,src,.42f),east258+up*.38f,.014f,.103f,Alpha258(iris258,0),Alpha258(pearl258,lit*Peak258(p)));
                }
                float travel=Smooth258((t-.36f)/.64f);
                if(travel<=0)return;
                var lift=up*(.16f+Mathf.Clamp((src-to).magnitude*.086f,.21f,1.23f));
                var head=Bend258(src,to,lift,travel);
                var prev=head;
                for(int j=1;j<=10;j++)
                {
                    float q=j*.1f,b=1-q;
                    var tip=Bend258(src,to,lift,Mathf.Max(0,travel-.54f*q));
                    var w=tip-prev;var side=east258*Vector3.Dot(w,up)-up*w.x;
                    if(side.sqrMagnitude>.00001f)
                    {
                        side.Normalize();
                        m.Soft(prev,tip,side,1.43f*(b+.12f),1.45f*b,Alpha258(ash258,.94f*(b+.1f)),Alpha258(iris258,.84f*b));
                        m.Slash(prev,tip,side,.42f*(b+.13f),.42f*b,Alpha258(lilac258,b+.1f),Alpha258(iris258,b));
                    }
                    prev=tip;
                }
                m.Mist(head,east258*2.3f,up*2.64f,Alpha258(iris258,.96f));
                Wisp258(m,head-up*.44f,head+up*(1.83f+travel),east258,.72f,travel*13,ash258,lilac258,pearl258,1);
                m.Mist(head,east258*1.39f,up*1.41f,pearl258);
                return;
            }
            float h=age/.49f,left=1-h,spread=1-left*left*left;
            m.Mist(to+up*.62f,east258*6.2f,up*4.7f,Alpha258(lilac258,left*.72f));
            m.Mist(to+up*.49f,east258*3,up*3.74f,Alpha258(pearl258,left*left));
            for(int i=0;i<11;i++)
            {
                var dir=Radial258(i*2.39996f);
                var stem=to+dir*c.radius*(.76f-.16f*(i%3))*spread;
                var peak=stem+up*((2.34f+(i%4)*.94f)*(.63f+Peak258(h)*.56f))+dir*(spread*.55f);
                Wisp258(i%3==0?m:epicFloor258,stem,peak,east258,.72f,age*8+i*1.21f,ash258,iris258,pearl258,left*.78f);
                m.Kite(peak+up*h*.5f,dir*.11f+east258*.068f,up*.24f,Alpha258(lilac258,0),Alpha258(pearl258,left));
            }
        }

        void Exhale258(Unit owner,NeutralCast170 c,float now,float age,float t,Vector3 start,Vector3 f,Vector3 s,Vector3 up)
        {
            if(age>=1.97f)return;
            var mouth=Muzzle258(owner,c,now);
            var end=start+f*c.range;
            var floor=epicFloor258;var m=epicFx258;
            const float lip=6.14f;
            float fade=Smooth258((1.97f-age)/.29f);
            float hot=Smooth258((t-.18f)*2.31f)*Mathf.Clamp01((1.76f-age)/.44f);
            var coal=new Color(.19f,.043f,.026f);
            var dark=new Color(.37f,.086f,.015f);
            if(age<0)Telegraph258(c,start,end,f,s,saffron258,t,age,1,true);
            else floor.Slash(start,end,s,c.width*.5f,c.width*.5f,Alpha258(coal,.19f*fade),Alpha258(dark,.28f*fade));
            // Keep both ends of the true rectangle and the lane divisions on
            // the floor. The lifted front never changes which bodies block it.
            for(int j=0;j<=5;j++)
            {
                var shift=s*((j-2.5f)*c.width/5);
                var bright=Alpha258(noon258,(j==0||j==5?.87f:.34f)*fade);
                floor.Slash(start+shift,end+shift,s,.054f,.069f,bright,bright);
            }
            if(age>=0)floor.Slash(end-s*(c.width*.5f),end+s*(c.width*.5f),f,.086f,.086f,Alpha258(saffron258,fade),Alpha258(saffron258,fade));
            float v=Wrap258(Mathf.Max(0,age)*2),impulse=age<0?0:(1-v)*(1-v);
            float beam=age<0?0:Mathf.Clamp01((1.81f-age)*5)*(.67f+.33f*impulse);
            // White-hot ball on the jaw. The five hovering seeds precede the
            // light, then the rays spring out in parallel on the contact frame.
            m.Mist(mouth,east258*2.42f,up*2.31f,Alpha258(ember258,.86f*hot));
            m.Mist(mouth,east258*1.37f,up*1.28f,Alpha258(noon258,.98f*hot));
            for(int j=0;j<5;j++)
            {
                var shift=s*((j-2)*c.width/5);var tail=start+shift;
                var source=tail+f*lip+up*.87f;
                var dest=end+shift+up*.87f;
                float settle=Smooth258((t-.39f-j*.048f)/.38f);
                var bead=Bend258(mouth,source,up*(.98f+.44f*j),settle);
                float size=(.35f+.25f*settle+.09f*Mathf.Cos(j*4+now*17))*(.49f+.51f*hot);
                if(age<0)
                {
                    float wind=hot*settle;
                    var q=end+shift;
                    floor.Kite(q-f*.8f,f*.68f,s*.32f,Alpha258(saffron258,0),Alpha258(noon258,t));
                    if(settle>0&&settle<1){
                        var behind=Bend258(mouth,source,up*(.98f+.44f*j),Mathf.Max(0,settle-.28f));
                        m.Soft(behind,bead,s,.04f,.61f,Alpha258(ember258,0),Alpha258(saffron258,hot));
                    }
                    Wisp258(m,bead-up*size*.53f,bead+up*(size*2.14f),east258,size*.79f,now*22+j*1.7f,ember258,saffron258,noon258,wind);
                }
                else
                {
                    // Broken, incandescent scorch strokes sit underneath the
                    // lanes. Fragments have stable trajectories across frames.
                    for(int k=0;k<5;k++)
                    {
                        var ground=tail+f*(lip+.96f+(c.range-lip-2)*k*.25f);
                        float sway=Mathf.Sin(j*1.7f+k*3.8f+age*7);
                        floor.Mist(ground,f*1.73f,s*1.16f,Alpha258(coal,.89f*fade),true);
                        floor.Kite(ground+f*(.16f*sway),f*(.91f+sway*.26f),s*.15f,Alpha258(ember258,fade),Alpha258(noon258,.83f*fade));
                        floor.Kite(ground+s*.28f,f*.72f,s*.071f,Alpha258(ember258,.15f*fade),Alpha258(saffron258,.96f*fade));
                    }
                    float width=.117f+.066f*impulse+.015f*Mathf.Sin(age*43+j);
                    float energy=(.89f+.1f*Mathf.Sin(j*6+age*21))*beam;
                    floor.Soft(source,dest,s,1.68f,1.63f,Alpha258(ember258,.87f*energy),Alpha258(ember258,.79f*energy));
                    floor.Soft(source,dest,s,.98f,.87f,Alpha258(saffron258,.96f*energy),Alpha258(ember258,energy));
                    floor.Slash(source,dest,s,width*1.9f,width*1.65f,Alpha258(saffron258,.77f*energy),Alpha258(saffron258,.83f*energy));
                    // Draw the hottest core under actors, a faint hot reflection over them.
                    float white=energy*1.54f;
                    var previous=source;
                    float half=width;
                    for(int k=1;k<=19;k++)
                    {
                        float h=k/19f,rough=Mathf.Sin(h*65+age*36+j*7.7f);
                        var next=Vector3.Lerp(source,dest,h)+s*(rough*.037f);
                        float radius=width*(1+.26f*rough);
                        floor.Slash(previous,next,s,half,radius,Alpha258(noon258,white),Alpha258(noon258,white));
                        previous=next;half=radius;
                    }
                    m.Soft(source,dest,s,.52f,.48f,Alpha258(saffron258,.26f*energy),Alpha258(saffron258,.21f*energy));
                    float surge=Smooth258(Mathf.Min(1,4*v));
                    var surgeP=Vector3.Lerp(source,dest,surge);
                    m.Mist(surgeP,f*2.36f,s*.75f,Alpha258(noon258,.56f*beam*impulse));
                    for(int k=0;k<22;k++)
                    {
                        float phase=Wrap258(age*(1.44f+.35f*(k%3))+k*.61803f+j*.12f);
                        float d=Mathf.Cos(k*51.13f+j*2.15f),w=Peak258(phase);
                        var speck=Vector3.Lerp(source,dest,phase)+s*(.81f*d)+up*(.57f*Mathf.Sin(k*32+phase*4.3f));
                        if(k%3==0)
                        {
                            float r=.053f+.061f*Mathf.Abs(d);
                            floor.Kite(speck,f*r*1.24f,up*r*.83f+s*r*.69f,Alpha258(coal,w*beam),Alpha258(ash258,w*fade));
                        }
                        else
                        {
                            var spark=Alpha258(k%2==1?noon258:saffron258,w*beam);
                            floor.Slash(speck-f*(.46f+d*.37f),speck,s,.006f,.12f,Alpha258(ember258,0),spark);
                            if(k%2==0)floor.Mist(speck,f*1.68f,s*1.01f,Alpha258(k%4==0?saffron258:ember258,.78f*w*beam),true);
                        }
                    }
                }
                float a=age<0?hot*settle:fade*(.81f+.19f*impulse);
                if(age>=0)size*=.57f+.32f*impulse;
                if(age>=0)m.Kite(bead,s*(.73f+.34f*impulse),f*.19f,Alpha258(ember258,0),Alpha258(noon258,a));
                m.Mist(bead,east258*(2+impulse*.65f),up*1.82f,Alpha258(ember258,.92f*a));
                m.Mist(bead,east258*(1.3f+impulse*.38f),up*1.28f,Alpha258(saffron258,a));
                m.Ring(bead,east258,up,0,size,0,circle258,Alpha258(noon258,a),Alpha258(noon258,(age<0?.74f:.14f)*a),10);
                if(age>=0)m.Kite(source,f*1.19f,s*.22f,Alpha258(noon258,.03f*beam),Alpha258(noon258,beam));
            }
        }

        static readonly short[] wakeJaw258={473,597,436,575,400,549,365,522,331,495,298,470,267,445,238,423,212,404,191,388,176,377,170,372,170,369,179,371,203,385,246,417,311,479,387,580,438,657,466,686,489,714,502,728,502,723,503,716,503,709,502,701,501,693,500,684,499,676,497,667,495,658,493,650,491,642,488,634,486,626,483,619,481,613,478,607,476,603,474,600,473,597};
        static readonly Color deep258=new Color(.028f,.06f,.15f);
        static readonly Color sea258=new Color(.05f,.46f,.62f);
        static readonly Color wave258=new Color(.05f,.92f,.94f);
        static readonly Color moon258=new Color(.84f,1,1);
        static readonly Color rime258=new Color(.45f,.7f,1);
        static readonly Color frost258=new Color(.85f,.943f,1);
        static readonly Color slate258=new Color(.102f,.207f,.339f);
        static void Mark258(EpicMesh258 floor,Vector3 foot,float t,float age,Color tint,float a)
        {
            float r=1.48f+1.18f*(1-t);
            var x=east258;var z=Vector3.forward;
            floor.Ring(foot,x,z,r-.21f,r+.13f,0,circle258,Alpha258(deep258,.7f*a),Alpha258(deep258,.91f*a),23);
            floor.Ring(foot,x,z,r-.117f,r+.037f,0,circle258,Alpha258(tint,.92f*a),Alpha258(moon258,a),23);
            if(age>=0)return;
            for(int j=0;j<3;j++)
            {
                float angle=j*2.0944f+.8f*t;
                floor.Ring(foot,x,z,r+.17f,r+.37f,angle,1.94f*t,Alpha258(tint,a),Alpha258(moon258,a),9);
                var dir=Radial258(angle);
                floor.Kite(foot+dir*r,dir*.38f,new Vector3(dir.z,0,-dir.x)*.17f,Alpha258(tint,a),Alpha258(pearl258,a));
            }
        }
        void OceanHaze258(Unit owner,NeutralCast170 c,float now,float age,float t,Vector3 start,Vector3 up,float a)
        {
            var m=epicFx258;var floor=epicFloor258;var x=east258;var z=Vector3.forward;
            var spot=Muzzle258(owner,c,now);var center=start+up*5.11f;
            float hit=age<0?0:Mathf.Clamp01(1-age/.36f);
            float light=t*t*(age<0?1:hit*hit);
            float radius=5.1f+2.06f*hit;
            floor.Mist(start,x*8,z*6.1f,Alpha258(sea258,.62f*a),true);
            floor.Mist(start,x*7.35f,z*5.4f,Alpha258(wave258,(.33f+hit*.48f)*a));
            for(int j=0;j<3;j++)
            {
                float rad=radius*(1+.16f*j);
                floor.Ring(start,x,z*.66f,rad*.85f,rad,j*2.18f+age,1.69f,Alpha258(sea258,0),Alpha258(moon258,.47f*a),19);
            }
            // The centroid follows the moving cyan slit of the existing
            // transformed pose, sampled independently of the actor pivot.
            m.Mist(spot,x*(2.65f+light),up*(2.42f+light),Alpha258(wave258,.78f*light));
            m.Mist(spot,x*2,up*1.09f,Alpha258(moon258,light));
            m.Kite(spot,x*(1.52f+3.08f*light),up*.111f,Alpha258(wave258,0),Alpha258(moon258,light));
            for(int j=0;j<19;j++)
            {
                float k=Wrap258(now*.64f+j*.618f);
                float glow=Peak258(k)*a;
                var dir=Radial258(j*2.39996f-k*.66f);
                var q=center+dir*(5.92f+hit*1.06f)+up*(k*5.44f-2.31f);
                m.Kite(q,x*.087f,up*(.16f+.57f*(j%4==0?1:0)),Alpha258(wave258,0),Alpha258(moon258,glow*.95f));
                if(j%3==0)m.Mist(q,x*.72f,up*.54f,Alpha258(wave258,.56f*glow));
            }
            for(int j=0;j<3;j++)
            {
                float theta=.42f+2.094f*j+age*.7f;
                float rad=5.74f+hit*.4f;
                m.Ring(center,x,up*.9f,rad-.49f,rad,theta,.77f,Alpha258(wave258,0),Alpha258(moon258,a*(.17f+.32f*light)),14);
                m.Ring(center,x,up*.9f,rad-.056f,rad,theta+.25f,.51f,Alpha258(moon258,.15f*a),Alpha258(moon258,.43f*a),7);
            }
        }
        void SeaStrike258(Vector3 foot,Vector3 up,float age,float t,float a,int index)
        {
            var x=east258;var z=Vector3.forward;var m=epicFx258;var floor=epicFloor258;
            float strength=age<0?t:Mathf.Clamp01(1-age/.58f);
            var mark=foot+up*1.28f;
            float center=age<0?1-t:1-strength*strength;
            float radius=1.04f+1.34f*center;
            floor.Mist(foot,x*3.13f,z*3.12f,Alpha258(wave258,.46f*strength));
            // A visible target cue, not a projectile. All selected bodies
            // resolve in the same snapshot. No stale actor or screen-space line.
            for(int j=0;j<2;j++)
            {
                var dir=j==0?1:-1;
                var q=foot+up*(.71f+1.82f*center)+x*radius*dir;
                m.Soft(q-up*1.08f,q+up*1.08f,x,.24f,.27f,Alpha258(wave258,0),Alpha258(moon258,.56f*strength));
                m.Slash(q-up*.19f,q+up*.9f,x,.043f,.027f,Alpha258(moon258,0),Alpha258(moon258,.85f*strength));
            }
            if(age<0)return;
            float decay=strength*strength,flare=Mathf.Clamp01(1-age/.225f);
            floor.Ring(foot,x,z,radius*.37f,radius*1.16f,0,circle258,Alpha258(sea258,.44f*strength),Alpha258(wave258,strength),26);
            m.Mist(mark,x*3.66f,up*3.23f,Alpha258(sea258,.81f*strength),true);
            m.Mist(mark,x*2.69f,up*3,Alpha258(wave258,.89f*decay));
            m.Mist(mark,x*1.55f,up*2.21f,Alpha258(moon258,flare));
            for(int k=0;k<2;k++)
            {
                float flip=k==0?1:-1;
                var point=foot+x*flip*(.3f+center*.62f);
                float width=.04f;
                for(int j=1;j<=9;j++)
                {
                    float phase=j/9f;
                    var offset=x*(flip*radius*Mathf.Sin(phase*2.57f+.1f))+
                        up*(phase*phase*(3.31f+1.26f*center)+.12f);
                    var next=foot+offset;
                    float seam=Peak258(phase)*.34f;
                    m.Slash(point,next,x,width,seam,Alpha258(sea258,.57f*a),Alpha258(wave258,.53f*a));
                    m.Slash(point+x*width*flip,next+x*seam*flip,x,.08f,.047f,Alpha258(moon258,.84f*a),Alpha258(moon258,a*.63f));
                    point=next;width=seam;
                }
                var nick=mark+up*.26f;
                m.Kite(nick,x*(2.84f+center*1.3f)+up*flip*2.36f,x*.22f-up*flip*.26f,Alpha258(wave258,0),Alpha258(moon258,flare));
            }
            for(int j=0;j<12;j++)
            {
                var dir=Radial258(2.39996f*j+index);
                var q=foot+dir*(.22f+center*2.65f)+up*(.38f+center*(1.94f+(j%4)*1.02f)-age*age*5.33f);
                var wing=x*(.12f+.13f*dir.z)+up*.12f;
                m.Quad(q-wing,q+wing,q+up*.47f,q+up*.47f,Alpha258(j%2==0?wave258:moon258,strength),Alpha258(moon258,.17f*strength));
                m.Slash(q-up*.69f,q,x,.015f,.046f,Alpha258(wave258,0),Alpha258(moon258,.83f*strength));
            }
        }
        void DrawCanon258(Unit owner,NeutralCast170 c,float now)
        {
            float age=now-c.started-c.hit,t=Mathf.Clamp01(1+age/c.hit);
            var up=viewAngle*Vector3.up;var f=new Vector3(c.dx,0,c.dz);var s=new Vector3(-f.z,0,f.x);
            var start=new Vector3(c.x,Height(c.x,c.z)+.14f,c.z);
            if(c.skill258=="gift"){Gift258(owner,c,now,age,t,start,f,s,up);return;}
            if(c.skill258=="breath"){Exhale258(owner,c,now,age,t,start,f,s,up);return;}
            bool ice=c.skill258=="surge";
            float span=ice?1.57f:.58f;
            if(c.marked258==null || c.marked258.Length==0 || age>=span || (!ice && c.skill258!="tide"))return;
            float alpha=Mathf.Clamp01((span-age)/.32f);
            if(!ice)OceanHaze258(owner,c,now,age,t,start,up,alpha);
            else
            {
                var center=start+up*5.37f;
                float bright=t*(age<0?1:1-Wrap258(age*2.5f))*.62f+.34f*t;
                epicFx258.Mist(center,east258*5.1f,up*4.15f,Alpha258(rime258,alpha*.62f*bright));
                epicFx258.Mist(center,east258*2.53f,up*1.63f,Alpha258(moon258,alpha*.84f*bright));
                epicFx258.Kite(center,east258*3.67f,up*.118f,Alpha258(rime258,0),Alpha258(moon258,alpha*bright));
            }
            for(int i=0;i<c.marked258.Length && i<(ice?2:3);i++)
            {
                if(!actors.TryGetValue(c.marked258[i],out var actor)||actor.unit==null||!actor.unit.alive)continue;
                var target=actor.unit;
                var foot=new Vector3(target.x,Height(target.x,target.z)+.16f,target.z);
                Mark258(epicFloor258,foot,t,age,ice?rime258:wave258,alpha);
                if(ice)IceStorm258(foot,up,age,t,alpha,i);
                else SeaStrike258(foot,up,age,t,alpha,i);
            }
        }

        void ColumnShard258(Vector3 foot,Vector3 up,float age,int index)
        {
            if(age<-.35f||age>=.33f)return;
            float a=Mathf.Clamp01((.33f-age)/.21f),t=Mathf.Clamp01(1+age/.35f);
            var x=east258;var z=Vector3.forward;var m=epicFx258;var floor=epicFloor258;
            var axis=up*.737f-x*.676f;var normal=up*.676f+x*.737f;
            float interval=age;
            float hit=age<0?0:Mathf.Clamp01(1-interval/.37f);
            var mark=foot+up*.41f;
            floor.Mist(foot,x*3.64f,z*3.73f,Alpha258(deep258,a*.82f),true);
            floor.Mist(foot,x*2.69f,z*2.86f,Alpha258(rime258,a*(.31f+.61f*hit)));
            // Each shard is bound to one point in the existing line.
            if(age<=.135f)
            {
                float local=age;
                float fall=Mathf.Clamp01(1+local/.35f),gone=Smooth258(Mathf.Max(0,local)/.135f);
                float alpha=a*Smooth258(fall*2)*(1-gone);
                var tip=mark+axis*((1-fall*fall)*8.85f);
                float len=(3.68f+.86f*Mathf.Sin(index*2+1))*(1-gone);
                var shoulder=tip+axis*len*.72f;
                var tail=tip+axis*len;
                var line=tip+axis*(len*.067f)+normal*.064f;
                var veil=Alpha258(frost258,.68f*alpha);
                m.Mist(shoulder,normal*2.06f,axis*4.38f,Alpha258(deep258,alpha*.64f),true);
                m.Soft(tip,tail+axis*.85f,normal,.53f,1.87f,Alpha258(moon258,alpha),veil);
                m.Slash(tip,shoulder,normal,.082f,.72f,Alpha258(moon258,alpha),Alpha258(rime258,alpha));
                // Narrow reflected splinters sweep with the shard, not a second hit.
                for(int k=-1;k<=1;k+=2)
                {
                    var dust=normal*(k*1.13f);
                    var nose=tip+dust+axis*(k>0?1.86f:.89f);
                    var top=nose+axis*(len*.54f);
                    m.Slash(nose,top,normal,.009f,.232f,Alpha258(frost258,alpha),Alpha258(deep258,alpha));
                    m.Slash(nose,top-normal*.1f,normal,.015f,.061f,Alpha258(moon258,alpha),Alpha258(rime258,.37f*alpha));
                }
                m.Soft(shoulder,tail+axis*1.24f,normal,1.19f,1.08f,Alpha258(rime258,.76f*alpha),Alpha258(slate258,0));
                m.Slash(tip,shoulder,normal,.027f,.56f,Alpha258(deep258,alpha),Alpha258(deep258,alpha));
                m.Slash(shoulder,tail,normal,.56f,.19f,Alpha258(deep258,alpha),Alpha258(slate258,alpha*.91f));
                m.Slash(line,shoulder-normal*.18f,normal,.035f,.214f,Alpha258(moon258,alpha),Alpha258(slate258,.83f*alpha));
                m.Slash(line,shoulder+normal*.16f,normal,.04f,.084f,Alpha258(frost258,alpha),Alpha258(rime258,alpha*.57f));
                m.Slash(shoulder+normal*.36f,tail,normal,.076f,.02f,Alpha258(frost258,alpha),Alpha258(rime258,.29f*alpha));
                m.Kite(shoulder,normal*.15f,axis*.37f,Alpha258(rime258,0),Alpha258(moon258,alpha));
            }
            for(int k=0;k<8;k++)
            {
                float v=Wrap258((age+1)*1.37f+.61803f*k),glint=Peak258(v)*a*t;
                var dir=Radial258(k*2.39996f-.72f*v+index);
                var q=foot+dir*(1.9f+hit*.88f)+up*((1-v)*4.26f);
                if(k%5==0)m.Mist(q,x*1.83f,up*1.55f,Alpha258(frost258,.33f*glint),true);
                m.Kite(q,normal*.081f,axis*(.17f+hit*.11f),Alpha258(rime258,.17f*glint),Alpha258(moon258,.94f*glint));
            }
            if(age<0)return;
            m.Mist(mark,x*(3+hit),up*2.85f,Alpha258(frost258,.68f*hit));
            float burst=1-hit*hit;
            floor.Ring(foot,x,z,burst*1.23f,burst*2.68f,0,circle258,Alpha258(rime258,0),Alpha258(frost258,.86f*hit),24);
            for(int j=0;j<8;j++)
            {
                var dir=Radial258(j*2.39996f+index);
                var q=foot+dir*(.65f+burst*1.16f);
                var tip=q+up*(.64f+burst*(1.28f+j%3*.82f))+dir*.57f;
                m.Mist(q+up*.71f,x*1.54f,up*1.77f,Alpha258(frost258,.41f*hit),true);
                m.Slash(q,tip,x,.19f,.005f,Alpha258(slate258,hit*.83f),Alpha258(moon258,hit));
                m.Slash(q-x*.12f,tip,x,.068f,.014f,Alpha258(moon258,hit),Alpha258(frost258,hit*.08f));
            }
        }

        // The binding channel and column attack are distinct. Localize the
        // screen-edge vine motif around each actually tracked unit in the arena.
        void IceStorm258(Vector3 foot,Vector3 up,float age,float t,float a,int index)
        {
            var x=east258;var z=Vector3.forward;var floor=epicFloor258;var m=epicFx258;
            float since=age-Mathf.Floor(age/.4f)*.4f;
            float hit=age<0?0:Mathf.Clamp01(1-since/.36f);
            float grow=Smooth258((age+.38f)/.5f);
            float weaken=Smooth258((age-.64f)/.28f);
            var root=foot+up*.18f;
            var dark=new Color(.036f,.055f,.11f);
            var bark=new Color(.20f,.29f,.42f);
            var rim=new Color(.63f,.84f,.97f);
            float light=.12f+.88f*grow;
            floor.Mist(foot,x*3.78f,z*3.06f,Alpha258(deep258,.84f*a*t),true);
            floor.Mist(foot,x*(2.57f+hit),z*2.71f,Alpha258(rime258,(.42f+.56f*hit)*a*t));
            // Four dark, rim-lit creeping tendrils at ground level.
            for(int j=0;j<4;j++)
            {
                var dir=Radial258(.63f+j*1.57f+.11f*index);var side=new Vector3(dir.z,0,-dir.x);
                float reach=4.16f+.7f*Mathf.Cos(j*8);
                float y=t*t*(1-.48f*(1-a));
                var last=foot+dir*reach;
                float width=.016f;
                for(int k=1;k<=9;k++)
                {
                    float s=k/9f;
                    var next=foot+dir*(reach-(reach-.58f)*s*y)+side*(Mathf.Sin(k*.98f+j*.84f+age*2.1f)*.56f*Peak258(s)*y);
                    float stem=.022f+.18f*s*t;
                    floor.Slash(last,next,side,width,stem,Alpha258(dark,t*a),Alpha258(dark,t*a));
                    floor.Slash(last+side*width*.64f,next+side*stem*.64f,side,width*.3f,stem*.27f,Alpha258(rim,a*t),Alpha258(frost258,a*t));
                    last=next;width=stem;
                }
            }
            float height=(3.57f+.24f*hit-.86f*weaken)*grow*a;
            for(int j=0;j<4;j++)
            {
                float start=1.570796f*j+age*.48f;
                float length=(j%2==0?1.15f:.96f);
                float reach=height*length;
                Vector3 prev=Vector3.zero,pr=Vector3.zero;
                for(int k=0;k<=15;k++)
                {
                    float frac=k/15f;
                    float theta=start+frac*3.76f;
                    float rad=(1.56f-.62f*frac+.19f*Mathf.Sin(k*.74f+age*6))*(1.15f-.25f*grow)+frac*frac*frac*.53f;
                    float back=Mathf.Sin(theta);
                    var p=root+x*(Mathf.Cos(theta)*rad)+up*(frac*reach+back*.39f+.27f);
                    var spine=(x*.45f+up*(back*.73f))*(.37f-.24f*frac)*grow;
                    if(k==0){prev=p;pr=spine;continue;}
                    var mesh=back<0?m:floor;
                    float opacity=(.98f-.12f*frac)*a*light;
                    var col=Alpha258(dark,opacity);
                    var gloss=Alpha258(Color.Lerp(rim,moon258,hit),a*light);
                    mesh.Quad(prev-pr*1.38f,prev+pr*1.38f,p+spine*1.38f,p-spine*1.38f,col,col);
                    mesh.Quad(prev-pr*.96f,prev+pr*.65f,p+spine*.65f,p-spine*.96f,Alpha258(bark,opacity),Alpha258(slate258,opacity));
                    mesh.Quad(prev+pr*.29f,prev+pr*.86f,p+spine*.86f,p+spine*.29f,gloss,gloss);
                    if((k+2*j)%6==0)
                    {
                        float flip=Mathf.Cos(theta)<0?-1:1;
                        var tip=p+(x*(.63f*flip)+up*(.51f+.45f*hit))*grow;
                        mesh.Slash(p,tip,x,.23f*grow,.007f,col,gloss);
                        mesh.Slash(p+x*(flip*.12f),tip,x,.095f*grow,0,gloss,Alpha258(pearl258,opacity));
                    }
                    prev=p;pr=spine;
                }
                var curl=prev+x*(j<2?-.58f:.58f)*grow+up*(.26f+.54f*hit)*grow;
                m.Slash(prev,curl,x,.103f*grow,.01f,Alpha258(dark,a*light),Alpha258(moon258,a*.42f*light));
            }
            // A frost wave travels through the knot at each actual damage tick.
            if(age>=0)
            {
                float radius=(1-hit*hit)*2.49f;
                floor.Ring(foot,x,z,radius*.5f,radius,0,circle258,Alpha258(rime258,0),Alpha258(frost258,.78f*hit),25);
                m.Mist(root+up*.91f,x*(2.76f+hit),up*2.32f,Alpha258(rime258,.58f*hit));
                m.Ring(root+up*(.34f+(1-hit)*height),x,up*.29f,1.18f,1.61f,2.02f+age*5,4.1f,Alpha258(rime258,0),Alpha258(moon258,hit*.81f),20);
            }
            for(int j=0;j<14;j++)
            {
                float r=Wrap258(age*1.17f+j*.61803f);
                float glint=a*Peak258(r)*t;
                var dir=Radial258(j*2.39996f+r*.71f);
                var q=foot+dir*(1.65f+.68f*hit)+up*(.7f+4.79f*r);
                m.Kite(q,x*.092f+up*.051f,up*.17f-x*.077f,Alpha258(rime258,0),Alpha258(moon258,glint));
                if(j%5==0)m.Mist(q,x*.68f,up*.62f,Alpha258(rime258,.58f*glint));
            }
        }
        void Column258(Vector3 origin,Vector3 f,Vector3 s,Vector3 up,NeutralCast170 c,float age)
        {
            // The attack remains one line damage query on the first impact.
            // No travel delay is applied along its length.
            for(int j=0;j<5;j++)
            {
                var point=origin+f*(c.range*(.125f+j*.19f))+s*((j%2==0?.35f:-.41f)*.8f);
                ColumnShard258(point,up,age,j);
            }
        }

        static readonly Color nacre258=new Color(1,.835f,.67f);
        static readonly Color shell258=new Color(.84f,.52f,.39f);
        static readonly Color ivory258=new Color(1,1,.91f);
        static readonly Color umber258=new Color(.165f,.091f,.185f);
        static void PearlRay258(EpicMesh258 mesh,Vector3 root,Vector3 dir,Vector3 tangent,float length,float turn,float width,Color color,float alpha)
        {
            var shoulder=root+dir*length*.33f+tangent*(turn*.69f);
            var tail=root+dir*length+tangent*turn*.46f;
            mesh.Slash(root,shoulder,tangent,width,width*.61f,Alpha258(ivory258,alpha),Alpha258(color,.81f*alpha));
            mesh.Slash(shoulder,tail,tangent,width*.61f,.004f,Alpha258(color,.81f*alpha),Alpha258(color,0));
        }
        void DrawTear258(NeutralZone163 c,float now)
        {
            if(now<c.at||now>=c.end)return;
            float elapsed=now-c.at,radius=c.r;
            bool hasTick=elapsed<6;
            float phase=Wrap258(elapsed/3),pulse=1-Mathf.Clamp01(phase*5.4f);
            float a=Mathf.Clamp01((c.end-now)/.28f)*(hasTick?1:1-Smooth258((elapsed-6)/1.24f));
            var p=new Vector3(c.x,Height(c.x,c.z)+.15f,c.z);
            var up=viewAngle*Vector3.up;
            var x=east258;var z=Vector3.forward;
            var floor=epicFloor258;var m=epicFx258;
            // Original footage shows an almost flat warm glint. The fine rim and
            // ticking arc are local free-movement cues, not an extra damage area.
            floor.Ring(p,x,z,0,radius,0,circle258,Alpha258(umber258,.83f*a),Alpha258(umber258,.46f*a),38);
            floor.Ring(p,x,z,radius-.29f,radius,0,circle258,Alpha258(umber258,0),Alpha258(nacre258,.68f*a),36);
            if(hasTick)floor.Ring(p,x,z,radius-.145f,radius+.01f,Mathf.PI/2,-circle258*phase,Alpha258(nacre258,a),Alpha258(ivory258,a),36);
            if(pulse>0)floor.Ring(p,x,z,radius*(1-pulse)*.56f,radius*(1-pulse),0,circle258,Alpha258(shell258,0),Alpha258(ivory258,pulse*a),32);
            float swell=(hasTick?Smooth258((phase-.65f)*2.85f):0)+pulse*.42f;
            var center=p+up*(.34f+.12f*Mathf.Sin(elapsed*4));
            m.Mist(center,x*(3.16f+.53f*swell),up*2.54f,Alpha258(shell258,a*.82f));
            m.Mist(center,x*2.1f,up*1.95f,Alpha258(nacre258,a*(.72f+.27f*swell)));
            for(int j=0;j<4;j++)
            {
                float theta=.28f+j*1.5707963f+Mathf.Sin(elapsed*2.32f+j)*.11f;
                var arm=x*Mathf.Cos(theta)+up*Mathf.Sin(theta);
                var side=x*Mathf.Sin(theta)-up*Mathf.Cos(theta);
                float reach=1.83f+.43f*swell+.2f*Mathf.Sin(j*6+elapsed*2.9f);
                for(int k=-2;k<=2;k++)
                {
                    float curve=k*.19f+.28f;
                    var dir=arm+side*(k*.128f);
                    PearlRay258(m,center,dir,side,reach*(1-.13f*Mathf.Abs(k)),curve,k==0?.22f:.075f,k==0?ivory258:nacre258,(k==0?1:.76f)*a);
                }
                for(int k=0;k<6;k++)
                {
                    float phase0=Wrap258(elapsed*.75f+.382f*k+.134f*j);
                    float shine=Peak258(phase0)*a;
                    var q=center+(arm+side*(k-3)*.17f)*(phase0*2.39f+.11f);
                    m.Slash(Vector3.Lerp(center,q,.39f),q,side,.033f,.005f,Alpha258(nacre258,.74f*shine),Alpha258(nacre258,0));
                    if(k%2==0)m.Kite(q,x*.066f,up*.115f,Alpha258(shell258,0),Alpha258(pearl258,shine));
                }
            }
            m.Mist(center,x*(.93f+swell*.37f),up*(.96f+swell*.64f),Alpha258(ivory258,a));
            if(pulse<=0 || elapsed<1 || !actors.TryGetValue(c.owner,out var source) || source.unit==null)return;
            var owner=source.unit;
            if(!c.intercepted258)
            {
                var to=new Vector3(owner.x,Height(owner.x,owner.z),owner.z)+up*4;
                var prev=Bend258(center,to,up*1.89f,1-pulse);
                float energy=Peak258(pulse)*a;
                m.Mist(prev,x*1.31f,up*1.17f,Alpha258(ivory258,energy));
                for(int j=1;j<=11;j++)
                {
                    float v=j/11f;
                    var q=Bend258(center,to,up*1.89f,Mathf.Max(0,1-pulse-.46f*v));
                    var axis=east258*(Vector3.Dot(q-prev,up))-up*(q.x-prev.x);
                    if(axis.sqrMagnitude>.0001f){
                        axis.Normalize();
                        m.Soft(prev,q,axis,.52f*(1.1f-v),.47f*(1-v),Alpha258(nacre258,(1.1f-v)*energy),Alpha258(nacre258,(1-v)*energy));
                        m.Slash(prev,q,axis,.133f*(1.1f-v),.1f*(1-v),Alpha258(ivory258,(1.09f-v)*energy),Alpha258(pearl258,(1-v)*energy));
                    }
                    prev=q;
                }
            }
            else
            {
                // An intercepted tick scatters locally. No false return trail.
                for(int j=0;j<11;j++)
                {
                    var direction=Radial258(2.39996f*j);
                    var q=center+direction*radius*(1-pulse*pulse)+up*(.47f+Peak258(pulse)*(1.07f+(j%3)*.68f));
                    m.Slash(q-up*.69f,q,x,.035f,.104f,Alpha258(nacre258,0),Alpha258(nacre258,pulse*a));
                    m.Kite(q,x*.12f,up*.36f,Alpha258(nacre258,0),Alpha258(ivory258,pulse*a));
                }
            }
        }

        void DrawEpicCast258(Unit owner,NeutralCast170 c,float now)
        {
            if(!string.IsNullOrEmpty(c.skill258)){DrawCanon258(owner,c,now);return;}
            bool skill=c.action=="skill",dragon=owner.epic163=="dragon";
            float age=now-c.started-c.hit,charge=Mathf.Clamp01(1+age/c.hit);
            float span=skill?.44f:.29f;
            if(age>span)return;
            float left=1-Mathf.Clamp01(age/span);
            var color=dragon?NeutralColor(owner.element163):c.role=="bossIshar"?new Color(.12f,.99f,.89f):
                c.role=="bossSui"?new Color(1,.58f,.12f):new Color(.32f,.7f,1);
            var lit=Color.Lerp(color,Color.white,.72f);
            var f=new Vector3(c.dx,0,c.dz);
            var s=new Vector3(-f.z,0,f.x);
            var p=new Vector3(c.x,Height(c.x,c.z)+.14f,c.z);
            var end=c.shape=="disc"?new Vector3(c.tx,Height(c.tx,c.tz)+.14f,c.tz):p+f*c.range;
            if(c.shape!="bolt")
                Telegraph258(c,p,end,f,s,color,charge,age,left,skill);
            if(dragon)
            {
                var mouth=Muzzle258(owner,c,now);
                float power=age<0?Mathf.SmoothStep(0,1,charge):left*left;
                Shine258(mouth,color,(skill?1.24f:.66f)*power,power);
                if(skill && age<0)
                {
                    for(int j=0;j<7;j++)
                    {
                        float t=Mathf.Repeat(charge*2+j*.271f,1),a=j*2.4f+t;
                        var delta=Vector3.right*Mathf.Cos(a)+viewAngle*Vector3.up*Mathf.Sin(a);
                        var v=mouth+delta*(1-t)*2.9f;
                        epicFx258.Slash(v+delta*.53f,v,s,0,.08f,Alpha258(color,0),Alpha258(lit,t*charge));
                    }
                }
                else if(skill)Breath258(owner,c,mouth,p,f,s,color,lit,age,left);
                return;
            }
            if(!skill && c.role=="bossSami" && c.shape=="line"){Column258(p,f,s,viewAngle*Vector3.up,c,age);return;}
            if(age<0)return;
            float surge=1-left*left,fade=left*left;
            if(c.shape=="disc")
            {
                var top=end+Vector3.up*(11*left);
                epicFx258.Slash(top,end,Vector3.right,.15f,1.34f*left,Alpha258(color,0),Alpha258(color,.57f*left));
                epicFx258.Slash(top,end,Vector3.right,.03f,.44f*left,Alpha258(lit,0),Alpha258(Color.white,.9f*left));
                Shine258(end,lit,left*2.75f,left);
                for(int j=0;j<13;j++)
                {
                    float a=j*2.4f,t=(j*37%11)*.1f;
                    var d=f*Mathf.Cos(a)+s*Mathf.Sin(a);
                    var pivot=end+d*((.13f+surge*.8f)*c.radius*(.47f+t*.5f));
                    var high=pivot+d*(.75f+t*.73f)+Vector3.up*((2+3*t)*Mathf.Sin((1-left)*Mathf.PI));
                    Spire258(pivot,high,(.37f+.50f*t)*left,color,lit,left);
                    var crack=end+d*(c.radius*(.51f+.34f*t))+new Vector3(-d.z,0,d.x)*.63f;
                    var axis=new Vector3(-d.z,0,d.x);
                    var mid=Vector3.Lerp(end,crack,.54f)+axis*(t-.5f);
                    epicFloor258.Slash(end,mid,axis,.19f*left,.15f*left,Alpha258(edge258,left),Alpha258(edge258,left));
                    epicFloor258.Slash(mid,crack,axis,.15f*left,0,Alpha258(edge258,left),Alpha258(color,left));
                    epicFloor258.Slash(end,mid,axis,.072f*left,.043f*left,Alpha258(Color.white,left),Alpha258(color,left));
                    epicFloor258.Slash(mid,crack,axis,.043f*left,0,Alpha258(color,left),Alpha258(lit,left));
                }
            }
            else if(c.shape=="line")
            {
                var root=p+viewAngle*Vector3.up*3;
                epicFx258.Slash(root,end,s,.61f*left,.21f,Alpha258(color,fade*.33f),Alpha258(lit,.79f*fade));
                for(int j=-2;j<=2;j++)
                {
                    float offset=j*c.width*.18f;
                    var to=end+s*offset;
                    epicFx258.Slash(root+s*offset*.62f,to,s,.20f*left,.09f*left,Alpha258(lit,0),Alpha258(Color.white,left));
                    if(skill)for(int k=0;k<3;k++)
                    {
                        float seed=Mathf.Sin(j*7.35f+k*2.543f);
                        float lift=2.7f+seed*1.12f+.49f*k;
                        float reach=.30f+.283f*k+.064f*seed;
                        var foot=Vector3.Lerp(p,to,reach)+s*offset*(1-reach)+s*(seed*.28f);
                        var tip=foot+(f*(1.56f+seed*.5f)+Vector3.up*lift)*(.17f+.83f*(1-Mathf.Pow(left,6)));
                        Spire258(foot,tip,(.62f+seed*.21f)*(.40f+left*.60f),color,lit,left);
                        var flake=Vector3.Lerp(foot,tip,.78f)+s*.63f+Vector3.up*surge;
                        epicFx258.Kite(flake,Vector3.right*.16f,viewAngle*Vector3.up*.48f,Alpha258(lit,0),Alpha258(lit,left));
                    }
                }
                Shine258(end,color,left*(skill?2:1),left);
            }
            else
            {
                float r=c.range*(.65f+.35f*surge);
                float a=c.angle;
                var center=p+Vector3.up*(.35f+surge*.83f);
                epicFx258.Ring(center,f,s,r-2.2f,r,-a*.5f,a,Alpha258(color,0),Alpha258(color,fade*.7f),28);
                epicFx258.Ring(center,f,s,r-.22f,r+.06f,-a*.5f,a,Alpha258(lit,fade),Alpha258(lit,0),28);
                if(skill)
                {
                    // A wave crest sweeps from one edge to the other after simultaneous contact.
                    for(int l=0;l<4;l++)
                    {
                        float spin=(l%2==0?1:-1)*(surge-.5f)*.73f;
                        float start=spin-a*(.29f-l*.026f),arc=a*(.58f-l*.052f);
                        float rr=r*(.59f+l*.094f);
                        var crest=center+Vector3.up*(.26f+l*.4f);
                        epicFx258.Ring(crest,f,s,rr-1.16f,rr,start,arc,Alpha258(color,0),Alpha258(new Color(.04f,.45f,.53f),left*.74f),18);
                        epicFx258.Ring(crest,f,s,rr-.22f,rr+.06f,start,arc,Alpha258(lit,left),Alpha258(Color.white,left*.63f),18);
                    }
                }
                if(skill)for(int j=0;j<16;j++)
                {
                    float t=j/15f-.5f,v=Mathf.Sin(j*8.7f);
                    var d=f*Mathf.Cos(t*a)+s*Mathf.Sin(t*a);
                    var tip=center+d*r+Vector3.up*(surge*(1.35f+v));
                    epicFx258.Slash(tip-d*(2.4f+v),tip,Vector3.up,.03f,.29f,Alpha258(color,0),Alpha258(lit,left));
                }
            }
        }
        void Telegraph258(NeutralCast170 c,Vector3 p,Vector3 end,Vector3 f,Vector3 s,Color hue,float t,float age,float fade,bool skill)
        {
            var mesh=epicFloor258;
            float a=(skill?1f:.72f)*fade;
            var ink=Alpha258(edge258,.75f*a);
            var glow=Alpha258(Color.Lerp(hue,Color.white,.17f+.5f*t),a);
            var fill=Alpha258(Color.Lerp(new Color(.75f,.08f,.08f),hue,.59f),(.11f+.19f*t)*a);
            var hot=Alpha258(hue,(age<0?.35f:.57f)*a);
            var clear=Alpha258(hue,0);
            if(c.shape=="line")
            {
                float w=c.width*.5f;
                var front=Vector3.Lerp(p,end,t);
                mesh.Slash(p,end,s,w,w,fill,fill);
                mesh.Slash(Vector3.Lerp(p,front,.62f),front,s,w,w,clear,hot);
                for(int j=-1;j<=1;j+=2)
                {
                    var delta=s*(w*j);
                    mesh.Slash(p+delta,end+delta,s,.16f,.16f,ink,ink);
                    mesh.Slash(p+delta,end+delta,s,.073f,.073f,glow,glow);
                    mesh.Slash(front+delta*.85f-f,front+delta*.55f,s,.02f,.15f,clear,glow);
                }
                mesh.Slash(end-s*w,end+s*w,f,.12f,.12f,ink,ink);
                mesh.Slash(front-s*w,front+s*w,f,.062f,.062f,glow,glow);
                mesh.Slash(end-s*w,end+s*w,f,.062f,.062f,glow,glow);
                return;
            }
            bool disc=c.shape=="disc";
            var origin=disc?end:p;
            float r=disc?c.radius:c.range,angle=disc?2*Mathf.PI:c.angle,start=-angle*.5f;
            int n=disc?48:24;
            mesh.Ring(origin,f,s,0,r,start,angle,Alpha258(fill,fill.a*.58f),fill,n);
            mesh.Ring(origin,f,s,r-.16f,r+.16f,start,angle,ink,ink,n);
            mesh.Ring(origin,f,s,r-.069f,r+.069f,start,angle,glow,glow,n);
            float sweep=age>=0?r*(1-fade*fade):disc?r*(1-t):r*t;
            mesh.Ring(origin,f,s,Mathf.Max(0,sweep-1.83f),sweep,start,angle,clear,hot,n);
            mesh.Ring(origin,f,s,Mathf.Max(0,sweep-.078f),sweep+.058f,start,angle,hot,glow,n);
            if(disc)
            {
                for(int j=0;j<8;j++)
                {
                    float rad=j*Mathf.PI*.25f+t*.37f;
                    var dir=f*Mathf.Cos(rad)+s*Mathf.Sin(rad);
                    var axis=s*Mathf.Cos(rad)-f*Mathf.Sin(rad);
                    mesh.Kite(origin+dir*(r-.65f),axis*.28f,dir*(j%2==0?.62f:.37f),ink,glow);
                    mesh.Ring(origin,f,s,r*.76f,r*.78f,rad+.12f,.54f,hot,glow,4);
                }
                mesh.Kite(origin,f*.23f,s*1.2f,hot,glow);mesh.Kite(origin,s*.23f,f*1.2f,hot,glow);
            }
            else
            {
                for(int j=-1;j<=1;j+=2)
                {
                    var dir=f*Mathf.Cos(start)+s*(Mathf.Sin(start)*j);
                    var axis=new Vector3(-dir.z,0,dir.x);
                    var rim=p+dir*r;
                    mesh.Slash(p,rim,axis,.16f,.16f,ink,ink);
                    mesh.Slash(p,rim,axis,.07f,.07f,glow,glow);
                }
                if(skill)for(int j=-2;j<=2;j++)
                {
                    var dir=f*Mathf.Cos(angle*j*.18f)+s*Mathf.Sin(angle*j*.18f);
                    mesh.Kite(p+dir*(r-.62f),new Vector3(-dir.z,0,dir.x)*.17f,dir*.42f,ink,glow);
                }
            }
        }
        void Breath258(Unit owner,NeutralCast170 c,Vector3 mouth,Vector3 p,Vector3 f,Vector3 s,Color color,Color lit,float age,float left)
        {
            float travel=1-left*left;
            for(int i=-6;i<=6;i++)
            {
                float angle=c.angle*i/13,rand=Mathf.Sin(i*5.7f);
                var dir=f*Mathf.Cos(angle)+s*Mathf.Sin(angle);
                var side=new Vector3(-dir.z,0,dir.x);
                var tip=p+dir*c.range*(.85f+.08f*rand+.07f*travel)+Vector3.up*(.4f+travel*(.48f+rand*.28f));
                var start=Vector3.Lerp(mouth,tip,.8f*travel);
                if(owner.element163=="electric")
                {
                    var prev=start;
                    for(int k=1;k<=5;k++)
                    {
                        var q=Vector3.Lerp(start,tip,k*.2f)+side*Mathf.Sin(k*3.6f+rand*5+Mathf.Floor(age*28)*1.7f)*.61f;
                        epicFx258.Slash(prev,q,viewAngle*Vector3.up,.19f,.19f,Alpha258(color,.47f*left),Alpha258(color,.41f*left));
                        epicFx258.Slash(prev,q,viewAngle*Vector3.up,.071f,.048f,Alpha258(lit,left),Alpha258(lit,left));
                        prev=q;
                    }
                }
                else
                {
                    bool spike=owner.element163=="earth"||owner.element163=="ice";
                    bool fire=owner.element163=="fire";
                    float drift=Mathf.Sin(i*13.17f+travel*3.6f);
                    var up=viewAngle*Vector3.up;
                    var under=fire?new Color(.86f,.11f,.024f):color;
                    var crest=fire?new Color(1,.78f,.18f):lit;
                    epicFx258.Slash(start,tip,side,.17f,1.06f,Alpha258(color,.12f*left),Alpha258(color,.41f*left));
                    if(spike)
                    {
                        float near=.57f+.13f*Mathf.Cos(i*9.17f);
                        var foot=Vector3.Lerp(p,tip,near);
                        var lead=foot+(dir*(1.64f+rand*.47f)+Vector3.up*(3.37f+1.43f*drift))*(.13f+.87f*(1-Mathf.Pow(left,6)));
                        Spire258(foot,lead,.72f+.21f*rand,color,lit,left);
                        if(i%2==0)Spire258(tip-dir,tip+Vector3.up*(2.7f+drift)*travel,.64f,color,lit,left*.86f);
                        epicFx258.Slash(mouth,foot,up,.23f,.053f,Alpha258(lit,0),Alpha258(lit,left));
                    }
                    else
                    {
                        var toe=Vector3.Lerp(p,tip,.42f+.33f*travel+.094f*rand);
                        var head=Vector3.Lerp(p,tip,.71f+.19f*travel+.12f*drift)+up*(.83f+.56f*rand);
                        var crestTip=tip+up*(1.81f+1.25f*drift)*(fire?1:.63f)+side*drift*.8f;
                        float broad=.91f+.28f*rand;
                        epicFx258.Slash(start,head,side,.27f,broad,Alpha258(under,.02f),Alpha258(under,.61f*left));
                        epicFx258.Slash(toe,head,side,broad*.37f,broad*.81f,Alpha258(color,.04f),Alpha258(crest,.94f*left));
                        epicFx258.Slash(head,crestTip,side,broad*.81f,.017f,Alpha258(crest,.94f*left),Alpha258(under,.31f*left));
                        epicFx258.Slash(head-side*.33f,crestTip,up,.24f,.015f,Alpha258(lit,left),Alpha258(lit,0));
                        var ember=head+up*((1.84f+rand)*travel)+side*(.62f+drift*.47f);
                        epicFx258.Kite(ember,Vector3.right*.19f,dir*(.4f+rand*.25f)+up*.53f,Alpha258(crest,0),Alpha258(lit,left));
                        if(i%2==0)Shine258(crestTip,crest,(.38f+rand*.16f)*left,left);
                    }
                }
            }
            if(owner.element163=="water")epicFx258.Ring(p+Vector3.up*.63f,f,s,c.range*(1-travel)-.15f,
                c.range*(1-travel)+.2f,-c.angle*.5f,c.angle,Alpha258(color,0),Alpha258(lit,left),20);
        }
    }
}
#endif
