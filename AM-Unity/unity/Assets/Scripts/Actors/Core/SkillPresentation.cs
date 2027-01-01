using System;
using System.Collections.Generic;
using UnityEngine;
using Cue = AshLan.SkillEventRouter.Cue;
using Style = AshLan.SkillLibrary.Style;

namespace AshLan
{
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
    // Local eSlash carries aim in radians even when navigation stops the step.
#endif

    // One instance per battlefield, shared by local play, network views and replays.
    internal sealed partial class SkillPresentation : IDisposable
    {
        // Each of ten operators can have both an E and an R field.
        internal bool ReduceFlashes { get; set; }
        const int MaxBursts=40, MaxShots=20, MaxFields=20;
        const float Floor=.32f;
        struct Burst
        {
            public Cue cue;
            public Style style;
            public SkillLibrary.Clip clip;
            public float length;
        }

        readonly BattleEffectPool pool;
        readonly SkillLibrary library=new SkillLibrary();
        readonly SkillEventRouter router=new SkillEventRouter();
        readonly List<Burst> bursts=new List<Burst>(MaxBursts);
        readonly List<SkillBoundary> boundaries=new List<SkillBoundary>();
        readonly List<(Unit owner,Unit target)> sustained=new List<(Unit,Unit)>(10);
        readonly List<(Unit unit,int slot,float remaining)> eyjaMarks=new List<(Unit,int,float)>(6);
        readonly List<Unit> returns=new List<Unit>(1);
        readonly List<Unit> recalls=new List<Unit>();
        readonly List<CombatEvent> recallEnds=new List<CombatEvent>();
        readonly List<SkillBoundary> returnEdges=new List<SkillBoundary>(1);
        readonly List<SkillBoundary> auras=new List<SkillBoundary>();
        readonly List<CalcificationField> calciumFields=new List<CalcificationField>(2);
        readonly List<SkillSector> sectors=new List<SkillSector>();
        readonly Action<Cue> accept;
        readonly Camera camera;
        readonly Func<float,float,float> height;
        Snapshot snapshot;
        Texture2D linkTrail;
        Texture2D returnIcon;
        Texture2D[] eyjaIcons;
        string team;
        bool drawing;
        WorldEffect[] lastShots;
        float shotSpan;

        readonly BrushImpact brushImpact;
        public SkillPresentation(Transform parent,Camera camera,Func<float,float,float> height,Brush[] brushes=null)
        {
            brushImpact=new BrushImpact(parent,camera,height,brushes);
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            autumnParent=parent;
#endif
            spellParent=parent;
            pool=new BattleEffectPool(parent,"Skill effect",overlay:true);
            traces=new BattleEffectPool(parent,"Operator trace",true,TraceShader);
            this.camera=camera;
            this.height=height;
            accept=Accept;
        }

        public void PrepareOpening(string hero,SkillLibrary.OpeningData early=null)
        {
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            PrepareTrio32(hero);
            PrepareFour(hero,true);
            // Native phases participate in the local loadout's asynchronous batch.
            if(hero=="theresis")PrepareRegent();
#endif
            if(hero=="saria")WarmCalcium();
            library.PrepareOpening(hero,early);
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            PrepareInk124(hero);
#endif
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            // Compile the cast dispatch and populate the deduplication table before combat.
            // This private presentation sample never enters the world, audio or replay streams.
            if(snapshot==null && !routerReady && AutumnEffects.PrimeEnabled)
            {
                routerReady=true;
                snapshot=new Snapshot {
                    units=new[]{new Unit {kind="hero",id="_init",hero="chen",alive=true}},
                    events=new[]{new CombatEvent {id=1,type="skill",slot=0,hero="chen",from="_init",x=1,dirX=1}}
                };
                try {router.Sync(snapshot,accept);}
                finally {router.Reset();bursts.Clear();snapshot=null;}
            }
#endif
        }

        public void Prepare(string hero,bool prime=false)
        {
            if(hero=="nearl2")PrepareSun();
            if(hero=="ines")PrepareInes();
            if(hero=="saria"){WarmCalcium();if(calciumFields.Count==0)calciumFields.Add(new CalcificationField());}
            library.Prepare(hero);
            if(hero=="amiya")
            {
                library.Prepare("amiyaGuard");
                library.Prepare("amiyaMedic");
            }
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            PrepareInk124(hero);
#endif
            if(hero=="logos" && !linkTrail)linkTrail=Resources.Load<Texture2D>("SkillLinks/trail_65");
            if(hero=="eyja")PrepareEyja();
            if(hero=="ulpian" && !returnIcon)returnIcon=Resources.Load<Texture2D>("SkillIcons/ulpian_2");
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            PrepareTrio32(hero);
            PrepareFour(hero,prime);
            if(hero=="ulpian")PrepareUlpian();
            if(hero=="theresis")PrepareRegent();
#endif
        }

#if UNITY_STANDALONE_WIN || UNITY_ANDROID
        bool tideReady,routerReady;
        // Exercise the variable length chain once under deployment. The film
        // strip renderer shares the same pool with regular attacks. Reset it
        // immediately so that no dummy link can reach the first camera pass.
        public void PrimeTide(Vector3 center)
        {
            if(tideReady || snapshot!=null || !camera || !tideHead)return;
            tideReady=true;
            var origin=new Vector2(center.x,center.z);
            var shot=new AnchorFlight{from=origin,to=origin+Vector2.right*9,travel=.25f};
            pool.Reserve(36);
            pool.Begin();
            try
            {
                DrawTideShot(shot,.18f);
                var contact=library.Lookup("ulpian",0)?.hit;
                if(contact!=null)DrawClip(contact,Texture2D.whiteTexture,.04f,center,Vector2.right,true);
            }
            finally { pool.Reset(); }
        }
#endif

        void PrepareEyja()
        {
            if(eyjaIcons!=null)return;
            eyjaIcons=new Texture2D[3];
            for(int i=0;i<3;i++)eyjaIcons[i]=Resources.Load<Texture2D>("SkillIcons/eyja_"+i);
        }

        // Prime first-use drawing code and the shared material under the loading
        // screen. No event is emitted or routed, and no frame can show the quad.
        public void PrepareRenderer(Vector3 center)
        {
            if(snapshot!=null)return;
            WarmSpells();
            PrimeTrace(center);
            var sample=new Burst {
                style=new Style(),
                cue=new Cue { hit=true, evt=new CombatEvent{type="hit"}, target=new Vector2(center.x,center.z) }
            };
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            pool.Reserve(20);
#if !UNITY_EDITOR
            Warm117();
#endif
            // Play alone misses the first non-empty frame: the common pass,
            // including strikes, marks, fields and returns, would still be JIT
            // compiled during a real cast. Exercise it on an empty private view.
            // No gameplay calls or actor data, and no frame survives Reset.
            snapshot=new Snapshot { hexMode=true, units=Array.Empty<Unit>() };
            sample.length=.28f;
            bursts.Add(sample);
            try { Animate(0); }
            finally { Reset(); }
#else
            pool.Begin();
            try { Play(sample,0); }
            finally { pool.Reset(); }
#endif
        }

#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
        bool Finished81(Cue cue)
        {
            if(Visible(cue.from)?.alive!=true)return true;
            if(cue.hero=="nearl2" && Visible(cue.to)?.alive!=true)return true;
            foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
            {
                if(e?.type!="operator167" || e.hero!=cue.hero || e.from!=cue.from || e.slot!=2 ||
                    e.time<cue.time || e.time>snapshot.time+.0001f)continue;
                if(e.action=="rCancel" || e.action=="boardCancel" ||
                   e.action=="rArrival" || e.action=="boardBorn")return true;
            }
            return false;
        }
#endif

        void Accept(Cue cue)
        {
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            // Keep poses, audio and committed hits. Old views retain their event path.
            // Q is armed at cast. Its contact clip belongs only on the victim.
            if(snapshot.solo102?.enabled==true && !cue.hit && cue.hero=="gdglow" &&
                cue.evt?.type=="skill" && cue.slot==0)return;
            if(snapshot.solo102?.enabled==true && !cue.hit && cue.slot==2 &&
                (cue.hero=="talulah" || cue.hero=="gladiia"))return;
#endif
            if(!cue.hit && (cue.hero=="logos" || cue.hero=="saria" || cue.hero=="eyja" || cue.hero=="texas2") &&
                !CastActive(cue,Visible(cue.from)))return;
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            // When typed events are present, a plain skill/hit is a combat
            // record of the same strike. Do not paint the burst twice.
            if(cue.hero=="theresis" && HandlesRegent(cue))return;
            if(FourOperator(cue.hero))return;
#endif
            // Keep the combat owner stable when a stance changes mid-cast.
            // Delayed hits carrying their own form use the original atlas.
            var art=cue.hero;
            if(art=="amiya")
                art=string.IsNullOrEmpty(cue.evt.form)?Visible(cue.from)?.OperatorArtKey:Unit.AmiyaArt(cue.evt.form);
            var style=library.Lookup(art,cue.slot);
            if(style==null || (cue.evt.type=="combatHeal160" && style.family!="heal"))return;
            bool shift=cue.evt.type=="amiya1512" && (cue.evt.action=="shiftBegin" || cue.evt.action=="shiftEnd");
            var clip=shift?style.shift:cue.hit?style.hit:style.cast;
            // Some personal buffs and heals contain only a contact animation.
            if(!cue.hit && style.self && clip==null)clip=style.hit;
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            // The legacy export names the ground shockwave "cast" and the
            // caster's awakening "hit". The latter belongs to the rise itself.
            if(cue.evt?.type=="mudrock1512" && cue.evt.action=="rise")clip=style.hit;
#if !UNITY_EDITOR
            if(!cue.hit && cue.hero=="skadi" && cue.slot==1 && cue.evt?.type=="skadi210" &&
                cue.evt.action=="eSlash")
            {
                // Keep the E cone and pose. Only the finisher uses slashAlt.
                var e=cue.evt;
                if(e.stage=="1" || e.stage=="2")clip=library.WeaponClip("skadi");
                if((e.stage=="1" || e.stage=="2" || e.stage=="3") &&
                    !float.IsNaN(e.angle) && !float.IsInfinity(e.angle))
                    cue.direction=new Vector2(Mathf.Cos(e.angle),Mathf.Sin(e.angle));
            }
#endif
#endif
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            if(snapshot.solo102?.enabled==true && cue.hero=="gdglow" && !cue.hit && cue.slot==1)
                clip=null; // the visible owner loop draws this once below
#endif
                        // chen_2_hit is the tenth strike. Superimposing the 680ms
            // finisher on every 120ms cut hides both combatants.
            if(cue.RapidCut)clip=null;
            float length=cue.RapidCut?CutDuration:Mathf.Max(cue.hit?.28f:.54f,clip?.duration??0);
            if(cue.hero=="ines" && cue.slot!=2)length=cue.hit?.27f:.36f;
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            if(inkSolo124)
            {
                if(IsVolley257(cue.hero))length=Duration257(cue);
                if(cue.hero=="logos" && (uint)cue.slot<3)
                {
                    if(cue.hit && cue.slot==1)
                    {
                        // One lock step may carry two damage components.
                        foreach(var b in bursts)
                            if(b.cue.hit && b.cue.slot==1 && b.cue.from==cue.from && b.cue.to==cue.to &&
                               Mathf.Abs(b.cue.time-cue.time)<.001f)return;
                    }
                    length=cue.hit?(haveScripts?(cue.slot==0?.39f:cue.slot==1?.44f:.52f):.295f)
                                  :(cue.slot==2?.82f:.51f);
                }
            }
#endif
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            if(IsPulse105(cue))length=.32f;
            if(SkillEventRouter.Warning81(cue.evt))
            {
                if(Finished81(cue))return;
                clip=null;
                float limit=cue.hero=="nearl2"?3f:1f;
                length=cue.evt.duration>0?Mathf.Min(limit,cue.evt.duration):limit;
            }
#endif
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            if(TrioEvent32.Owns(cue))
            {
                length=TrioEvent32.Life(cue);
                if(length<=0)return;
                if(ConsumeTrio32(cue))return;
            }
            else if(cue.hit && TrioEvent32.Supported(cue.hero) && PairedTrio32(cue))return;
#endif
            if(cue.hero=="saria")
            {
                WarmCalcium();
                if(!cue.hit && cue.evt?.action=="calcium")length=Mathf.Max(.82f,length);
            }
            if(snapshot.time-cue.time>=length)return;
            int capacity=MaxBursts;
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            capacity=Capacity257();
#endif
            if(bursts.Count>=capacity)
            {
                // Preserve casts under heavy multi-hit damage.
                int oldestHit=0;
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                if(inkSolo124 && FxQuality257D.Level>=1)
                {
                    for(;oldestHit<bursts.Count;oldestHit++)
                    {
                        var old=bursts[oldestHit].cue;
                        if(old.hit && old.from!=viewer && old.to!=viewer)break;
                    }
                    if(oldestHit==bursts.Count)
                    {
                        if(cue.hit && cue.from!=viewer && cue.to!=viewer)return;
                        oldestHit=0;
                    }
                }
#endif
                while(oldestHit<bursts.Count && !bursts[oldestHit].cue.hit)oldestHit++;
                if(oldestHit==bursts.Count && cue.hit)return;
                bursts.RemoveAt(oldestHit==bursts.Count?0:oldestHit);
            }
            bursts.Add(new Burst{cue=cue,style=style,clip=clip,length=length});
        }

        Unit Visible(string id)
        {
            if(string.IsNullOrEmpty(id))return null;
            foreach(var u in snapshot.units??Array.Empty<Unit>())if(u?.id==id)return u;
            return null;
        }

        // A seek can deliver an older cast and its cancellation in one view.
        // Preserve already committed impacts and older views without live state.
        static bool CastActive(Cue cue,Unit owner)
        {
            if(cue.hit)return true;
            if(cue.hero=="texas2")return owner!=null && owner.alive;
            if(cue.hero=="eyja")return owner!=null && owner.alive &&
                !(cue.slot==0 && owner.buffs?.eyja2?.t>0);
            if(cue.hero=="saria" && cue.slot==2)return owner!=null && owner.alive &&
                (owner.buffs==null || owner.buffs.saria2?.t>0);
            if(cue.hero!="logos")return true;
            var state=owner?.logos195;
            return owner!=null && owner.alive && (state==null || state.life==0 ||
                state.Active(cue.slot) && (cue.evt.life==0 || state.life==cue.evt.life) &&
                (cue.slot!=1 || state.ETarget==cue.to));
        }

        public void Sync(Snapshot view,string observer,string self=null,bool liveEffects117=false)
        {
            if(!string.IsNullOrEmpty(view.winner)){Reset();return;}
            if(snapshot!=null && (view.time<snapshot.time || observer!=team))Reset();
            viewer=self;
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            if(snapshot==null && view.solo102?.enabled==true && view.roster!=null)
                foreach(var row in view.roster)
                    if(row?.hero=="skadi"){Band105(0);break;}
#endif
            if(snapshot==null && view.roster!=null)
                foreach(var row in view.roster)
                    if(row!=null && Weapon.For(row.hero).shape!=0)library.Prepare(row.hero);
            if(snapshot==null || snapshot.time!=view.time)
            {
                shotSpan=snapshot==null?0:view.time-snapshot.time;
                lastShots=shotSpan>0 && shotSpan<=.125f?snapshot.flyingProjectiles195:null;
            }
            var previous=snapshot;
            snapshot=view;
            // Q changes Magallan's mode without emitting a cast when there
            // are no drones. Only compare adjacent, visible samples.
            if(previous?.units!=null && view.units!=null && view.time>previous.time && view.time-previous.time<.35f)
            {
                foreach(var prior in previous.units)
                {
                    if(prior?.hero!="magallan" || !prior.alive || string.IsNullOrEmpty(prior.trio209?.mode))continue;
                    var actor=Visible(prior.id);
                    if(actor?.hero!="magallan" || !actor.alive || string.IsNullOrEmpty(actor.trio209?.mode) ||
                        prior.trio209.mode==actor.trio209.mode)continue;
                    var at=new Vector2(actor.x,actor.z);
                    Accept(new Cue {hero=actor.hero, from=actor.id, slot=0, time=view.time,
                        origin=at,target=at,direction=Vector2.right,evt=new CombatEvent{type="trio209",action="magMode"}});
                }
            }
            if(view.hexMode)SyncHex();
            else if(previous?.hexMode==true)ResetHex();
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            if(previous==null && view.roster!=null)
                foreach(var seat in view.roster)
                {
                    if(seat?.hero=="theresis")PrepareRegent();
                    PrepareFour(seat?.hero);
                }
#endif
            team=observer;
            brushImpact.Sync(view,self);
            SyncSpells();
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            SyncInk124(liveEffects117);
            Sync4(view);
            if(inkSolo124 && !elementReady && view.roster!=null && FxQuality257D.Level>0)
                foreach(var h in view.roster)if(h?.hero=="texas2" || h?.hero=="surtr" || h?.hero=="gladiia"){WarmElement();break;}
            if(inkSolo124 && !detail257.started && view.units!=null)
            {
                detail257.started=view.roster!=null && Visible(self)!=null;
                int level=FxQuality257D.Level;
                detail257.Register(library,Visible(self)?.hero,level);
                if(view.roster!=null)foreach(var row in view.roster)
                    detail257.Register(library,row?.hero,level);
                foreach(var unit in view.units)if(unit?.kind=="hero")
                    detail257.Register(library,unit.hero,level);
            }
#else
            springVisible125=false;
            foreach(var unit in view.units)
                if(unit.alive && (unit.Ram125 || unit.Rider125)){springVisible125=true;break;}
#endif
            SyncStrikes();
            solarSentries.Clear();
            SyncInes();
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            Receive117(liveEffects117,previous);
#endif
            sustained.Clear();
            gauntlets.Clear();
            eyjaMarks.Clear();
            returns.Clear();
            recalls.Clear();
            recallEnds.Clear();
            // Only currently visible units can supply mobile centers. Never
            // reconstruct a hidden caster from the roster or an earlier event.
            foreach(var u in view.units??Array.Empty<Unit>())
            {
                if(u==null || !u.alive)continue;
                if(u.kind=="sentry" && (u.nearlSun167 || u.id?.StartsWith("sun167-",StringComparison.Ordinal)==true))solarSentries.Add(u);
                if((u.kind=="sentry" && u.role=="inesSentry") || (u.hero=="ines" && u.buffs?.ines1?.t>0))
                    inesAnchors.Add(u);
                if(u.eyjaSummon149f && u.kind=="summon" && (uint)u.eyjaSlot159F<2 && u.expires149f>view.time)
                {
                    // A visible companion may be the only visible member of
                    // the pair. The slot belongs to it and needs no owner ID.
                    PrepareEyja();
                    eyjaMarks.Add((u,u.eyjaSlot159F,u.expires149f-view.time));
                }
                if(u.kind!="hero")continue;
                if(u.recall?.t>0)recalls.Add(u);
                if(UlpianRecast.Ready(u,team))
                {
                    if(!returnIcon)Prepare(u.hero);
                    returns.Add(u);
                }
                if(u.hero=="eyja")
                {
                    if(u.buffs?.eyja2?.t>0)eyjaMarks.Add((u,2,u.buffs.eyja2.t));
                    else if(u.buffs?.eyja0?.t>0)eyjaMarks.Add((u,0,u.buffs.eyja0.t));
                }
                if(CalciumState.Read(u)!=null){WarmCalcium();gauntlets.Add(u);}
                if(u.hero=="saria" && u.buffs?.saria2?.t>0)sustained.Add((u,null));
                if(u.hero=="texas2" && u.texas193?.rUntil>view.time)sustained.Add((u,null));
                if(u.hero!="logos" || u.logos195==null)continue;
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                if(inkSolo124)continue;
#endif
                // E and R are mutually exclusive. Never project a line to an
                // old event coordinate when either endpoint leaves this view.
                if(u.logos195.Eactive && u.logos195.Eremaining>0 && !string.IsNullOrEmpty(u.logos195.ETarget))
                {
                    var target=Visible(u.logos195.ETarget);
                    if(target?.kind=="hero" && target.alive && target.team!=u.team)sustained.Add((u,target));
                    continue;
                }
                if(!u.logos195.Ractive)continue;
                var field=u.logos195.field;
                if(field!=null && field.owner==u.id && field.team==u.team && field.life==u.logos195.life &&
                    field.rad>0 && field.arc>0 && field.arc<=360 && field.expires>view.time &&
                    u.logos195.Rremaining>0)sustained.Add((u,null));
            }
            foreach(var e in view.events??Array.Empty<CombatEvent>())
            {
                if(e.type!="recallComplete" && e.type!="recallCancel")continue;
                float age=view.time-e.time;
                if(age<0 || age>=(e.type=="recallComplete"?RecallArrival:RecallInterrupt))continue;
                var caster=Visible(e.from);
                if(caster?.alive==true && !(caster.recall?.t>0))recallEnds.Add(e);
            }
            for(int i=bursts.Count-1;i>=0;i--)
            {
                var b=bursts[i];
                var owner=Visible(b.cue.from);
                if(view.time-b.cue.time>=b.length || (owner?.hero!=b.cue.hero && !SkillEventRouter.VisibleMon3tr(b.cue.evt,owner)) ||
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                    (SkillEventRouter.Warning81(b.cue.evt) && Finished81(b.cue)) ||
#endif
                    !CastActive(b.cue,owner) ||
                    (!string.IsNullOrEmpty(b.cue.to) && Visible(b.cue.to)==null))bursts.RemoveAt(i);
            }
            router.Sync(view,accept);
            SyncTraces();
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            SyncUlpian(previous);
            SyncRegent();
            SyncFourFx();
#endif
            Animate(0);
        }

        public void Animate(float elapsed)
        {
            inesContacts.Clear();
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            contacts46.Clear();
#endif
            library.Stream();
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            if(inkSolo124){detail257.Tick();if(snapshot!=null){PumpElement();Pump4();}}
#endif
            if(snapshot==null)return;
            brushImpact.Animate(snapshot.time+elapsed);
            DrawTraces(snapshot.time+elapsed,elapsed);
            var shots=snapshot.flyingProjectiles195;
            var fields=snapshot.fields23;
            if(
#if !(UNITY_STANDALONE_WIN || UNITY_ANDROID) || UNITY_EDITOR
                !springVisible125 &&
#endif
                gauntlets.Count==0 && solarSentries.Count==0 && !inesActive && strikes.Count==0 && bursts.Count==0 && sustained.Count==0 && eyjaMarks.Count==0 && returns.Count==0 && recalls.Count==0 && recallEnds.Count==0 &&
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
#if !UNITY_EDITOR
                !hasInk124 && !running4 && live117.Count==0 && !(snapshot.boards167?.Length>0) && !(snapshot.solo102?.fields?.Length>0) &&
#endif
                !ulpianActive && regentCount==0 && shields.Count==0 && !hasFourFields && fourCount==0 &&
#endif
                !(shots?.Length>0) && !(fields?.Length>0) && !(snapshot.gdglowMarks1516?.Length>0) &&
                hexCues.Count==0 && !(snapshot.hexFields206?.Length>0))
            {
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                autumn?.End(true);
                foreach(var bank in native19.Values)bank.End(true);
#endif
                if(drawing)pool.Reset();
                drawing=false;
                return;
            }
            drawing=true;
            pool.Begin();
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            BeginInk124();
            Draw4(snapshot.time+elapsed,elapsed);
#endif
            float now=snapshot.time+elapsed;
            for(int i=bursts.Count-1;i>=0;i--)
            {
                var b=bursts[i];
                float age=now-b.cue.time;
                if(age>=0 && age<b.length)Play(b,age);
            }
            DrawGauntlets(elapsed);
            DrawSolarFields(now);
            DrawStrikes(now);
            if(inesActive)DrawInesWorld(now);
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            DrawUlpian(now);
            DrawRegent(now);
            DrawFourFx(now);
#if !UNITY_EDITOR
            Fields88(now);
            Channels102(now);
            Draw117(now);
#endif
#endif
            int count=0;
            foreach(var shot in shots??Array.Empty<WorldEffect>())
            {
                if(count>=MaxShots)break;
                if(Projectile(shot,elapsed))count++;
            }
            count=0;
            foreach(var field in fields??Array.Empty<WorldEffect>())
            {
                if(count>=MaxFields)break;
                if(field.r<=0 || field.end<=now || now<field.start)continue;
                var p=new Vector3(field.x,height(field.x,field.z),field.z);
                if(!OnScreen(p,field.r))continue;
                #if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                if(Ready4("dionysus"))Stage4(field,p,now);
#endif
            var style=library.Lookup("dionysus",field.i);
                var color=style?.tint??Color.cyan;
                color.a=.44f;
                pool.Draw(p,Horizontal,field.r*2,
                    new Vector4(5,(now-field.start)%1,0,0),color);
                // The pulse fades each second. Keep a separate, steady edge at
                // the real damage radius for the entire active interval.
                if(count==boundaries.Count)boundaries.Add(new SkillBoundary());
                boundaries[count].Draw(pool,p,field.r,height,FieldTeam(field),team);
                count++;
            }
            // Use only current, visible target marks. No persistent follow-up
            // object survives a dispel, rewind, death or lost sight.
            foreach(var mark in snapshot.gdglowMarks1516??Array.Empty<GlowMark1516>())
            {
                if(count>=MaxFields || mark==null || mark.remaining<=elapsed || mark.radius<=0 ||
                    Visible(mark.to)?.alive!=true)continue;
                var at=Ground(new Vector2(mark.x,mark.z));
                if(!OnScreen(at,mark.radius))continue;
                if(count==boundaries.Count)boundaries.Add(new SkillBoundary());
                boundaries[count++].Draw(pool,at,mark.radius,height,mark.team,team);

#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                if(inkSolo124){Mark257(mark,at,now,elapsed);continue;}
#endif
                float phase=1-Mathf.Clamp01((mark.delayRemaining-elapsed)/.65f);
                pool.Draw(at,Horizontal,mark.radius*2,new Vector4(5,phase,0,0),
                    new Color(.95f,.43f,.93f,.64f));
            }
            // These first impacts are instantaneous. Their fixed centers do
            // not follow a moving companion or a subsequent rain pulse.
            foreach(var b in bursts)
            {
                var cue=b.cue;
                bool rain=cue.hero=="texas2" && cue.slot==2;
                if(!rain && (cue.hero!="eyja" || cue.slot!=1))continue;
                if(cue.hit || now<cue.time || now>=cue.time+.27f)continue;
                float r=rain && cue.radius>0?cue.radius:b.style.radius;
                var p=new Vector3(cue.target.x,height(cue.target.x,cue.target.y),cue.target.y);
                if(r<=0 || !OnScreen(p,r))continue;
                if(count==boundaries.Count)boundaries.Add(new SkillBoundary());
                boundaries[count++].Draw(pool,p,r,height,Visible(cue.from)?.team,team,impact:true);
            }
            if(snapshot.hexMode)DrawHex(now,count);
            DrawSustained(now,elapsed);
            DrawEyja(elapsed);
            DrawReturns();
            DrawRecalls(now,elapsed);
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            FlushInk124(now,elapsed);
#else
            if(springVisible125)DrawSpringLite125(now);
#endif
            pool.End();
        }

#if !(UNITY_STANDALONE_WIN || UNITY_ANDROID) || UNITY_EDITOR
        // Reuse the existing battle effect pool instead of loading the desktop
        // effect atlases on a phone. Only present actors in the team snapshot.
        bool springVisible125;
        void DrawSpringLite125(float now)
        {
            var ally=new Color(.33f,.86f,1f,.83f);
            var hostile=new Color(1f,.47f,.34f,.83f);
            foreach(var u in snapshot.units)
            {
                if(!u.alive || !(u.Ram125 || u.Rider125))continue;
                var point=Ground(new Vector2(u.x,u.z));
                if(!OnScreen(point,5))continue;
                pool.Draw(point,Horizontal,u.Rider125?6:4.5f,
                    new Vector4(5,Mathf.Repeat(now-u.spring125.start,1),0,0),u.team==team?ally:hostile);
            }
            int remaining=12;
            foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
            {
                if(e.type!="springFire125" && e.type!="springBite125")continue;
                float t=(now-e.time)/.16f;
                if(t<0 || t>=1 || Visible(e.from)==null || Visible(e.to)==null)continue;
                var from=Ground(new Vector2(e.ox,e.oz))+camera.transform.up*(e.type=="springFire125"?7:2);
                var to=Ground(new Vector2(e.x,e.z))+camera.transform.up*1.55f;
                var point=Vector3.Lerp(from,to,t);
                if(!OnScreen(point,2))continue;
                pool.Draw(point,camera.transform.rotation,1.85f,new Vector4(2,t,0,0),e.team==team?ally:hostile);
                if(--remaining==0)break;
            }
        }
#endif
        const float RecallArrival=.78f,RecallInterrupt=.23f;
        static float Ease(float t)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(t));

        void DrawRecalls(float now,float elapsed)
        {
            foreach(var u in recalls)
            {
                var center=new Vector3(u.x,height(u.x,u.z)+.13f,u.z);
                if(!OnScreen(center,6))continue;
                float t=1-Mathf.Clamp01((u.recall.t-elapsed)/5f);
                float age=5*t,open=Ease(age/.38f),lift=Ease((t-.84f)/.16f);
                int order=5000-Mathf.RoundToInt(u.z*10);
                var tint=new Color(.22f,.88f,1f,open);
                // Phase starts with this channel, independent of match time.
                // Contract the inner light as the last part of the arc fills.
                float diameter=Mathf.Lerp(5.8f,9.6f,open);
                pool.Draw(center,Horizontal,Vector2.one*diameter,new Vector4(13,t,age,0),tint,fixedOrder:order-3);
                float h=(7.6f+4*lift)*(.52f+.48f*open);
                pool.Draw(center+camera.transform.up*(h*.46f),camera.transform.rotation,
                    new Vector2(9.4f-2.3f*lift,h),new Vector4(14,t,age,0),tint,fixedOrder:order-2);

                // Each mote travels around the operator in world space. Sort
                // the far side behind the sprite, with a soft birth and exit.
                var right=camera.transform.right;
                var depth=Vector3.Cross(right,Vector3.up);
                for(int i=0;i<9;i++)
                {
                    float phase=Mathf.Repeat(age*(.37f+.057f*(i%4))+i*.618034f,1);
                    float angle=i*2.4f+age*(.87f+.11f*(i%3))+.7f*phase+lift;
                    float side=Mathf.Sin(angle);
                    float radius=(3.48f-.85f*phase+.2f*Mathf.Cos(i))*(1-.6f*lift);
                    float rise=phase*(4.6f+.8f*(i%4))+lift*3.2f;
                    var position=center+(right*Mathf.Cos(angle)+depth*side)*radius+Vector3.up*rise;
                    float alpha=open*Ease(phase*6)*Ease((1-phase)*3.5f);
                    float size=.56f+.17f*(i%3);
                    pool.Draw(position,camera.transform.rotation,new Vector2(size,size*(1.4f+lift)),
                        new Vector4(14,phase,age,2),new Color(.59f,1,1,alpha),fixedOrder:side>0?order-1:order+1);
                }
            }
            foreach(var e in recallEnds)
            {
                bool complete=e.type=="recallComplete";
                float t=(now-e.time)/(complete?RecallArrival:RecallInterrupt);
                var center=new Vector3(e.x,height(e.x,e.z)+.13f,e.z);
                if(t<0 || t>=1 || !OnScreen(center,7))continue;
                int order=5000-Mathf.RoundToInt(e.z*10);
                float fade=1-Ease(t);
                float spread=1-(1-t)*(1-t);
                var tint=new Color(.26f,.9f,1f,fade*(complete?1:.65f));
                pool.Draw(center,Horizontal,Vector2.one*(complete?5+8*spread:9.6f-1.4f*spread),
                    new Vector4(13,t,0,complete?1:-1),tint,fixedOrder:order-3);
                if(!complete)continue;
                float h=10*fade+1;
                pool.Draw(center+camera.transform.up*(h*.46f),camera.transform.rotation,
                    new Vector2(7+3*spread,h),new Vector4(14,t,0,1),tint,fixedOrder:order-2);
            }
        }

        void DrawReturns()
        {
            int count=0;
            // An aim event may precede collision resolution. Only a live
            // allied anchor can authorize this second-stage footprint.
            foreach(var u in returns)
            {
                var a=u.anchor;
                var center=new Vector3(a.x,height(a.x,a.z),a.z);
                if(!OnScreen(center,UlpianRecast.Radius))continue;
                if(count==returnEdges.Count)returnEdges.Add(new SkillBoundary(anchor:true));
                returnEdges[count++].Draw(pool,center,UlpianRecast.Radius,height,u.team,team,impact:true);
                if(returnIcon)
                    pool.Draw(center+Vector3.up*1.2f,camera.transform.rotation,Vector2.one*2.6f,
                        new Vector4(12,1,2,0),new Color(.22f,.91f,1),returnIcon,fixedOrder:BattleEffectPool.BadgeOrder);
            }
        }

        void DrawEyja(float elapsed)
        {
            foreach(var (unit,slot,remaining) in eyjaMarks)
            {
                if(remaining<=elapsed || eyjaIcons==null || !eyjaIcons[slot])continue;
                bool hero=unit.kind=="hero";
                // A Q companion usually trails to the caster's right.
                var p=new Vector3(unit.x,height(unit.x,unit.z)+1.2f,unit.z)+camera.transform.right*(hero?-2.1f:1.5f);
                if(!OnScreen(p,1.2f))continue;
                // Q and E summons both last for the Q duration. The E impact
                // itself has no duration and must never start a second clock.
                float duration=library.Lookup("eyja",slot==2?2:0)?.duration??0;
                if(duration<=0)continue;
                float progress=Mathf.Clamp01((remaining-elapsed)/duration);
                var color=unit.team==team?new Color(.22f,.91f,1):new Color(1,.37f,.31f);
                pool.Draw(p,camera.transform.rotation,Vector2.one*(hero?2.2f:1.9f),new Vector4(12,progress,slot,0),
                    color,eyjaIcons[slot],fixedOrder:BattleEffectPool.BadgeOrder);
            }
        }

        void DrawSustained(float now,float elapsed)
        {
            int circles=0,wedges=0,calcium=0;
            foreach(var (u,target) in sustained)
            {
                if(target!=null)
                {
                    if(elapsed<u.logos195.Eremaining)DrawLink(u,target,now);
                }
                else if(u.hero=="saria" || u.hero=="texas2")
                {
                    bool rain=u.hero=="texas2";
                    if(rain?now>=u.texas193.rUntil:elapsed>=u.buffs.saria2.t)continue;
                    float r=rain?9f:(library.Lookup("saria",2)?.radius??14.4f);
                    var at=new Vector3(u.x,height(u.x,u.z),u.z);
                    if(r<=0 || !OnScreen(at,r))continue;
                    if(!rain)
                    {
                        if(calcium==calciumFields.Count)calciumFields.Add(new CalcificationField());
                        bool reduced=false;
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                        reduced=FxQuality257D.Level<=0;
#endif
                        float age=Mathf.Clamp(10f-u.buffs.saria2.t+elapsed,0,10);
                        calciumFields[calcium++].Draw(pool,camera,at,r,age,height,u.team,team,snapshot?.units,reduced);
                        continue;
                    }
                    if(rain)
                    {
                        // The exported sword and rain aura share one atlas.
                        // Use the authoritative five-second window, so a seek
                        // or returning from fog resumes the right pulse.
                        float age=Mathf.Max(0,5+now-u.texas193.rUntil);
                        float pulse=age-Mathf.Floor(age);
                        var clip=library.Lookup("texas2",2)?.cast;
                        if(clip!=null && pulse<clip.duration)
                            DrawClip(clip,SkillLibrary.Resolve(clip),pulse,at+Vector3.up*Floor,Vector2.right,false);
                        // The first 0.27 seconds show the 7-unit landing.
                        if(age<.27f)continue;
                    }
                    if(circles==auras.Count)auras.Add(new SkillBoundary(aura:true));
                    auras[circles++].Draw(pool,at,r,height,u.team,team);
                }
                else
                {
                    var field=u.logos195.field;
                    if(elapsed>=u.logos195.Rremaining || now>=field.expires)continue;
                    var at=new Vector3(field.x,height(field.x,field.z),field.z);
                    if(!OnScreen(at,field.rad))continue;
                    if(wedges==sectors.Count)sectors.Add(new SkillSector());
                    sectors[wedges++].Draw(pool,at,field,height,team);
                }
            }
        }

        void DrawLink(Unit caster,Unit target,float now)
        {
            if(!linkTrail)return;
            var a=new Vector3(caster.x,height(caster.x,caster.z)+3,caster.z);
            var b=new Vector3(target.x,height(target.x,target.z)+3,target.z);
            var center=(a+b)*.5f;
            var axis=b-a;
            float length=axis.magnitude;
            if(length<.01f || !OnScreen(center,length*.5f+1))return;
            // Keep local X exactly on the 3D endpoints. Only the transverse
            // direction faces the camera, including on uneven terrain.
            var up=Vector3.Cross(camera.transform.forward,axis);
            if(up.sqrMagnitude<.000001f)return;
            var rotation=Quaternion.LookRotation(Vector3.Cross(axis,up),up);
            var tint=Color.Lerp(new Color32(0xa6,0x9b,0xd7,255),
                caster.team==team?new Color(.22f,.91f,1):new Color(1,.37f,.31f),.52f);
            pool.Draw(center,rotation,new Vector2(length,1.5f),new Vector4(11,Mathf.Repeat(now*2,1),0,0),tint,linkTrail);
        }

        string FieldTeam(WorldEffect field)
        {
            // A public area can remain visible while its caster is in fog.
            // Only consult the public roster for affiliation, never position.
            if(!string.IsNullOrEmpty(field.team))return field.team;
            if(string.IsNullOrEmpty(field.owner))return null;
            if(snapshot.roster!=null)
                foreach(var u in snapshot.roster)if(u.id==field.owner)return u.team;
            return Visible(field.owner)?.team;
        }

        static readonly Quaternion Horizontal=Quaternion.Euler(90,0,0);
        Vector3 Ground(Vector2 point)=>new Vector3(point.x,height(point.x,point.y)+Floor,point.y);

        bool OnScreen(Vector3 p,float margin)
        {
            var v=camera.WorldToViewportPoint(p);
            float radius=margin/(2*camera.orthographicSize);
            return v.z>0 && Mathf.Abs(v.x-.5f)<.5f+radius/camera.aspect && Mathf.Abs(v.y-.5f)<.5f+radius;
        }

        Quaternion Billboard(Vector2 axis)
        {
            var rotation=camera.transform.rotation;
            var projected=Quaternion.Inverse(rotation)*new Vector3(axis.x,0,axis.y);
            return rotation*Quaternion.AngleAxis(Mathf.Atan2(projected.y,projected.x)*Mathf.Rad2Deg,Vector3.forward);
        }

#if UNITY_STANDALONE_WIN || UNITY_ANDROID
        internal Func<string,Vector3,(Vector3 point,Vector3 muzzle)?> TowerLaunch;
#endif
        bool Projectile(WorldEffect shot,float elapsed)
        {
            var point=new Vector2(shot.x,shot.z);
            var weapon=Weapon.For(shot.hero);
            // Interpolate between two visible samples only. On a gap, fog
            // transition, or a dispel there is no predicted continuation.
            float blend=Mathf.Min(.045f,shotSpan);
            CombatEvent launch=null;
            bool hex=snapshot.hexMode && shot.id!=null && hexLaunches.TryGetValue(shot.id,out launch) &&
                launch.from==shot.owner;
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            // The CourtPresenter already draws this basic attack. Keep the
            // ordinary projectile when the caster is hidden or a hex owns it.
            if(!hex && shot.hero=="duke234" && shot.slot<0 && shot.kind=="homing" &&
                Visible(shot.owner)!=null)
            {
                foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
                    if(e?.type=="duke234" && e.action=="attack" && e.from==shot.owner &&
                        e.time<=snapshot.time+.001f && snapshot.time<=e.time+e.duration+.001f && Visible(e.to)!=null)
                        return false;
            }
#endif
            bool basic=hex || weapon.Ranged && shot.kind=="homing" && shot.slot<0;
            var axis=new Vector2(shot.x-shot.ox,shot.z-shot.oz);
            bool smoothShot=basic || shot.kind=="injection";
            #if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            smoothShot|=inkSolo124 && !hex && Ready4(shot.hero) && (shot.kind=="ceobe"||shot.kind=="schwarz");
#endif
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            bool quill=inkSolo124 && !hex && IsQuill124(shot);
            smoothShot|=quill || (inkSolo124 && !hex && shot.kind=="homing" && (shot.hero=="typhon" || shot.hero=="gdglow"));
#endif
            if(smoothShot && lastShots!=null && !string.IsNullOrEmpty(shot.id))
                foreach(var prev in lastShots)
                    if(prev.id==shot.id && prev.owner==shot.owner && prev.hero==shot.hero)
                    {
                        var from=new Vector2(prev.x,prev.z);
                        // Keep the last visible tangent even after interpolation
                        // ends. A homing shot should not turn back to its muzzle.
                        var segment=point-from;
                        if(segment.sqrMagnitude>.0001f)axis=segment.normalized*axis.magnitude;
                        if(elapsed<blend)point=Vector2.Lerp(from,point,elapsed/blend);
                        break;
                    }
            #if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            if(!hex && shot.kind!="injection" && Shot4(shot,point,axis,snapshot.time+elapsed))return true;
#endif
            if(shot.kind=="injection")return InjectorFlight(shot,point);
            var p=Ground(point)+(basic?camera.transform.up*2.52f:Vector3.up*1.68f);
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            if(!basic && TowerLaunch!=null)
            {
                var origin=TowerLaunch(shot.owner,p);
                if(origin.HasValue)
                {
                    var launchPoint=origin.Value;
                    // A barrel is above and off the tower's centreline. Use
                    // the actual 3D segment to orient and trim its tracer.
                    var rotation=camera.transform.rotation;
                    var travel=Quaternion.Inverse(rotation)*(launchPoint.point-launchPoint.muzzle);
                    float visible=new Vector2(travel.x,travel.y).magnitude;
                    if(visible<.25f)return false; // muzzle flash only
                    if(!OnScreen(launchPoint.point,3))return false;
                    var aim=rotation*Quaternion.AngleAxis(Mathf.Atan2(travel.y,travel.x)*Mathf.Rad2Deg,Vector3.forward);
                    float span=Mathf.Min(visible,4.2f);
                    var tint=shot.team==team?new Color(.53f,.87f,1):new Color(1,.55f,.24f);
                    pool.Draw(launchPoint.point-aim*Vector3.right*(span*.255f),aim,new Vector2(span,1.7f),
                        new Vector4(10,0,0,0),tint);
                    return true;
                }
            }
#endif
            if(!OnScreen(p,3))return false;
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            if(quill)return QuillFlight124(point,axis,shot);
            if(inkSolo124 && !hex && shot.kind=="homing" && (shot.hero=="typhon" || shot.hero=="gdglow"))
                return Flight257(shot,point,axis,snapshot.time+elapsed);
#endif
            if(hex)
            {
                DrawHexFlight(launch.hexProjectile206,p,axis,shot.owner==viewer?1:.83f,snapshot.time+elapsed);
                return true;
            }
            if(basic)
            {
                var tint=weapon.tint;
                tint.a=shot.owner==viewer?1f:.83f;
                var clip=library.Flight(shot.hero);
                var tex=SkillLibrary.Resolve(clip);
                if(tex && axis.sqrMagnitude>=.001f)
                {
                    // Keep the luminous head on the public projectile sample. No
                    // extrapolation, duplicate trail or offscreen target lookup.
                    float launched=shot.launchAt>0?shot.launchAt:shot.start;
                    float age=Mathf.Max(0,snapshot.time+elapsed-launched);
                    int cell=Mathf.Min(15,(int)(16*Mathf.Repeat(age/clip.duration,1)));
                    var rotation=Billboard(axis);
                    float scale=Mathf.Clamp((axis.magnitude+1.6f)/3.4f,.55f,1);
                    pool.Draw(p,rotation,clip.span*scale,new Vector4(0,cell,.065f,0),
                        new Color(1,1,1,tint.a),tex);
                }
                else if(axis.sqrMagnitude<.001f)
                    pool.Draw(p,camera.transform.rotation,1.35f,new Vector4(2,0,0,0),tint);
                else
                {
                    var rotation=Billboard(axis);
                    float length=Mathf.Min(weapon.tail,1.5f+axis.magnitude);
                    pool.Draw(p-rotation*Vector3.right*(length*.255f),rotation,new Vector2(length,weapon.width),
                        new Vector4(19,0,weapon.shape,1),tint,fixedOrder:BattleEffectPool.ImpactOrder);
                }
                return true;
            }
            var style=library.Lookup(shot.hero,shot.slot);
            var color=style?.tint??(shot.team==team?new Color(.53f,.87f,1):new Color(1,.55f,.24f));
            // Anchor the luminous head to the public projectile coordinate.
            // Do not extrapolate through fog or use a hidden target's position.
            if(axis.sqrMagnitude>.001f)
            {
                var rotation=Billboard(axis);
                float length=Mathf.Clamp(axis.magnitude*1.35f,1.35f,4.2f);
                pool.Draw(p-rotation*Vector3.right*(length*.255f),rotation,new Vector2(length,1.7f),
                    new Vector4(10,0,0,0),color);
            }
            else pool.Draw(p,camera.transform.rotation,1.12f,new Vector4(2,0,0,0),color);
            return true;
        }

        void DrawClip(SkillLibrary.Clip clip,Texture2D texture,float age,Vector3 at,Vector2 direction,bool hit,float opacity=1,bool behind=false,float scale=1)
        {
            if(!texture)return;
            int frame=Mathf.Clamp((int)(16*age/clip.duration),0,15);
            var rotation=clip.directional?Billboard(direction):camera.transform.rotation;
            var center=at+Vector3.up*(hit?1.87f:1.24f);
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            if(clip.hero=="ulpian" && (clip.slot==0 || clip.slot==2))
            {
                if(hit)DrawTideContact(clip,texture,center,frame,opacity);
                else pool.Draw(center,rotation,clip.span,new Vector4(-2,frame,4,4),new Color(1,1,1,opacity),texture);
                return;
            }
#endif
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            if(inkSolo124 && FxQuality257D.Level>0)
            {
                var shape=Cell257(age/clip.duration,clip.directional);
                if(FxQuality257D.Level>=2 && detail257.Get(clip.name,out var hi))
                {
                    texture=hi;
                }
                else if(!DetailList257D.Smooth(clip.name))
                    shape=new Vector4(0,frame,.064f,0);
                pool.Draw(center,rotation,Vector2.one*(clip.span*scale),shape,new Color(1,1,1,opacity),texture,
                    fixedOrder:behind?TrailOrder+2:0);
                return;
            }
#endif
            pool.Draw(center,rotation,Vector2.one*(clip.span*scale),new Vector4(0,frame,.064f,0),new Color(1,1,1,opacity),texture,
                fixedOrder:behind?TrailOrder+2:0);
        }

        void Play(Burst b,float age)
        {
            var cue=b.cue;
            if(cue.hero=="saria" && MedicBurst(b,age))return;
            if(cue.hero=="nearl2" && cue.slot==0 && cue.evt?.type=="skill")return;
            if(cue.hero=="ines" && cue.slot!=2){DrawInes(b,age);return;}
            var style=b.style;
            if(cue.RapidCut)return;
            if(ReduceFlashes && cue.hit && style.family!="heal" &&
                (age>.22f || !string.IsNullOrEmpty(viewer) && cue.from!=viewer && cue.to!=viewer))return;
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            if(TrioEvent32.Owns(cue)){DrawTrio32(cue,age,b.length);return;}
#if !UNITY_EDITOR
            if(Suppressed4(cue))return;
            if(inkSolo124 && IsVolley257(cue.hero) && VolleyCue257(b,age))return;
            if(IsPulse105(cue)){Pulse105(cue,age);return;}
            if(inkSolo124 && InkCue124(b,age))return;
            if(SkillEventRouter.Warning81(cue.evt))
            {
                if(cue.hero=="wang")
                {
                    float half=cue.evt.half;
                    if(!(half>0 && half<=40))half=13;
                    DrawBoard88(cue.target,half,Visible(cue.from)?.team,age,true);
                    return;
                }
                // Only track visible targets. The field shader fades its last
                // half-cycle, so keep it in the lit phase until impact.
                var target=Visible(cue.to);
                if(target==null || !target.alive)return;
                var ground=Ground(new Vector2(target.x,target.z));
                if(!OnScreen(ground,style.radius))return;
                var warn=style.tint;
                warn.a=.72f;
                pool.Draw(ground,Horizontal,style.radius*2.22f,
                    new Vector4(5,.08f+.4f*age/b.length,0,age*3),warn);
                return;
            }
#endif
#endif
            bool area=style.family=="area" || style.family=="summon";
            bool attached=!cue.hit && (style.self || cue.hero=="logos");
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            // Do not drag a committed impact along when the caster walks away.
            if(cue.evt?.type=="mudrock1512")attached=false;
#endif
            var point=cue.hit || (!style.self && (area || style.family=="target" || style.family=="heal"))?cue.target:cue.origin;
            if(attached)
            {
                var owner=Visible(cue.hero=="kaltsit" && !string.IsNullOrEmpty(cue.to)?cue.to:cue.from);
                if(owner==null || !owner.alive)return;
                point=new Vector2(owner.x,owner.z);
                if(cue.hero=="logos" && cue.slot==2 && owner.logos195?.field is LogosField field && field.owner==owner.id)
                {
                    point=new Vector2(field.x,field.z);
                    cue.direction=new Vector2(Mathf.Cos(field.dir),Mathf.Sin(field.dir));
                }
            }
            var at=Ground(point);
            float span=b.clip?.span??0;
            if(!OnScreen(at,Mathf.Max(span*.5f,cue.hit?4:Mathf.Clamp(style.range,9,32))))return;

            var tex=b.clip!=null && age<b.clip.duration?SkillLibrary.Resolve(b.clip):null;
            // Fade secondary multi-hit layers in a pileup. Cast telegraphs,
            // local hits, healing, and persistent zone edges keep full weight.
            float opacity=cue.hit && bursts.Count>10 && viewer!=null && cue.from!=viewer &&
                cue.to!=viewer && style.family!="heal"?Mathf.Lerp(1,.44f,(bursts.Count-10)/14f):1;
            if(ReduceFlashes && style.family!="heal")
                opacity*=cue.hit?.58f:cue.from==viewer?.78f:.53f;
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            if(inkSolo124 && pigment124 && cue.hero!="mlynar")
            {
                opacity=Contact257(opacity);
                if(ElementBurst(b,at,age,opacity))return;
                if(cue.hit)ContactDetail257(b,at,age,opacity);
                else DetailCast257(b,age,opacity);
            }
#endif
            if(cue.hero=="ines" && cue.slot==2 && cue.hit && tex!=null)
                opacity*=InesReturn(b,at,age,opacity);
            bool texas=!cue.hit && cue.hero=="texas2";
            bool rain=texas && cue.slot==2 && Visible(cue.from)?.texas193?.rUntil>0;
            if(tex!=null && !rain)
            {
                // The slash and crossing trails are centered on the actual
                // path. The cone itself still originates at the caster's feet.
                var attach=texas?Ground(cue.slot==2?cue.target:(cue.origin+cue.target)*.5f):at;
                // Preserve the silhouette when a cast atlas, a live shape
                // and a hit coincide. Contacts still read in front.
                bool custom=!cue.hit && UsesCustomTrace(cue);
                if(custom)
                {
                    opacity*=cue.hero=="talulah" && cue.slot==1?.55f:.76f;
                    if(cue.hero=="lee" && cue.slot==2 || cue.hero=="skadi" && cue.slot==2)
                        attach=Ground(cue.origin);
                }
                bool finisher=cue.hero=="chen" && cue.hit && cue.slot==2;
                if(finisher)opacity*=cue.evt?.final==true?.83f:.46f;
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                if(!DrawBand105(b,tex,attach,age))
#endif
                    DrawClip(b.clip,tex,age,attach,cue.direction,cue.hit,opacity,custom || ReduceFlashes && !cue.hit,
                    finisher?.65f:1);
            }

#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            if(cue.evt?.type=="operator167" && cue.evt.action=="boardBorn" &&
                snapshot.boards167?.Length>0)return;
#endif
            // Thin ground accents keep the source particles legible over pale stone.
            // For stages with no exported layers they carry the full shape and hue.
            float life=cue.hit?.265f:.49f;
            if(age>=life)return;
            float t=age/life;
            var tint=style.tint;
            float phase=cue.slot*.93f;
            bool faint=tex!=null && b.clip.visible<260;
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            // Keep the baked contact. Its sparse 9/16 active frames need the
            // existing short accent even when the atlas is already resident.
            if(snapshot.solo102?.enabled==true && cue.hit && cue.hero=="mlynar" && cue.slot==2 && tex!=null)
                faint=true;
#endif
            tint.a=(tex==null?.91f:faint?.69f:.31f)*opacity;
            if(cue.hit)
            {
                if(tex!=null && !faint)return;
                var size=(cue.slot==2?6.4f:4.7f)*(.76f+t*.38f);
                pool.Draw(at+Vector3.up*1.94f,camera.transform.rotation,size,
                    new Vector4(style.family=="heal"?7:6,t,0,phase),tint);
                return;
            }

            if(UsesCustomTrace(cue))return;
            float radius=cue.radius>0?cue.radius:style.radius;
            var axis=cue.direction;
            float angle=Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg;
            var flat=Quaternion.AngleAxis(-angle,Vector3.up)*Horizontal;
            switch(style.family)
            {
                case "line":
                case "dash":
                    float distance=(cue.target-cue.origin).magnitude;
                    float length=style.range>0 && style.range<=36?style.range:Mathf.Clamp(distance,3,36);
                    if(cue.hero=="ulpian" && cue.slot==2 && distance<=.1f)
                    {
                        pool.Draw(at,Horizontal,UlpianRecast.Radius*2,new Vector4(5,t,0,phase),tint);
                        break;
                    }
                    #if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                    if(cue.hero=="dionysus" && cue.evt?.type=="v23wave")
                        length=distance;
                    else
#endif
                    if(texas || cue.hero=="ulpian" && distance>.1f)length=distance;
                    else if(style.family=="dash" && distance>1)length=Mathf.Min(length,distance);
                    float width=Mathf.Clamp(style.width*1.38f,2.7f,10);
                    pool.Draw(Ground(cue.origin+axis*(length*.5f)),flat,new Vector2(length,width),
                        new Vector4(3,t,0,phase),tint);
                    break;
                case "cone":
                    float reach=Mathf.Clamp(style.range>0?style.range:radius,3,27);
                    float halfAngle=(style.angle>0?style.angle:100)*Mathf.Deg2Rad*.5f;
                    pool.Draw(at,flat,reach*2.28f,new Vector4(4,t,halfAngle,phase),tint);
                    break;
                case "area":
                case "summon":
                    float r=Mathf.Clamp(radius>0?radius:4.2f,1.6f,18);
                    pool.Draw(at,Horizontal,r*2.22f,new Vector4(style.shape=="square"?9:5,t,0,phase),tint);
                    break;
                case "target":
                    if(tex==null || faint)pool.Draw(at+Vector3.up*1.75f,camera.transform.rotation,
                        5.2f,new Vector4(6,t,0,phase),tint);
                    break;
                case "heal":
                    pool.Draw(at+Vector3.up*(1.42f+2*t),camera.transform.rotation,
                        5.5f,new Vector4(7,t,0,phase),tint);
                    break;
                default:
                    pool.Draw(at,Horizontal,Mathf.Clamp(radius*2.3f,6.75f,18),
                        new Vector4(8,t,0,phase),tint);
                    break;
            }
        }

        public void Reset()
        {
            brushImpact.Reset();
            solarSentries.Clear();
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            contacts46.Clear();
#endif
            ClearSpells();
            router.Reset();
            ClearTraces();
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
#if !UNITY_EDITOR
            Clear117();
            ClearInk124();
            Reset4();
#endif
            ResetUlpian();
            ResetRegent();
            ResetFourFx();
#endif
            ResetHex();
            strikes.Clear();
            ResetInes();
            lastLaunch=0;
            lastShots=null;
            snapshot=null;
            drawing=false;
            bursts.Clear();
            sustained.Clear();
            gauntlets.Clear();
            eyjaMarks.Clear();
            returns.Clear();
            recalls.Clear();
            recallEnds.Clear();
            pool.Reset();
        }

        public void Dispose()
        {
            Reset();
            brushImpact.Dispose();
            DisposeSun();
            DisposeHex();
            foreach(var field in calciumFields)field.Dispose();
            calciumFields.Clear();
            inesArt?.Dispose();
            inesArt=null;
            foreach(var disc in inesDiscs)disc.Dispose();
            inesDiscs.Clear();
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            autumn?.Dispose();
            foreach(var bank in native19.Values)bank.Dispose();
            native19.Clear();
            fog20=null;smokeRim=fistRing=null;
#endif
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            foreach(var strip in strips102)Battlefield.DestroyOwned(strip);
            strips102.Clear();
            ClearBands105();
            Dispose117();
            DisposeInk124();
            detail257.Dispose();
            ReleaseElement();
            Release4();
#endif
            DisposeSpells();
            pool.Dispose();
            traces.Dispose();
            foreach(var edge in boundaries)edge.Dispose();
            boundaries.Clear();
            foreach(var aura in auras)aura.Dispose();
            auras.Clear();
            foreach(var sector in sectors)sector.Dispose();
            sectors.Clear();
            foreach(var edge in returnEdges)edge.Dispose();
            returnEdges.Clear();
        }
    }
}
