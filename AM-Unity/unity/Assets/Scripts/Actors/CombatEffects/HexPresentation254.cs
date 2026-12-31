using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public partial class CombatEvent
    {
        public string cardId, projectile195Id;
        public float targetX, targetZ, fromX, fromZ, dx, dz, r;
    }

    // Use the same shader, surface sampler, bounds tests, match clock and pool as
    // normal skills. A spectator or a fog transition never needs a second simulation.
    internal sealed partial class SkillPresentation
    {
        readonly List<CombatEvent> hexCues=new List<CombatEvent>();
        readonly List<SkillBoundary> hexWarnings=new List<SkillBoundary>();
        readonly List<SkillSector> waterSectors=new List<SkillSector>();
        readonly LogosField waterShape=new LogosField { arc=90 };
        Dictionary<string,CombatEvent> hexLaunches=new Dictionary<string,CombatEvent>();
        Dictionary<string,CombatEvent> priorLaunches=new Dictionary<string,CombatEvent>();

        void ResetHex()
        {
            hexCues.Clear();
            hexLaunches.Clear();
            priorLaunches.Clear();
        }

        void DisposeHex()
        {
            foreach(var edge in hexWarnings)edge.Dispose();
            foreach(var sector in waterSectors)sector.Dispose();
            hexWarnings.Clear();
            waterSectors.Clear();
        }

        // A skill shot or empowered attack from the same owner keeps its normal
        // art. Bind only the specific flight named in a launch, including Ceobe
        // and Schwarz. Discard this binding when the projectile leaves vision.
        void SyncHex()
        {
            hexCues.Clear();
            var swap=priorLaunches;
            priorLaunches=hexLaunches;
            hexLaunches=swap;
            hexLaunches.Clear();
            var shots=snapshot.flyingProjectiles195;
            if(shots!=null && priorLaunches.Count!=0)
                foreach(var q in shots)
                    if(q.id!=null && priorLaunches.TryGetValue(q.id,out var evt) && evt.from==q.owner)
                        hexLaunches[q.id]=evt;
            foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
            {
                if(e==null || e.time>snapshot.time)continue;
                // The event tail can cover several attacks per owner. Reuse confirmed
                // bindings rather than rescanning all shots for a known launch.
                if(e.type=="attack" && !string.IsNullOrEmpty(e.hexProjectile206) &&
                    !string.IsNullOrEmpty(e.projectile195Id) && shots?.Length>0 && !hexLaunches.ContainsKey(e.projectile195Id))
                {
                    foreach(var q in shots)
                        if(e.projectile195Id==q.id && e.from==q.owner){hexLaunches[q.id]=e;break;}
                }
                if(e.type!="hex206" || string.IsNullOrEmpty(e.cardId) || snapshot.time-e.time>=.65f)continue;
                switch(e.kind)
                {
                    case "projectileHit":case "bounce":case "curseDot":case "lotusReturn":
                    case "waterWarning":case "waterCannon":case "wolfWarning":case "wolf":
                    case "droneWarning":case "iceWarning":case "iceDrop":case "grenade":
                    case "mirror":case "mirrorSwap":
                        if(Visible(e.from)==null || !string.IsNullOrEmpty(e.to) && Visible(e.to)==null)continue;
                        if(hexCues.Count==MaxBursts)hexCues.RemoveAt(0);
                        hexCues.Add(e);
                        break;
                }
            }
        }

        // Shape numbers refer to weaponTrace in VivianaEffect. Keep the hue on
        // both the travelling weapon and its contact or secondary proc.
        static Color HexColor(string id,out int shape)
        {
            switch(id)
            {
                case "P01": shape=8;return new Color32(255,125,167,255);
                case "P02": shape=10;return new Color32(172,239,56,255);
                case "P03": shape=9;return new Color32(255,176,58,255);
                case "P04": shape=8;return new Color32(70,232,231,255);
                case "P05": shape=10;return new Color32(248,103,73,255);
                case "P06": shape=9;return new Color32(255,129,38,255);
                case "P07": shape=7;return new Color32(91,196,255,255);
                case "P08": shape=10;return new Color32(110,229,255,255);
                case "EP01":shape=6;return new Color32(232,55,85,255);
                case "EP02":shape=8;return new Color32(175,79,245,255);
                case "EP03":shape=8;return new Color32(146,205,255,255);
                case "EP04":shape=9;return new Color32(248,215,145,255);
                case "EP05":shape=6;return new Color32(255,93,26,255);
                case "EP06":shape=10;return new Color32(18,195,161,255);
                case "S02": shape=7;return new Color32(82,255,172,255);
                case "S03": shape=6;return new Color32(255,74,59,255);
                case "S04": shape=8;return new Color32(155,134,255,255);
                case "S05": shape=6;return new Color32(113,188,255,255);
                default:shape=7;return new Color32(74,212,255,255);
            }
        }

        // Projectiles start on the same sample as their owner. At that point
        // the trajectory has zero length; never draw a right-facing tracer by default.
        void DrawHexFlight(string card,Vector3 point,Vector2 axis,float opacity,float now)
        {
            var tint=HexColor(card,out int shape);
            tint.a=opacity;
            float distance=axis.magnitude;
            if(distance<.02f)
            {
                pool.Draw(point,camera.transform.rotation,Vector2.one*1.32f,
                    new Vector4(2,0,0,0),tint,fixedOrder:BattleEffectPool.ImpactOrder);
                return;
            }
            var rotation=Billboard(axis);
            float width=shape==7?1.6f:shape==9?1.9f:2.55f;
            float length=Mathf.Min(shape==9?5.8f:4.35f,distance+1.5f);
            pool.Draw(point-rotation*Vector3.right*(length*.255f),rotation,new Vector2(length,width),
                new Vector4(19,0,shape,1),tint,fixedOrder:BattleEffectPool.ImpactOrder);
            // All accents use the same effect pool and count at most one extra quad per shot.
            // Never advance a head past the confirmed sample.
            Vector4 accent;
            Vector2 size;
            switch(card)
            {
                case "P01": case "P04":
                    accent=new Vector4(8,.12f,0,now*(card=="P01"?8:35));
                    size=card=="P01"?new Vector2(2.7f,2.4f):new Vector2(3.2f,1.55f);
                    break;
                case "P05": case "P06":
                    rotation*=Quaternion.AngleAxis(now*(card=="P05"?-840:920),Vector3.forward);
                    accent=card=="P05"?new Vector4(19,.40f,1,1):new Vector4(19,.38f,4,1);
                    size=new Vector2(2.7f,2.4f);
                    break;
                case "P07":
                    accent=new Vector4(19,0,7,1);
                    size=new Vector2(length*.79f,1.1f);
                    point+=rotation*new Vector3(-length*.33f,.38f*Mathf.Sin(now*54),0);
                    tint.a*=.75f;
                    break;
                case "EP02":case "EP03":
                    accent=new Vector4(19,0,8,1);
                    size=new Vector2(2.25f,1.35f);
                    point-=rotation*Vector3.right*(length*.62f);
                    break;
                default:return;
            }
            pool.Draw(point,rotation,size,accent,tint,fixedOrder:BattleEffectPool.ImpactOrder);
        }

        static Vector4 HexContact(string card,float t,float phase)
        {
            // Match the card family at contact without covering the target with stacked flashes.
            switch(card)
            {
                case "P01":case "P04":case "EP02":return new Vector4(8,t,0,phase+t*6);
                case "P02":case "P08":case "EP06":return new Vector4(5,t,0,phase);
                case "P03":case "EP04":case "P07":return new Vector4(15,t,phase*.3f,0);
                case "P05":case "P06":return new Vector4(19,t,card=="P05"?1:4,1);
                case "EP03":case "EP05":return new Vector4(16,t,phase,0);
                default:return new Vector4(6,t,0,phase);
            }
        }

        void DrawHex(float now,int circles)
        {
            int warnings=0,sectorsUsed=0;
            foreach(var f in snapshot.hexFields206??Array.Empty<HexField254>())
            {
                if(f==null || f.r<=0 || now<f.start || now>=f.end)continue;
                var at=Ground(new Vector2(f.x,f.z));
                float age=now-f.start;
                if(f.kind=="yoyo")
                {
                    var axis=new Vector2(f.endX-f.x,f.endZ-f.z);
                    var point=Ground(new Vector2(f.x,f.z)+axis*(age/(f.end-f.start)))+camera.transform.up*1.4f;
                    if(OnScreen(point,3))DrawHexFlight(f.cardId,point,axis,.9f,now);
                    continue;
                }
                if(!OnScreen(at,f.r))continue;
                bool charging=now<f.active;
                if(charging)Warning(at,f.r,f.team);
                else Edge(at,f.r,f.team,false);
                var tint=HexColor(f.cardId,out _);
                tint.a=charging?.26f:.60f;
                float pulse=Mathf.Repeat(age*(f.kind=="spin"?2.5f:f.kind=="acidPool"?2:1),1);
                pool.Draw(at,Horizontal,f.r*2,new Vector4(5,pulse,0,age*4),tint);
                if(f.kind=="drone")
                    pool.Draw(at+camera.transform.up*(2.7f+.18f*Mathf.Sin(age*5)),camera.transform.rotation,4.15f,
                        new Vector4(7,pulse*.5f,0,0),tint);
                else if(f.kind=="fox" || f.kind=="spin")
                    pool.Draw(at,Horizontal,f.r*(f.kind=="spin"?2.35f:1.7f),
                        new Vector4(8,.18f,0,age*(f.kind=="spin"?30:6)),tint);
            }
            foreach(var e in hexCues)
            {
                float age=now-e.time;
                float duration=e.duration>0?Mathf.Min(.65f,e.duration):.30f;
                if(age<0 || age>=duration)continue;
                var at=Ground(new Vector2(e.x,e.z));
                var tint=HexColor(e.cardId,out _);
                tint.a=e.from==viewer?1:.78f;
                float t=age/duration;
                if(e.kind=="bounce" || e.kind=="lotusReturn")
                {
                    var end=new Vector2(e.targetX,e.targetZ);
                    if(e.kind=="lotusReturn")
                    {
                        var owner=Visible(e.from);
                        if(owner==null)continue;
                        end=new Vector2(owner.x,owner.z);
                    }
                    var start=new Vector2(e.x,e.z);
                    var point=Ground(Vector2.Lerp(start,end,t))+camera.transform.up*2.52f;
                    if(OnScreen(point,3))DrawHexFlight(e.cardId,point,end-start,tint.a,now);
                    continue;
                }
                if(!OnScreen(at,Mathf.Max(3,e.r)))continue;
                if(e.kind=="waterWarning" || e.kind=="waterCannon")
                {
                    bool warning=e.kind=="waterWarning";
                    var axis=warning?new Vector2(e.targetX-e.x,e.targetZ-e.z):new Vector2(e.dx,e.dz);
                    if(axis.sqrMagnitude<.0001f || e.r<=0)continue;
                    float dir=Mathf.Atan2(axis.y,axis.x);
                    if(warning)
                    {
                        if(sectorsUsed==waterSectors.Count)waterSectors.Add(new SkillSector());
                        waterShape.dir=dir;waterShape.rad=e.r;waterShape.team=e.team;
                        waterSectors[sectorsUsed++].Draw(pool,at,waterShape,height,team);
                        tint.a*=.42f;
                    }
                    pool.Draw(at,Quaternion.AngleAxis(-dir*Mathf.Rad2Deg,Vector3.up)*Horizontal,e.r*2.32f,
                        new Vector4(4,warning?.3f*t:t,Mathf.PI*.25f,0),tint);
                }
                else if(e.kind=="droneWarning" || e.kind=="wolfWarning" || e.kind=="iceWarning")
                {
                    if(e.r<=0)continue;
                    Warning(at,e.r,e.team);
                    pool.Draw(at,Horizontal,e.r*(2.1f-1.5f*t),new Vector4(8,.24f,0,t*5),tint);
                }
                else if(e.kind=="wolf" || e.kind=="iceDrop" || e.kind=="grenade")
                {
                    if(e.r<=0)continue;
                    Edge(at,e.r,e.team,true);
                    pool.Draw(at,Horizontal,e.r*2.25f,new Vector4(5,t,0,0),tint);
                    if(e.kind=="wolf")
                        pool.Draw(at+Vector3.up*.7f,camera.transform.rotation,new Vector2(e.r*2.1f,e.r*1.3f),
                            new Vector4(19,t,5,1),tint,fixedOrder:BattleEffectPool.ImpactOrder);
                    else pool.Draw(at+Vector3.up*1.4f,camera.transform.rotation,e.r*1.85f,new Vector4(6,t,0,0),tint);
                }
                else if(e.kind=="mirror" || e.kind=="mirrorSwap")
                {
                    if(e.kind=="mirrorSwap")
                    {
                        var axis=new Vector2(e.x-e.fromX,e.z-e.fromZ);
                        var flat=Quaternion.AngleAxis(-Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg,Vector3.up)*Horizontal;
                        pool.Draw(Ground(new Vector2(e.fromX,e.fromZ)+axis*.5f),flat,new Vector2(axis.magnitude,2.6f),
                            new Vector4(3,t,0,0),tint);
                    }
                    pool.Draw(at,Horizontal,4.5f,new Vector4(8,t,0,0),tint);
                }
                else if(e.kind=="projectileHit")
                {
                    var shape=HexContact(e.cardId,t,e.id%10);
                    float size=shape.x==5?1.1f+2.65f*t:shape.x==16?4.5f:3.85f;
                    pool.Draw(at+camera.transform.up*2.52f,camera.transform.rotation,Vector2.one*size,
                        shape,tint,fixedOrder:BattleEffectPool.ImpactOrder);
                }
                else pool.Draw(at+camera.transform.up*2.52f,camera.transform.rotation,Vector2.one*4.25f,
                    new Vector4(6,t,0,e.id%10),tint,fixedOrder:BattleEffectPool.ImpactOrder);
            }

            void Warning(Vector3 at,float r,string owner)
            {
                if(warnings==hexWarnings.Count)hexWarnings.Add(new SkillBoundary(charge:true));
                hexWarnings[warnings++].Draw(pool,at,r,height,owner,team);
            }
            void Edge(Vector3 at,float r,string owner,bool impact)
            {
                if(circles==boundaries.Count)boundaries.Add(new SkillBoundary());
                boundaries[circles++].Draw(pool,at,r,height,owner,team,impact);
            }
        }
    }
}
