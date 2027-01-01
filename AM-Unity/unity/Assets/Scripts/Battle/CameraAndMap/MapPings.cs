using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        int pingInputFrame=-1;
        float nextMapPing;

        bool ReadMapPing(Rect area,Rect mini,Vector2 cursor,bool allowed,bool training)
        {
            float now=Time.unscaledTime;
            if(!battlefield.ChoosingMapPing)
            {
                bool key=Input.GetKeyDown(KeyCode.C);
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
        }
        readonly List<MapPing> mapPings=new List<MapPing>(20);
        static readonly Vector2[] pingDirections={Vector2.zero,new Vector2(-.866f,.5f),Vector2.down,new Vector2(.866f,.5f)};
        static readonly Vector2[] touchPingDirections={Vector2.zero,Vector2.left,Vector2.down,Vector2.right};
        bool touchWheel;
        Vector2 PingAxis(int kind)=>touchWheel?touchPingDirections[kind]:pingDirections[kind];
        static readonly Color[] pingColors={Color.clear,new Color32(255,221,51,255),
            new Color32(255,68,55,255),new Color32(62,162,255,255)};
        static readonly Vector2[] worldOffsets={new Vector2(0,-32),new Vector2(-25,-21),
            new Vector2(25,-21),new Vector2(-32,0),new Vector2(32,0),new Vector2(0,32)};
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

        // Repaints can be suspended while the room clock and the team feed keep running.
        internal void ExpireMapPings()=>ExpireMapPingsAt(Time.unscaledTime);

        void ExpireMapPingsAt(float now)
        {
            if(mapPings.Count==0)return;
            while(mapPings.Count>0 && now-mapPings[0].at>=PingLifetime)mapPings.RemoveAt(0);
        }

        void DrawWorldPings(Rect area,Rect dock)
        {
            if(mapPings.Count==0)return;
            float now=Time.unscaledTime;
            var prior=GUI.color;
            foreach(var ping in mapPings)
            {
                var foot=GroundScreen(area,ping.ground.x,ping.ground.y);
                if(!area.Contains(foot) || dock.Contains(foot))continue;
                var center=new Vector2(Mathf.Clamp(foot.x,area.xMin+16,area.xMax-16),
                    foot.y<area.yMin+52?foot.y+32:foot.y-32);
                // Keep the pin on the exact ground point, and the badge clear of health bars.
                foreach(var offset in worldOffsets)
                {
                    var box=MobileBattleLayout.Centered(foot+offset,31);
                    if(!area.Contains(box.min) || !area.Contains(box.max) || !FreeHud(box,occupiedHud,1))continue;
                    center=box.center;
                    occupiedHud.Add(box);
                    break;
                }
                float age=now-ping.at;
                var color=pingColors[ping.kind];
                color.a=PingAlpha(age);
                Outline(foot,center,color,1.8f);
                PingCircle(foot,9,color);
                DrawPingBadge(center,ping.kind,31,age);
            }
            GUI.color=prior;
        }

        static readonly Vector2[] pingOffsets=PingOffsets();
        static Vector2[] PingOffsets()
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
        Rect PlacePingBadge(Rect area,Vector2 anchor,float size)
        {
            var origin=ClampMapCenter(area,anchor,size);
            var best=origin;
            float clearance=-1;
            foreach(var offset in pingOffsets)
            {
                var center=ClampMapCenter(area,origin+offset*size,size);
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

        void DrawMinimapPings(Rect rect)
        {
            if(mapPings.Count==0)return;
            float now=Time.unscaledTime;
            float size=Mathf.Clamp(rect.width*.14f,16,23);
            int portraits=mapBadgeSpace.Count;
            GUI.BeginGroup(rect);
            foreach(var ping in mapPings)
            {
                var point=MapAnchor(rect,ping.ground.x,ping.ground.y);
                var box=PlacePingBadge(rect,point,size);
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
            if(age>=0 && !ReduceFlashes)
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
