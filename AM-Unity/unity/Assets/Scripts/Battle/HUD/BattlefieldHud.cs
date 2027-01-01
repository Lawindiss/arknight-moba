using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        internal MatchCatalog HudRoster => frontCatalog ?? localMatch?.Catalog;
    }

    public sealed partial class Battlefield
    {
        struct HudPlate
        {
            public Actor actor;
            public Vector2 anchor;
            public Rect bounds;
            public string name;
            public Color accent;
            public int priority, level, health;
            public float width, height;
            public AmmoState.Meter ammo, reserve;
            public float AmmoHeight => ammo.max<=0?0:reserve.max>0?14:7;
            public bool hero, selected, showHealth, lastHitReady;
        }

        struct DamageBurst
        {
            public float damage, absorbed, last, angle;
            public int bucket, id;
            public string weaponHero;
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            public string impactSource;
            public int impactSlot46;
#endif
            public bool personal, outgoing, critical, arts, basic;
        }

        static readonly Color HudInk=new Color32(19,29,35,239);
        static readonly Color HudTrack=new Color32(53,64,68,255);
        static readonly Color HudSelf=new Color32(72,211,91,255);
        static readonly Color HudFriend=new Color32(60,195,221,255);
        static readonly Color HudFoe=new Color32(239,68,58,255);
        static readonly Color HudMana=new Color32(46,145,248,255);
        static readonly Color HudFrame=new Color32(9,13,18,255);
        static readonly Color HudGold=new Color32(221,185,109,255);
        static readonly Color HudNameShadow=new Color32(6,11,17,247);
        const float HeroBarHeight=16,HeroNameHeight=16,HeroWidth=97;
        static readonly Color HudNeutral=new Color32(223,182,110,255);
        static readonly Color HudSelection=new Color32(255,222,60,255);
        static readonly Color HudText=new Color32(247,246,232,255);
        static readonly Color HudMuted=new Color32(188,201,204,255);
        static readonly Comparison<HudPlate> HudOrder=(a,b)=>{
            int rank=a.priority.CompareTo(b.priority);
            return rank!=0?rank:string.CompareOrdinal(a.actor.unit.id,b.actor.unit.id);
        };

        readonly List<HudPlate> hudPlates=new List<HudPlate>(96);
        readonly List<Rect> occupiedHud=new List<Rect>(96);
        internal Rect ScoreBounds;
        readonly Dictionary<string,DamageBurst> hudHits=new Dictionary<string,DamageBurst>();
        readonly Dictionary<string,string> hudOperatorNames=new Dictionary<string,string>();
        readonly int[] hudNumberKeys=new int[256];
        readonly string[] hudNumberValues=new string[256];
        readonly GUIContent hudContent=new GUIContent();
        readonly Dictionary<string,float> hudTextWidths=new Dictionary<string,float>();
        int hudMeasuredFontSize;
        float hudStyleScale;
        bool hudHitsDirty=true;
        string hudHitsOwner;
        GUIStyle hudNameStyle,hudNumberStyle,hudDamageStyle,heroNameStyle,heroLevelStyle;
        LanClient hudClient;
        MatchCatalog hudRoster;
        bool searchedHudClient;

        void RefreshHudRoster()
        {
            if(!searchedHudClient)
            {
                hudClient=UnityEngine.Object.FindObjectOfType<LanClient>();
                searchedHudClient=true;
            }
            var roster=hudClient?hudClient.HudRoster:null;
            if(roster==hudRoster || roster?.heroes==null)return;
            hudOperatorNames.Clear();
            foreach(var entry in roster.heroes)
                if(!string.IsNullOrEmpty(entry.id) && !string.IsNullOrEmpty(entry.name))hudOperatorNames[entry.id]=entry.name;
            hudRoster=roster;
        }

        string HudHeroName(Unit u)
        {
            if(u.hero!=null && hudOperatorNames.TryGetValue(u.hero,out var name))return name;
            if(u.hero=="trainingDummy176")return "训练假人";
            if(!string.IsNullOrEmpty(u.name) && u.name!=u.hero)
                foreach(char c in u.name)if(c>='\u3400' && c<='\u9fff')return u.name;
            return "干员";
        }

        string HudNumber(int value)
        {
            int index=value&255;
            if(hudNumberKeys[index]!=value || hudNumberValues[index]==null)
            {
                hudNumberKeys[index]=value;
                hudNumberValues[index]=value.ToString(CultureInfo.InvariantCulture);
            }
            return hudNumberValues[index];
        }

        static GUIStyle HudStyle(TextAnchor align)
        {
            return new GUIStyle(GUI.skin.label) {
                alignment=align,clipping=TextClipping.Clip,wordWrap=false,richText=false,
                padding=new RectOffset(),margin=new RectOffset(),normal={textColor=Color.white}
            };
        }

        internal float PrepareHud(float width)
        {
            RefreshHudRoster();
            if(hudNameStyle==null)
            {
                hudNameStyle=HudStyle(TextAnchor.MiddleLeft);
                hudNameStyle.fontStyle=Application.isMobilePlatform?FontStyle.Normal:FontStyle.Bold;
                hudNumberStyle=HudStyle(TextAnchor.MiddleCenter);
                heroNameStyle=HudStyle(TextAnchor.MiddleCenter);
                heroLevelStyle=HudStyle(TextAnchor.MiddleCenter);
                heroNameStyle.fontStyle=hudNameStyle.fontStyle;
                heroLevelStyle.fontStyle=FontStyle.Bold;
                hudDamageStyle=HudStyle(TextAnchor.MiddleCenter);
                hudDamageStyle.fontStyle=FontStyle.Bold;
            }
            float scale=Mathf.Clamp(width/1000f,.9f,1.2f);
            if(hudStyleScale!=scale)
            {
                hudStyleScale=scale;
                int nameSize=Mathf.RoundToInt(12*scale);
                heroNameStyle.fontSize=hudNameStyle.fontSize=nameSize;
                heroLevelStyle.fontSize=Mathf.RoundToInt(10.5f*scale);
                hudNumberStyle.fontSize=Mathf.RoundToInt(10*scale);
                hudDamageStyle.fontSize=Mathf.RoundToInt(14*scale);
                if(hudMeasuredFontSize!=nameSize)
                {
                    hudMeasuredFontSize=nameSize;
                    hudTextWidths.Clear();
                }
            }
            return scale;
        }

        void DrawCombatHud(Rect area,string team,string self,string selected,Rect minimap,Rect dock)
        {
            if(current==null || area.width<40 || area.height<30)return;
            float scale=PrepareHud(area.width);
            var pointer=Event.current.mousePosition;
            hudPlates.Clear();occupiedHud.Clear();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            bool hasEmote=false;
#endif
            if(minimap.width>0)occupiedHud.Add(new Rect(minimap.x,minimap.y,minimap.width,minimap.height+(ShowClocks?17:0)));
            // On a short, wide display a hit above a stacked hero plate can
            // rise into the timer. Reserve the same header the client draws.
            if(ScoreBounds.width>0)occupiedHud.Add(ScoreBounds);
            if(portraits?.HudLayout is MobileBattleLayout controls)
                for(int i=0;i<PortraitTargets.Capacity;i++)
                    if(portraits[i]!=null)occupiedHud.Add(controls.Portrait(i));
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(FrameReadout.width>0)occupiedHud.Add(FrameReadout);
            if(BannerArea29.width>0)occupiedHud.Add(BannerArea29);
            if(FeedArea29.width>0)occupiedHud.Add(FeedArea29);
#endif
            if(dock.width>0 && dock.height>0)occupiedHud.Add(dock);
            if(!HideAmmo && AmmoArea.width>0)occupiedHud.Add(AmmoArea);
            RefreshDamageBursts(self);
            int farmSeat=0;
            if(!string.IsNullOrEmpty(self) && actors.TryGetValue(self,out var farmer) &&
                farmer.unit.alive && farmer.unit.team==team && string.IsNullOrEmpty(current.winner))
                farmSeat=farmer.unit.farmSeat;
            foreach(var a in actors.Values)
            {
                var u=a.unit;
                if(u.VisualCompanion || !u.alive && !hudHits.ContainsKey(u.id))continue;
                if(u.id==selected && u.alive && a.root.activeSelf && seen.Contains(u.id))
                {
                    var feet=ActorPoint(area,a,0);
                    if(area.Contains(feet) && !minimap.Contains(feet))
                    {
                        if(!commandGlyphs)commandGlyphs=BuildCommandGlyphs();
                        var tint=GUI.color;
                        float ringWidth=(u.kind=="minion"?32:u.kind=="hero"?48:58)*scale;
                        DrawCommandGlyph(area,feet,ringWidth,.58f,0,AimBlue);
                        GUI.color=tint;
                    }
                }
                var p=ActorPoint(area,a,1);
                bool local=u.id==self, target=u.id==selected, hero=u.kind=="hero";
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                // Keep plate clearance independent of the pose. Do not change
                // BodyHeight, which also drives pointer targeting and impacts.
                if(hero && (a.sheet!=null || a.red!=null))
                    #if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                    p=ActorPoint(area,a,u.Rider125?1.055f:6.74f/BodyHeight(a));
#else
                    p=ActorPoint(area,a,6.74f/BodyHeight(a));
#endif
#if UNITY_STANDALONE_WIN
                else if(u.kind=="tower" && spireSites.ContainsKey(a.root))
                    p=ActorPoint(area,a,(PoolVisible(u)?7.14f:9.02f)/BodyHeight(a));
#endif
#else
                if(u.Rider125)p=ActorPoint(area,a,1.055f);
#endif
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                hasEmote|=hero && u.emote001.seq>0;
#endif
                if(hero && p.y<area.yMin && area.Contains(ActorPoint(area,a,0)))p.y=area.yMin;
                if(!area.Contains(p))continue;
                bool epic=a.neutral!=null && NeutralMotion.IsEpic(u);
                bool hovered=a.neutral!=null && (pointer-p).sqrMagnitude<140*140 && TargetDistance(area,pointer,a,p)<18;
                bool tracking=u.leash170?.engaged==true || u.leash170?.returning==true;
                bool engaged=a.neutral!=null && (u.hp<u.maxHp || tracking);
                string name=hero?HudHeroName(u):a.neutral!=null && (epic || target || hovered || engaged)?NeutralMotion.DisplayName(u):null;
                if(current?.balanceP0==true && u.team!=team && (u.kind=="tower" || u.kind=="base"))
                    name=u.structureLockP0==0?"可进攻":u.structureLockP0==1?"先破前塔":
                        u.structureLockP0==2?"先打通一路":"先破门牙";
                if(u.leash170?.returning==true)name="脱战回营";
                bool health=name!=null && a.neutral!=null;
                int level=hero?u.level:u.level163;
                if(u.Ram125)
                {
                    level=0;health=true;name="淘气包";
                    p=ActorPoint(area,a,1.1f);
                }
                float width=hero?HeroWidth:epic?118:a.neutral!=null?39:u.kind=="tower" || u.kind=="base"?43:21;
                if(name!=null)
                {
                    if(!hudTextWidths.TryGetValue(name,out float textWidth))
                    {
                        hudContent.text=name;
                        hudTextWidths[name]=textWidth=hudNameStyle.CalcSize(hudContent).x;
                    }
                    float numberSpace=hero?0:(level>0?19:0)+(health?34:0);
                    width=Mathf.Max(width,Mathf.Min(175,textWidth/scale+numberSpace+9));
                }
                // Reserve the chevron even when unselected. Target changes must
                // never resize a hero plate or change its placement order.
                float plateHeight=hero?HeroNameHeight+HeroBarHeight+10:tracking?26:name!=null?22:5;
                AmmoState.Meter ammo=default,reserve=default;
                if(local && hero && !HideAmmo && AmmoState.Read(u,out ammo,out reserve))
                    plateHeight+=reserve.max>0?14:7;
                if(LeashWarning(u.leash170))
                {
                    width=Mathf.Max(width,110);
                    plateHeight+=LeashWarningHeight;
                }
                hudPlates.Add(new HudPlate { actor=a,anchor=p,name=name,level=level,hero=hero,selected=target,showHealth=health,
                    health=Mathf.CeilToInt(u.hp),width=width*scale,height=plateHeight*scale,ammo=ammo,reserve=reserve,
                    lastHitReady=u.kind=="minion" && u.team!=team && (u.farmReady & farmSeat)!=0,
                    priority=local?0:hero?1:target?2:epic?3:hovered?4:a.neutral!=null?5:u.kind=="minion"?7:6,
                    accent=hero?(local?HudSelf:u.team==team?HudFriend:HudFoe):
                        u.leash170?.returning==true?LeashColor(u.leash170):
                        a.neutral!=null?CampColor(u.camp,u.epic163,u.kind=="crab"):u.team==team?new Color32(102,218,215,255):new Color32(254,120,100,255) });
            }

            hudPlates.Sort(HudOrder);
            var saved=GUI.color;
            for(int i=0;i<hudPlates.Count;i++)
            {
                var plate=hudPlates[i];
                if(!plate.actor.unit.alive)continue;
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                if(ShowStun(plate.actor))DrawStunOrbit(plate,scale);
#endif
                var rect=new Rect(plate.anchor.x-plate.width*.5f,plate.anchor.y-plate.height-5*scale,plate.width,plate.height);
                bool placed=plate.hero?PlaceHeroHud(area,rect,scale,plate.actor,out plate.bounds):
                    plate.showHealth?FindHudSpace(area,rect,scale,occupiedHud,out plate.bounds):
                    FindPlate(area,rect,plate.priority<5,scale,occupiedHud,out plate.bounds);
                if(!placed)continue;
                hudPlates[i]=plate;
                occupiedHud.Add(plate.bounds);
                var stem=new Vector2(Mathf.Clamp(plate.anchor.x,plate.bounds.xMin+3*scale,plate.bounds.xMax-3*scale),plate.bounds.yMax);
                if(plate.name!=null && (stem-plate.anchor).sqrMagnitude>130*scale*scale)
                    Outline(stem,plate.anchor,new Color(plate.accent.r,plate.accent.g,plate.accent.b,.62f));
            }
            foreach(var plate in hudPlates)if(plate.bounds.width>0)DrawPlate(plate,scale);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(hasEmote)DrawEmoteBubbles(area,scale);
#endif
            int shown=0;
            for(int pass=0;hudHits.Count>0 && pass<2 && shown<8;pass++)
            foreach(var plate in hudPlates)
            {
                if(shown>=8)break;
                if(!hudHits.TryGetValue(plate.actor.unit.id,out var hit) || hit.personal!=(pass==0))continue;
                if(DrawBurst(area,plate,hit,scale))shown++;
            }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            DrawPayouts(area,self,scale);
#endif
            GUI.color=saved;
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        internal Rect BannerArea29,FeedArea29;
        readonly GoldPayouts27 goldPayouts=new GoldPayouts27();
        GUIStyle payoutStyle;

        void DrawPayouts(Rect area,string self,float scale)
        {
            if(goldPayouts.Count==0 || Event.current.type!=EventType.Repaint)return;
            if(payoutStyle==null)
            {
                payoutStyle=HudStyle(TextAnchor.MiddleCenter);
                payoutStyle.fontStyle=FontStyle.Bold;
            }
            // A narrow margin keeps gold on-screen. The moving banner and
            // kill log already have precise reservations in occupiedHud.
            area.yMin+=Mathf.Min(area.height*.23f,8);
            float now=current.time+Mathf.Min(.15f,lastAnimatedElapsed);
            for(int pass=0;pass<2;pass++)
            for(int i=goldPayouts.Count-1;i>=0;i--)
            {
                var flight=goldPayouts[i].At(now);
                if(flight.hero!=(pass==0))continue;
                float age=now-flight.time;
                if(age<0 || age>=GoldPayouts27.Duration)continue;
                // Prefer an existing, visible nameplate. No projection of a
                // reward's coordinates when its target has left allied sight.
                Vector2 origin=new Vector2(area.center.x,area.yMin+area.height*.68f);
                float spread=0;
                foreach(var plate in hudPlates)
                {
                    if(plate.bounds.width<=0)continue;
                    string id=plate.actor.unit.id;
                    if(id!=self && id!=flight.target)continue;
                    origin=new Vector2(plate.bounds.center.x,plate.bounds.yMin);
                    spread=plate.bounds.width*.5f+7*scale;
                    if(id==flight.target)break;
                }
                float t=age/GoldPayouts27.Duration;
                float rise=1+23*(1-(1-t)*(1-t));
                float size=(flight.hero?16.5f:12.5f)*scale;
                payoutStyle.fontSize=Mathf.RoundToInt(size*(1+.12f*Mathf.Clamp01(1-age/.14f)));
                hudContent.text=flight.label;
                var bounds=payoutStyle.CalcSize(hudContent)+new Vector2(6,4)*scale;
                float x=origin.x-spread-bounds.x;
                if(x<area.xMin || x<area.xMin+134*scale && origin.y<area.yMin+86*scale)
                    x=origin.x+spread;
                var wanted=new Rect(x,origin.y-bounds.y*.5f-rise*scale,bounds.x,bounds.y);
                if(!FindHudSpace(area,wanted,scale,occupiedHud,out var place))continue;
                occupiedHud.Add(place);
                float alpha=Mathf.Clamp01((1-t)*4);
                var shade=new Color(.115f,.062f,.018f,alpha);
                float edge=Mathf.Max(1,Mathf.Round(scale*(flight.hero?1.26f:1.04f)));
                for(int dy=-1;dy<=1;dy++)
                for(int dx=-1;dx<=1;dx++)
                {
                    if(dx==0 && dy==0)continue;
                    var border=place;
                    border.position+=new Vector2(dx*edge,(dy+.28f)*edge);
                    HudLabel(border,flight.label,payoutStyle,shade);
                }
                HudLabel(place,flight.label,payoutStyle,
                    flight.hero?new Color(1f,.87f,.33f,alpha):new Color(1f,.82f,.26f,alpha));
            }
        }
#endif

        // Capture the contact direction once. Turning or walking after a
        // confirmed hit must not rotate its sparks on subsequent frames.
        float ContactAngle(CombatEvent hit)
        {
            float fallback=(hit.id%2==0?.72f:-.72f)+(hit.id%5-2)*.09f;
            if(!hit.BasicContactP0 || string.IsNullOrEmpty(hit.from) ||
                !seen.Contains(hit.from) || !actors.TryGetValue(hit.from,out var actor))return fallback;
            var weapon=Weapon.For(hit.hero);
            if(weapon.shape==0)return fallback;
            float x=actor.unit.x,z=actor.unit.z;
            if(weapon.Ranged && current?.flyingProjectiles195!=null && hit.time-current.time<=.125f)
                foreach(var shot in current.flyingProjectiles195)
                    if(shot.owner==hit.from && shot.to==hit.to && shot.hero==hit.hero &&
                        shot.slot<0 && shot.kind=="homing")
                    {x=shot.x;z=shot.z;break;}
            var axis=Quaternion.Inverse(viewAngle)*new Vector3(hit.x-x,0,hit.z-z);
            if(axis.sqrMagnitude<.01f)return fallback;
            return Mathf.Atan2(axis.y,axis.x)+(weapon.Ranged?0:(hit.attack188Id&1)==0?.56f:-.56f);
        }

        void RefreshDamageBursts(string self)
        {
            if(!hudHitsDirty && hudHitsOwner==self)return;
            hudHitsDirty=false;hudHitsOwner=self;
            hudHits.Clear();
            foreach(var entry in hits)
            {
                var hit=entry.hit;
                bool outgoing=!string.IsNullOrEmpty(self) && hit.from==self;
                bool personal=outgoing || hit.to==self;
                if(!personal && hit.n<=0)continue;
                int bucket=Mathf.FloorToInt(hit.time*4);
                if(hudHits.TryGetValue(hit.to,out var burst))
                {
                    // Preserve the local player's number in a crowded fight. Never
                    // add a teammate's damage to it, even on the same tick.
                    if(burst.personal && !personal)continue;
                    if(burst.personal!=personal)burst=default;
                    else if(bucket<burst.bucket)continue;
                    else if(bucket!=burst.bucket)burst=default;
                }
                burst.bucket=bucket;
                burst.damage+=Mathf.Max(0,hit.n);
                burst.absorbed+=Mathf.Max(0,hit.absorbed171);
                burst.personal=personal;
                burst.outgoing=outgoing;
                burst.critical|=hit.critical1517 || hit.critical160;
                burst.basic|=hit.BasicContactP0;
                if(hit.time>=burst.last)
                {
                    burst.id=hit.id;burst.last=hit.time;burst.angle=entry.angle;
                    burst.weaponHero=hit.BasicContactP0?hit.hero:null;
                    burst.arts=hit.damageType160=="arts";
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                    burst.impactSource=hit.from;
                    burst.impactSlot46=hit.audioSlot;
#endif
                }
                hudHits[hit.to]=burst;
            }
        }

        static float TrailingHealth(Actor actor,float now)
        {
            float t=Mathf.Clamp01((now-actor.healthLostAt-.10f)/.33f);
            return Mathf.Lerp(actor.healthBeforeHit,actor.unit.hp,t*t);
        }

        // Follow the interpolated feet. The authoritative remaining duration
        // handles reconnects, refreshes, expiry and seeks without a local timer.
        void DrawJungleBuffs(float now)
        {
            float elapsed=Mathf.Max(0,now-current.time);
            foreach(var a in actors.Values)
            {
                var unit=a.unit;
                if(unit.kind!="hero" || !unit.alive || !a.root.activeSelf || !seen.Contains(unit.id))continue;
                float red=(unit.buffs?.red?.t??0)-elapsed,blue=(unit.buffs?.blue?.t??0)-elapsed;
                if(red<=0 && blue<=0)continue;
                float size=Mathf.Clamp(BodyHeight(a)*1.38f,7.2f,10);
                var center=a.root.transform.position+camera.transform.up*(size*.095f);
                var screen=camera.WorldToViewportPoint(center);
                if(screen.z<=0 || screen.x<-.09f || screen.x>1.09f || screen.y<-.15f || screen.y>1.15f)continue;
                if(red>0)DrawBuff(center,size,now,red,true);
                if(blue>0)DrawBuff(center,size,now,blue,false);
            }
        }

        void DrawBuff(Vector3 center,float size,float now,float remaining,bool red)
        {
            var tint=red?new Color(1,.16f,.025f):new Color(.035f,.53f,1);
            tint.a=Mathf.Clamp01(remaining*2.5f);
            impacts.Draw(center,camera.transform.rotation,Vector2.one*size,
                new Vector4(18,now,red?1:0,remaining),tint,fixedOrder:BattleEffectPool.ImpactOrder-2);
        }

        void DrawImpacts(float now)
        {
            impacts.Begin();
            if(!string.IsNullOrEmpty(current.winner)){impacts.End();return;}
            DrawWindup(now);
            DrawJungleBuffs(now);
            int count=0;
            foreach(var pair in hudHits)
            {
                var hit=pair.Value;
                if(!hit.personal || !seen.Contains(pair.Key) || !actors.TryGetValue(pair.Key,out var a))continue;
                float duration=hit.outgoing && hit.weaponHero!=null?(hit.critical?.29f:.205f):(hit.critical?.34f:.265f);
                float t=(now-hit.last)/duration;
                if(t<0 || t>=1)continue;
                float height=BodyHeight(a);
                var point=a.root.transform.position+camera.transform.up*(height*.48f);
                var screen=camera.WorldToViewportPoint(point);
                if(screen.z<=0 || screen.x<-.06f || screen.x>1.06f || screen.y<-.08f || screen.y>1.08f)continue;
                float size=Mathf.Clamp(height*1.44f,5.3f,10f)*(hit.critical?1.26f:hit.basic?1:.83f);
                // A short gold strike for physical damage, cool sparks for arts or a shield.
                Color tint=hit.damage<=0?new Color(.28f,.86f,1f):!hit.outgoing?new Color(1f,.16f,.07f):
                    hit.critical?new Color(1f,.29f,.025f):hit.arts?new Color(.34f,.58f,1f):new Color(1f,.55f,.075f);
                var weapon=Weapon.For(hit.weaponHero);
                if(hit.outgoing && !hit.critical && hit.damage>0 && weapon.shape!=0)tint=weapon.tint;
                if(!hit.outgoing){size*=.72f;tint.a=.72f;}
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                // Let the authored contact take precedence over the HUD spark.
                // Preserve shield, incoming and critical feedback.
                else if(!hit.critical && hit.damage>0 && hit.impactSource!=null &&
                    actors.TryGetValue(hit.impactSource,out var caster))
                {
                    switch(caster.unit.hero)
                    {
                        case "saria":
                            if(!hit.basic && hit.absorbed<=0 && skills.HasMedicineContact(hit.id))continue;
                            break;
                        case "ines":
                            if(hit.absorbed<=0 && skills.HasInesContact(hit.id))continue;
                            break;
                        #if !UNITY_EDITOR
                        case "typhon":case "mudrock":case "gdglow":
                            if(livePresentation257 && hit.absorbed<=0)
                            {
                                tint=caster.unit.hero=="typhon"?new Color(.78f,.58f,1f,.48f):
                                     caster.unit.hero=="mudrock"?new Color(1f,.67f,.31f,.53f):new Color(1f,.76f,.93f,.44f);
                                size*=.46f;
                            }
                            break;
                        case "eyja":
                            if(!hit.basic && hit.absorbed<=0 && hit.impactSlot46==2 && caster.unit.spring125!=null)
                                continue;
                            break;
#endif
                        case "ray": case "lee":
                            if(!hit.basic && hit.absorbed<=0 && pair.Key!=hit.impactSource &&
                               skills.HasContact46(caster.unit.hero,hit.impactSource,pair.Key,hit.impactSlot46,hit.last))
                                continue;
                            break;
                        case "duke234": tint=new Color(1f,.055f,.14f,.44f); size*=.54f; break;
                        case "theresis": tint=new Color(1f,.27f,.39f,.48f); size*=.53f; break;
                        case "ulpian": tint.a=.48f; size*=.6f; break;
                        case "qiubai": case "hellagur": case "chongyue": case "crownslayer":
                            if(skills.FourContactReady(hit.id)){tint.a=.35f; size*=.46f;}
                            break;
                    }
                }
#endif
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                if(hit.outgoing && !hit.critical && hit.absorbed<=0 && hit.damage>0 && skills.DrewContact4(hit.id))continue;
#endif
                if(ReduceFlashes)tint.a*=.55f;
                impacts.Draw(point,camera.transform.rotation,Vector2.one*size,
                    new Vector4(15,t,hit.angle,hit.critical?1:0),tint,fixedOrder:BattleEffectPool.ImpactOrder+1);
                if(++count>=10)break;
            }
            foreach(var e in shieldBreaks)
            {
                float t=(now-e.time)/ShatterDuration;
                if(t<0 || t>=1 || !seen.Contains(e.to) || !actors.TryGetValue(e.to,out var a))continue;
                float height=BodyHeight(a);
                var point=a.root.transform.position+camera.transform.up*(height*.46f);
                var screen=camera.WorldToViewportPoint(point);
                if(screen.z<=0 || screen.x<-.1f || screen.x>1.1f || screen.y<-.12f || screen.y>1.12f)continue;
                float size=Mathf.Clamp(height*2.1f,7.8f,15);
                impacts.Draw(point,camera.transform.rotation,Vector2.one*size,
                    new Vector4(16,t,(e.id%7)*.19f,0),new Color(.21f,.84f,1f,.98f),fixedOrder:BattleEffectPool.ImpactOrder+2);
            }
            impacts.End();
        }

        // Project from the rendered root, never from the current animation
        // frame. Stay on the same vertical axis as the hero in a crowd.
        bool PlaceHeroHud(Rect area,Rect desired,float scale,Actor actor,out Rect placed)
        {
            placed=desired;
            if(desired.width>area.width || desired.height>area.height)return false;
            placed.x=Mathf.Clamp(Mathf.Round(desired.x),area.xMin,area.xMax-desired.width);
            placed.y=Mathf.Clamp(Mathf.Round(desired.y),area.yMin,area.yMax-desired.height);
            float top=placed.y;
            // A larger separation is needed to leave a stack than to enter it.
            // This prevents alternate frames swapping rows at a shared edge.
            float gap=(actor.hudStacked?6:1)*scale;
            for(int pass=0;pass<=occupiedHud.Count;pass++)
            {
                float next=placed.y;
                foreach(var other in occupiedHud)
                {
                    if(placed.xMax+gap<=other.xMin || placed.xMin>=other.xMax+gap ||
                        placed.yMax+gap<=other.yMin || placed.yMin>=other.yMax+gap)continue;
                    next=Mathf.Min(next,Mathf.Floor(other.yMin-placed.height-2*scale));
                }
                if(next==placed.y)
                {
                    actor.hudStacked=placed.y<top;
                    return true;
                }
                if(next<area.yMin)break;
                placed.y=next;
                gap=scale;
            }
            // At the very top of the viewport the stack may not fit.
            return FindHudSpace(area,desired,scale,occupiedHud,out placed);
        }

        // Keep each name and both bars together. Prefer stacking above the
        // same actor to moving a full bar-width over the next character.
        internal static bool FindHudSpace(Rect area,Rect desired,float scale,List<Rect> occupied,out Rect placed)
        {
            placed=default;
            if(desired.width>area.width || desired.height>area.height)return false;
            float gap=2*scale;
            float x0=Mathf.Clamp(desired.x,area.xMin,area.xMax-desired.width);
            float y0=Mathf.Clamp(desired.y,area.yMin,area.yMax-desired.height);
            var best=new Rect(x0,y0,desired.width,desired.height);
            if(FreeHud(best,occupied,scale)){placed=best;return true;}
            float cost=float.PositiveInfinity;

            void TryRow(float y)
            {
                if(y<area.yMin || y+desired.height>area.yMax)return;
                // Only overlap the body below its anchor as a last resort at the screen edge.
                float vertical=Mathf.Abs(y-y0)+(y>y0?110*scale:0);
                if(vertical>=cost)return;
                void Test(float x)
                {
                    float distance=vertical+1.2f*Mathf.Abs(x-x0);
                    if(distance>=cost || x<area.xMin || x+desired.width>area.xMax)return;
                    var rect=new Rect(x,y,desired.width,desired.height);
                    if(!FreeHud(rect,occupied,scale))return;
                    best=rect;cost=distance;
                }
                Test(x0);
                if(cost<=vertical)return;
                foreach(var other in occupied)
                {
                    if(other.yMax+scale<=y || y+desired.height+scale<=other.yMin)continue;
                    Test(other.xMin-gap-desired.width);
                    Test(other.xMax+gap);
                }
            }

            TryRow(y0);
            foreach(var other in occupied)
            {
                TryRow(other.yMin-gap-desired.height);
                TryRow(other.yMax+gap);
            }
            placed=best;
            return !float.IsPositiveInfinity(cost);
        }

        // The first free slot belongs to the higher priority actor. Small bars have
        // a short search radius so distant waves cannot form a floating wall of bars.
        internal static bool FindPlate(Rect area,Rect desired,bool named,float scale,List<Rect> occupied,out Rect placed)
        {
            placed=default;
            if(desired.width>area.width || desired.height>area.height)return false;
            int tiers=named?4:2;
            float right=area.xMax-desired.width, bottom=area.yMax-desired.height;
            float centerX=Mathf.Clamp(desired.x,area.xMin,right);
            float previousY=float.NegativeInfinity;
            for(int tier=0;tier<tiers;tier++)
            {
                float y=Mathf.Clamp(desired.y-tier*(desired.height+3*scale),area.yMin,bottom);
                if(y==previousY)continue;
                previousY=y;
                for(int side=0;side<3;side++)
                {
                    float x=centerX;
                    if(side!=0)
                    {
                        float dx=(side==1?-1:1)*(desired.width+3*scale);
                        x=Mathf.Clamp(desired.x+dx,area.xMin,right);
                        if(x==centerX)continue;
                    }
                    var rect=new Rect(x,y,desired.width,desired.height);
                    if(!FreeHud(rect,occupied,scale))continue;
                    placed=rect;return true;
                }
            }
            return false;
        }

        static bool FreeHud(Rect rect,List<Rect> occupied,float gap)
        {
            for(int i=0;i<occupied.Count;i++)
            {
                var other=occupied[i];
                if(rect.xMin<other.xMax+gap && rect.xMax+gap>other.xMin &&
                   rect.yMin<other.yMax+gap && rect.yMax+gap>other.yMin)return false;
            }
            return true;
        }

        static void HudRect(Rect rect,Color color)
        {
            GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);
        }

        void HudLabel(Rect rect,string text,GUIStyle style,Color color)
        {
            hudContent.text=text;GUI.color=color;GUI.Label(rect,hudContent,style);
        }

        static void MeterFill(Rect bounds,float fraction,Color color,float scale)
        {
            if(fraction<=0)return;
            bounds.width*=Mathf.Clamp01(fraction);
            HudRect(bounds,color);
            if(bounds.height<5*scale)return;
            HudRect(new Rect(bounds.x,bounds.y,bounds.width,scale),Color.Lerp(color,Color.white,.32f));
            HudRect(new Rect(bounds.x,bounds.yMax-2*scale,bounds.width,2*scale),Color.Lerp(color,HudFrame,.24f));
        }

        static void DrawHealthMarks(Rect health,float maximum,float scale)
        {
            if(maximum<=100)return;
            // Preserve 500 HP landmarks as the bar runs out of pixels for 100 HP notches.
            float step=100;
            if(health.width*step/maximum<2.1f*scale)step=250;
            if(health.width*step/maximum<2.1f*scale)step=500;
            while(maximum/step>40)step*=2;
            for(float value=step;value<maximum;value+=step)
            {
                bool major=value%500==0;
                float w=(major?.92f:.6f)*scale;
                float h=major?health.height:health.height*.53f;
                var tick=new Rect(health.x+health.width*value/maximum-w*.5f,health.y,w,h);
                HudRect(tick,new Color(0,.035f,.055f,major?.78f:.56f));
            }
        }

        static void HeroMeters(HudPlate plate,float scale,out Rect badge,out Rect health,out Rect mana)
        {
            var r=plate.bounds;
            float bottom=r.yMax-plate.AmmoHeight*scale;
            float level=plate.level>0?17:0;
            badge=new Rect(r.x,bottom-HeroBarHeight*scale,level*scale,HeroBarHeight*scale);
            float x=badge.xMax+1.5f*scale;
            float width=r.xMax-x-1.5f*scale;
            bool resource=plate.actor.unit.ResourceLimit>0;
            health=new Rect(x,badge.y+1.5f*scale,width,(resource?8.5f:13)*scale);
            mana=new Rect(x,bottom-5*scale,width,resource?3.5f*scale:0);
        }

        void DrawHeroPlate(HudPlate plate,float scale)
        {
            var u=plate.actor.unit;
            var r=plate.bounds;
            HeroMeters(plate,scale,out var badge,out var health,out var mana);
            var frame=new Rect(r.x,badge.y,r.width,badge.height);
            var name=new Rect(r.x,frame.y-HeroNameHeight*scale,r.width,(HeroNameHeight-1.5f)*scale);
            if(plate.selected)DrawSelection(frame,new Vector2(r.center.x,name.y-2*scale),scale);
            if(skillPrimary==u)
            {
                // The plate can overlap the marker when players stack.
                float pad=1.5f*scale;
                HudRect(new Rect(frame.x-pad,frame.y-pad,frame.width+pad*2,frame.height+pad*2),skillPrimaryTint);
            }
            // The name floats above the frame with an outline on bright roads and in fog.
            float edge=.94f*scale;
            for(int dx=-1;dx<=1;dx++)
            for(int dy=-1;dy<=1;dy++)
            {
                if(dx==0 && dy==0)continue;
                var outline=name;
                outline.position+=new Vector2(dx*edge,(dy+.22f)*edge);
                HudLabel(outline,plate.name,heroNameStyle,HudNameShadow);
            }
            HudLabel(name,plate.name,heroNameStyle,Color.white);
            if(u.hero=="typhon" && u.typhonShotsP0==0 && plate.priority==0)
            {
                var stance=new Rect(frame.xMax+2*scale,frame.y,48*scale,frame.height);
                HudRect(stance,HudFrame);
                HudLabel(stance,u.typhonFar?"远视眼":"近视眼",heroLevelStyle,u.typhonFar?HudGold:Color.white);
            }
            if(u.typhonShotsP0>0)
            {
                // Only the visible shooter projects this state. Never consult a hidden target.
                var rounds=new Rect(frame.xMax+2*scale,frame.y,48*scale,frame.height);
                bool firing=u.typhonRemaining>0 && u.typhonRemaining<=1.5f;
                HudRect(rounds,firing?HudGold:HudFrame);
                HudLabel(rounds,"重弹 "+HudNumber(u.typhonShotsP0),heroLevelStyle,firing?HudFrame:HudGold);
            }

            HudRect(frame,HudFrame);
            bool own=plate.priority==0;
            if(own)
            {
                HudRect(new Rect(frame.x,frame.y,frame.width,.65f*scale),HudGold);
                // Keep the local attack clock visible after the range circle
                // fades. Reuse the bottom trim without covering either meter.
                float progress=AttackProgress(u,lastAnimatedElapsed);
                if(progress<1 && u.attack188!=null && !u.Rider125)
                    HudRect(new Rect(health.x,frame.yMax-1.5f*scale,health.width*progress,1.5f*scale),HudGold);
                else HudRect(new Rect(frame.x,frame.yMax-.65f*scale,frame.width,.65f*scale),HudGold);
            }
            if(plate.level>0)
            {
                HudRect(badge,own?HudGold:new Color32(147,132,102,255));
                var inset=new Rect(badge.x+scale,badge.y+scale,badge.width-2*scale,badge.height-2*scale);
                HudRect(inset,HudFrame);
                HudLabel(badge,HudNumber(plate.level),heroLevelStyle,own?new Color32(255,233,163,255):HudText);
            }
            DrawHealthFill(plate,health,scale);
            if(mana.height>0)
            {
                HudRect(mana,new Color32(24,42,67,255));
                MeterFill(mana,u.ResourceValue/u.ResourceLimit,u.ResourceTint(HudMana),scale);
            }
            if(plate.ammo.max>0)
            {
                var strip=new Rect(health.x-scale,frame.yMax+scale,health.width+2*scale,6*scale);
                DrawRounds(strip,plate.ammo,false,scale);
                if(plate.reserve.max>0)
                {
                    strip.y+=7*scale;
                    DrawRounds(strip,plate.reserve,true,scale);
                }
            }
        }

        void DrawSelection(Rect rect,Vector2 tip,float scale)
        {
            HudRect(new Rect(rect.x-2*scale,rect.y-2*scale,rect.width+4*scale,rect.height+4*scale),HudSelection);
            var wingLeft=tip+new Vector2(-7,-6)*scale;
            var wingRight=tip+new Vector2(7,-6)*scale;
            Outline(wingLeft,tip,HudInk,6*scale);
            Outline(wingRight,tip,HudInk,6*scale);
            Outline(wingLeft,tip,HudSelection,3*scale);
            Outline(wingRight,tip,HudSelection,3*scale);
        }

        // Compress both segments together when a shield extends past full health.
        internal static float HealthSegments(float hp,float maxHp,float shield,float minWidth,
            out float fraction,out float barrier)
        {
            hp=Mathf.Max(0,hp);
            float capacity=Mathf.Max(1,Mathf.Max(maxHp,hp+shield));
            barrier=shield>0?Mathf.Clamp(shield/capacity,Mathf.Min(1,minWidth),1):0;
            fraction=Mathf.Min(hp/capacity,1-barrier);
            return capacity;
        }

        void DrawHealthFill(HudPlate plate,Rect health,float scale)
        {
            var unit=plate.actor.unit;
            float capacity=HealthSegments(unit.hp,unit.maxHp,unit.TotalShield,1.5f*scale/health.width,
                out float fraction,out float barrier);
            if(fraction!=1)HudRect(health,HudTrack);
            if(fraction<1 && current.time-plate.actor.healthLostAt<.43f)
            {
                float tail=TrailingHealth(plate.actor,current.time+lastAnimatedElapsed)/capacity;
                if(tail>fraction)
                    HudRect(new Rect(health.x+health.width*fraction,health.y,health.width*(Mathf.Min(1,tail)-fraction),health.height),
                        new Color32(255,239,192,255));
            }
            // Only the existing minion bar changes. Keep its dark outline and
            // tick a white top edge even when less than one pixel of HP is left.
            MeterFill(health,fraction,plate.lastHitReady?Color.white:plate.accent,scale);
            if(plate.lastHitReady)
                HudRect(new Rect(health.x,health.y-scale,health.width,Mathf.Max(1,scale)),Color.white);
            if(plate.hero)DrawHealthMarks(health,capacity,scale);
            if(barrier<=0)return;
            var white=new Rect(health.x+health.width*fraction,health.y,health.width*barrier,health.height);
            HudRect(white,Color.white);
            HudRect(new Rect(white.x,white.yMax-scale,white.width,scale),new Color32(168,224,253,255));
        }

        const float LeashWarningHeight=19;
        static readonly string[] leashCountdown=LeashCountdownLabels();

        static string[] LeashCountdownLabels()
        {
            var labels=new string[33];
            for(int i=0;i<labels.Length;i++)labels[i]=(i*.1f).ToString("0.0",CultureInfo.InvariantCulture)+" 秒";
            return labels;
        }

        void DrawLeashWarning(Rect bounds,CampLeash leash,float scale)
        {
            bool urgent=leash.losing && leash.remaining<=1.2f;
            var accent=urgent?Color.Lerp(new Color32(224,48,34,255),new Color32(255,98,66,255),LeashPulse(leash)):
                (Color)new Color32(255,181,58,255);
            var row=new Rect(bounds.x,bounds.y,bounds.width,17*scale);
            HudRect(row,accent);
            var sign=new Rect(row.x,row.y,row.height,row.height);
            HudLabel(sign,"!",hudDamageStyle,urgent?Color.white:HudFrame);
            var body=new Rect(sign.xMax,row.y+scale,row.width-sign.width-scale,row.height-2*scale);
            HudRect(body,urgent?new Color32(90,16,16,251):HudInk);
            if(!leash.losing)
            {
                HudLabel(body,"接近脱战边界",heroLevelStyle,accent);
                return;
            }
            var timer=new Rect(body.xMax-37*scale,body.y,37*scale,body.height);
            body.xMax=timer.x;
            HudLabel(body,"即将脱战",heroLevelStyle,urgent?Color.white:accent);
            int tenths=Mathf.Max(1,Mathf.CeilToInt(leash.remaining*10));
            string time=tenths<leashCountdown.Length?leashCountdown[tenths]:
                (tenths*.1f).ToString("0.0",CultureInfo.InvariantCulture)+" 秒";
            HudLabel(timer,time,heroLevelStyle,Color.white);
        }

        void DrawPlate(HudPlate plate,float scale)
        {
            if(plate.hero){DrawHeroPlate(plate,scale);return;}
            var rect=plate.bounds;
            if(plate.selected)DrawSelection(rect,new Vector2(rect.center.x,rect.y-5*scale),scale);
            var leash=plate.actor.unit.leash170;
            if(LeashWarning(leash))
            {
                DrawLeashWarning(rect,leash,scale);
                rect.yMin+=LeashWarningHeight*scale;
            }
            HudRect(rect,HudInk);
            if(leash!=null && (leash.engaged || leash.returning))
            {
                var patience=new Rect(rect.x+scale,rect.yMax-3*scale,rect.width-2*scale,2*scale);
                HudRect(patience,HudTrack);
                float dx=plate.actor.unit.x-leash.x,dz=plate.actor.unit.z-leash.z;
                patience.width*=leash.returning?Mathf.Clamp01(1-Mathf.Sqrt(dx*dx+dz*dz)/leash.r):Mathf.Clamp01(leash.patience);
                HudRect(patience,LeashColor(leash));
                rect.height-=4*scale;
            }
            DrawHealthFill(plate,new Rect(rect.x+scale,rect.yMax-4*scale,rect.width-2*scale,3*scale),scale);
            if(plate.name==null)return;
            float left=rect.x+4*scale,right=rect.xMax-3*scale;
            if(plate.level>0)
            {
                var badge=new Rect(rect.x+scale,rect.y+scale,17*scale,rect.height-6*scale);
                HudRect(badge,plate.accent);
                HudLabel(badge,HudNumber(plate.level),hudNumberStyle,HudInk);
                left=badge.xMax+3*scale;
            }
            if(plate.showHealth)
            {
                var value=new Rect(right-32*scale,rect.y,32*scale,rect.height-4*scale);
                HudLabel(value,HudNumber(plate.health),hudNumberStyle,HudMuted);
                right=value.xMin-2*scale;
            }
            HudLabel(new Rect(left,rect.y,right-left,rect.height-4*scale),plate.name,hudNameStyle,HudText);
        }

        bool DrawBurst(Rect area,HudPlate plate,DamageBurst hit,float scale)
        {
            float age=current.time+Mathf.Min(.15f,lastAnimatedElapsed)-hit.last;
            if(age<0 || age>=.7f)return false;
            bool shield=hit.damage<=0 && hit.absorbed>0;
            bool critical=hit.personal && hit.critical && !shield;
            var p=plate.bounds.width>0?plate.bounds:new Rect(plate.anchor.x-10*scale,plate.anchor.y-8*scale,20*scale,6*scale);
            int value=Mathf.Max(1,Mathf.RoundToInt(shield?hit.absorbed:hit.damage));
            string number=shield?"格挡 "+HudNumber(value):critical?"暴击 "+HudNumber(-value):HudNumber(-value);
            float alpha=Mathf.Clamp01((.7f-age)/.21f);
            float rise=hit.personal?29*Mathf.Sqrt(age/.7f):age*13;
            float pop=hit.personal?1+.24f*Mathf.Clamp01(1-age/.16f):1;
            float font=critical?25:hit.outgoing?21:hit.personal?18:14;
            hudDamageStyle.fontSize=Mathf.RoundToInt(font*scale*pop);
            hudContent.text=number;
            var size=hudDamageStyle.CalcSize(hudContent);
            float w=size.x+6*scale,h=size.y+4*scale;
            Rect r;
            if(hit.personal)
            {
                // The selected hero's chevron already occupies space within its plate.
                float gap=plate.selected && !plate.hero?14:3;
                var wanted=new Rect(p.center.x-w*.5f,p.y-h-(gap+rise)*scale,w,h);
                if(!FindHudSpace(area,wanted,scale,occupiedHud,out r))return false;
            }
            else
            {
                bool right=(plate.actor.unit.id.Length&1)==0;
                var wanted=new Rect(right?p.xMax+4*scale:p.xMin-w-4*scale,p.center.y-h*.5f-rise*scale,w,h);
                if(!FindPlate(area,wanted,false,scale,occupiedHud,out r))return false;
            }
            occupiedHud.Add(r);
            var ink=new Color(.045f,.035f,.06f,alpha);
            if(hit.personal)
            {
                float edge=scale*(critical?1.8f:1.3f);
                for(int dx=-1;dx<=1;dx++)
                for(int dy=-1;dy<=1;dy++)
                {
                    if(dx==0 && dy==0)continue;
                    var outline=r;
                    outline.position+=new Vector2(dx*edge,(dy+.26f)*edge);
                    HudLabel(outline,number,hudDamageStyle,ink);
                }
            }
            else
            {
                var under=r;under.position+=new Vector2(scale,scale);
                HudLabel(under,number,hudDamageStyle,ink);
            }
            Color color=shield?new Color(.48f,.93f,1f):!hit.personal?new Color(.91f,.84f,.77f):
                !hit.outgoing?new Color(1f,.44f,.36f):critical?new Color(1f,.53f,.12f):
                hit.arts?new Color(.54f,.85f,1f):new Color(1f,.87f,.36f);
            color.a=alpha;
            HudLabel(r,number,hudDamageStyle,color);
            return true;
        }
    }
}
