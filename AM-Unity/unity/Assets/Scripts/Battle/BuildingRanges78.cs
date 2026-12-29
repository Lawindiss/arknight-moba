using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        internal bool ShowAllBuildingRanges78 { get; set; }

        const int ArcCount78=96;
        static readonly Vector2[] Arc78=MakeArc78();
        static Vector2[] MakeArc78()
        {
            var arc=new Vector2[ArcCount78+1];
            for(int i=0;i<ArcCount78;i++)
            {
                float phase=i*(2f*Mathf.PI/ArcCount78);
                arc[i]=new Vector2(Mathf.Cos(phase),Mathf.Sin(phase));
            }
            arc[ArcCount78]=arc[0];
            return arc;
        }

        // The public frame is the only source of building coordinates and live ranges.
        internal bool BuildingRing78(Unit u,Unit me,bool hover,Vector3 point,out Color color)
            =>BuildingRingState78(current,u,me,ShowAllBuildingRanges78,hover,point,out color,out _);

        // Both renderers use this frame alone for P0. A projectile can outlive
        // a range exit or retarget, and can be slowed or cleared in flight.
        internal static bool BuildingRingState78(Snapshot view,Unit u,Unit me,bool showAll,
            bool hover,Vector3 point,out Color color,out float incomingAge)
        {
            color=default;
            incomingAge=-1f;
            if(u==null || me==null || !u.alive || !(u.hp>0) || !(u.range>0) ||
                float.IsInfinity(u.range) || (u.kind!="tower" && u.kind!="base"))return false;
            bool hostile=u.team!=me.team;
            if(hostile && view?.balanceP0==true && me.alive && !string.IsNullOrEmpty(me.id) &&
                !string.IsNullOrEmpty(u.id) && view.flyingProjectiles195!=null)
            {
                foreach(var shot in view.flyingProjectiles195)
                {
                    if(shot==null || shot.kind!="homing" || shot.owner!=u.id || shot.team!=u.team ||
                        shot.to!=me.id || !(shot.launchAt>=0 && shot.launchAt<=view.time))continue;
                    float age=view.time-shot.launchAt;
                    if(incomingAge<0 || age<incomingAge)incomingAge=age;
                }
            }
            if(incomingAge>=0)
            {
                color=new Color32(255,38,70,255);
                return true;
            }
            float dx=u.x-me.x,dz=u.z-me.z,d2=dx*dx+dz*dz;
            float px=u.x-point.x,pz=u.z-point.z,near=u.range+13f;
            if(!showAll && d2>=near*near && !(hover && px*px+pz*pz<25f))return false;
            bool threat=hostile && d2<=u.range*u.range;
            if(u.kind=="base")
            {
                color=u.team=="A"?new Color32(102,212,255,255):new Color32(255,114,92,255);
                color.a=threat?.78f:hostile?.45f:.30f;
            }
            else
            {
                color=threat?new Color32(255,76,76,217):
                    hostile?new Color32(239,163,99,115):new Color32(101,197,221,71);
            }
            return true;
        }

        // Team snapshots already carry the real tower range and attack
        // events. Never infer aggro from proximity or an approaching minion.
        Material rangeDial131;
        bool triedRangeDial131;
        readonly System.Collections.Generic.Dictionary<string,float> personalShots131 =
            new System.Collections.Generic.Dictionary<string,float>(8);
        static readonly int Bearing131=Shader.PropertyToID("_Bearing");
        static readonly int Dial131=Shader.PropertyToID("_Dial");
        int lastEvent131;
        float lastClock131;
        string viewer131;

        void TrackTowerShots131(Unit me)
        {
            if(viewer131!=me.id || current.time<lastClock131)
            {
                personalShots131.Clear();
                lastEvent131=0;
                viewer131=me.id;
            }
            lastClock131=current.time;
            var events=current.events;
            if(events==null || events.Length==0 || events[events.Length-1].id<=lastEvent131)return;
            foreach(var e in events)
            {
                if(e.id<=lastEvent131)continue;
                lastEvent131=e.id;
                if(e.type!="attack" || string.IsNullOrEmpty(e.from))continue;
                if(e.to!=me.id){personalShots131.Remove(e.from);continue;}
                foreach(var building in current.units)
                {
                    if(building==null || building.id!=e.from)continue;
                    if(building.kind=="tower" || building.kind=="base")
                        personalShots131[e.from]=e.time;
                    break;
                }
            }
        }

        bool TryRangeDial131(Rect area,Unit me,bool hover,Vector3 point,float pixels)
        {
            if(!triedRangeDial131)
            {
                triedRangeDial131=true;
                var shader=Resources.Load<Shader>("TowerRange131");
                if(shader!=null && shader.isSupported)
                    rangeDial131=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
                else Debug.LogWarning("Tower range shader unavailable, using solid outlines.");
            }
            if(rangeDial131==null)return false;
            if(!current.balanceP0)TrackTowerShots131(me);
            var start=GUIUtility.GUIToScreenPoint(Vector2.zero);
            var scale=GUIUtility.GUIToScreenPoint(Vector2.one)-start;
            if(scale.x<=0 || scale.y<=0)return false;
            float density=Mathf.Clamp(Screen.height/980f,1f,1.65f);
            bool flat=relief==null;
            GL.PushMatrix();
            try
            {
                GL.LoadPixelMatrix(-start.x/scale.x,(Screen.width-start.x)/scale.x,
                    (Screen.height-start.y)/scale.y,-start.y/scale.y);
                foreach(var u in current.units)
                {
                    if(!BuildingRingState78(current,u,me,ShowAllBuildingRanges78,hover,point,out _,out float age))continue;
                    var center=GroundScreen(area,u.x,u.z);
                    float margin=(u.range+3f)*pixels+12f;
                    if(center.x<area.xMin-margin || center.x>area.xMax+margin ||
                       center.y<area.yMin-margin || center.y>area.yMax+margin)continue;
                    float x=me.x-u.x,z=me.z-u.z;
                    float length=Mathf.Sqrt(x*x+z*z);
                    bool hostile=u.team!=me.team;
                    bool entered=hostile && x*x+z*z<=u.range*u.range;
                    bool incoming=age>=0,locked=incoming;
                    if(!current.balanceP0)
                    {
                        age=personalShots131.TryGetValue(u.id,out float at)?current.time-at:100f;
                        locked=entered && age>=0 && age<1.2f;
                    }
                    float pulse=locked?Mathf.Clamp01(1-age/.46f):0;
                    float dx=point.x-u.x,dz=point.z-u.z;
                    bool marked=hover && dx*dx+dz*dz<25f;
                    float emphasis=marked||incoming?1f:Mathf.Clamp01(1f-Mathf.Abs(length-u.range)/12f);
                    float opacity=hostile?(entered||incoming?1f:.87f):.58f;
                    if(u.kind=="base")opacity*=.85f;
                    if(marked)opacity=Mathf.Max(.92f,opacity);
                    float size=u.range*pixels*scale.x;
                    float inv=1f/Mathf.Max(.001f,length);
                    rangeDial131.SetVector(Bearing131,new Vector4(x*inv,z*inv,
                        locked?3:entered?2:hostile?1:0,pulse));
                    rangeDial131.SetVector(Dial131,new Vector4(density,size,emphasis,opacity));
                    if(!rangeDial131.SetPass(0))return false;
                    // A narrow band limits fill rate. Flat lanes need only three
                    // projections. Sample both rails individually on raised terrain.
                    var right=flat?GroundScreen(area,u.x+u.range,u.z)-center:default;
                    var up=flat?GroundScreen(area,u.x,u.z+u.range)-center:default;
                    float pad=density/Mathf.Max(1f,size);
                    float inner=Mathf.Max(.40f,1f-53f*pad);
                    float outer=Mathf.Min(1.30f,1.003f+19f*pad);
                    Vector2 Project(Vector2 t)=>flat?center+t.x*right+t.y*up:
                        GroundScreen(area,u.x+u.range*t.x,u.z+u.range*t.y);
                    var a=Arc78[0]*inner;var b=Arc78[0]*outer;
                    var pa=Project(a);var pb=Project(b);
                    GL.Begin(GL.QUADS);
                    for(int j=1;j<=ArcCount78;j++)
                    {
                        var c=Arc78[j]*outer;var d=Arc78[j]*inner;
                        var pc=Project(c);var pd=Project(d);
                        GL.TexCoord2(a.x,a.y);GL.Vertex3(pa.x,pa.y,0);
                        GL.TexCoord2(b.x,b.y);GL.Vertex3(pb.x,pb.y,0);
                        GL.TexCoord2(c.x,c.y);GL.Vertex3(pc.x,pc.y,0);
                        GL.TexCoord2(d.x,d.y);GL.Vertex3(pd.x,pd.y,0);
                        a=d;b=c;pa=pd;pb=pc;
                    }
                    GL.End();
                }
            }
            finally {GL.PopMatrix();}
            return true;
        }

        internal void DrawBuildingRanges78(Rect area,Unit me,Rect dock,Rect mini,bool pointer=true)
        {
            if(current?.units==null || !string.IsNullOrEmpty(current.winner) || !me.alive || area.width<1 || area.height<1)return;
            var mouse=Event.current.mousePosition;
            Vector3 point=default;
            bool hover=pointer && area.Contains(mouse) && !dock.Contains(mouse) && !mini.Contains(mouse) &&
                TryGroundPoint(area,mouse,out point);
            float pixels=Mathf.Max(area.height,area.width/camera.aspect)/(2f*camera.orthographicSize);
            if(TryRangeDial131(area,me,hover,point,pixels))return;
            bool opened=false;
            try
            {
                foreach(var u in current.units)
                {
                    if(!BuildingRing78(u,me,hover,point,out var color))continue;
                    var center=GroundScreen(area,u.x,u.z);
                    float margin=(u.range+3f)*pixels;
                    if(center.x<area.xMin-margin || center.x>area.xMax+margin ||
                       center.y<area.yMin-margin || center.y>area.yMax+margin)continue;
                    bool flat=relief==null;
                    var prev=GroundScreen(area,u.x+u.range,u.z);
                    var right=prev-center;
                    var up=flat?GroundScreen(area,u.x,u.z+u.range)-center:default;
                    var border=new Color(.035f,.055f,.08f,color.a*.6f);
                    float width=color.a>.7f?2.25f:1.6f;
                    for(int i=1;i<=ArcCount78;i++)
                    {
                        var t=Arc78[i];
                        var p=flat?center+t.x*right+t.y*up:
                            GroundScreen(area,u.x+t.x*u.range,u.z+t.y*u.range);
                        if(Mathf.Max(p.x,prev.x)>=area.xMin-3 && Mathf.Min(p.x,prev.x)<=area.xMax+3 &&
                           Mathf.Max(p.y,prev.y)>=area.yMin-3 && Mathf.Min(p.y,prev.y)<=area.yMax+3)
                        {
                            if(!opened){BeginIndicator();opened=true;}
                            Stroke(prev,p,width+1.8f,border);
                            Stroke(prev,p,width,color);
                        }
                        prev=p;
                    }
                }
            }
            finally
            {
                if(opened){GL.End();GL.PopMatrix();}
            }
        }
    }
}
