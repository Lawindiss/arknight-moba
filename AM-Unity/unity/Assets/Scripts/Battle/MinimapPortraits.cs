using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        internal BattleMedia MinimapMedia { get; set; }
        const float MapDeathDuration=4.2f;
        static readonly Color MapAlly=new Color32(47,224,255,255);
        static readonly Color MapEnemy=new Color32(255,68,60,255);

        struct MapDeath
        {
            public string id,hero,team;
            public float x,z,time;
        }

        struct MapPortrait
        {
            public string hero;
            public Vector2 anchor;
            public Rect bounds;
            public Color edge;
            public bool self,dead;
            public float opacity;
        }

        readonly List<MapDeath> mapDeaths=new List<MapDeath>(10);
        readonly List<MapPortrait> mapPortraits=new List<MapPortrait>(10);
        readonly List<Rect> mapBadgeSpace=new List<Rect>(30);

        static bool IsMapHero(Unit u)=>u.kind=="hero" && !u.trainingDummy176 && u.hero!="trainingDummy176";

        static Unit MapHero(Snapshot view,string id)
        {
            foreach(var u in view.units)
                if(u.id==id && IsMapHero(u))return u;
            return null;
        }

        void ExpireMapDeaths(Snapshot view)
        {
            for(int i=mapDeaths.Count-1;i>=0;i--)
            {
                var death=mapDeaths[i];
                if(view.time-death.time>=MapDeathDuration || MapHero(view,death.id)?.alive==true)
                    mapDeaths.RemoveAt(i);
            }
        }

        void RecordMapDeath(Snapshot view,CombatEvent hit)
        {
            if(string.IsNullOrEmpty(hit.to))return;
            foreach(var death in mapDeaths)if(death.id==hit.to && death.time==hit.time)return;
            // Kill announcements are global. Only a team snapshot can place the victim.
            var victim=MapHero(view,hit.to);
            if(victim==null)
            {
                // A kill can remove vision in the same tick. Never bridge a replay seek.
                if(current==null || current.time>hit.time || view.time-current.time>.35f)return;
                victim=MapHero(current,hit.to);
                if(victim==null || !victim.alive)return;
            }
            else if(victim.alive)return;
            mapDeaths.Add(new MapDeath{id=victim.id,hero=victim.hero,team=victim.team,
                x=victim.x,z=victim.z,time=hit.time});
        }

        Vector2 MapAnchor(Rect rect,float x,float z)=>new Vector2(
            rect.center.x+x/halfX*rect.width*.5f,rect.center.y-z/halfZ*rect.height*.5f);

        void AddMapHero(Rect rect,Unit u,string team,bool self)
        {
            var portrait=new MapPortrait{hero=u.hero,anchor=MapAnchor(rect,u.x,u.z),opacity=1,self=self,
                edge=self?HudSelection:u.team==team?MapAlly:MapEnemy};
            if(self)mapPortraits.Insert(0,portrait);
            else mapPortraits.Add(portrait);
        }

        void LayoutMapPortraits(Rect rect,string team)
        {
            foreach(var death in mapDeaths)
                mapPortraits.Add(new MapPortrait{hero=death.hero,anchor=MapAnchor(rect,death.x,death.z),
                    edge=death.team==team?MapAlly:MapEnemy,dead=true,
                    opacity=Mathf.Clamp01((MapDeathDuration-(current.time-death.time))/.6f)});

            float side=Mathf.Min(rect.width,rect.height);
            float size=Mathf.Round(Mathf.Clamp(side*.145f,14,26));
            mapBadgeSpace.Clear();
            for(int i=0;i<mapPortraits.Count;i++)
            {
                var p=mapPortraits[i];
                float diameter=Mathf.Min(side,size+(p.self?3:p.dead?-2:0));
                p.bounds=PlaceMapBadge(rect,p.anchor,diameter);
                mapBadgeSpace.Add(p.bounds);
                mapPortraits[i]=p;
            }
        }

        static readonly Vector2[] portraitOffsets=PortraitOffsets();
        static Vector2[] PortraitOffsets()
        {
            var offsets=new Vector2[1+8*12];
            int index=1;
            for(int ring=1;ring<=8;ring++)
            for(int j=0;j<12;j++)
            {
                float a=j*(Mathf.PI/6);
                offsets[index++]=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(ring*.25f);
            }
            return offsets;
        }

        // Search near the real position first. Allow the dark outer rims to touch.
        Rect PlaceMapBadge(Rect area,Vector2 anchor,float size)
        {
            float radius=size*.5f;
            Vector2 Clamp(Vector2 v)=>new Vector2(Mathf.Clamp(v.x,area.xMin+radius,area.xMax-radius),
                Mathf.Clamp(v.y,area.yMin+radius,area.yMax-radius));
            var origin=Clamp(anchor);
            var best=origin;
            float clearance=-1;
            foreach(var offset in portraitOffsets)
            {
                var center=Clamp(origin+offset*size);
                float nearest=1;
                foreach(var prior in mapBadgeSpace)
                {
                    float gap=(size+prior.width)*.44f;
                    nearest=Mathf.Min(nearest,(center-prior.center).sqrMagnitude/(gap*gap));
                    if(nearest<=clearance)break;
                }
                if(nearest>=1)return MobileBattleLayout.Centered(center,size);
                if(nearest>clearance){best=center;clearance=nearest;}
            }
            return MobileBattleLayout.Centered(best,size);
        }

        void DrawMapPortraits()
        {
            GUI.color=Color.white;
            foreach(var p in mapPortraits)
            {
                var center=p.bounds.center;
                if((center-p.anchor).sqrMagnitude<=p.bounds.width*p.bounds.width*.25f)continue;
                var edge=p.edge;
                edge.a=p.opacity;
                Outline(p.anchor,center,edge,1.2f);
            }
            for(int i=mapPortraits.Count-1;i>=0;i--)
            {
                var p=mapPortraits[i];
                var center=p.bounds.center;
                float size=p.bounds.width;
                var edge=p.edge;
                edge.a=p.opacity;
                var ink=HudFrame;
                ink.a=p.opacity;
                void Disc(float width,Texture2D texture,Color color)
                {
                    GUI.DrawTexture(MobileBattleLayout.Centered(center,width),texture,
                        ScaleMode.ScaleAndCrop,true,0,color,0,width*.5f);
                }
                Disc(size,Texture2D.whiteTexture,ink);
                Disc(size-2,Texture2D.whiteTexture,edge);
                var icon=MinimapMedia?.VisibleIcon(p.hero);
                if(icon!=null)
                {
                    Disc(size-5,Texture2D.whiteTexture,ink);
                    float tone=p.dead?.48f:1;
                    Disc(size-5,icon,new Color(tone,tone,tone,p.opacity));
                }
                if(!p.dead)continue;
                var d=Vector2.one*(size*.28f);
                var cross=new Color(1,1,1,p.opacity);
                Outline(center-d,center+d,cross,2);
                d.x=-d.x;
                Outline(center-d,center+d,cross,2);
            }
        }
    }
}
