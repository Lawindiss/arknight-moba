using System;
using System.Collections.Generic;
using UnityEngine;
using Cue = AshLan.SkillEventRouter.Cue;
using Style = AshLan.SkillLibrary.Style;

namespace AshLan
{
    // One instance per battlefield, shared by local play, network views and replays.
    internal sealed partial class SkillPresentation : IDisposable
    {
        // Each of ten operators can have both an E and an R field.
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

        public SkillPresentation(Transform parent,Camera camera,Func<float,float,float> height)
        {
            pool=new BattleEffectPool(parent,"Skill effect",overlay:true);
            this.camera=camera;
            this.height=height;
            accept=Accept;
        }

        public void Prepare(string hero)
        {
            library.Prepare(hero);
            if(hero=="logos" && !linkTrail)linkTrail=Resources.Load<Texture2D>("SkillLinks/trail_65");
            if(hero=="eyja")PrepareEyja();
            if(hero=="ulpian" && !returnIcon)returnIcon=Resources.Load<Texture2D>("SkillIcons/ulpian_2");
        }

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
            var sample=new Burst {
                style=new Style(),
                cue=new Cue { hit=true, target=new Vector2(center.x,center.z) }
            };
            pool.Begin();
            try { Play(sample,0); }
            finally { pool.Reset(); }
        }

        void Accept(Cue cue)
        {
            if(!cue.hit && (cue.hero=="logos" || cue.hero=="saria" || cue.hero=="eyja" || cue.hero=="texas2") &&
                !CastActive(cue,Visible(cue.from)))return;
            var style=library.Lookup(cue.hero,cue.slot);
            if(style==null || (cue.evt.type=="combatHeal160" && style.family!="heal"))return;
            var clip=cue.hit?style.hit:style.cast;
            // Some personal buffs and heals contain only a contact animation.
            if(!cue.hit && style.self && clip==null)clip=style.hit;
            float length=Mathf.Max(cue.hit?.28f:.54f,clip?.duration??0);
            if(snapshot.time-cue.time>=length)return;
            if(bursts.Count==MaxBursts)
            {
                // Preserve casts under heavy multi-hit damage.
                int oldestHit=0;
                while(oldestHit<bursts.Count && !bursts[oldestHit].cue.hit)oldestHit++;
                if(oldestHit==bursts.Count && cue.hit)return;
                bursts.RemoveAt(oldestHit==bursts.Count?0:oldestHit);
            }
            bursts.Add(new Burst{cue=cue,style=style,clip=clip,length=length});
        }

        Unit Visible(string id)
        {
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

        public void Sync(Snapshot view,string observer,string self=null)
        {
            if(!string.IsNullOrEmpty(view.winner)){Reset();return;}
            if(snapshot!=null && (view.time<snapshot.time || observer!=team))Reset();
            viewer=self;
            if(snapshot==null && view.roster!=null)
                foreach(var row in view.roster)
                    if(row!=null && Weapon.For(row.hero).shape!=0)library.Prepare(row.hero);
            if(snapshot==null || snapshot.time!=view.time)
            {
                shotSpan=snapshot==null?0:view.time-snapshot.time;
                lastShots=shotSpan>0 && shotSpan<=.125f?snapshot.flyingProjectiles195:null;
            }
            snapshot=view;
            SyncStrikes();
            team=observer;
            sustained.Clear();
            eyjaMarks.Clear();
            returns.Clear();
            recalls.Clear();
            recallEnds.Clear();
            // Only currently visible units can supply mobile centers. Never
            // reconstruct a hidden caster from the roster or an earlier event.
            foreach(var u in view.units??Array.Empty<Unit>())
            {
                if(u==null || !u.alive)continue;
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
                if(u.hero=="saria" && u.buffs?.saria2?.t>0)sustained.Add((u,null));
                if(u.hero=="texas2" && u.texas193?.rUntil>view.time)sustained.Add((u,null));
                if(u.hero!="logos" || u.logos195==null)continue;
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
                if(view.time-b.cue.time>=b.length || owner?.hero!=b.cue.hero || !CastActive(b.cue,owner) ||
                    (!string.IsNullOrEmpty(b.cue.to) && Visible(b.cue.to)==null))bursts.RemoveAt(i);
            }
            router.Sync(view,accept);
            Animate(0);
        }

        public void Animate(float elapsed)
        {
            library.Stream();
            if(snapshot==null)return;
            var shots=snapshot.flyingProjectiles195;
            var fields=snapshot.fields23;
            if(strikes.Count==0 && bursts.Count==0 && sustained.Count==0 && eyjaMarks.Count==0 && returns.Count==0 && recalls.Count==0 && recallEnds.Count==0 &&
                !(shots?.Length>0) && !(fields?.Length>0))
            {
                if(drawing)pool.Reset();
                drawing=false;
                return;
            }
            drawing=true;
            pool.Begin();
            float now=snapshot.time+elapsed;
            for(int i=bursts.Count-1;i>=0;i--)
            {
                var b=bursts[i];
                float age=now-b.cue.time;
                if(age>=0 && age<b.length)Play(b,age);
            }
            DrawStrikes(now);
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
            DrawSustained(now,elapsed);
            DrawEyja(elapsed);
            DrawReturns();
            DrawRecalls(now,elapsed);
            pool.End();
        }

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
            int circles=0,wedges=0;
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
                    float r=rain?9:library.Lookup("saria",2)?.radius??0;
                    var at=new Vector3(u.x,height(u.x,u.z),u.z);
                    if(r<=0 || !OnScreen(at,r))continue;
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

        bool Projectile(WorldEffect shot,float elapsed)
        {
            var point=new Vector2(shot.x,shot.z);
            var weapon=Weapon.For(shot.hero);
            // Interpolate between two visible samples only. On a gap, fog
            // transition, or a dispel there is no predicted continuation.
            float blend=Mathf.Min(.045f,shotSpan);
            if(weapon.Ranged && shot.slot<0 && shot.kind=="homing" && lastShots!=null &&
                elapsed<blend && !string.IsNullOrEmpty(shot.id))
                foreach(var prev in lastShots)
                    if(prev.id==shot.id && prev.owner==shot.owner && prev.hero==shot.hero)
                    {
                        point=Vector2.Lerp(new Vector2(prev.x,prev.z),point,elapsed/blend);
                        break;
                    }
            bool basic=weapon.Ranged && shot.kind=="homing" && shot.slot<0;
            var p=Ground(point)+(basic?camera.transform.up*2.52f:Vector3.up*1.68f);
            if(!OnScreen(p,3))return false;
            var axis=new Vector2(shot.x-shot.ox,shot.z-shot.oz);
            if(basic)
            {
                var tint=weapon.tint;
                tint.a=shot.owner==viewer?1f:.83f;
                if(axis.sqrMagnitude<.001f)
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

        void DrawClip(SkillLibrary.Clip clip,Texture2D texture,float age,Vector3 at,Vector2 direction,bool hit,float opacity=1)
        {
            if(!texture)return;
            int frame=Mathf.Clamp((int)(16*age/clip.duration),0,15);
            var rotation=clip.directional?Billboard(direction):camera.transform.rotation;
            var center=at+Vector3.up*(hit?1.87f:1.24f);
            pool.Draw(center,rotation,clip.span,new Vector4(0,frame,.064f,0),new Color(1,1,1,opacity),texture);
        }

        void Play(Burst b,float age)
        {
            var cue=b.cue;
            var style=b.style;
            bool area=style.family=="area" || style.family=="summon";
            bool attached=!cue.hit && (style.self || cue.hero=="logos");
            var point=cue.hit || (!style.self && (area || style.family=="target" || style.family=="heal"))?cue.target:cue.origin;
            if(attached)
            {
                var owner=Visible(cue.from);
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
            bool texas=!cue.hit && cue.hero=="texas2";
            bool rain=texas && cue.slot==2 && Visible(cue.from)?.texas193?.rUntil>0;
            if(tex!=null && !rain)
            {
                // The slash and crossing trails are centered on the actual
                // path. The cone itself still originates at the caster's feet.
                var attach=texas?Ground(cue.slot==2?cue.target:(cue.origin+cue.target)*.5f):at;
                DrawClip(b.clip,tex,age,attach,cue.direction,cue.hit,opacity);
            }

            // Thin ground accents keep the source particles legible over pale stone.
            // For stages with no exported layers they carry the full shape and hue.
            float life=cue.hit?.265f:.49f;
            if(age>=life)return;
            float t=age/life;
            var tint=style.tint;
            float phase=cue.slot*.93f;
            bool faint=tex!=null && b.clip.visible<260;
            tint.a=(tex==null?.91f:faint?.69f:.31f)*opacity;
            if(cue.hit)
            {
                if(tex!=null && !faint)return;
                var size=(cue.slot==2?6.4f:4.7f)*(.76f+t*.38f);
                pool.Draw(at+Vector3.up*1.94f,camera.transform.rotation,size,
                    new Vector4(style.family=="heal"?7:6,t,0,phase),tint);
                return;
            }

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
                    if(texas)length=distance;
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
            router.Reset();
            strikes.Clear();
            lastLaunch=0;
            lastShots=null;
            snapshot=null;
            drawing=false;
            bursts.Clear();
            sustained.Clear();
            eyjaMarks.Clear();
            returns.Clear();
            recalls.Clear();
            recallEnds.Clear();
            pool.Reset();
        }

        public void Dispose()
        {
            Reset();
            pool.Dispose();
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
