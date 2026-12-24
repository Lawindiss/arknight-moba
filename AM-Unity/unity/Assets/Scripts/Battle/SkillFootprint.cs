using UnityEngine;

namespace AshLan
{
    // Client prediction only. Keep the dimensions in server X/Z units. A cast
    // distance limits the endpoint, while the footprint can extend beyond it.
    internal enum SkillArea { None, Sector, Strip, Capsule, Disk, Lock, Dash, Aura, Empower, Self }
    internal enum SkillLock { None, Whirlpool, Link, Strike, Decay, Shield, Heal, Trap }

    internal struct SkillFootprint
    {
        internal SkillArea area;
        internal SkillLock pick;
        internal float reach,radius,angle,secondary;
        internal bool fixedLength,dual,texas;

        internal static SkillFootprint For(Unit me,int slot,AimShape guide)
        {
            var s=new SkillFootprint {reach=guide?.range??0,radius=guide?.radius??0,angle=guide?.angle??0};
            if((uint)slot>=3)return default;
            switch(me.hero)
            {
                case "chen":
                    s.area=slot==0?SkillArea.Sector:SkillArea.Strip;
                    s.fixedLength=true;
                    if(slot>0)s.radius=slot==1?3.5f:4;
                    break;
                case "gladiia":
                    if(slot==2){s.area=SkillArea.Disk;s.pick=SkillLock.Whirlpool;}
                    else {s.area=SkillArea.Strip;s.radius=1.5f;s.fixedLength=true;}
                    break;
                case "eyja":
                    s.area=slot==1?SkillArea.Disk:SkillArea.Empower;
                    // Empowered basic attacks use the buffed range plus
                    // Match.attack's one-unit target allowance.
                    if(slot!=1)s.reach=slot==2?19:12.7f;
                    break;
                case "exusiai":
                    if(slot==1){s.area=SkillArea.Lock;s.pick=SkillLock.Link;}
                    else s.area=SkillArea.Dash;
                    break;
                case "saria":
                    s.area=SkillArea.Aura;
                    s.reach=slot==0?9:slot==1?11.7f:14.4f;
                    if(slot==0)s.pick=SkillLock.Heal;
                    else s.dual=true;
                    break;
                case "ulpian":
                    if(slot==1){s.area=SkillArea.Empower;s.reach=8.2f;}
                    else {s.area=SkillArea.Capsule;s.radius=slot==0?2.7f:3.15f;}
                    break;
                case "texas2":
                    // The server adds a standard unit's .75 body radius to
                    // these tests. The outer two units of Q apply silence.
                    s.texas=true;
                    if(slot==0){s.area=SkillArea.Sector;s.secondary=8-.75f*.25f;s.fixedLength=true;}
                    if(slot==1){s.area=SkillArea.Capsule;s.pick=SkillLock.Strike;s.radius=1.5f;}
                    if(slot==2){s.area=SkillArea.Disk;s.secondary=9;}
                    break;
                case "logos":
                    if(slot==0){s.area=SkillArea.Aura;s.reach=18;}
                    if(slot==1){s.area=SkillArea.Lock;s.pick=SkillLock.Decay;}
                    if(slot==2){s.area=SkillArea.Sector;s.fixedLength=true;}
                    break;
                case "schwarz":
                    if(slot==0){s.area=SkillArea.Capsule;s.reach=Mathf.Max(me.range,s.reach);s.radius=2;s.fixedLength=true;}
                    if(slot==1)s.area=SkillArea.Dash;
                    if(slot==2)
                    {
                        s.area=SkillArea.Empower;
                        int rank=me.skillLv?.Length>2?me.skillLv[2]:1;
                        s.reach=24+2*Mathf.Clamp(rank-1,0,2);
                    }
                    break;
                case "haruka":
                    if(slot==0){s.area=SkillArea.Lock;s.pick=SkillLock.Shield;}
                    // Both trap and wave test distance against radius + 1.
                    if(slot==1){s.area=SkillArea.Disk;s.radius+=1;s.pick=SkillLock.Trap;}
                    if(slot==2){s.area=SkillArea.Capsule;s.fixedLength=true;s.radius=4;s.dual=true;}
                    break;
            }
            return s;
        }

        internal float Padding=>texas ? .75f : 0;
        internal bool NeedsTarget=>area==SkillArea.Lock || pick==SkillLock.Strike || pick==SkillLock.Whirlpool;

        internal bool Contains(Vector2 offset,Vector2 end,Vector2 dir)
        {
            const float eps=.0001f;
            float along=Vector2.Dot(offset,dir);
            switch(area)
            {
                case SkillArea.Aura:return offset.magnitude<=reach+eps;
                case SkillArea.Disk:return (offset-end).magnitude<=radius+Padding+eps;
                case SkillArea.Sector:
                    float d=offset.magnitude;
                    return d<=reach+Padding+eps && along+eps>=d*Mathf.Cos(angle*Mathf.Deg2Rad*.5f);
                case SkillArea.Strip:
                    return along>=-eps && along<=end.magnitude+eps &&
                        Mathf.Abs(offset.x*dir.y-offset.y*dir.x)<=radius+eps;
                case SkillArea.Capsule:
                    return (offset-dir*Mathf.Clamp(along,0,end.magnitude)).magnitude<=radius+Padding+eps;
                default:return false;
            }
        }
    }

    public sealed partial class Battlefield
    {
        static Vector2 SkillPosition(Unit u)=>new Vector2(u.x,u.z);
        bool SkillVisible(Actor a)=>a.unit.alive && seen.Contains(a.unit.id) && a.root.activeSelf;
        static bool SkillEnemy(Unit u,Unit me)=>u.team!=me.team && u.kind!="tower" && u.kind!="base" &&
            u.kind!="support1512" && !u.chess23 && !u.protectedObjective;

        // Use the same pointer and snapshot for preview and click. Link always
        // prioritises another ally, even if the cursor is over an enemy.
        Unit SkillTarget(Unit me,SkillFootprint spec,Vector2 cursor)
        {
            if(spec.pick==SkillLock.None)return null;
            Unit best=null;
            float score=float.PositiveInfinity;
            foreach(var a in actors.Values)
            {
                var u=a.unit;
                if(!SkillVisible(a))continue;
                bool ally=u.team==me.team;
                float range=Vector2.Distance(SkillPosition(u),SkillPosition(me));
                float d=Vector2.Distance(SkillPosition(u),cursor);
                if(spec.pick!=SkillLock.Trap && range>spec.reach+spec.Padding)continue;
                switch(spec.pick)
                {
                    case SkillLock.Link:
                        if(u==me || u.kind!="hero")continue;
                        if(!ally)d+=10000;
                        break;
                    case SkillLock.Shield:
                        if(!ally || u.kind!="hero" || d>3)continue;
                        break;
                    case SkillLock.Heal:
                        if(!ally || u.kind!="hero" || u.hp>=u.maxHp)continue;
                        d=u.hp/Mathf.Max(1,u.maxHp);
                        break;
                    default:
                        if(!SkillEnemy(u,me))continue;
                        if(spec.pick==SkillLock.Decay && u.kind!="hero")continue;
                        if(spec.pick==SkillLock.Whirlpool && d>4)continue;
                        if(spec.pick==SkillLock.Trap && d>spec.radius)continue;
                        break;
                }
                if(d>score)continue;
                if(d==score && best!=null && (spec.pick==SkillLock.Strike
                    ?range>=Vector2.Distance(SkillPosition(best),SkillPosition(me))
                    :string.CompareOrdinal(u.id,best.id)>=0))continue;
                best=u;score=d;
            }
            return best??(spec.pick==SkillLock.Shield || spec.pick==SkillLock.Link?me:null);
        }

        // Match the wall clearance used by Navigator.walkClear24 on both
        // 5v5 maps. Bounds avoid walking every polygon on each sweep sample.
        sealed class SkillWall
        {
            readonly Rect bounds;
            readonly Vector2[] points;
            internal SkillWall(PathLine wall)
            {
                points=System.Array.ConvertAll(wall.points,p=>new Vector2(p.x,p.z));
                var lo=points[0];var hi=lo;
                foreach(var p in points){lo=Vector2.Min(lo,p);hi=Vector2.Max(hi,p);}
                bounds=Rect.MinMaxRect(lo.x-.65f,lo.y-.65f,hi.x+.65f,hi.y+.65f);
            }
            internal void NearestEdge(Battlefield field,Vector2 p,ref Vector2 result,ref float best)
            {
                var a=points[points.Length-1];
                foreach(var b in points)
                {
                    var axis=b-a;
                    if(axis.sqrMagnitude>.000001f)
                    {
                        var foot=a+axis*Mathf.Clamp01(Vector2.Dot(p-a,axis)/axis.sqrMagnitude);
                        var normal=new Vector2(-axis.y,axis.x).normalized*.76f;
                        for(int side=-1;side<=1;side+=2)
                        {
                            var q=foot+side*normal;
                            float d=(p-q).sqrMagnitude;
                            if(d>=best || !field.SkillClear(q))continue;
                            best=d;result=q;
                        }
                    }
                    a=b;
                }
            }

            internal bool Blocks(Vector2 p)
            {
                if(!bounds.Contains(p))return false;
                var a=points[points.Length-1];
                bool inside=false;
                foreach(var b in points)
                {
                    var axis=b-a;
                    float t=Mathf.Clamp01(Vector2.Dot(p-a,axis)/Mathf.Max(.000001f,axis.sqrMagnitude));
                    if((p-a-t*axis).sqrMagnitude<.65f*.65f)return true;
                    if((a.y>p.y)!=(b.y>p.y) && p.x<a.x+axis.x*(p.y-a.y)/axis.y)inside=!inside;
                    a=b;
                }
                return inside;
            }
        }
        readonly System.Collections.Generic.List<SkillWall> skillWalls=new System.Collections.Generic.List<SkillWall>();
        bool SkillClear(Vector2 p)
        {
            if(Mathf.Abs(p.x)>halfX-.5f || Mathf.Abs(p.y)>halfZ-.5f)return false;
            if(skillWalls.Count>0 && (Mathf.Abs(p.x)>extent-3 || Mathf.Abs(p.y)>extent-3))return false;
            foreach(var wall in skillWalls)if(wall.Blocks(p))return false;
            return true;
        }

        Vector2 SkillLanding(Vector2 origin,Vector2 delta,bool blink,float step=.2f)
        {
            // Texas searches backwards from her destination. Sweeps and
            // ordinary dashes stop at the first obstruction instead.
            int n=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/step-.0001f));
            for(int i=1;i<=n;i++)
            {
                var at=delta*((blink?n+1-i:i)/(float)n);
                if(SkillClear(origin+at)){if(blink)return at;}
                else if(!blink)return delta*((i-1)/(float)n);
            }
            return blink?Vector2.zero:delta;
        }
    }
}
