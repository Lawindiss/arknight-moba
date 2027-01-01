using System;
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
        internal Unit CoinHeal(Unit me,float reach,Vector2? cursor=null,string onlyId=null)
        {
            Unit nearest=null,wounded=null;
            float distance=2.5f*2.5f,low=1,near=float.PositiveInfinity;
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

        // One centre bottle, followed by complete groups of four. The axes
        // belong to the battlefield and never rotate with the cursor.
        internal readonly struct BottleLayout
        {
            internal readonly Vector2 center;
            internal readonly int count;
            internal BottleLayout(Vector2 point,int count){center=point;this.count=count;}
            internal Vector2 this[int i]
            {
                get
                {
                    if(i==0)return center;
                    float r=(1+(i-1)/4)*3.5f;
                    switch((i-1)%4)
                    {
                        case 0:return center+Vector2.right*r;
                        case 1:return center-Vector2.right*r;
                        case 2:return center+Vector2.up*r;
                        default:return center-Vector2.up*r;
                    }
                }
            }
            internal bool Contains(Vector2 at)
            {
                for(int i=0;i<count;i++)
                    if((at-this[i]).sqrMagnitude<=1.8f*1.8f+.0001f)return true;
                return false;
            }
        }

        bool BottleFits(Vector2 point)=>Mathf.Abs(point.x)<=halfX-.7f && Mathf.Abs(point.y)<=halfZ-.7f && SkillClear(point);
        internal BottleLayout Bottles(Vector2 center,int coins)
        {
            if(!BottleFits(center))return default;
            var grid=new BottleLayout(center,1+4*Mathf.Clamp(coins,0,4));
            for(int i=1;i<grid.count;i++)
                if(!BottleFits(grid[i]))return new BottleLayout(center,1+(i-1)/4*4);
            return grid;
        }
    }
}
