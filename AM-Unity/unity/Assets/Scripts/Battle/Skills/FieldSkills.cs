using System;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace AshLan
{
    // The rules use q/e/r for the first, second and ultimate slots,
    // independent of the selected keyboard layout.
    [Serializable] public sealed class SkillStock
    {
        public int q,qMax,e,eMax,r,rMax,ammo,ammoMax,reserve,reserveMax,beacons,beaconMax;
        public int nextRound;
        public TargetMark[] marks;
        public float qNext,eNext,rNext,eGate,eDelay,eWindow,qWindow,rWindow,edgeTime,lockEnd,rEnd,energy,beaconDelay;
        public bool returnReady,shadowLimit,meltdown,eActive,rActive;
    }

    [Serializable] public sealed class GrenadeState
    {
        public int qCharges;
        public float qRecharge,qReadyGap;
    }

    [Serializable] public sealed class SkillObject
    {
        public string team,phase;
        public int slot;
        public bool armed;
        public float x,z,dx,dz,radius,remaining,duration;
    }

    public partial class Unit
    {
        public GrenadeState cqbw1514;
    }

    public partial class Snapshot
    {
        public SkillObject[] cqbwObjects1514,swireShots158,swireTraps158;
    }

    public sealed partial class Battlefield
    {
        // An explicit ally overrides every fallback, including when invalid.
        // A click on self or the floor follows swireTarget158.
        internal Unit CoinHeal(Unit me,float reach,Vector2? cursor=null,string onlyId=null,SkillParameters parameters=null)
        {
            Unit nearest=null,wounded=null;
            float pick=(float?)parameters?.Mechanism?["allyPickRadius"]??2.5f;
            float distance=pick*pick,low=1,near=float.PositiveInfinity;
            float limit=reach*reach+.0001f;
            foreach(var a in actors.Values)
            {
                var u=a.unit;
                if(!SkillVisible(a) || u.kind!="hero" || u.team!=me.team || u.trainingDummy176 ||
                    u.maxHp<=0 || onlyId!=null && u.id!=onlyId)continue;
                float r=(SkillPosition(u)-SkillPosition(me)).sqrMagnitude;
                if(cursor.HasValue)
                {
                    float d=(SkillPosition(u)-cursor.Value).sqrMagnitude;
                    if(d<distance || d==distance && (nearest==null || string.CompareOrdinal(u.id,nearest.id)<0))
                    {
                        distance=d;
                        nearest=u;
                    }
                }
                if(r>limit || u.hp>=u.maxHp)continue;
                if(onlyId!=null)return u;
                float ratio=u.hp/u.maxHp;
                if(ratio<low || ratio==low && (r<near || r==near && string.CompareOrdinal(u.id,wounded.id)<0))
                {
                    wounded=u;low=ratio;near=r;
                }
            }
            if(onlyId!=null)return null;
            if(nearest!=null && nearest.id!=me.id)
                return nearest.hp<nearest.maxHp && (SkillPosition(nearest)-SkillPosition(me)).sqrMagnitude<=limit?nearest:null;
            return me.hp<me.maxHp?me:wounded;
        }

        // Decode once per catalogue revision. Offsets are in battlefield axes,
        // including any initial bottles placed away from the cursor.
        internal sealed class BottlePattern
        {
            internal readonly SkillParameters source;
            internal readonly Vector2[] initial,group;
            internal readonly float spacing,triggerRadius,blastRadius;
            internal readonly int maxCost,limit;

            static Vector2[] Read(JArray offsets)
            {
                if(offsets==null)return null;
                var points=new Vector2[offsets.Count];
                for(int i=0;i<points.Length;i++)
                    points[i]=new Vector2((float)offsets[i][0],(float)offsets[i][1]);
                return points;
            }

            internal BottlePattern(SkillParameters parameters)
            {
                source=parameters;
                var rule=parameters?.Mechanism;
                var pattern=rule?["pattern"];
                initial=Read(pattern?["initial"] as JArray)??new[]{Vector2.zero};
                group=Read(pattern?["group"] as JArray)??new[]{Vector2.right,Vector2.left,Vector2.up,Vector2.down};
                spacing=(float?)rule?["axisSpacing"]??3.5f;
                triggerRadius=(float?)rule?["triggerRadius"]??1.8f;
                blastRadius=(float?)rule?["blastRadius"]??2.76f;
                maxCost=(int?)rule?["maxCoinCost"]??4;
                limit=((int?)rule?["maxActiveGroups"]??2)>0?((int?)rule?["maxBottlesPerCast"]??int.MaxValue):0;
            }

            internal Vector2 Offset(int index)
            {
                if(index<initial.Length)return initial[index]*spacing;
                int i=index-initial.Length;
                return group[i%group.Length]*(spacing*(1+i/group.Length));
            }
        }

        BottlePattern bottlePattern;

        internal readonly struct BottleLayout
        {
            readonly BottlePattern pattern;
            internal readonly Vector2 center;
            internal readonly int count,coins,initialCount;
            internal readonly float triggerRadius,blastRadius;
            internal BottleLayout(Vector2 point,BottlePattern pattern,int count)
            {
                this.pattern=pattern;
                center=point;
                this.count=count;
                initialCount=count==0?0:pattern.initial.Length;
                coins=count==initialCount?0:(count-initialCount)/pattern.group.Length;
                triggerRadius=pattern.triggerRadius;
                blastRadius=pattern.blastRadius;
            }
            internal Vector2 this[int i]=>center+pattern.Offset(i);
            internal bool Contains(Vector2 at)
            {
                float limit=triggerRadius*triggerRadius+(triggerRadius>0 ? .0001f : 0);
                for(int i=0;i<count;i++)
                    if((at-this[i]).sqrMagnitude<=limit)return true;
                return false;
            }
        }

        bool BottleFits(Vector2 point)=>Mathf.Abs(point.x)<=halfX-.7f && Mathf.Abs(point.y)<=halfZ-.7f && SkillClear(point);
        internal BottleLayout Bottles(Vector2 center,int coins,SkillParameters parameters=null)
        {
            if(bottlePattern==null || bottlePattern.source!=parameters)bottlePattern=new BottlePattern(parameters);
            var pattern=bottlePattern;
            // Match SkillKit.placement. An invalid group drops the whole ring
            // and every outer ring. Only complete paid groups consume coins.
            int budget=Mathf.Min(coins,pattern.maxCost);
            int count=0;
            for(int n=0;n==0 || n<=budget;n++)
            {
                int size=n==0?pattern.initial.Length:pattern.group.Length;
                if(size==0 || size>pattern.limit-count)break;
                for(int i=0;i<size;i++)
                    if(!BottleFits(center+pattern.Offset(count+i)))return new BottleLayout(center,pattern,count);
                count+=size;
            }
            return new BottleLayout(center,pattern,count);
        }
    }
}
