using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        readonly List<Actor> radiantActors=new List<Actor>(2);
        readonly List<Daybreak> lances=new List<Daybreak>(2);
        Material dayMaterial;
        void DrawLances(Snapshot view,float elapsed)
        {
            int used=0;
            foreach(var a in radiantActors)
            {
                if(!a.image || !a.image.enabled || !a.root.activeSelf || !a.unit.alive)continue;
                if(!dayMaterial)
                {
                    var shader=Resources.Load<Shader>("SkillFX/BrushPulse");
                    if(!shader)return;
                    dayMaterial=new Material(shader){name="Champion / gilt blade"};
                }
                if(lances.Count==used)lances.Add(new Daybreak(scene.transform,dayMaterial));
                lances[used++].Draw(a,view,elapsed,camera.transform);
            }
            for(int i=used;i<lances.Count;i++)lances[i].Hide();
        }
        void ResetLances()
        {
            radiantActors.Clear();
            foreach(var v in lances)v.Hide();
        }
        void DisposeLances()
        {
            foreach(var v in lances)v.Dispose();
            lances.Clear();
            DestroyOwned(dayMaterial);
        }

        sealed partial class Daybreak
        {
            // Pixel landmarks in the two 24-frame attack strips. Unity samples
            // the same column at each pose tick. Use the sprite pivot at runtime:
            // the basic slash and the solar thrust have different body offsets.
            static readonly Vector2[] Cleave={
                new(221,141),new(216,102),new(184,48),new(131,16),new(93,14),new(85,14),
                new(87,13),new(234,157),new(169,232),new(171,230),new(172,227),new(173,224),
                new(174,223),new(176,222),new(181,218),new(189,211),new(199,200),new(209,185),
                new(216,165),new(220,147),new(221,132),new(221,128),new(221,132),new(222,138)
            };
            static readonly Vector2[] Thrust={
                new(195,202),new(191,208),new(185,213),new(177,216),new(171,217),new(167,218),
                new(166,216),new(170,215),new(238,203),new(242,203),new(243,202),new(243,201),
                new(243,201),new(243,201),new(241,198),new(232,192),new(223,188),new(218,191),
                new(213,195),new(208,197),new(204,200),new(201,202),new(198,202),new(196,202)
            };
            static readonly float[] GuardAngle={0,16,46,78,96,99,99,-5,-44,-44,-43,-42,-41,-40,-37,-32,-26,-18,-10,-4,1,3,1,0};
            readonly BrushImpact.Sheet sheet,rear;
            BrushImpact.Sheet ink;
            internal void Hide(){sheet.Hide();rear.Hide();}
            internal void Dispose(){sheet.Dispose();rear.Dispose();}
            Vector3 side,up;
            static Color Tone(uint code,float a)
            {
                Color c=new Color32((byte)(code>>16),(byte)(code>>8),(byte)code,255);
                c.a=Clamp01(a);return c;
            }
            const uint brass=0xffad27,lemon=0xffdf67,ivory=0xffffdb,rust=0x9d3a0d;
            public Daybreak(Transform parent,Material mat)
            {
                sheet=ink=new BrushImpact.Sheet(parent,mat,"Solar / weapon trace",BattleEffectPool.ImpactOrder+1);
                rear=new BrushImpact.Sheet(parent,mat,"Solar / channel light",2800);
            }
            Vector3 Normal(Vector3 dir)=>up*Vector3.Dot(dir,side)-side*Vector3.Dot(dir,up);
            void Glare(Vector3 p,Vector3 d,float length,float width,Color c)
            {
                if(c.a<.01f)return;
                var x=d*length;var y=Normal(d)*width;
                ink.V(p-x-y,c,-1,-1,2);ink.V(p-x+y,c,-1,1,2);
                int i=ink.V(p+x-y,c,1,-1,2);ink.V(p+x+y,c,1,1,2);ink.Link(i);
            }
            void Point(Vector3 tail,Vector3 tip,float width,uint rgb,float alpha,float flare=.28f)
            {
                if(alpha<.01f)return;
                var q=Normal((tip-tail).normalized)*width;
                var c=Tone(rgb,alpha);var mid=Vector3.Lerp(tail,tip,flare);
                ink.V(tail,c,0,-1,1);ink.V(tail,c,0,1,1);
                int i=ink.V(mid-q,c,.36f,-1,1);ink.V(mid+q,c,.36f,1,1);ink.Link(i);
                i=ink.V(tip,c,1,-1,1);ink.V(tip,c,1,1,1);ink.Link(i);
            }

            // Sample actual packed weapon endpoints from the rendered body when
            // the empowered rig is active, including mirroring and clip scale.
            bool Endpoints(Actor a,int col,out Vector3 guard,out Vector3 tip)
            {
                var feet=a.root.transform.position;
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                var rig=a.idle257;
                if(rig!=null && rig.draw.enabled && rig.last>=0 && a.unit.nearlLight258)
                {
                    var asset=rig.clip;
                    int first=asset.poses[rig.last]+2;
                    Vector3 Edge(int j)
                    {
                        var x=unchecked((short)Short257(asset.bytes,j))+unchecked((short)Short257(asset.bytes,j+4));
                        var y=unchecked((short)Short257(asset.bytes,j+2))+unchecked((short)Short257(asset.bytes,j+6));
                        return rig.draw.transform.TransformPoint(new Vector3(x,y,0)*(.5f*asset.unit))-feet;
                    }
                    tip=Edge(first+8);
                    guard=Vector3.Lerp(Edge(first),tip,.625f);
                    return true;
                }
#endif
                bool basic=a.pose.row==2 || a.pose.row==5;
                var px=(basic?Cleave:Thrust)[col];
                var sp=a.image.sprite;
                float k=sp.rect.height/(256f*sp.pixelsPerUnit);
                var off=new Vector2(px.x,256-px.y)*k-sp.pivot/sp.pixelsPerUnit;
                var body=a.image.transform;
                tip=body.TransformPoint(new Vector3(a.image.flipX?-off.x:off.x,off.y,0))-feet;
                float theta=(basic?GuardAngle[col]:Clamp((203-px.y)*.7f,-11,8))*Deg2Rad;
                guard=tip-(side*Cos(theta)+up*Sin(theta))*k*body.lossyScale.x*(basic?73:65);
                return false;
            }
            // Sweep the leading edge over a curved path from the high guard.
            // End every band precisely on the drawn frame, even under attack speed.
            void Arc(Vector3 hinge,Vector3 tip,float span,float width,float radius,float alpha,uint rgb)
            {
                Vector3 v=(tip-hinge)*radius;
                var w=Normal(v);
                for(int i=0;i<=22;i++){
                    float u=i/22f,angle=(1-u)*span;
                    var offset=(v*Cos(angle)+w*Sin(angle))*(.76f+.24f*u);
                    var edge=offset.normalized*(width*(.2f+.8f*Sin(u*2.6f)));
                    var c=Tone(rgb,alpha*SmoothStep(0,1,u*1.54f));
                    int idx=sheet.V(hinge+offset-edge,c,u,-1,1,.12f);
                    sheet.V(hinge+offset+edge,c,u,1,1,.12f);
                    if(i>0)sheet.Link(idx);
                }
            }
            public void Draw(Actor a,Snapshot view,float elapsed,Transform eye)
            {
                var feet=a.root.transform.position;
                float phase=a.pose.At(elapsed);
                side=eye.right*(a.image.flipX?-1:1);up=eye.up;
                sheet.Start(feet);
                if(a.image.sprite && (a.pose.row==2 || a.pose.row==3))
                {
                    int col=Clamp(a.lastDrawnFrame,0,23);
                    bool lit=Endpoints(a,col,out var h,out var tip);
                    bool slash=a.pose.row==2 && !lit;
                    var d=(tip-h).normalized;
                    var normal=Normal(d);
                    float z=lit?1.24f:1;
                    float t=phase*24;
                    float crest=slash?7:lit?7.45f:8;
                    float warm=SmoothStep(0,1,t/5.5f)*(1-SmoothStep(0,1,(t-crest-1)/5.2f));
                    float flash=SmoothStep(0,1,(t-crest+1.1f)/1.1f)*(1-SmoothStep(0,1,(t-crest)/4.5f));
                    if(slash && col>=7 && col<=12)
                    {
                        var hinge=h-d*1.47f;
                        float span=col==7?1.83f:2.44f;
                        Arc(hinge,tip,span,.69f,.92f,.79f*flash,rust);
                        Arc(hinge,tip,span*.95f,.53f,.94f,.95f*flash,brass);
                        Arc(hinge,tip,span*.88f,.15f,1,.99f*flash,ivory);
                        Arc(hinge,tip,span*.69f,.07f,1.12f,.89f*flash,lemon);
                        for(int k=0;k<7;k++){
                            float angle=(.16f+.31f*k)+.04f*(t-7);
                            var v=d*Cos(angle)+normal*Sin(angle);
                            var q=hinge+v*(Vector3.Distance(tip,hinge)+.28f+.19f*(k%3)+.09f*(t-7));
                            Point(q,q-Normal(v)*(.22f+.19f*(k%4)),.079f,lemon,flash,.53f);
                        }
                    }
                    else if(!slash && flash>.002f)
                    {
                        float power=a.pose.row==3?1:.74f;
                        var lead=tip+d*(power*z*(1.46f+.26f*Min(3,t-crest)));
                        if(a.pose.row==3)
                        {
                            // Paired winglets unfurl from the actual guard.
                            for(int j=0;j<2;j++)
                            {
                                float sign=j==0?-1:1;
                                var quill=h+normal*(sign*(.83f+.96f*flash))-d*(.8f+.48f*flash);
                                var root=h+d*.39f;
                                Point(quill,root,.28f,brass,.85f*flash,.73f);
                                Point(quill,root,.076f,ivory,flash,.68f);
                                Point(quill+normal*.49f*sign+d*.38f,root+d*.48f,.084f,lemon,flash);
                            }
                        }
                        Point(h-d*1.6f,lead,.75f*z,brass,.68f*flash,.61f);
                        Point(h-d*.72f,lead,.27f*z,ivory,.96f*flash,.54f);
                        for(int k=0;k<6;k++){
                            float sign=k%2==0?1:-1;
                            var edge=normal*(sign*(.33f+.205f*(k/2))*z);
                            var n=tip+edge;
                            Point(n-d*(1.82f+.41f*k)+edge*.65f,n+d*(1-.18f*k),.064f+.023f*(k%3),k<2?ivory:lemon,flash);
                        }
                    }
                    Glare((tip+h)*.5f,d,2.36f,.91f,Tone(brass,.61f*warm));
                    Point(h-d*.25f,tip+d*.34f,.155f*z,ivory,warm);
                    Glare(tip,d,1.68f*z,1.36f*z,Tone(brass,.84f*flash));
                    Point(tip-normal*.73f,tip+normal*1.34f,.095f,ivory,flash,.36f);
                }
                DrawDescent(a,view,elapsed,eye);
                sheet.Commit();
            }
        }
    }
}
