using System;
using System.Collections.Generic;
using UnityEngine;
using Cue = AshLan.SkillEventRouter.Cue;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        // Indices match SkillFX/OperatorTrace. This material uses no atlas,
        // particle system, wall clock or per-cast GameObjects.
        enum Mark { Ring, Warning, Ember, Beam, Cloud, Crescent, Reticle, Impact, Shield, Charm, Path, Stacks, Grenade, Bottle, Coin }
        const string TraceShader="SkillFX/OperatorTrace";
        const int ZoneOrder=1800,TrailOrder=2400;
        readonly BattleEffectPool traces;
        readonly List<Unit> liveCasts=new List<Unit>(10);
        readonly List<CombatEvent> accents=new List<CombatEvent>(32);
        int traceSequence,traceCount;
        internal Func<float,float,WorldEffect[],bool> TerrainVisible;
        WorldEffect[] visibleSmoke;
        const int MaxAccents=36;
        const float CutDuration=.165f;
        readonly int traceLimit=Application.isMobilePlatform?48:80;

        static readonly Color Fire=new Color32(255,91,24,255);
        static readonly Color Amber=new Color32(255,188,52,255);
        static readonly Color Glacier=new Color32(77,213,255,255);
        static readonly Color Jade=new Color32(145,249,98,255);
        static readonly Color Mist=new Color32(236,67,103,255);
        static readonly Color Blood=new Color32(240,24,63,255);
        static readonly Color Dusk=new Color32(179,157,255,255);
        static readonly Color Aid=new Color32(62,237,173,255);

        static Vector2 Feet(Unit u)=>new Vector2(u.x,u.z);
        static Vector2 XZ(Point p)=>new Vector2(p.x,p.z);
        static Quaternion Facing(Vector2 axis)=>
            Quaternion.AngleAxis(-Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg,Vector3.up)*Horizontal;

        void PrimeTrace(Vector3 center)
        {
            traces.Begin();
            try {traces.Draw(center,Horizontal,1,new Vector4((int)Mark.Ring,1,0,0),Color.clear);}
            finally {traces.Reset();}
        }

        void ClearTraces()
        {
            traceSequence=0;
            visibleSmoke=null;
            liveCasts.Clear();
            accents.Clear();
            traces.Reset();
        }

        static bool IsAccent(CombatEvent e)
        {
            switch(e.type)
            {
                case "v23wave":return e.hero=="dionysus" && e.slot==0 && e.pulse1511>0;
                case "jian193":
                    return e.fromPoint!=null && e.toPoint!=null &&
                        (e.phase=="rBlink" || e.phase=="eDash" || e.phase=="rDetonate" && e.index==0);
                case "trio209":
                    switch(e.action)
                    {
                        case "magLaser":case "magFrost":case "magBomb":return true;
                        case "leeCharm":return e.mode=="attach";
                        case "leeBurst":case "leeBlink":
                        case "rayRoll":case "rayHit":return true;
                    }
                    break;
                case "cqbw1514":case "swire158":return e.action=="explode";
                case "op250":
                    switch(e.action)
                    {
                        case "cut":case "land":case "slash":case "slam":
                        case "finish":case "sheath":case "explode":return true;
                    }
                    break;
                case "kaltsit201":return e.action=="dashStart" || e.action=="healHit";
                case "skadi210":return e.action=="rEnd";
                case "duke234":return e.action=="rHit" || e.action=="take";
            }
            return false;
        }

        bool AccentVisible(CombatEvent e)
        {
            var caster=Visible(e.from);
            if(caster==null || !caster.alive)return false;
            // The same tick can change the caster into the fallen hero.
            // Duke events have no hero field, so keep using the court state.
            if(e.type=="duke234")
            {
                if(caster.duke234==null && caster.hero!="duke234")return false;
            }
            else if(caster.hero!=e.hero && !SkillEventRouter.VisibleMon3tr(e,caster))return false;
            if(!string.IsNullOrEmpty(e.to) && Visible(e.to)==null)return false;
            if((e.type=="cqbw1514" || e.type=="swire158") && caster.team!=team)
            {
                if(TerrainVisible!=null && snapshot.vision!=null)return TerrainVisible(e.x,e.z,snapshot.vision);
                foreach(var source in snapshot.vision??Array.Empty<WorldEffect>())
                    if(source!=null && Vector2.SqrMagnitude(new Vector2(e.x-source.x,e.z-source.z))<=source.r*source.r)
                        return true;
                return false;
            }
            if(e.type!="trio209" || string.IsNullOrEmpty(e.actor))return true;
            // The drone has its own stealth and visibility. Seeing its owner
            // never authorizes rendering the drone's point of origin.
            foreach(var u in snapshot.trioSummons209??Array.Empty<Unit>())
                if(u?.id==e.actor && u.owner==e.from)return true;
            return false;
        }

        void SyncTraces()
        {
            liveCasts.Clear();
            visibleSmoke=null;
            foreach(var u in snapshot.units??Array.Empty<Unit>())
            {
                // The team view attaches anonymous smoke to a witness.
                // Its visibility does not depend on the witness being alive.
                if(u?.smokeAreas250?.Length>0)visibleSmoke=u.smokeAreas250;
                if(u==null || !u.alive || u.kind!="hero")continue;
                if(u.talulah202!=null || u.kaltsit201!=null || u.trio209!=null || u.skadi210!=null ||
                    u.duke234!=null || u.op250!=null || u.skillStock?.marks!=null ||
                    u.hero=="mlynar" && u.skillStock?.edgeTime>0 ||
                    u.hero=="chen" && u.chen152?.max>0 && u.chen152.stacks>=u.chen152.max)
                    liveCasts.Add(u);
            }
            for(int i=accents.Count-1;i>=0;i--)
            {
                var e=accents[i];
                if(snapshot.time-e.time>=TraceLife(e) || !AccentVisible(e))accents.RemoveAt(i);
            }
            int latest=traceSequence;
            foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
            {
                if(e==null || e.id<=traceSequence || e.time>snapshot.time+.0001f)continue;
                latest=Math.Max(latest,e.id);
                if(!IsAccent(e) || snapshot.time-e.time>=TraceLife(e) || !AccentVisible(e))continue;
                if(accents.Count==MaxAccents)accents.RemoveAt(0);
                accents.Add(e);
            }
            traceSequence=latest;
        }

        static float TraceLife(CombatEvent e)
        {
            if(e.type=="jian193" && e.phase=="rBlink")return e.detonateAt>e.time?Mathf.Min(.6f,e.detonateAt-e.time):.5f;
            switch(e.action)
            {
                case "take":return .62f;
                case "rHit":return .32f;
                case "magLaser":return .38f;
                case "magFrost":return .65f;
                case "leeCharm":return 14f/37;
                case "dashStart":return Mathf.Clamp(e.duration+.07f,.1f,.9f);
                case "slash":return .2f;
                case "cut":return .25f;
                case "explode":return .56f;
                default:return .38f;
            }
        }

        void Stamp(Mark mark,Vector3 center,Quaternion rotation,Vector2 size,Color tint,float opacity,
            float t,float now,float seed=0,int order=ZoneOrder)
        {
            if(opacity<=.005f || traceCount>=traceLimit || !OnScreen(center,.55f*Mathf.Max(size.x,size.y)))return;
            tint.a=Mathf.Min(1,opacity);
            traces.Draw(center,rotation,size,new Vector4((int)mark,t,now,seed),tint,fixedOrder:order);
            traceCount++;
        }

        void Disk(Mark mark,Vector2 point,float radius,Color tint,float opacity,float t,float now,float seed=0)
        {
            if(!(radius>0) || radius>32)return;
            Stamp(mark,Ground(point),Horizontal,Vector2.one*radius*2,tint,opacity,t,now,seed);
        }

        void Badge(Mark mark,Vector2 point,float span,Color tint,float opacity,float t,float now,float seed=0)
        {
            if(ReduceFlashes && mark==Mark.Impact)opacity*=.58f;
            Stamp(mark,Ground(point)+camera.transform.up*2.6f,camera.transform.rotation,Vector2.one*span,
                tint,opacity,t,now,seed,mark==Mark.Reticle?BattleEffectPool.BadgeOrder:BattleEffectPool.ImpactOrder);
        }

        void Segment(Mark mark,Vector2 start,Vector2 end,float width,Color tint,float opacity,float t,float now,float seed=0)
        {
            Vector2 axis=end-start;
            float length=axis.magnitude;
            if(!(length>.02f) || length>90)return;
            var a=Ground(start);
            var b=Ground(end);
            // Align the band with both endpoint heights on crossing slopes.
            Vector3 right=(b-a).normalized;
            Vector3 across=Vector3.Cross(right,Vector3.up);
            var rotation=Quaternion.LookRotation(Vector3.Cross(right,across),across);
            Stamp(mark,(a+b)*.5f,rotation,new Vector2((b-a).magnitude,width),tint,opacity,t,now,seed,TrailOrder);
        }

        void Blade(Vector2 origin,Vector2 dir,float radius,float angle,Color tint,float t,float now,bool reverse=false)
        {
            if(t<0 || t>=1)return;
            Stamp(Mark.Crescent,Ground(origin),Facing(dir),Vector2.one*radius*2.15f,tint,
                1-Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.58f)/.42f)),t,now,
                angle*Mathf.Deg2Rad*(reverse?-.5f:.5f),TrailOrder);
        }

        void DrawTraces(float now,float elapsed)
        {
            traces.Begin();
            traceCount=0;
            // The local hero has first call on the bounded pool in a team fight.
            for(int pass=0;pass<2;pass++)
                foreach(var u in liveCasts)
                    if((u.id==viewer)==(pass==0))LiveTrace(u,now,elapsed);
            if(visibleSmoke!=null)
                foreach(var fog in visibleSmoke)
                    if(fog!=null)Disk(Mark.Cloud,new Vector2(fog.x,fog.z),fog.r,Mist,1,1,now,1);
            for(int i=accents.Count-1;i>=0 && traceCount<traceLimit;i--)
            {
                var e=accents[i];
                float t=(now-e.time)/TraceLife(e);
                if(t>=0 && t<1)Accent(e,t,now);
            }
            DrawOrdnance(now,elapsed);
            int contacts=0;
            for(int i=bursts.Count-1;i>=0 && traceCount<traceLimit;i--)
            {
                var b=bursts[i];var cue=b.cue;
                float age=now-cue.time;
                if(age<0 || age>=.45f)continue;
                if(!cue.hit){CastTrace(b,age,now);continue;}
                if(cue.RapidCut)
                {
                    if(age<CutDuration && contacts<8)
                    {
                        DrawSwordCut(cue,age/CutDuration,now);
                        contacts++;
                    }
                    continue;
                }
                // Contact sparks are confirmation only. Never duplicate a
                // heal, a prediction, or another player's remote pile-up.
                if(age>=.19f || contacts>=8 || b.style.family=="heal" || cue.evt.type=="combatHeal160" ||
                    cue.from!=viewer && cue.to!=viewer)continue;
                float t=age/.19f;
                bool critical=cue.evt.critical1517 || cue.evt.critical160;
                if(ReduceFlashes && !critical)continue;
                Badge(Mark.Impact,cue.target,critical?6.2f:4.65f,
                    cue.to==viewer?Mist:b.style.tint,(1-t)*.94f,t,now,cue.slot*.7f);
                contacts++;
            }
            DrawBottles(now);
            traces.End();
        }


        void DrawSwordCut(Cue cue,float progress,float now)
        {
            // Use the server's strike index for each target, so multi-target
            // hits line up on seeks and don't depend on the renderer frame.
            int beat=cue.evt.tick!=0?cue.evt.tick:cue.evt.index;
            float tilt=(beat%2==0?1:-1)*(23+beat%3*10);
            var rotation=camera.transform.rotation*Quaternion.AngleAxis(tilt,Vector3.forward);
            float length=8.4f+1.6f*Mathf.Sin(progress*Mathf.PI);
            var center=Ground(cue.target)+camera.transform.up*1.95f;
            float strength=(1-progress*progress)*(ReduceFlashes?.60f:.93f);
            var tint=beat%2==0?new Color32(255,92,60,255):new Color32(255,196,112,255);
            Stamp(Mark.Path,center,rotation,new Vector2(length,2.7f),tint,strength,
                Mathf.Clamp01(progress*1.9f),now,beat*.8f,BattleEffectPool.ImpactOrder);
        }

        void DrawOrdnance(float now,float elapsed)
        {
            // Never infer a projectile from the attacker's future target. These
            // arrays contain only the current position in the observing view.
            foreach(var o in snapshot.cqbwObjects1514??Array.Empty<SkillObject>())
            {
                if(traceCount>=traceLimit)break;
                if(o==null)continue;
                var pos=new Vector2(o.x,o.z);
                var color=o.team==team?Amber:Mist;
                if(o.phase=="attached" || o.phase=="trap")
                {
                    float t=Mathf.Clamp01((o.remaining-elapsed)/Mathf.Max(.01f,o.duration));
                    Disk(Mark.Ring,pos,o.radius,color,.95f,t,now);
                    if(o.phase=="trap")Disk(Mark.Ring,pos,1.8f,color,.69f,0,now);
                    Stamp(Mark.Grenade,Ground(pos)+camera.transform.up*(o.phase=="trap"?.65f:1.7f),
                        camera.transform.rotation,Vector2.one*3.4f,color,1,t,now,0,BattleEffectPool.ImpactOrder);
                }
                else if(o.phase=="flight")
                {
                    float t=1-Mathf.Clamp01(o.remaining/Mathf.Max(.01f,o.duration));
                    var axis=new Vector2(o.dx,o.dz);
                    float height=.75f+(o.slot==1?3*Mathf.Sin(Mathf.PI*t):0);
                    if(o.slot!=1)Segment(Mark.Path,pos-axis*3,pos,1.9f,color,.85f,1,now);
                    Stamp(Mark.Grenade,Ground(pos)+Vector3.up*height,camera.transform.rotation,Vector2.one*2.8f,
                        color,1,t,now,0,BattleEffectPool.ImpactOrder);
                }
            }
            foreach(var coin in snapshot.swireShots158??Array.Empty<SkillObject>())
            {
                if(traceCount>=traceLimit)break;
                if(coin==null)continue;
                var pos=new Vector2(coin.x,coin.z);
                var axis=new Vector2(coin.dx,coin.dz);
                Segment(Mark.Path,pos-axis*4,pos,1.6f,Amber,.88f,1,now);
                Stamp(Mark.Coin,Ground(pos)+Vector3.up*.9f,camera.transform.rotation,Vector2.one*2.25f,
                    Amber,1,0,now,0,BattleEffectPool.ImpactOrder);
            }
        }

        void DrawBottles(float now)
        {
            // A single low-contrast quad per bottle. Bursts, aim cues and
            // confirmed contacts always take priority over idle traps.
            foreach(var b in snapshot.swireTraps158??Array.Empty<SkillObject>())
            {
                if(traceCount>=traceLimit)break;
                if(b==null)continue;
                var pos=new Vector2(b.x,b.z);
                Disk(Mark.Bottle,pos,1.8f/.92f,b.team==team?Amber:Mist,b.armed?.89f:.5f,0,now,b.armed?1:0);
            }
        }

        void LiveTrace(Unit u,float now,float elapsed)
        {
            bool mine=u.id==viewer;
            var at=Feet(u);
            var op=u.op250;
            if(mine)
            {
                if(u.hero=="surtr")Stacks(u.skillStock?.marks,30,Fire,now,elapsed);
                if(u.hero=="talulah")Stacks(u.talulah202?.marks,6,Fire,now,elapsed);
                if(u.hero=="lee")Stacks(u.trio209?.marks,3,Amber,now,elapsed);
                if(u.hero=="chongyue")Stacks(op?.marks,4,Amber,now,elapsed);
                if(u.hero=="qiubai")Stacks(op?.marks,6,Dusk,now,elapsed);
            }
            switch(u.hero)
            {
                case "mlynar" when mine && u.skillStock?.edgeTime>elapsed:
                    Disk(Mark.Ring,at,2.6f,Amber,.75f,(u.skillStock.edgeTime-elapsed)/5,now);
                    break;
                case "chen" when mine && u.chen152?.max>0 && u.chen152.stacks>=u.chen152.max:
                    Disk(Mark.Ring,at,2.7f,Glacier,.77f,1,now);
                    break;
                case "talulah" when u.talulah202!=null:
                    var t=u.talulah202;
                    if(t.wRemaining>elapsed)
                        Badge(Mark.Shield,at,7,Amber,.88f,(t.wRemaining-elapsed)/4,now);
                    if(t.channelRemaining>elapsed && t.channel!=null)DrawFire(t.channel,now,elapsed,true);
                    if(t.rainActive && t.rain!=null)DrawFire(t.rain,now,elapsed,false);
                    break;
                case "kaltsit" when u.kaltsit201!=null:
                    var k=u.kaltsit201;
                    if(k.qRemaining>elapsed)Badge(Mark.Shield,at,6.4f,Jade,.65f,k.qRemaining-elapsed,now);
                    var pet=SkillPaths.Companion(snapshot,u);
                    if(pet==null)break;
                    var companion=Feet(pet);
                    if(k.rRemaining>elapsed || k.qRemaining>elapsed)
                    {
                        bool meltdown=k.rRemaining>elapsed;
                        var color=meltdown?Mist:Jade;
                        Badge(Mark.Shield,companion,7.6f,color,meltdown?.91f:.7f,0,now);
                        Disk(Mark.Ring,companion,3.1f,color,.82f,
                            meltdown?(k.rRemaining-elapsed)/20:(k.qRemaining-elapsed)/4,now);
                    }
                    if(mine && k.petMode=="deployed")Segment(Mark.Beam,at,companion,1,Jade,.68f,.2f,now,.04f);
                    break;
                case "lee":case "magallan":case "ray":
                    DrawCompanions(u,at,now,elapsed);
                    break;
                case "skadi" when u.skadi210!=null:
                    var s=u.skadi210;
                    if(s.qRemaining>elapsed)Badge(Mark.Shield,at,6.8f,Glacier,.92f,s.qRemaining-elapsed,now);
                    if(s.channelRemaining>elapsed)
                        Disk(Mark.Ring,new Vector2(s.landingX,s.landingZ),6.5f,
                            u.team==team?Glacier:Amber,.98f,(s.channelRemaining-elapsed)/.55f,now);
                    else if(s.tideRemaining>elapsed)
                        Disk(Mark.Ring,at,3.2f,Glacier,.68f,Mathf.Clamp01((s.tideRemaining-elapsed)/8),now);
                    break;
                case "qiubai" when op!=null:
                    if(op.activeR>elapsed)Disk(Mark.Ring,at,3,Glacier,.8f,(op.activeR-elapsed)/10,now);
                    if(op.slashes!=null)
                        foreach(var edge in op.slashes)
                            if(edge!=null)Segment(Mark.Beam,new Vector2(edge.x,edge.z),new Vector2(edge.ex,edge.ez),
                                1.25f,Dusk,.78f,0,now,.18f);
                    break;
                case "chongyue" when op?.activeE>elapsed:
                    Disk(Mark.Ring,at,3.6f,Amber,.86f,(op.activeE-elapsed)/4,now);
                    break;
                case "hellagur" when op?.activeE>elapsed:
                    Badge(Mark.Shield,at,6.7f,Amber,.98f,op.activeE-elapsed,now);
                    break;
                case "crownslayer" when op?.smoke!=null && op.activeR>elapsed:
                    var smoke=op.smoke;
                    Disk(Mark.Cloud,new Vector2(smoke.x,smoke.z),smoke.r,Mist,
                        Mathf.Clamp01((op.activeR-elapsed)*5),1,now,1);
                    break;
                case "duke234" when u.duke234!=null:
                    var duke=u.duke234;
                    if(duke.zones!=null)
                        foreach(var fog in duke.zones)
                            if(fog!=null && fog.start<=now && fog.end>now)
                            {
                                var center=new Vector2(fog.x,fog.z);
                                Disk(Mark.Cloud,center,fog.r,Blood,Mathf.Clamp01((fog.end-now)*6),1,now-fog.start);
                                Disk(Mark.Ring,center,fog.r,Blood,.86f,(fog.end-now)/5,now);
                            }
                    if(duke.guardRemaining>elapsed)Badge(Mark.Shield,at,7,Blood,.87f,0,now);
                    if(mine && duke.unlocked && Visible(duke.targetId) is Unit prey && prey.alive)
                        Badge(Mark.Reticle,Feet(prey),6,Blood,.69f,.6f,now);
                    break;
            }
        }

        void Stacks(TargetMark[] marks,float lifetime,Color color,float now,float elapsed)
        {
            if(marks==null)return;
            foreach(var mark in marks)
            {
                if(mark==null || mark.n<1 || mark.remaining<=elapsed)continue;
                var target=Visible(mark.id);
                if(target?.alive!=true || target.team==team)continue;
                Disk(Mark.Stacks,Feet(target),target.kind=="hero"?2.95f:2.15f,color,1,
                    (mark.remaining-elapsed)/lifetime,now,Mathf.Min(mark.n,5));
            }
        }

        void Rescue(Unit caster,string targetId,Color tint,float remaining,float now)
        {
            var at=Feet(caster);
            Disk(Mark.Ring,at,3.6f,tint,.98f,remaining,now);
            var ally=Visible(targetId);
            if(ally==null || !ally.alive || ally.team!=caster.team)return;
            var to=Feet(ally);
            Disk(Mark.Ring,to,3.85f,tint,.96f,remaining,now);
            Segment(Mark.Beam,at,to,1.4f,tint,.84f,remaining,now,.22f);
        }

        void DrawCompanions(Unit u,Vector2 at,float now,float elapsed)
        {
            var state=u.trio209;
            if(state==null)return;
            if(state.shots!=null)
                foreach(var shot in state.shots)
                {
                    if(shot==null)continue;
                    var axis=new Vector2(shot.dx,shot.dz);
                    var atShot=new Vector2(shot.x,shot.z);
                    if(axis.sqrMagnitude<.00001f)continue;
                    bool card=u.hero=="lee";
                    Segment(Mark.Path,atShot-axis*(card?3:5),atShot,card?1.5f:2.1f,
                        Amber,.94f,1,now);
                    if(card)Stamp(Mark.Charm,Ground(atShot)+Vector3.up*.55f,Billboard(axis),
                        new Vector2(3,2.6f),Amber,1,0,now,0,BattleEffectPool.ImpactOrder);
                }
            if(u.hero=="lee")
            {
                if(state.fieldRemaining>elapsed && state.field!=null)
                {
                    var field=state.field;
                    var place=new Vector2(field.x,field.z);
                    Disk(Mark.Ring,place,field.r,Amber,1,(state.fieldRemaining-elapsed)/6,now);
                }
                if(state.channelRemaining>elapsed)
                    Rescue(u,state.targetId,Amber,(state.channelRemaining-elapsed)/3,now);
                return;
            }
            if(u.hero=="ray" && state.aiming && state.aimRemaining>elapsed &&
                Visible(state.targetId) is Unit victim && victim.alive)
            {
                Badge(Mark.Reticle,Feet(victim),7.5f,Amber,.94f,state.aimRemaining-elapsed,now);
                Segment(Mark.Beam,at,Feet(victim),1.2f,Amber,.94f,.1f,now,.06f);
            }
            if(u.id!=viewer || snapshot.trioSummons209==null)return;
            foreach(var pet in snapshot.trioSummons209)
            {
                if(pet==null || pet.owner!=u.id || pet.team!=u.team || pet.returning)continue;
                if(pet.kind=="sandbeast" || pet.kind=="mimic")
                    Disk(Mark.Ring,Feet(pet),6,Amber,.54f,0,now);
                else if(pet.kind=="drone")
                    Disk(Mark.Ring,Feet(pet),1.65f,pet.mode=="laser"?Jade:pet.mode=="armed"?Amber:Glacier,.82f,1,now);
            }
        }

        void DrawFire(FireFront field,float now,float elapsed,bool warning)
        {
            if(field.origin==null || field.dir==null || !(field.width>0 && field.width<=64) ||
                !(field.length>0 && field.length<=80))return;
            var point=XZ(field.origin);
            var axis=XZ(field.dir).normalized;
            if(axis.sqrMagnitude<.9f)return;
            if(warning)
            {
                float fraction=Mathf.InverseLerp(field.start,field.end,now);
                Segment(Mark.Warning,point,point+axis*field.length,field.width,Fire,.74f,fraction,now);
                Disk(Mark.Ring,point,3.8f,Fire,.94f,1-fraction,now);
                return;
            }
            if(field.active==null || field.columns<=0 || field.columns>16 || field.columnSlots<=0 || !(field.speed>0))return;
            var side=new Vector2(-axis.y,axis.x);
            var facing=Facing(axis);
            foreach(var wave in field.active)
            {
                if(wave==null || wave.born>now)continue;
                float front=wave.distance+Mathf.Min(.05f,elapsed)*field.speed;
                if(front>field.length+.01f || now-wave.born>field.length/field.speed+.08f)continue;
                for(int j=0;j<field.columns;j++)
                {
                    // The simulation offsets every third source by .35 of a unit.
                    float column=field.columns==1?(field.columnSlots-1)*.5f:
                        (float)j*(field.columnSlots-1)/(field.columns-1);
                    float across=((column+.5f)/field.columnSlots-.5f)*field.width;
                    var head=point+axis*Mathf.Max(0,front-column%3*.35f)+side*across;
                    float r=Mathf.Clamp(field.impactRadius,1,4);
                    Stamp(Mark.Ember,Ground(head),facing,new Vector2(r*4.4f,r*2.1f),Fire,1,0,now,
                        j*.64f+wave.index*.25f,TrailOrder+1);
                }
            }
        }

        // Do not give a shield, an interruptible channel or a multi-shot
        // attack a misleading single, instant line under the authored clip.
        bool UsesCustomTrace(Cue cue)
        {
            switch(cue.hero)
            {
                case "mlynar":case "surtr":return cue.slot<2;
                case "dionysus":return cue.slot==0;
                case "cqbw":return Visible(cue.from)?.cqbw1514!=null;
                case "swire2":return cue.slot>0 && Visible(cue.from)?.swire158?.max>0;
                case "talulah":return cue.slot!=0;
                case "kaltsit":case "skadi":case "lee":return true;
                case "ray":return cue.slot==2 || cue.evt.action=="rayRoll";
                case "magallan":return cue.slot==2;
                case "crownslayer":return cue.slot==1 || cue.slot==2;
                case "qiubai":return cue.slot!=2;
                case "duke234":return cue.slot!=0;
                case "chongyue":return cue.slot==0 || cue.slot==3;
                case "hellagur":return true;
                default:return false;
            }
        }

        void CastTrace(Burst b,float age,float now)
        {
            var cue=b.cue;
            float t=age/.38f;
            if(t>=1)return;
            float strength=1-t;
            var a=cue.origin;var z=cue.target;
            switch(cue.hero)
            {
                case "mlynar" when cue.slot<2:
                    Segment(Mark.Path,a,z,4,Amber,strength,t,now);
                    if(cue.slot==0)Blade(z,cue.direction,2.45f,165,Amber,t,now);
                    break;
                case "surtr" when cue.slot==0:
                    Blade(a,cue.direction,9,120,Fire,t,now);
                    break;
                case "surtr" when cue.slot==1:
                    bool follow=cue.evt.surtrStage171==2;
                    Segment(Mark.Beam,a,z,4,follow?Amber:Fire,1-t*t,t,now,1);
                    if(!ReduceFlashes)
                    {
                        var step=new Vector2(-cue.direction.y,cue.direction.x)*(follow?-1.4f:1.4f);
                        Segment(Mark.Path,a-step,z+step,1.9f,follow?Fire:Amber,strength,t,now);
                    }
                    break;
                case "talulah":
                    if(cue.evt.phase=="wSlash")Blade(a,cue.direction,9,100,Fire,t,now);
                    if(cue.slot==3)Segment(Mark.Path,a,z,3.2f,Amber,strength,t,now);
                    break;
                case "skadi" when cue.slot==1:
                    Blade(a,cue.direction,cue.evt.stage=="3"?7:6.5f,cue.evt.stage=="3"?80:120,Glacier,t,now,cue.evt.stage=="2");
                    break;
                case "skadi" when cue.slot==2 && cue.evt.action=="rEnd":
                    Disk(Mark.Ring,z,6.5f,Glacier,strength,t,now);
                    break;
                case "kaltsit" when cue.slot==1 && cue.evt.mode=="tap":
                    Blade(a,cue.direction,4.5f,120,Jade,t,now);
                    break;
                case "qiubai":
                    if(cue.slot!=2)Segment(Mark.Path,a,z,3.1f,Dusk,strength,t,now);
                    break;
                case "hellagur" when cue.slot==0:
                    Segment(Mark.Path,a,z,4,Amber,.9f,t,now);
                    break;
                case "chongyue" when cue.slot==0:
                    Segment(Mark.Path,z,z+cue.direction*3,3,Amber,strength,t,now);
                    break;
                case "duke234" when cue.slot==2:
                    if(age<.35f)
                    {
                        // Only a dotted warning while the column is pending.
                        float windup=age/.35f;
                        Segment(Mark.Beam,a,z,2.4f,Blood,.62f+.34f*windup,windup,now,.05f);
                        Disk(Mark.Ring,a,2.4f,Blood,.94f,windup,now);
                    }
                    break;
            }
        }

        void Accent(CombatEvent e,float t,float now)
        {
            if(e.type=="v23wave")
            {
                // The second pulse reuses the recorded origin even after the
                // operator moves. It must never follow the current cursor.
                var startWave=new Vector2(e.ox,e.oz);
                var endWave=new Vector2(e.x,e.z);
                bool echo=e.pulse1511==2;
                var color=echo?Glacier:Dusk;
                Segment(Mark.Beam,startWave,endWave,3.8f,color,.83f*(1-t*t),t,now,1);
                var direction=(endWave-startWave).normalized;
                Blade(Vector2.Lerp(startWave,endWave,Mathf.Min(.86f,t*1.6f)),direction,2.2f,109,color,t,now,echo);
                return;
            }
            if(e.type=="jian193")
            {
                var from=XZ(e.fromPoint);
                var to=XZ(e.toPoint);
                var metal=new Color32(238,210,155,255);
                if(e.phase=="rBlink")
                {
                    Segment(Mark.Beam,from,to,3.8f,metal,.82f,t,now,.025f);
                    Disk(Mark.Ring,to,2.1f,metal,.82f,t,now);
                }
                else if(e.phase=="eDash")
                {
                    Segment(Mark.Path,from,to,3.1f,metal,1-t,t,now);
                    if(e.reached)Disk(Mark.Ring,to,8,metal,1-t,.65f+.35f*t,now);
                }
                else
                {
                    // The rules emit three simultaneous hits. Draw one cut
                    // with a pair of closing edges, independent of hit count.
                    var d=(to-from).normalized;
                    var edge=new Vector2(-d.y,d.x)*(1.28f*(1-t)*(1-t));
                    Segment(Mark.Beam,from,to,3.4f,metal,1-t*t,t,now,1);
                    if(!ReduceFlashes)
                    {
                        Segment(Mark.Beam,from+edge,to-edge,1.3f,metal,.83f*(1-t),t,now,.4f);
                        Segment(Mark.Beam,from-edge,to+edge,1.3f,metal,.83f*(1-t),t,now,.4f);
                    }
                }
                return;
            }
            bool extra=e.type=="op250" || e.action=="dashStart";
            var start=extra?new Vector2(e.ox,e.oz):new Vector2(e.x,e.z);
            var end=new Vector2(e.tx,e.tz);
            var axis=end-start;
            float opacity=1-t*t;
            switch(e.action)
            {
                case "rHit":
                    Segment(Mark.Beam,start,end,2*Mathf.Max(1.2f,e.radius),Blood,opacity,1-t,now,1);
                    Badge(Mark.Impact,end,6.5f,Blood,opacity,t,now);
                    break;
                case "take":
                    Disk(Mark.Ring,end,1.6f+4.1f*(1-t),Blood,opacity,1,now);
                    Badge(Mark.Shield,end,4.8f+2.3f*t,Blood,opacity,t,now);
                    break;
                case "magLaser":
                    Segment(Mark.Beam,start,end,2.6f,Glacier,opacity,1-t,now,1);
                    break;
                case "magFrost":
                    Disk(Mark.Ring,start,e.radius,Glacier,opacity,1-t,now);
                    Disk(Mark.Ring,start,e.radius*(.15f+.85f*t),Glacier,.76f*opacity,1,now);
                    break;
                case "magBomb":
                    Disk(Mark.Ring,end,e.radius,Amber,opacity,1-t,now);
                    Badge(Mark.Impact,end,6,Amber,opacity,t,now);
                    break;
                case "leeCharm":
                    if(e.mode=="attach")Badge(Mark.Reticle,end,5,Amber,opacity,1-t,now);
                    break;
                case "leeBurst":
                    Badge(Mark.Impact,end,7,Amber,opacity,t,now);
                    break;
                case "leeBlink":
                    if(e.mode=="land")Disk(Mark.Ring,end,3.5f,Amber,opacity,1-t,now);
                    break;
                case "rayRoll":case "rEnd":
                    Segment(Mark.Path,start,end,2.7f,e.action=="rEnd"?Glacier:Amber,opacity,t,now);
                    break;
                case "rayHit":
                    Badge(Mark.Impact,end,6.3f,Amber,opacity,t,now);
                    break;
                case "dashStart":
                    // Draw the trail only up to the visible pet's current
                    // location. A stun or wall can stop the dash early.
                    var pet=Visible(e.from);
                    if(pet!=null)Segment(Mark.Path,start,Feet(pet),2.5f,Jade,opacity,t,now);
                    break;
                case "healHit":
                    var patient=Visible(e.to);
                    if(patient!=null)
                    {
                        var v=Feet(patient);
                        Segment(Mark.Beam,start,v,1.4f,Aid,opacity,t,now,.44f);
                        Disk(Mark.Ring,v,2.6f,Aid,opacity,1-t,now);
                    }
                    break;
                case "cut":case "slash":
                    Segment(Mark.Path,start,end,e.action=="cut"?2.2f:4,e.action=="cut"?Mist:Amber,opacity,t,now,e.index);
                    break;
                case "finish":
                    Blade(start,axis,8,90,Amber,t,now);
                    break;
                case "land":case "slam":
                    Disk(Mark.Ring,end,e.action=="land"?4.5f:3,e.action=="land"?Mist:Amber,opacity,1-t,now);
                    Badge(Mark.Impact,end,6,e.action=="land"?Mist:Amber,opacity,t,now);
                    break;
                case "explode":
                    if(e.type=="cqbw1514" || e.type=="swire158")
                    {
                        var tone=e.type=="swire158"?Amber:Fire;
                        Disk(Mark.Ring,start,e.radius, tone,opacity,1-t,now);
                        Disk(Mark.Ring,start,e.radius*(.32f+.68f*t),tone,opacity,1,now);
                        Badge(Mark.Impact,start,7,tone,opacity,t,now);
                        break;
                    }
                    Disk(Mark.Ring,end,12,Mist,opacity,1,now);
                    Disk(Mark.Cloud,end,12*(.6f+.4f*t),Mist,opacity,t,now);
                    break;
                case "sheath":
                    // The last endpoint closes the polygon back to the first.
                    var edges=e.slashes;
                    if(edges==null)break;
                    for(int i=0;i<edges.Length && i<5;i++)
                    {
                        var line=edges[i];var next=edges[(i+1)%edges.Length];
                        if(line==null)continue;
                        var tail=new Vector2(line.ex,line.ez);
                        Segment(Mark.Beam,new Vector2(line.x,line.z),tail,1.6f,Dusk,opacity,t,now,1);
                        if(edges.Length>1 && next!=null)
                            Segment(Mark.Beam,tail,new Vector2(next.x,next.z),1.6f,Dusk,opacity,t,now,1);
                    }
                    break;
            }
        }
    }
}
