using UnityEngine;

namespace AshLan
{
    // IMGUI uses a scaled, top-left origin. The camera still covers the whole
    // screen. Only controls and panels are inset for a notch or navigation bar.
    internal readonly struct MobileBattleLayout
    {
        public readonly Rect Safe,Dock,Mini,Pad,Attack,Cancel,LastHit,Tower,Zoom,Follow,Reinforce;
        readonly float scale;
        readonly Vector2 arc;
        readonly TouchButtons custom;
        readonly float shopLimit;
        internal float UnitScale=>scale;
        public static Rect Centered(Vector2 p,float size)=>new Rect(p.x-size*.5f,p.y-size*.5f,size,size);
        public static Rect ZoomButton(Rect mini)=>mini.width<=0?default:new Rect(mini.xMax+5,mini.y,33,33);
        public static bool Inside(Rect button,Vector2 p)=>button.width>0 &&
            (button.center-p).sqrMagnitude<=button.width*button.width*.25f;

        public MobileBattleLayout(Rect safe,Rect dock,Rect mini,bool hasReinforcements=false,TouchButtons buttons=null)
        {
            Safe=safe;Dock=dock;Mini=mini;
            scale=Mathf.Min(1,Mathf.Min(safe.width/760f,(dock.y-safe.y)/309f));
            float s=scale;
            var at=new Vector2(safe.xMax-76*s,dock.y-52*s);
            arc=at;
            custom=buttons;
            shopLimit=dock.y-157*s;
            Attack=Centered(at,88*s);
            LastHit=Centered(at+new Vector2(-83,12)*s,49*s);
            Tower=Centered(at+new Vector2(12,-82)*s,49*s);
            Cancel=Centered(at+new Vector2(-145,-204)*s,54*s);
            Pad=Centered(new Vector2(safe.x+108*s,dock.y-74*s),134*s);
            if(buttons!=null)
            {
                Pad=buttons.Apply(0,Pad,safe,dock,s);
                Attack=buttons.Apply(1,Attack,safe,dock,s);
                LastHit=buttons.Apply(2,LastHit,safe,dock,s);
                Tower=buttons.Apply(3,Tower,safe,dock,s);
                Cancel=buttons.Apply(4,Cancel,safe,dock,s);
            }
            Zoom=ZoomButton(mini);
            Follow=mini.width<=0?default:new Rect(Zoom.x,Zoom.yMax+5,33,33);
            Reinforce=default;
            if(hasReinforcements)
            {
                var shop=Shop;
                // Keep the shop and attribute shortcut together in either map size.
                Reinforce=shop.y<mini.yMax ? new Rect(shop.x,shop.yMax+5,76,shop.height)
                    : new Rect(Attributes.xMax+5,shop.y,76,shop.height);
            }
        }

        public Rect Skill(int slot)
        {
            var d=slot==0?new Vector2(-152,-29):slot==1?new Vector2(-106,-111):
                slot==3?new Vector2(-202,-106):new Vector2(-13,-160);
            return Place(5+slot,Centered(arc+d*scale,(slot==2?66:61)*scale));
        }

        Rect Place(int index,Rect button)=>custom==null?button:custom.Apply(index,button,Safe,Dock,scale);

        internal Rect Button(int index)
        {
            switch(index)
            {
                case 0:return Pad;
                case 1:return Attack;
                case 2:return LastHit;
                case 3:return Tower;
                case 4:return Cancel;
                default:return index<9?Skill(index-5):index<11?Summon(index-9):Utility(index-11);
            }
        }

        // Only the stick and thumb arc use this baseline. The open area
        // between them stays available for world taps.
        public static Rect BattleAnchor(Rect safe)=>new Rect(safe.center.x,safe.yMax-62,0,0);
        public Rect Summon(int slot)=>Place(9+slot,Centered(arc+new Vector2(-188+61*slot,66)*scale,52*scale));
        public Rect Utility(int slot)=>Place(11+slot,Centered(arc+new Vector2(-293+49*slot,69)*scale,41*scale));
        public Rect Shop=>Mini.yMax+78<shopLimit
            ?new Rect(Mini.x,Mini.yMax+21,62,46):new Rect(Zoom.x,Follow.yMax+6,62,46);
        public Rect Attributes=>new Rect(Shop.xMax+5,Shop.y,48,Shop.height);
        public Rect Menu=>new Rect(Safe.xMax-56,Safe.y+6,50,36);
        public static Rect SignalButton(Rect safe)=>new Rect(safe.xMax-54,safe.y+52,46,46);
        public Rect Signal=>SignalButton(Safe);
        public Rect Expand=>new Rect(Menu.x-68,Menu.y,62,36);
        public Rect Score=>new Rect(Safe.center.x-80,Menu.y,160,33);
        public bool PanelButton(Vector2 p)=>Shop.Contains(p) || Attributes.Contains(p) || Reinforce.Contains(p) || Menu.Contains(p) ||
            Expand.Contains(p) || Score.Contains(p);

        // Give the thumb a little room outside the painted rim. Never take a
        // press from a visible neighbour, including the circular level-up icon.
        public int SpellAt(Vector2 p,int skills,bool extended,bool learn,out bool summon)
        {
            summon=false;
            if(!Safe.Contains(p) || Dock.Contains(p) || Mini.Contains(p) || Zoom.Contains(p) ||
                Follow.Contains(p) || Inside(Attack,p) || StickZone(p))return -1;
            if(extended && (PanelButton(p) || Inside(LastHit,p) || Inside(Tower,p) ||
                Inside(Utility(0),p) || Inside(Utility(1),p)))return -1;
            if(learn)for(int i=0;i<Mathf.Min(3,skills);i++)if(Inside(Learn(i),p))return -1;
            int slot=-1;
            float nearest=float.PositiveInfinity;
            for(int i=0;i<skills+(extended?2:0);i++)
            {
                bool lower=i>=skills;
                var button=lower?Summon(i-skills):Skill(i);
                float radius=button.width*.5f;
                float distance=(p-button.center).sqrMagnitude/(radius*radius);
                if(distance>1.21f*1.21f || distance>=nearest)continue;
                nearest=distance;
                summon=lower;
                slot=lower?i-skills:i;
            }
            return slot;
        }

        public Rect Learn(int slot)
        {
            var r=Skill(slot);
            float s=r.width/(slot==2?66:61);
            return Centered(r.center+new Vector2(-30,-27)*s,28*s);
        }

        public Rect Portrait(int slot)
        {
            float size=46*scale;
            // Above the skill arc, leaving room on the right for signals.
            // The compact duel viewport has no score or menu in this row.
            float y=Mathf.Min(Dock.y-283*scale,Mathf.Max(Safe.y+49+size*.5f,Dock.y-312*scale));
            float right=y-size*.5f<Safe.y+43 && Dock.width==0?153:86;
            return Centered(new Vector2(Safe.xMax-right-slot*53*scale,y),size);
        }

        public bool StickZone(Vector2 p)
        {
            if(!Safe.Contains(p) || Mini.Contains(p) || Dock.Contains(p) || Zoom.Contains(p) || Follow.Contains(p))return false;
            // Capture only on the visible joystick. A captured finger can
            // still move beyond the rim and pull the base along with it.
            return Inside(Pad,p);
        }

        public static Vector2 ToGui(Vector2 pixel,float height,float scale)=>
            new Vector2(pixel.x/scale,(height-pixel.y)/scale);

        public static Rect SafeArea(Rect area,Rect pixels,float height,float scale)
        {
            var topLeft=ToGui(new Vector2(pixels.xMin,pixels.yMax),height,scale);
            var bottomRight=ToGui(new Vector2(pixels.xMax,pixels.yMin),height,scale);
            float left=Mathf.Max(area.xMin,topLeft.x),top=Mathf.Max(area.yMin,topLeft.y);
            float right=Mathf.Min(area.xMax,bottomRight.x),bottom=Mathf.Min(area.yMax,bottomRight.y);
            return left<right && top<bottom?Rect.MinMaxRect(left,top,right,bottom):area;
        }

        public static Rect Panel(Rect area,Rect safe)=>Rect.MinMaxRect(
            Mathf.Max(area.x+14,safe.xMin),Mathf.Max(area.y+12,safe.yMin),
            Mathf.Min(area.xMax-14,safe.xMax),Mathf.Min(area.yMax-12,safe.yMax));
    }

    internal enum MobileAction { None, Aim, Cast, Cancel, Attack, Minimap, Field, Zoom, Follow, Learn, Summon, Recall, Restore,
        MapHold, PingWheel, PingRelease }

    // Android can lose focus without a pause (e.g. the keyboard), or pause
    // before focus changes. Resume controls only once both have cleared.
    internal struct MobileInputGate
    {
        bool unfocused;
        public bool Paused {get;private set;}
        public bool Blocked=>unfocused || Paused;
        public bool Update(bool pauseEvent,bool blocked)
        {
            bool before=Blocked;
            if(pauseEvent)Paused=blocked;
            else unfocused=blocked;
            return before!=Blocked;
        }
    }

    internal readonly struct BattleTouch
    {
        public readonly int id;
        public readonly TouchPhase phase;
        public readonly Vector2 point;
        public BattleTouch(int id,TouchPhase phase,Vector2 point)
        {
            this.id=id;this.phase=phase;this.point=point;
        }
    }

    // Each finger is captured only on Began. Iteration order can change every
    // frame and Android can drop a finger without delivering its final phase.
    internal sealed class MobileTouchState
    {
        const float DragThreshold=10,AimRange=52;
        int moveId=-1,skillId=-1,attackId=-1,mapId=-1,panId=-1;
        int portraitId=-1;
        public string PressedPortrait {get;private set;}
        const float MapHoldTime=.3f;
        float holdStart;
        bool mapDrag,mapWheel;
        public bool FromSignal {get;private set;}
        public Vector2 MapTarget {get;private set;}
        public bool HoldingMap=>mapId>=0 && !mapDrag && !mapWheel;
        public float MapProgress(float now)=>Mathf.Clamp01((now-holdStart)/MapHoldTime);
        Vector2 panStart,panLast;
        public Vector2 PanDelta {get;private set;}
        public bool Panning {get;private set;}
        Vector2 attackOrigin;
        float lastStickSample,lastSkillSample,lastAttackSample,skillPressedAt;
        const float QuickTapWindow=.22f,DescriptionDelay=.5f;
        public bool InspectOnly {get;private set;}
        public bool ShowingDescription=>CapturingSkill && !dragged && lastSkillSample-skillPressedAt>=DescriptionDelay;
        public void InspectSkill() => InspectOnly=true;
        public bool QuickAim=>CapturingSkill && !dragged && Time.unscaledTime-skillPressedAt<=QuickTapWindow;
        public bool QuickTap {get;private set;}
        const float SampleGrace=.09f;
        const float SkillDrag=6,SkillReturn=4;
        // Player preferences survive a gesture reset and are shared with
        // the practice screen. They never change the initial hit areas.
        public bool FixedStick {get;set;}
        public bool CompactAim {get;set;}
        public Vector2 StickCenter {get;private set;}
        public bool Steering=>moveId>=0;
        public bool NewStick {get;private set;}
        public bool Attacking=>attackId>=0;
        public int AttackKind {get;private set;}
        public bool AttackStarted {get;private set;}
        public bool AttackReleased {get;private set;}
        public bool AttackAiming {get;private set;}
        public bool AttackCancel {get;private set;}
        public const float AttackRadius=54;
        public Vector2 AttackDrag {get;private set;}
        Vector2 pressed;
        bool dragged,waitForRelease;
        public Vector2 Move {get;private set;}
        public Vector2 Point {get;private set;}
        bool wardPressP0;
        internal Vector2? FieldPreviewP0=>wardPressP0 && panId>=0?panStart:(Vector2?)null;
        public Vector2 Delta {get;private set;}
        public int Slot {get;private set;}
        public bool Dragging=>skillId>=0 && dragged;
        public bool CapturingSkill=>skillId>=0;
        public bool Summoning {get;private set;}
        public float DragRadius {get;private set;}=AimRange;
        // A long line amplifies small thumb movements. Keep the raw point for
        // cancel zones, but use the same steady heading for preview and cast.
        internal bool SpearAim {get;set;}
        Vector2 spearDelta;
        internal Vector2 DialDelta=>SpearAim?spearDelta:Delta;
        public Vector2 AimDelta=>DialDelta*(AimRange/DragRadius);
        public bool CanCast(MobileBattleLayout layout)=>Delta.sqrMagnitude>=SkillReturn*SkillReturn &&
            layout.Safe.Contains(Point) && !layout.Dock.Contains(Point) && !MobileBattleLayout.Inside(layout.Cancel,Point);

        public void Reset(bool wait=false)
        {
            moveId=mapId=-1;
            DropPortrait();
            DropPan();
            DropSkill();
            ReleaseAttack();NewStick=false;
            Move=Delta=Point=Vector2.zero;
            dragged=false;
            waitForRelease=wait;
        }

        public void DropSkill()
        {
            skillId=-1;
            InspectOnly=false;
            QuickTap=false;
            Summoning=false;
            SpearAim=false;
            spearDelta=Vector2.zero;
            dragged=false;
            Delta=Vector2.zero;
        }

        // Convert a screen-space drag into a ground-space direction under the
        // same orthographic pitch as the field. Distance scales up to range.
        public static Vector2 GroundOffset(Vector2 delta,float range,float vertical)
        {
            float distance=Mathf.Clamp01(delta.magnitude/AimRange)*(range>0?Mathf.Min(range,90):12);
            return new Vector2(delta.x,-delta.y/Mathf.Max(.01f,vertical)).normalized*distance;
        }

        static int Find(BattleTouch[] touches,int count,int id)
        {
            if(id>=0)for(int i=0;i<count;i++)
                if(touches[i].id==id && touches[i].phase!=TouchPhase.Began)return i;
            return -1;
        }

        // Keep the captured thumb and the floating pad together across a
        // brief missing sample when a second finger presses/releases a button.
        // A real lift, cancellation, reused id or empty input wins immediately.
        bool ButtonTransition(MobileBattleLayout layout,BattleTouch[] touches,int count,bool extended,int skillCount)
        {
            bool active=Attacking || portraitId>=0;
            for(int i=0;i<count;i++)
            {
                var t=touches[i];
                if(t.id==moveId)return false;
                // A lone skill-up cannot stand in for a missing movement thumb.
                if(t.id==skillId && (t.phase==TouchPhase.Moved || t.phase==TouchPhase.Stationary))active=true;
                if(t.phase!=TouchPhase.Began)continue;
                active|=layout.SpellAt(t.point,skillCount,extended,false,out _)>=0 ||
                    MobileBattleLayout.Inside(layout.Attack,t.point) ||
                    extended && (MobileBattleLayout.Inside(layout.LastHit,t.point) || MobileBattleLayout.Inside(layout.Tower,t.point));
            }
            return active;
        }

        void ReadStick(MobileBattleLayout layout,BattleTouch[] touches,int count,bool extended,float now,int skillCount)
        {
            int index=Find(touches,count,moveId);
            NewStick=false;
            if(index<0 && Steering && Move!=Vector2.zero && count>0 &&
                now-lastStickSample<SampleGrace && ButtonTransition(layout,touches,count,extended,skillCount))return;
            if(index<0 || touches[index].phase==TouchPhase.Ended || touches[index].phase==TouchPhase.Canceled)
            {
                moveId=-1;
                Move=Vector2.zero;
                StickCenter=layout.Pad.center;
                for(int i=0;i<count;i++)
                {
                    var touch=touches[i];
                    if(touch.phase!=TouchPhase.Began || !layout.StickZone(touch.point))continue;
                    moveId=touch.id;
                    NewStick=true;
                    index=i;
                    break;
                }
            }
            if(moveId<0)return;
            lastStickSample=now;
            float limit=layout.Pad.width*.31f;
            var offset=touches[index].point-StickCenter;
            // Follow the thumb beyond the rim. Reversing never requires
            // dragging all the way back from the edge of the screen.
            if(!FixedStick && offset.magnitude>limit)
            {
                var center=touches[index].point-offset.normalized*limit;
                float r=layout.Pad.width*.5f;
                StickCenter=new Vector2(Mathf.Clamp(center.x,layout.Safe.x+r,Mathf.Min(layout.Pad.xMax,layout.Safe.xMax-r)),
                    Mathf.Clamp(center.y,layout.Pad.y,Mathf.Max(layout.Pad.center.y,layout.Dock.y-r)));
                offset=touches[index].point-StickCenter;
            }
            float magnitude=offset.magnitude;
            float dead=limit*(Move==Vector2.zero?.17f:.11f);
            Move=magnitude<=dead?Vector2.zero:new Vector2(offset.x,-offset.y).normalized*
                Mathf.Clamp01((magnitude-limit*.08f)/(limit*.91f));
        }

        public void ReleaseAttack()
        {
            attackId=-1;
            AttackKind=0;
            AttackDrag=Vector2.zero;
            AttackStarted=AttackReleased=AttackAiming=AttackCancel=false;
        }
        public MobileAction ReadSkillPress(MobileBattleLayout layout,BattleTouch[] touches,int count,
            int skills,bool extended,bool learn,float now)
        {
            if(CapturingSkill)return MobileAction.None;
            for(int i=0;i<count;i++)
            {
                var t=touches[i];
                if(t.phase!=TouchPhase.Began)continue;
                int slot=layout.SpellAt(t.point,skills,extended,learn,out bool summon);
                if(slot<0)continue;
                waitForRelease=false;
                DropPan();
                mapId=-1;
                skillPressedAt=lastSkillSample=now;
                return BeginAim(layout,t,slot,summon);
            }
            return MobileAction.None;
        }

        MobileAction BeginAim(MobileBattleLayout layout,BattleTouch touch,int slot,bool summon)
        {
            ReleaseAttack();
            InspectOnly=false;
            skillId=touch.id;
            Slot=slot;
            Summoning=summon;
            SpearAim=false;
            spearDelta=Vector2.zero;
            pressed=Point=touch.point;
            Delta=Vector2.zero;
            dragged=false;
            // The lower row is near the system gesture edge. A downward drag
            // can reach full range without leaving the safe area.
            DragRadius=summon?Mathf.Clamp(layout.Safe.yMax-pressed.y-4,16,38):CompactAim?38:AimRange;
            return summon?MobileAction.Summon:MobileAction.Aim;
        }

        void DropPan()
        {
            panId=-1;
            wardPressP0=false;
            Panning=false;
            PanDelta=Vector2.zero;
        }

        // Placement consumes only the field finger. The other thumb can keep
        // moving. Drag to inspect the projected position, release to commit.
        MobileAction TrackWardP0(MobileBattleLayout layout,BattleTouch[] touches,int count)
        {
            int i=Find(touches,count,panId);
            if(i<0 || touches[i].phase==TouchPhase.Canceled)
            {
                DropPan();
                return MobileAction.Cancel;
            }
            panStart=touches[i].point;
            if(touches[i].phase!=TouchPhase.Ended)return MobileAction.None;
            Point=panStart;
            DropPan();
            return !layout.Safe.Contains(Point) || MobileBattleLayout.Inside(layout.Cancel,Point) ||
                layout.Mini.Contains(Point) || layout.Dock.Contains(Point)
                ?MobileAction.Cancel:MobileAction.Field;
        }

        // Wait for release to distinguish an enemy tap from a camera drag.
        // Only the finger that started on the field may pan across controls.
        MobileAction TrackPan(BattleTouch[] touches,int count)
        {
            int i=Find(touches,count,panId);
            if(i<0 || touches[i].phase==TouchPhase.Canceled){DropPan();return MobileAction.None;}
            var t=touches[i];
            Panning|=(t.point-panStart).sqrMagnitude>=DragThreshold*DragThreshold;
            if(t.phase==TouchPhase.Ended)
            {
                bool tap=!Panning;
                Point=panStart;
                DropPan();
                return tap?MobileAction.Field:MobileAction.None;
            }
            PanDelta=Panning?t.point-panLast:Vector2.zero;
            if(Panning)panLast=t.point;
            return MobileAction.None;
        }

        MobileAction TrackMap(MobileBattleLayout layout,BattleTouch touch,float now)
        {
            bool released=touch.phase==TouchPhase.Ended;
            if(released)mapId=-1;
            Point=touch.point;
            if(!mapWheel && !mapDrag)
            {
                if(FromSignal && (layout.Signal.Contains(Point) || !layout.Safe.Contains(Point) || layout.Dock.Contains(Point)))
                    holdStart=float.PositiveInfinity;
                else if(float.IsPositiveInfinity(holdStart) || (Point-MapTarget).sqrMagnitude>DragThreshold*DragThreshold)
                {
                    // Once a minimap drag starts, stopping mid-pan must never arm a ping.
                    if(!FromSignal)mapDrag=true;
                    else {MapTarget=Point;holdStart=now;}
                }
                else if(now-holdStart>=MapHoldTime)mapWheel=true;
            }
            if(mapWheel)return released?MobileAction.PingRelease:MobileAction.PingWheel;
            if(FromSignal)return released?MobileAction.None:MobileAction.MapHold;
            if(!mapDrag && !released)return MobileAction.MapHold;
            Point=new Vector2(Mathf.Clamp(Point.x,layout.Mini.x,layout.Mini.xMax),
                Mathf.Clamp(Point.y,layout.Mini.y,layout.Mini.yMax));
            return MobileAction.Minimap;
        }

        void DropPortrait()
        {
            portraitId=-1;
            PressedPortrait=null;
        }

        // This finger is independent of the joystick and a held attack. A
        // disappearing enemy must not transfer the tap to its replacement.
        void TrackPortrait(MobileBattleLayout layout,BattleTouch[] touches,int count,Battlefield.PortraitTargets targets)
        {
            if(targets==null){DropPortrait();return;}
            if(portraitId>=0)
            {
                int index=Find(touches,count,portraitId);
                if(index>=0 && touches[index].phase!=TouchPhase.Canceled && targets.Hit(layout,touches[index].point)==PressedPortrait)
                {
                    if(touches[index].phase!=TouchPhase.Ended)return;
                    targets.Toggle(PressedPortrait);
                }
                DropPortrait();
            }
            for(int i=0;i<count;i++)
            {
                var t=touches[i];
                if(t.phase!=TouchPhase.Began || !layout.Safe.Contains(t.point))continue;
                var enemy=targets.Hit(layout,t.point);
                if(enemy==null)continue;
                portraitId=t.id;
                PressedPortrait=enemy;
                break;
            }
        }

        MobileAction ReadButtons(MobileBattleLayout layout,BattleTouch[] touches,int count,bool extended,bool learn,int skillCount,bool allowPan,
            bool allowPings,float now,bool attackGestures,Battlefield.PortraitTargets portraits)
        {
            int map=Find(touches,count,mapId);
            if(map>=0 && touches[map].phase!=TouchPhase.Canceled &&
                !(mapDrag && touches[map].phase==TouchPhase.Ended))return TrackMap(layout,touches[map],now);
            mapId=-1;
            int held=Find(touches,count,attackId);
            AttackStarted=false;
            // A joystick update can arrive without the other thumb for one
            // frame. Keep its capture but never shoot from a missing sample.
            if(attackGestures && held<0 && Attacking && now-lastAttackSample<SampleGrace &&
                count==1 && (touches[0].id==portraitId && portraitId!=attackId ||
                touches[0].id==moveId && (touches[0].phase==TouchPhase.Moved || touches[0].phase==TouchPhase.Stationary)))
                return MobileAction.None;
            if(held<0 || touches[held].phase==TouchPhase.Canceled)ReleaseAttack();
            else
            {
                lastAttackSample=now;
                var t=touches[held];
                AttackDrag=t.point-attackOrigin;
                if(attackGestures && AttackKind==0)
                {
                    AttackAiming|=AttackDrag.sqrMagnitude>=12*12;
                    AttackCancel=!layout.Safe.Contains(t.point) || layout.Cancel.Contains(t.point) ||
                        AttackAiming && AttackDrag.sqrMagnitude<8*8;
                    if(t.phase==TouchPhase.Ended)
                    {
                        attackId=-1;
                        AttackReleased=true;
                    }
                }
                else if(t.phase==TouchPhase.Ended)ReleaseAttack();
            }
            MobileAction next=MobileAction.None;
            for(int i=0;i<count;i++)
            {
                var touch=touches[i];
                var p=touch.point;
                if(touch.phase!=TouchPhase.Began || !layout.Safe.Contains(p) || layout.Dock.Contains(p) ||
                    layout.StickZone(p))continue;
                if(touch.id==portraitId || portraits?.Hit(layout,p)!=null)continue;
                if(layout.Zoom.Contains(p))return MobileAction.Zoom;
                if(layout.Follow.Contains(p))return MobileAction.Follow;
                bool signal=allowPings && layout.Signal.Contains(p);
                if(signal || layout.Mini.Contains(p))
                {
                    mapId=touch.id;MapTarget=Point=p;ReleaseAttack();
                    FromSignal=signal;
                    mapDrag=!allowPings;
                    mapWheel=false;
                    holdStart=signal?float.PositiveInfinity:now;
                    return mapDrag?MobileAction.Minimap:MobileAction.MapHold;
                }
                if(extended)
                {
                    if(layout.PanelButton(p))continue;
                    for(int n=0;n<2;n++)
                    {
                        if(MobileBattleLayout.Inside(layout.Utility(n),p))
                            return n==0?MobileAction.Recall:MobileAction.Restore;
                    }
                }
                if(learn)for(int n=0;n<Mathf.Min(3,skillCount);n++)
                    if(MobileBattleLayout.Inside(layout.Learn(n),p)){Slot=n;return MobileAction.Learn;}
                int button=MobileBattleLayout.Inside(layout.Attack,p)?0:
                    extended && MobileBattleLayout.Inside(layout.LastHit,p)?1:
                    extended && MobileBattleLayout.Inside(layout.Tower,p)?2:-1;
                if(button>=0)
                {
                    ReleaseAttack();
                    AttackStarted=true;
                    AttackKind=button;
                    attackId=touch.id;attackOrigin=p;lastAttackSample=now;
                    next=MobileAction.Attack;continue;
                }
                if(attackGestures && (Attacking || AttackReleased))continue;
                if(allowPan)
                {
                    if(panId<0){panId=touch.id;panStart=panLast=p;}
                    continue;
                }
                if(next==MobileAction.None){next=MobileAction.Field;Point=p;}
            }
            if(next==MobileAction.Field)ReleaseAttack();
            return next==MobileAction.None && (Attacking || AttackReleased) && attackGestures?MobileAction.Attack:next;
        }

        MobileAction TrackSkill(MobileBattleLayout layout,BattleTouch[] touches,int count,float now)
        {
            int index=Find(touches,count,skillId);
            // A transient gap during multi-touch is not a release. Never cast
            // on timeout, a recycled finger id, or an OS cancellation.
            if(index<0 && count>0 && now-lastSkillSample<SampleGrace)
            {
                bool continuing=false,pressedAgain=false;
                for(int i=0;i<count;i++)
                {
                    var t=touches[i];
                    continuing|=t.phase==TouchPhase.Stationary || t.phase==TouchPhase.Moved;
                    pressedAgain|=t.phase==TouchPhase.Began;
                }
                if(continuing && !pressedAgain)return MobileAction.None;
            }
            if(index<0 || touches[index].phase==TouchPhase.Canceled)
            {
                DropSkill();
                return MobileAction.Cancel;
            }
            lastSkillSample=now;
            var touch=touches[index];
            Point=touch.point;
            Delta=Point-pressed;
            float threshold=SpearAim?10:SkillDrag;
            dragged|=Delta.sqrMagnitude>=threshold*threshold;
            if(SpearAim && dragged)
            {
                // Ignore lift-off jitter, but accept a deliberate last-frame flick.
                float tolerance=touch.phase==TouchPhase.Ended?5:1.5f;
                if(Delta.sqrMagnitude>=SkillDrag*SkillDrag &&
                    (Delta-spearDelta).sqrMagnitude>=tolerance*tolerance)
                    spearDelta=Delta;
            }
            if(touch.phase!=TouchPhase.Ended)return MobileAction.None;
            // A stationary inspection never reaches quick, self or charged release.
            if(InspectOnly || ShowingDescription)
            {
                DropSkill();
                return MobileAction.Cancel;
            }
            skillId=-1;
            if(!layout.Safe.Contains(Point) || layout.Dock.Contains(Point) || MobileBattleLayout.Inside(layout.Cancel,Point))
                return MobileAction.Cancel;
            if(!dragged)
            {
                QuickTap=now-skillPressedAt<=QuickTapWindow;
                return MobileAction.None;
            }
            return CanCast(layout)?MobileAction.Cast:MobileAction.Cancel;
        }

        public MobileAction Read(MobileBattleLayout layout,BattleTouch[] touches,int count,bool aimed,int skillCount=3,bool extended=false,bool learn=false,float? sampleTime=null,bool allowPan=false,bool allowPings=false,bool attackGestures=false,bool wardPreviewP0=false,Battlefield.PortraitTargets portraits=null)
        {
            QuickTap=false;
            float now=sampleTime??Time.unscaledTime;
            if(waitForRelease)
            {
                if(count==0)waitForRelease=false;
                // Old panel touches stay ignored. A fresh skill press does not
                // require the other thumb to lift first.
                return ReadSkillPress(layout,touches,count,skillCount,extended,learn,now);
            }
            if(aimed || CapturingSkill || Attacking && AttackAiming)portraits=null;
            TrackPortrait(layout,touches,count,portraits);
            ReadStick(layout,touches,count,extended,now,skillCount);
            wardPreviewP0&=aimed && allowPan;
            if((aimed && !wardPreviewP0) || wardPressP0!=wardPreviewP0 || skillId>=0 || !allowPan ||
                !wardPreviewP0 && panId>=0 && Find(touches,count,panId)<0)DropPan();
            if(aimed)
                for(int i=0;i<count;i++)
                    if(touches[i].phase==TouchPhase.Began && MobileBattleLayout.Inside(layout.Cancel,touches[i].point))
                    {
                        DropPan();
                        DropSkill();
                        return MobileAction.Cancel;
                    }
            if(skillId>=0)return TrackSkill(layout,touches,count,now);
            var press=ReadSkillPress(layout,touches,count,skillCount,extended,learn,now);
            if(press!=MobileAction.None)return press;

            bool tracking=panId>=0;
            // Practice has the main attack button but no last-hit, tower or utility buttons.
            var action=ReadButtons(layout,touches,count,extended,learn,skillCount,allowPan && (!aimed || wardPreviewP0),allowPings && !aimed,now,extended || attackGestures,portraits);
            if(action!=MobileAction.None)DropPan();
            else if(wardPreviewP0 && panId>=0)
            {
                wardPressP0=true;
                // Find intentionally ignores Began so a recycled finger ID
                // cannot finish an older gesture. ReadButtons captured it now.
                return tracking?TrackWardP0(layout,touches,count):MobileAction.None;
            }
            else if(tracking)return TrackPan(touches,count);
            return action;
        }
    }
}
