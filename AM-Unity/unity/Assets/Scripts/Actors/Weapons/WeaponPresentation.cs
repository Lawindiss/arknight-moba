using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    // Shape indices match weaponTrace in VivianaEffect.shader. A single quad
    // carries the whole stroke, including the second edge on paired swords.
    internal readonly struct Weapon
    {
        public readonly int shape;
        public readonly Color tint;
        public readonly float duration, width, tail;
        public bool Ranged => shape>=6;
        Weapon(int shape,byte r,byte g,byte b,float duration,float width,float tail=0)
        {
            this.shape=shape;
            tint=new Color32(r,g,b,255);
            this.duration=duration;
            this.width=width;
            this.tail=tail;
        }
        public static Weapon For(string hero)
        {
            switch(hero)
            {
                case "chen":    return new Weapon(1,255,58,34,.19f,5.4f);
                case "gladiia": return new Weapon(2,83,224,255,.17f,3.7f);
                case "saria":   return new Weapon(3,255,201,91,.22f,5.7f);
                case "ulpian":  return new Weapon(4,29,176,216,.26f,6.3f);
                case "texas2":  return new Weapon(5,164,125,255,.16f,4.6f);
                case "eyja":    return new Weapon(6,255,94,38,.16f,2.6f,4.1f);
                case "exusiai": return new Weapon(7,255,209,78,.11f,1.55f,5.4f);
                case "logos":   return new Weapon(8,160,114,255,.18f,2.7f,4.7f);
                case "schwarz": return new Weapon(9,255,99,61,.14f,1.95f,6.1f);
                case "haruka":  return new Weapon(10,70,243,219,.19f,2.8f,3.7f);
                // Durations are strike windows, not attack intervals. Dedicated
                // atlases replace the analytic stroke once asynchronously loaded.
                case "theresis":return new Weapon(1,255,104,127,16f/60,6.9f);
                case "jian":return new Weapon(5,141,211,255,.18f,5.2f);
                case "wisdel":return new Weapon(6,255,109,61,.24f,3.45f,6.2f);
                case "ascln":return new Weapon(5,228,83,116,.193f,4.25f);
                case "hsguma":return new Weapon(3,115,232,161,.235f,5.65f);
                case "typhon":return new Weapon(9,163,133,255,.17f,2.45f,7.4f);
                case "surtr":return new Weapon(4,255,79,22,.255f,7.15f);
                case "zuole":return new Weapon(1,112,231,236,.174f,5.9f);
                case "mlynar":return new Weapon(4,255,203,57,.254f,6.75f);
                case "mon3tr":return new Weapon(8,108,241,205,.171f,2.4f,5.1f);
                case "dionysus":return new Weapon(8,195,109,225,.205f,3.05f,4.4f);
                case "wang":return new Weapon(10,211,240,228,.19f,2.55f,3.2f);
                case "ines":return new Weapon(2,211,119,228,.173f,3.55f);
                case "ceobe":return new Weapon(9,247,157,72,.188f,2.45f,4.95f);
                case "bagpipe":return new Weapon(2,251,142,36,.198f,4.1f);
                case "swire2":return new Weapon(5,255,194,108,.179f,4.65f);
                case "silence2":return new Weapon(8,129,247,153,.168f,2.6f,4.18f);
                case "mudrock":return new Weapon(3,190,152,134,.252f,7.05f);
                case "cqbw":return new Weapon(6,250,82,45,.185f,2.7f,4.25f);
                case "gdglow":return new Weapon(8,243,146,253,.164f,2.27f,4.66f);
                case "dusk":return new Weapon(10,53,232,209,.227f,3.45f,5.31f);
                case "nearl2":return new Weapon(2,255,224,133,.215f,5.12f);
                case "viviana":return new Weapon(2,255,216,157,.184f,3.22f);
                case "talulah":return new Weapon(1,255,78,31,.29f,5.88f);
                case "kaltsit":return new Weapon(8,95,247,177,.29f,2.4f,4.21f);
                case "ray":return new Weapon(9,255,172,79,.29f,1.86f,6.35f);
                case "magallan":return new Weapon(8,106,223,255,.29f,2.35f,4.9f);
                case "lee":return new Weapon(1,247,174,56,.29f,4.4f);
                case "skadi":return new Weapon(4,96,216,252,.29f,6.2f);
                case "qiubai":return new Weapon(1,171,227,255,.29f,5.28f);
                case "hellagur":return new Weapon(1,252,187,91,.29f,5.73f);
                case "crownslayer":return new Weapon(5,251,88,64,.29f,4.45f);
                case "chongyue":return new Weapon(3,255,198,96,.29f,4.53f);
                default:return default;
            }
        }
    }

    internal sealed partial class SkillPresentation
    {
        struct Strike
        {
            public CombatEvent launch;
            public Vector2 start,axis;
            public Weapon weapon;
            public float duration;
            public bool contact;
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            public bool dawn,miss;
#endif
            public SkillLibrary.Clip clip;
        }
        readonly List<Strike> strikes=new List<Strike>(16);
        int lastLaunch;
        string viewer;

        void SyncStrikes()
        {
            for(int i=strikes.Count-1;i>=0;i--)
            {
                var s=strikes[i];
                var e=s.launch;
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                if(s.dawn)
                {
                    var caster=Visible(e.from);
                    if(snapshot.solo102?.enabled!=true || snapshot.time-e.time>=s.duration ||
                       caster?.hero!=e.hero || !caster.alive || (!s.miss && Visible(e.to)==null))strikes.RemoveAt(i);
                    continue;
                }
#endif
                if(snapshot.time-e.time>=s.duration || Visible(e.from)?.hero!=e.hero || Visible(e.to)==null)
                    strikes.RemoveAt(i);
            }
            foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
            {
                if(e==null || e.id<=lastLaunch || e.time>snapshot.time)continue;
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                if(FourOperator(e.hero))continue;
#endif
                // The selected projectile owns its launch and impact, not a second weapon atlas.
                if(snapshot.hexMode && !string.IsNullOrEmpty(e.hexProjectile206))continue;
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                if(snapshot.solo102?.enabled==true && e.type=="attack" && e.hero=="mlynar" && e.slot==2)
                {
                    // Silent rows are damage destinations, not additional swings.
                    lastLaunch=e.id;
                    if(!e.silent)LaunchDawn123(e);
                    continue;
                }
#endif
                bool heal=e.type=="kaltsit201" && e.action=="healStart";
                bool hit=e.type=="hit" && e.audioSlot<0 && (e.n>0 || e.absorbed171>0) && library.Contact(e.hero)!=null;
                if(!hit && !heal && (e.type!="attack" || !e.attackLaunched188 || e.attack188Id<=0))continue;
                lastLaunch=e.id;
                var w=Weapon.For(e.hero);
                var clip=hit?library.Contact(e.hero):library.WeaponClip(e.hero);
                float duration=clip?.duration??w.duration;
                if(e.hero=="ines")duration=hit?.24f:Mathf.Max(.16f,e.flight40);
                if(snapshot.time-e.time>=duration)continue;
                var owner=Visible(e.from);
                if(owner==null || owner.hero!=e.hero || owner.kind!="hero" || Visible(e.to)==null ||
                    !hit && owner.attack188?.id==e.attack188Id && owner.attack188.phase=="cancelled")continue;
                var start=new Vector2(owner.x,owner.z);
                // The shooter may already be retreating when a room snapshot
                // arrives. Anchor a launched shot at its actual public muzzle.
                if(!hit && !heal && w.Ranged && !string.IsNullOrEmpty(e.projectile195Id))
                    foreach(var shot in snapshot.flyingProjectiles195??Array.Empty<WorldEffect>())
                        if(shot.id==e.projectile195Id && shot.owner==e.from && shot.hero==e.hero)
                        {start=new Vector2(shot.ox,shot.oz);break;}
                var target=Visible(e.to);
                var axis=(heal?new Vector2(target.x,target.z):new Vector2(e.x,e.z))-start;
                if(axis.sqrMagnitude<.01f)axis=owner.face<0?Vector2.left:Vector2.right;
                if(strikes.Count==32)strikes.RemoveAt(0);
                if(hit)start=new Vector2(target.x,target.z);
                strikes.Add(new Strike{launch=e,start=start,axis=axis,weapon=w,duration=duration,contact=hit,clip=clip});
            }
        }

#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
        void LaunchDawn123(CombatEvent e)
        {
            var owner=Visible(e.from);
            if(owner?.hero!="mlynar" || owner.kind!="hero" || !owner.alive)return;
            bool miss=e.whiff && string.IsNullOrEmpty(e.to);
            if(!miss && (!e.attackLaunched188 || e.attack188Id<=0 || Visible(e.to)==null ||
                owner.attack188?.id==e.attack188Id && owner.attack188.phase=="cancelled"))return;
            var start=miss?new Vector2(owner.x,owner.z):new Vector2(e.ox,e.oz);
            var axis=new Vector2(e.x,e.z)-start;
            if(axis.sqrMagnitude<.01f)axis=owner.face<0?Vector2.left:Vector2.right;
            float flight=Mathf.Clamp(e.flight40>0?e.flight40:axis.magnitude/55f,.08f,.32f);
            float duration=flight+.145f;
            if(snapshot.time-e.time>=duration)return;
            if(strikes.Count==32)strikes.RemoveAt(0);
            strikes.Add(new Strike{launch=e,start=start,axis=axis,dawn=true,miss=miss,duration=duration});
        }

        // Existing projected arc primitive. Its centreline is at x=.64+.21*t
        // in local blade space. Keep that bright edge on the confirmed path.
        void DrawDawn123(Strike s,float age)
        {
            float flight=s.duration-.145f;
            float travel=Mathf.Clamp01(age/flight);
            float alpha=(viewer==s.launch.from?1f:.78f)*(1-Mathf.SmoothStep(0,1,(age-flight)/.145f));
            var tip=Vector3.Lerp(Ground(s.start),Ground(s.start+s.axis),travel)+camera.transform.up*2.36f;
            if(!OnScreen(tip,7))return;
            var rot=Billboard(s.axis);
            var forward=rot*Vector3.right;
            float span=Mathf.Lerp(6.2f,10.8f,Mathf.SmoothStep(0,1,travel));
            float phase=.31f+.30f*travel;
            var center=tip-forward*((.64f+.21f*phase)*span*.5f);
            pool.Draw(center,rot,new Vector2(span,span*1.28f),
                new Vector4(4,phase,1.29f,0),new Color(1,.48f,.045f,alpha),fixedOrder:BattleEffectPool.ImpactOrder-1);
            pool.Draw(center-forward*.44f,rot,new Vector2(span,span*.98f),
                new Vector4(4,phase,.99f,0),new Color(1,.85f,.34f,alpha*.69f),fixedOrder:BattleEffectPool.ImpactOrder-1);
        }
#endif

        void DrawStrikes(float now)
        {
            foreach(var s in strikes)
            {
                var e=s.launch;
                var w=s.weapon;
                float t=(now-e.time)/s.duration;
                if(t<0 || t>=1)continue;
                if(e.hero=="nearl2" && !s.contact)continue;
                if(e.hero=="ines"){DrawInesStrike(s,t);continue;}
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                if(s.dawn){DrawDawn123(s,now-e.time);continue;}
                if(Own4(e))continue;
            if(inkSolo124 && WeaponE(s,t,now-e.time))continue;
                if(inkSolo124 && !s.contact && e.hero=="talulah" && DrawBlade257D(s,t,now))continue;
                if(inkSolo124 && !s.contact && e.hero=="skadi" && DrawTideEdge257D(s,t,now))continue;
                if(inkSolo124 && IsVolley257(e.hero))
                {
                    if(!s.contact)Muzzle257(s,now-e.time);
                    continue;
                }
#endif
                var end=s.start+s.axis;
                // The sprite stands along camera up. World up alone projects
                // close to the feet in the tactical camera.
                var lift=camera.transform.up*2.52f;
                var at=Ground(s.start)+lift;
                var tint=w.tint;
                tint.a=viewer==e.from?1:viewer==e.to?.82f:.60f;
                var clip=s.clip;
                var tex=SkillLibrary.Resolve(clip);
                if(tex)
                {
                    if(!OnScreen(at,clip.span*.5f))continue;
                    float scale=s.contact?1:w.Ranged?.72f:Mathf.Clamp(s.axis.magnitude/5.25f,.64f,1.48f);
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                    if(e.hero=="theresis" && !s.contact)scale=Mathf.Max(.9f,scale);
#else
                    if(e.hero=="theresis")tint.a*=.7f;
#endif
                    var rot=s.contact?camera.transform.rotation:Billboard(s.axis);
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                    if(inkSolo124 && FxQuality257D.Level>=1 && s.contact)
                    {
                        pool.Draw(at,rot,clip.span*scale,Cell257(t,true),new Color(1,1,1,tint.a),tex);
                        continue;
                    }
                    int cell=Mathf.Min(15,(int)(16*t));
#else
                    int cell=Mathf.Min(15,(int)(16*t));
#endif
                    pool.Draw(at,rot,clip.span*scale,new Vector4(0,cell,.064f,0),
                        new Color(1,1,1,tint.a),tex);
                    continue;
                }
                // Never turn an unloaded impact into a second swing.
                if(s.contact)continue;
                if(w.Ranged)
                {
                    if(!OnScreen(at,4))continue;
                    var rotation=Billboard(s.axis);
                    pool.Draw(at+rotation*Vector3.right*1.85f,rotation,new Vector2(w.width*1.65f,w.width*1.35f),
                        new Vector4(6,t,0,w.shape),tint,fixedOrder:BattleEffectPool.ImpactOrder-1);
                    continue;
                }
                var delta=Ground(end)+lift-at;
                var center=at+delta*.5f;
                if(!OnScreen(center,7))continue;
                var local=Quaternion.Inverse(camera.transform.rotation)*delta;
                float len=Mathf.Clamp(new Vector2(local.x,local.y).magnitude+2,4.4f,13);
                var facing=camera.transform.rotation*Quaternion.AngleAxis(Mathf.Atan2(local.y,local.x)*Mathf.Rad2Deg,Vector3.forward);
                pool.Draw(center,facing,new Vector2(len,w.width),
                    new Vector4(19,t,w.shape,(e.attack188Id&1)==0?1:-1),tint,fixedOrder:BattleEffectPool.ImpactOrder-1);
            }
        }
    }

    public sealed partial class Battlefield
    {
        // The current snapshot can arrive without its opening windup event.
        // Only track a target which is still part of this team's visible view.
        void DrawWindup(float now)
        {
            var unit=followedActor?.unit;
            var a=unit?.attack188;
            if(a?.phase!="windup" || !unit.alive || unit.stun>0 || a.launchAt<=a.startedAt ||
                string.IsNullOrEmpty(a.target) || !seen.Contains(a.target) ||
                !actors.TryGetValue(a.target,out var victim) || !victim.unit.alive ||
                !victim.root.activeSelf || victim.unit.team==unit.team)return;
            var w=Weapon.For(unit.hero);
            if(w.shape==0)return;
            float t=Mathf.InverseLerp(a.startedAt,a.launchAt,now);
            var point=victim.root.transform.position+Vector3.up*.22f;
            float size=Mathf.Clamp(BodyHeight(victim)*1.13f,5,8);
            impacts.Draw(point,Quaternion.Euler(90,0,0),Vector2.one*size,
                new Vector4(20,t,0,0),w.tint,fixedOrder:BattleEffectPool.ImpactOrder-2);
        }
    }
}
