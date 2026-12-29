using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Explicitly saved skill, summoner and recall keys take precedence.
        bool MapPingKeyFree(string hero)=>LayoutKeys(hero,MouseScheme).IndexOf('C')<0;
        string MapPingHint(string hero)=>MapPingKeyFree(hero)?"    长按中键或 C 标记":"    长按中键标记";

        int pingInputFrame=-1;
        float nextMapPing;

        bool ReadMapPing(Rect area,Rect mini,Vector2 cursor,bool allowed,bool training)
        {
            float now=Time.unscaledTime;
            if(!battlefield.ChoosingMapPing)
            {
                bool key=Input.GetKeyDown(KeyCode.C) && Plain53() &&
                    MapPingKeyFree(training?(rulesDuel==null?"chen":duelHero?.id):InputCaster()?.hero);
                if(!allowed || (!key && !Input.GetMouseButtonDown(2)) || Input.GetMouseButton(0) ||
                    Input.GetMouseButton(1) || now<nextMapPing || !area.Contains(cursor))return false;
                bool pan=!key && FreeCamera && !mini.Contains(cursor);
                if(!battlefield.BeginMapPing(area,mini,cursor,key,pan?now+.2f:now))return false;
                CancelPointerDrag();
                ResetCursorAttack();
            }

            if(battlefield.PendingPan(now,cursor,out var start))
            {
                // Moving immediately still pans a free camera from the original press.
                battlefield.CancelMapPing();
                draggingCamera=true;
                lastCameraPointer=start;
                return false;
            }
            pingInputFrame=Time.frameCount;
            if(Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
            {
                battlefield.CancelMapPing();
                return true;
            }
            bool held=battlefield.KeyboardPing?Input.GetKey(KeyCode.C):Input.GetMouseButton(2);
            UpdatePingSelection(cursor,held,now,training);
            return true;
        }

        void UpdatePingSelection(Vector2 cursor,bool held,float now,bool training)
        {
            if(battlefield.UpdateMapPing(cursor,held,now,out int kind,out var ground))
            {
                nextMapPing=now+.25f;
                if(!training)nativeRoom?.SendMapPing(kind,ground.x,ground.y);
            }
        }
    }

    public sealed partial class Battlefield
    {
        const float PingLifetime=5;
        struct MapPing
        {
            public Vector2 ground;
            public float at;
            public int kind;
#if UNITY_STANDALONE_WIN
            public int previousAnchor;
#endif
        }
        readonly List<MapPing> mapPings=new List<MapPing>(20);
        static readonly Vector2[] pingDirections={Vector2.zero,new Vector2(-.866f,.5f),Vector2.down,new Vector2(.866f,.5f)};
        static readonly Vector2[] touchPingDirections={Vector2.zero,Vector2.left,Vector2.down,Vector2.right};
        bool touchWheel;
        Vector2 PingAxis(int kind)=>touchWheel?touchPingDirections[kind]:pingDirections[kind];
        static readonly Color[] pingColors={Color.clear,new Color32(255,221,51,255),
            new Color32(255,68,55,255),new Color32(62,162,255,255)};
        static readonly Vector2[] worldOffsets={new Vector2(0,-32),new Vector2(-25,-21),
            new Vector2(25,-21),new Vector2(-32,0),new Vector2(32,0),new Vector2(0,32)
#if UNITY_STANDALONE_WIN
            ,new Vector2(-31,28),new Vector2(31,28),new Vector2(-44,-36),new Vector2(44,-36),
            new Vector2(-45,27),new Vector2(45,27),new Vector2(0,-62),new Vector2(0,54),
            new Vector2(-60,0),new Vector2(60,0),new Vector2(-42,46),new Vector2(42,46)
#endif
        };
        Texture2D pingGlyphs;
        Vector2 pingOrigin,pingCenter,pingGround;
        float wheelAt;
        int pingChoice;
        internal bool ChoosingMapPing {get;private set;}
        internal bool KeyboardPing {get;private set;}

        internal bool BeginMapPing(Rect area,Rect mini,Vector2 cursor,bool keyboard,float openAt,Rect? touchSafe=null)
        {
            if(current==null || !string.IsNullOrEmpty(current.winner))return false;
            if(mini.Contains(cursor))pingGround=MinimapGround(mini,cursor);
            else if(TryGroundPoint(area,cursor,out var p))pingGround=new Vector2(p.x,p.z);
            else return false;
            pingOrigin=cursor;
            touchWheel=touchSafe.HasValue;
            var safe=touchSafe??area;
            float inset=touchWheel?80:65;
            pingCenter=new Vector2(Mathf.Clamp(cursor.x,safe.xMin+inset,safe.xMax-inset),
                Mathf.Clamp(cursor.y,safe.yMin+(touchWheel?80:69),safe.yMax-(touchWheel?72:55)));
            KeyboardPing=keyboard;
            wheelAt=openAt;
            pingChoice=0;
            ChoosingMapPing=true;
            return true;
        }

        internal bool PendingPan(float now,Vector2 cursor,out Vector2 start)
        {
            start=pingOrigin;
            return now<wheelAt && (cursor-start).sqrMagnitude>25;
        }

        internal void CancelMapPing()=>ChoosingMapPing=false;

        internal bool UpdateMapPing(Vector2 cursor,bool held,float now,out int kind,out Vector2 ground)
        {
            kind=0;
            ground=pingGround;
            if(!ChoosingMapPing)return false;
            var delta=cursor-pingCenter;
            pingChoice=0;
            if(now>=wheelAt && (cursor-pingOrigin).sqrMagnitude>=(touchWheel?144:64) &&
                delta.sqrMagnitude>=(touchWheel?324:144) && (!touchWheel || delta.y<=Mathf.Abs(delta.x)))
            {
                float best=0;
                for(int i=1;i<=3;i++)
                {
                    float score=Vector2.Dot(delta,PingAxis(i));
                    if(score>best){pingChoice=i;best=score;}
                }
            }
            if(held)return false;
            CancelMapPing();
            kind=pingChoice;
            return AddMapPing(kind,ground,now);
        }

        internal bool AddMapPing(int kind,Vector2 ground,float now)
        {
            if(kind<1 || kind>3 || !(Mathf.Abs(ground.x)<=halfX && Mathf.Abs(ground.y)<=halfZ))return false;
            if(mapPings.Count==20)mapPings.RemoveAt(0);
            mapPings.Add(new MapPing{kind=kind,ground=ground,at=now});
            return true;
        }

        void ExpireMapPings(float now)
        {
            while(mapPings.Count>0 && now-mapPings[0].at>=PingLifetime)mapPings.RemoveAt(0);
        }

        void DrawWorldPings(Rect area,Rect dock)
        {
            if(mapPings.Count==0)return;
            float now=Time.unscaledTime;
            ExpireMapPings(now);
            if(mapPings.Count==0)return;
            var prior=GUI.color;
#if UNITY_STANDALONE_WIN
            // Reserve currently rendered operators as well as their nameplates. Never read hidden positions.
            int fixedHud=occupiedHud.Count;
            foreach(var plate in hudPlates)
            {
                if(!plate.hero || !plate.actor.unit.alive || !plate.actor.root.activeSelf)continue;
                var feet=ActorPoint(area,plate.actor,0);
                float height=feet.y-plate.anchor.y;
                if(height<=0)continue;
                float radius=Mathf.Clamp(height*.39f,13,43);
                occupiedHud.Add(new Rect(feet.x-radius,plate.anchor.y,radius*2,height+3));
            }
#endif
            for(int index=0;index<mapPings.Count;index++)
            {
                var ping=mapPings[index];
                var foot=GroundScreen(area,ping.ground.x,ping.ground.y);
                if(!area.Contains(foot) || dock.Contains(foot))continue;
                var center=new Vector2(Mathf.Clamp(foot.x,area.xMin+16,area.xMax-16),
                    foot.y<area.yMin+52?foot.y+32:foot.y-32);
                // The pin always retains the original ground coordinates. Reuse a clear anchor to limit jitter.
#if UNITY_STANDALONE_WIN
                bool placed=false;
                for(int candidate=-1;candidate<worldOffsets.Length;candidate++)
                {
                    if(candidate==ping.previousAnchor)continue;
                    int k=candidate<0?ping.previousAnchor:candidate;
                    var box=MobileBattleLayout.Centered(foot+worldOffsets[k],31);
                    if(!area.Contains(box.min) || !area.Contains(box.max) || !FreeHud(box,occupiedHud,1))continue;
                    center=box.center;
                    occupiedHud.Add(box);
                    placed=true;
                    if(ping.previousAnchor!=k){ping.previousAnchor=k;mapPings[index]=ping;}
                    break;
                }
#else
                foreach(var offset in worldOffsets)
                {
                    var box=MobileBattleLayout.Centered(foot+offset,31);
                    if(!area.Contains(box.min) || !area.Contains(box.max) || !FreeHud(box,occupiedHud,1))continue;
                    center=box.center;
                    occupiedHud.Add(box);
                    break;
                }
#endif
                float age=now-ping.at;
                var color=pingColors[ping.kind];
                color.a=PingAlpha(age);
#if UNITY_STANDALONE_WIN
                if(!placed)
                {
                    // Keep the full signal on the minimap even when all nearby HUD slots are occupied.
                    PingCircle(foot,10,color,2);
                    continue;
                }
#endif
                Outline(foot,center,color,1.8f);
                PingCircle(foot,9,color);
                DrawPingBadge(center,ping.kind,31,age);
            }
#if UNITY_STANDALONE_WIN
            occupiedHud.RemoveRange(fixedHud,occupiedHud.Count-fixedHud);
#endif
            GUI.color=prior;
        }

        void DrawMinimapPings(Rect rect)
        {
            if(mapPings.Count==0)return;
            float now=Time.unscaledTime;
            ExpireMapPings(now);
            float size=Mathf.Clamp(rect.width*.14f,16,23);
            int portraits=mapBadgeSpace.Count;
            GUI.BeginGroup(rect);
            foreach(var ping in mapPings)
            {
                var point=MapAnchor(rect,ping.ground.x,ping.ground.y);
                var box=PlaceMapBadge(rect,point,size);
                mapBadgeSpace.Add(box);
                float age=now-ping.at;
                if(!box.Contains(point))
                {
                    var tint=pingColors[ping.kind];
                    tint.a=PingAlpha(age);
                    Outline(point-rect.position,box.center-rect.position,tint,1.5f);
                    PingCircle(point-rect.position,4,tint);
                }
                DrawPingBadge(box.center-rect.position,ping.kind,size,age);
            }
            GUI.EndGroup();
            mapBadgeSpace.RemoveRange(portraits,mapBadgeSpace.Count-portraits);
        }

        static float PingAlpha(float age)=>Mathf.Clamp01((PingLifetime-age)*3);

        static void PingCircle(Vector2 center,float size,Color tint,float border=0)
        {
            GUI.color=Color.white;
            GUI.DrawTexture(MobileBattleLayout.Centered(center,size),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,tint,border,size*.5f);
        }

        void DrawPingBadge(Vector2 center,int kind,float size,float age)
        {
            if(pingGlyphs==null)pingGlyphs=BuildPingGlyphs();
            float alpha=PingAlpha(age);
            if(age>=0)
            {
                float pulse=Mathf.Repeat(age,1);
                var ring=pingColors[kind];
                ring.a=(1-pulse)*alpha*.85f;
                PingCircle(center,size*(1+1.1f*pulse),ring,1.5f);
            }
            GUI.color=new Color(1,1,1,alpha);
            GUI.DrawTextureWithTexCoords(MobileBattleLayout.Centered(center,size),pingGlyphs,
                new Rect((kind-1)/3f,0,1f/3,1));
        }

        internal void DrawMapPingWheel()
        {
            if(!ChoosingMapPing || Event.current.type!=EventType.Repaint || Time.unscaledTime<wheelAt)return;
            var prior=GUI.color;
            float diameter=touchWheel?142:111;
            PingCircle(pingCenter,diameter,new Color(.035f,.075f,.11f,.86f));
            PingCircle(pingCenter,diameter,new Color(.72f,.88f,1,.5f),1);
            if((pingCenter-pingOrigin).sqrMagnitude>4)PingCircle(pingOrigin,7,Color.white);
            for(int i=1;i<=3;i++)
            {
                var center=pingCenter+PingAxis(i)*(touchWheel?50:38);
                bool chosen=pingChoice==i;
                float size=touchWheel?(chosen?52:44):(chosen?44:35);
                if(chosen)
                {
                    Outline(pingCenter,center,pingColors[i],4);
                    PingCircle(center,size+3,Color.white);
                }
                DrawPingBadge(center,i,size,-1);
            }
            PingCircle(pingCenter,23,HudFrame);
            var d=new Vector2(4,4);
            Outline(pingCenter-d,pingCenter+d,Color.white,1.5f);
            d.x=-4;
            Outline(pingCenter-d,pingCenter+d,Color.white,1.5f);
            GUI.color=prior;
        }

        // Bake all three glyphs once so the flag and punctuation stay crisp regardless of the UI font.
        static Texture2D BuildPingGlyphs()
        {
            const int n=128;
            var atlas=new Texture2D(n*3,n,TextureFormat.RGBA32,true)
                {name="Team map pings",wrapMode=TextureWrapMode.Clamp};
            var pixels=atlas.GetRawTextureData<Color32>();
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                float u=(x+.5f)*64/n-32,v=(y+.5f)*64/n-32,r=Mathf.Sqrt(u*u+v*v);
                bool dot=u*u+(v+15)*(v+15)<21;
                float arc=Mathf.Sqrt(u*u+(v-9)*(v-9));
                bool question=dot || (arc>=5 && arc<=14 && (v>=9 || u>=0)) ||
                    (Mathf.Abs(u)<4.4f && v>=-6 && v<=1);
                bool alert=dot || (v>=-6 && v<=20 && Mathf.Abs(u)<4.4f+v*.08f);
                float wave=v-2*Mathf.Sin(u*.23f);
                bool flag=(u>=-13 && u<=-8 && v>=-18 && v<=18) ||
                    (u>=-9 && u<=16 && wave>=1 && wave<=17);
                for(int i=1;i<=3;i++)
                {
                    bool glyph=i==1?question:i==2?alert:flag;
                    var tint=glyph || (r>26 && r<30)?pingColors[i]:HudFrame;
                    tint.a=Mathf.Clamp01(31.8f-r);
                    pixels[(y*3+i-1)*n+x]=tint;
                }
            }
            atlas.Apply(true,true);
            return atlas;
        }
    }
}
