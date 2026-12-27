#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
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
        {
            color=default;
            if(u==null || me==null || !u.alive || !(u.hp>0) || !(u.range>0) ||
                float.IsInfinity(u.range) || (u.kind!="tower" && u.kind!="base"))return false;
            float dx=u.x-me.x,dz=u.z-me.z,d2=dx*dx+dz*dz;
            float px=u.x-point.x,pz=u.z-point.z,near=u.range+13f;
            if(!ShowAllBuildingRanges78 && d2>=near*near && !(hover && px*px+pz*pz<25f))return false;
            bool hostile=u.team!=me.team,threat=hostile && d2<u.range*u.range;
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

        internal void DrawBuildingRanges78(Rect area,Unit me,Rect dock,Rect mini)
        {
            if(current?.units==null || !string.IsNullOrEmpty(current.winner) || !me.alive || area.width<1 || area.height<1)return;
            var mouse=Event.current.mousePosition;
            Vector3 point=default;
            bool hover=area.Contains(mouse) && !dock.Contains(mouse) && !mini.Contains(mouse) &&
                TryGroundPoint(area,mouse,out point);
            float pixels=Mathf.Max(area.height,area.width/camera.aspect)/(2f*camera.orthographicSize);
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
#endif
