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
                if(snapshot.time-e.time>=s.weapon.duration || Visible(e.from)?.hero!=e.hero || Visible(e.to)==null)
                    strikes.RemoveAt(i);
            }
            foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
            {
                if(e==null || e.type!="attack" || !e.attackLaunched188 || e.attack188Id<=0 ||
                    e.id<=lastLaunch || e.time>snapshot.time)continue;
                lastLaunch=e.id;
                var w=Weapon.For(e.hero);
                if(snapshot.time-e.time>=w.duration)continue;
                var owner=Visible(e.from);
                if(owner==null || owner.hero!=e.hero || owner.kind!="hero" || Visible(e.to)==null ||
                    owner.attack188?.id==e.attack188Id && owner.attack188.phase=="cancelled")continue;
                var start=new Vector2(owner.x,owner.z);
                var axis=new Vector2(e.x,e.z)-start;
                if(axis.sqrMagnitude<.01f)axis=owner.face<0?Vector2.left:Vector2.right;
                if(strikes.Count==16)strikes.RemoveAt(0);
                strikes.Add(new Strike{launch=e,start=start,axis=axis,weapon=w});
            }
        }

        void DrawStrikes(float now)
        {
            foreach(var s in strikes)
            {
                var e=s.launch;
                var w=s.weapon;
                float t=(now-e.time)/w.duration;
                if(t<0 || t>=1)continue;
                var end=s.start+s.axis;
                // The sprite stands along camera up. World up alone projects
                // close to the feet in the tactical camera.
                var lift=camera.transform.up*2.52f;
                var at=Ground(s.start)+lift;
                var tint=w.tint;
                tint.a=viewer==e.from?1:viewer==e.to?.82f:.60f;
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
