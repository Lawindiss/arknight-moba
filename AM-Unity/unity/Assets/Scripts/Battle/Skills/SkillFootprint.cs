using UnityEngine;

namespace AshLan
{
    // Client prediction only. Keep the dimensions in server X/Z units. A cast
    // distance limits the endpoint, while the footprint can extend beyond it.
    internal enum SkillArea { None, Sector, Strip, Capsule, Disk, Lock, Dash, Aura, Empower, Self, Square }
    internal enum SkillLock { None, Whirlpool, Link, Strike, Decay, Shield, Trap, Operator, Flame }

    internal struct SkillFootprint
    {
        internal SkillArea area;
        internal SkillLock pick;
        internal float reach,radius,angle,secondary;
        internal bool fixedLength,dual,texas;

        internal static SkillFootprint For(Unit me,int slot,AimShape guide)
        {
            var s=new SkillFootprint {reach=guide?.range??0,radius=guide?.radius??0,angle=guide?.angle??0};
            if(me?.dioReach126>0 && slot==0 && guide?.shape=="line")
            {s.area=SkillArea.Strip;s.fixedLength=true;s.reach=me.dioReach126;s.radius=1.9f;return s;}
            if(guide?.shape=="hexWater"){s.area=SkillArea.Sector;s.fixedLength=true;return s;}
            if(guide?.shape=="hexArea"){s.area=SkillArea.Disk;return s;}
            if((uint)slot>3 || slot==3 && !LanClient.HasCommand(me.hero))return default;
            if(OperatorTargeting.Locked(me,slot))
            {
                s.area=SkillArea.Lock;
                s.pick=SkillLock.Operator;
                if(me.hero=="typhon"){s.reach=23;s.radius=3.2f;}
                s.dual=me.hero=="talulah" || me.hero=="lee";
                return s;
            }
            switch(me.hero)
            {
                case "nearl2":
                    if(slot==2 && SunCharge.Ready(me))
                    {
                        s.area=SkillArea.Strip;s.fixedLength=true;
                        s.reach=SunCharge.Reach;s.radius=SunCharge.Radius;
                    }
                    break;
                case "patriot":
                    s.area=guide?.shape=="line"?SkillArea.Strip:SkillArea.Empower;
                    s.fixedLength=guide?.shape=="line";
                    return s;
                case "talulah":
                    if(slot==2){s.area=SkillArea.Strip;s.radius=22;s.fixedLength=true;}
                    else if(slot==1 && guide?.shape=="cone"){s.area=SkillArea.Sector;s.angle=100;s.fixedLength=true;}
                    else s.area=SkillArea.Self;
                    break;
                case "kaltsit":
                    s.area=guide?.shape=="self"?SkillArea.Self:SkillArea.Disk;
                    // 10.5 is the doctor's command reach. The pet's path
                    // starts at its own position and has a separate hit test.
                    if(slot<2)s.radius=1.25f;
                    break;
                case "skadi":
                    var wave=me.skadi210;
                    if(slot==1)
                    {
                        s.area=SkillArea.Sector;s.fixedLength=true;
                        if(wave?.eStages>0)
                        {
                            s.reach=s.radius=wave.eRadius;
                            s.angle=wave.eAngle;
                        }
                        else
                        {
                            // Match the original sector in older recordings.
                            bool final=wave?.CanContinue==true && wave.eStage+1==wave.StageCount;
                            s.reach=s.radius=final?7f:6.5f;s.angle=final?80:120;
                        }
                    }
                    else if(slot==2)
                    {
                        s.area=SkillArea.Disk;
                        s.radius=wave?.eStages>0?wave.rRadius:6.5f;
                        s.reach=wave?.eStages>0?wave.rRange:16+2*Mathf.Clamp((me.skillLv?.Length>2?me.skillLv[2]:1)-1,0,2);
                    }
                    else s.area=SkillArea.Self;
                    break;
                case "ray":case "magallan":case "lee":
                case "duke234":case "qiubai":case "hellagur":case "chongyue":case "crownslayer":
                    s.Catalogue(guide);
                    if(s.area==SkillArea.Sector && s.angle<=0)
                        s.angle=me.hero=="chongyue" && slot==3?90:110;
                    if(me.hero=="magallan" && slot==1)s.radius=me.trio209?.mode=="frost"?8:1;
                    if(me.hero=="lee" && slot==0 || me.hero=="magallan" && slot==2)s.radius=.85f;
                    if(me.hero=="chongyue")
                    {
                        if(slot==0 || slot==2){s.fixedLength=false;s.radius=1.5f;}
                        if(slot==1 && me.op250?.empower==true && me.op250.power>0)s.reach=8.05f;
                    }
                    if(me.hero=="duke234" && slot==1){s.area=SkillArea.Aura;s.reach=12;}
                    if(me.hero=="crownslayer" && slot==2){s.area=SkillArea.Aura;s.reach=12;}
                    break;
                case "amiya":
                    if (me.amiya1512?.form == "guard" && slot == 1)
                    { s.area = SkillArea.Capsule; s.radius = 3; }
                    else if (me.amiya1512?.form == "guard" && slot == 2)
                    { s.area = SkillArea.Sector; s.angle = 197.25f; s.fixedLength = true; }
                    else if (me.amiya1512?.form == "medic" && slot == 1)
                    { s.area = SkillArea.Disk; s.dual = true; }
                    else if (me.amiya1512?.form == "medic" && slot == 2)
                    { s.area = SkillArea.Aura; s.dual = true; }
                    else s.area = SkillArea.Empower;
                    break;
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
                    if(slot==2 && me?.spring125!=null && me.spring125.phase!=2)
                    {s.area=SkillArea.Strip;s.fixedLength=true;s.reach=18;s.radius=2.1f;break;}
                    s.area=slot==1?SkillArea.Disk:SkillArea.Empower;
                    // Empowered basic attacks use the buffed range plus
                    // Match.attack's one-unit target allowance.
                    if(slot!=1)s.reach=slot==2?19:me.attackReachP0>0?me.attackReachP0:12.7f;
                    break;
                case "exusiai":
                    if(slot==1){s.area=SkillArea.Lock;s.pick=SkillLock.Link;}
                    else s.area=SkillArea.Dash;
                    break;
                case "saria":
                    s.dual=true;
                    if(slot==0)
                    {
                        s.area=SkillArea.Strip;
                        s.fixedLength=true;
                        s.reach=s.reach>0?s.reach:13.5f;
                        s.radius=s.radius>0?s.radius:1.2f;
                    }
                    else if(slot==2 && CalciumState.Read(me)?.phase!="ready" && CalciumState.Read(me)?.phase!="ground")
                    {
                        s.dual=false;
                        s.area=SkillArea.Strip;
                        s.fixedLength=true;
                        s.reach=CalciumState.Read(me)?.reach??6;
                        s.radius=2.3f;
                    }
                    else {s.area=SkillArea.Aura;s.reach=slot==1?11.7f:14.4f;}
                    break;
                case "ulpian":
                    if(slot==1){s.area=SkillArea.Empower;s.reach=me.attackReachP0>0?me.attackReachP0:8.2f;}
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
                case "mlynar" when slot<2:
                    // Q hits along the actual dash, E grants an empowered
                    // attack when crossing a unit within the same corridor.
                    s.area=SkillArea.Capsule;s.radius=2;s.reach=slot==0?6:4;
                    break;
                case "dionysus" when slot==0:
                    s.area=SkillArea.Strip;s.reach=14;s.radius=1.9f;s.fixedLength=true;
                    break;
                case "logos":
                    if(slot==0){s.area=SkillArea.Aura;s.reach=18;}
                    if(slot==1){s.area=SkillArea.Lock;s.pick=SkillLock.Decay;}
                    if(slot==2){s.area=SkillArea.Sector;s.fixedLength=true;}
                    break;
                case "typhon":
                    if(slot==2){s.area=SkillArea.Self;break;}
                    s.area=SkillArea.Empower;
                    int scope=me.skillLv?.Length>0?me.skillLv[0]:1;
                    s.reach=slot==0?(me.typhonFar?13:18.5f+.5f*Mathf.Clamp(scope-1,0,4)):me.range;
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
                default:
                    s.Catalogue(guide);
                    // These casts use dimensions from the rule implementation
                    // that differ from the catalogue or describe movement only.
                    if(me.hero=="ascln")
                    {
                        if(slot==1){s.area=SkillArea.Disk;s.fixedLength=false;s.radius=6.3f;}
                        else {s.area=SkillArea.Aura;s.reach=slot==0?7.2f:9;}
                    }
                    if(me.hero=="jian" && slot==2)
                    {s.area=SkillArea.Capsule;s.radius=2.1f;s.fixedLength=false;}
                    if(me.hero=="cqbw" && slot==0)s.fixedLength=false;
                    if(me.hero=="viviana" && slot==2 && guide?.shape=="circle")
                    {s.area=SkillArea.Disk;s.pick=SkillLock.Flame;s.radius=4;}
                    if(me.hero=="viviana" && slot==1)
                    {s.area=SkillArea.Dash;s.fixedLength=true;}
                    if(me.hero=="ines" && slot<2)s.fixedLength=false;
                    if(me.hero=="silence2" && slot!=0)s.dual=true;
                    if(me.hero=="swire2" && slot==0){s.area=SkillArea.Lock;s.pick=SkillLock.Shield;}
                    // The deployment circle is a cast range, not a damaging
                    // area. Global locks keep their dedicated targeting.
                    if(me.hero=="nearl2" && slot==2)s.area=SkillArea.None;
                    if(me.hero=="wisdel" && slot==0 && me.range>0)
                    {s.area=SkillArea.Disk;s.reach=me.range;s.radius=1;}
                    break;
            }
            return s;
        }

        void Catalogue(AimShape guide)
        {
            switch(guide?.shape)
            {
                case "line":
                    area=SkillArea.Strip;
                    radius=guide.width>0?guide.width*.5f:1.5f;
                    fixedLength=true;
                    break;
                case "circle":area=SkillArea.Disk;break;
                case "square":area=SkillArea.Square;break;
                case "cone":
                    area=SkillArea.Sector;fixedLength=true;
                    if(angle>0 && angle<=Mathf.PI*2)angle*=Mathf.Rad2Deg;
                    break;
                case "dash":area=SkillArea.Dash;fixedLength=true;break;
                case "selfCircle":area=SkillArea.Aura;if(reach<=0)reach=radius;break;
                case "self":case "buff":area=SkillArea.Self;reach=0;break;
            }
        }

        internal float Padding=>texas ? .75f : 0;
        internal bool NeedsTarget=>area==SkillArea.Lock || pick==SkillLock.Strike || pick==SkillLock.Whirlpool || pick==SkillLock.Flame;

        internal bool Contains(Vector2 offset,Vector2 end,Vector2 dir)
        {
            const float eps=.0001f;
            float along=Vector2.Dot(offset,dir);
            switch(area)
            {
                case SkillArea.Aura:return offset.magnitude<=reach+eps;
                case SkillArea.Disk:return (offset-end).sqrMagnitude<=(radius+Padding+eps)*(radius+Padding+eps);
                case SkillArea.Square:
                    return Mathf.Abs(offset.x-end.x)<=radius+eps && Mathf.Abs(offset.y-end.y)<=radius+eps;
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

        // Body selection for a piercing-width shot. Use the front of the hit
        // circle, not the unit centre or pointer distance. Consult visible rows only.
        Unit InjectorContact(Unit me,SkillFootprint spec,Vector2 direction)
        {
            Unit first=null;
            float nearest=float.PositiveInfinity;
            foreach(var actor in actors.Values)
            {
                if(!SkillVisible(actor))continue;
                var u=actor.unit;
                if(u.id==me.id)continue;
                if(u.team==me.team)
                {
                    if(u.kind!="hero" || u.hp>=u.maxHp)continue;
                }
                else if(!SkillEnemy(u,me) || u.kind=="construct" || u.kind=="sentry" ||
                    u.kind=="treasure" || u.kind=="trialChest" || u.kind=="hexPoint206" || u.kind=="chess167")continue;
                var v=SkillPosition(u)-SkillPosition(me);
                float d=Vector2.Dot(v,direction),side=v.x*direction.y-v.y*direction.x;
                if(d<0||d>spec.reach||Mathf.Abs(side)>spec.radius)continue;
                float edge=Mathf.Max(0,d-Mathf.Sqrt(Mathf.Max(0,spec.radius*spec.radius-side*side)));
                if(edge<nearest || edge==nearest && string.CompareOrdinal(u.id,first?.id)<0){first=u;nearest=edge;}
            }
            return first;
        }

        // Use the same pointer and snapshot for preview and click. Link always
        // prioritises another ally, even if the cursor is over an enemy.
        Unit SkillTarget(Unit me,SkillFootprint spec,Vector2 cursor)
        {
            if(spec.pick==SkillLock.None)return null;
            if(me.hero=="swire2" && spec.pick==SkillLock.Shield)return CoinHeal(me,spec.reach,cursor);
            if(spec.pick==SkillLock.Operator)
                return OperatorTargeting.Find(current,me,spec.reach,cursor.x,cursor.y,HeroesOnly);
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
                    default:
                        if(!SkillEnemy(u,me))continue;
                        if((spec.pick==SkillLock.Decay || spec.pick==SkillLock.Flame) && u.kind!="hero")continue;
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
            readonly string tower;
            internal SkillWall(PathLine wall)
            {
                // The four nexus towers in the arena kept their original 2.5.4
                // plinths. The relocated ones carry their live ID in the hull.
                if(wall.id?.StartsWith("hull254-",System.StringComparison.Ordinal)==true)
                    tower=wall.id.Substring("hull254-".Length);
                else switch(wall.id)
                {
                    case "sr-wall-005":tower="towerA6";break;
                    case "sr-wall-003":tower="towerA7";break;
                    case "sr-wall-084":tower="towerE6";break;
                    case "sr-wall-086":tower="towerE7";break;
                }
                points=System.Array.ConvertAll(wall.points,p=>new Vector2(p.x,p.z));
                var lo=points[0];var hi=lo;
                foreach(var p in points){lo=Vector2.Min(lo,p);hi=Vector2.Max(hi,p);}
                bounds=Rect.MinMaxRect(lo.x-.65f,lo.y-.65f,hi.x+.65f,hi.y+.65f);
            }
            bool Retired(Battlefield field)=>tower!=null && field.actors.TryGetValue(tower,out var a)
                && a.unit?.kind=="tower" && !a.unit.alive && bounds.Contains(SkillPosition(a.unit));

            internal void NearestEdge(Battlefield field,Vector2 p,ref Vector2 result,ref float best)
            {
                if(Retired(field))return;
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

            internal void ClosestContact(Battlefield field,Vector2 from,Vector2 p,ref Vector2 normal,ref float best)
            {
                if(!bounds.Contains(p) || Retired(field))return;
                var a=points[points.Length-1];
                foreach(var b in points)
                {
                    var edge=b-a;
                    var t=Mathf.Clamp01(Vector2.Dot(p-a,edge)/Mathf.Max(.000001f,edge.sqrMagnitude));
                    var offset=p-a-t*edge;
                    if(offset.sqrMagnitude<best)
                    {
                        best=offset.sqrMagnitude;
                        float s=Mathf.Clamp01(Vector2.Dot(from-a,edge)/Mathf.Max(.000001f,edge.sqrMagnitude));
                        normal=from-a-s*edge;
                    }
                    a=b;
                }
            }

            internal bool Blocks(Battlefield field,Vector2 p) =>
                bounds.Contains(p) && !Retired(field) && CoversPoint(p);

            // Rendering also needs the original closed joint on replay seeks,
            // before actor retirement has caught up with the requested frame.
            internal bool ClosedFootprint(Vector2 p)=>bounds.Contains(p) && CoversPoint(p);

            bool CoversPoint(Vector2 p)
            {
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
            foreach(var wall in skillWalls)if(wall.Blocks(this,p))return false;
            return true;
        }

        Vector2 CrossingLanding(Vector2 origin,Vector2 delta)
        {
            // Match.dash23 samples forward every .15. Mlynar can cross
            // a blocked cell and lands at the last clear sample.
            float length=delta.magnitude;
            if(length<.0001f)return Vector2.zero;
            var direction=delta/length;
            var last=Vector2.zero;
            for(float d=.15f;d<=length+.15f;d+=.15f)
            {
                var offset=direction*Mathf.Min(d,length);
                if(SkillClear(origin+offset))last=offset;
            }
            return last;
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
