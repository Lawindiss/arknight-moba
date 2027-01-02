using Newtonsoft.Json.Linq;
using UnityEngine;

namespace AshLan
{
    // X/Z segments drive both the overlay and the hit preview. Only the
    // team's visible snapshot is available for interception and extra emitters.
    internal struct SkillPaths
    {
        internal readonly struct Lane
        {
            internal readonly Vector2 start,end,impact;
            internal readonly float halfWidth,blast;
            internal readonly Unit Intercept;

            internal Lane(Vector2 a,Vector2 b,float w,Vector2 impact,float blast,Unit intercept=null)
            {
                start=a;end=b;halfWidth=w;this.impact=impact;this.blast=blast;
                Intercept=intercept;
            }

            internal bool Contains(Vector2 point,float body)
            {
                if(blast>0)return (point-impact).sqrMagnitude<=blast*blast+.0001f;
                Vector2 offset=point-start,axis=end-start;
                float projection=Vector2.Dot(offset,axis);
                if(body==0 && (projection<-.0001f || projection>axis.sqrMagnitude+.0001f))return false;
                var nearest=axis*Mathf.Clamp01(projection/Mathf.Max(.000001f,axis.sqrMagnitude));
                float r=halfWidth+body;
                return (offset-nearest).sqrMagnitude<=r*r+.0001f;
            }
        }

        enum Pattern { Plain, Grenade, Card, Drone, Blade, Orb, Rain }
        Pattern pattern;
        // A caster and three clones/drones fit inline. Larger configurable
        // fans may grow. Rain columns are calculated directly from their slot.
        Lane first,second,third,fourth;
        Lane[] extra;
        RainColumns rain;
        float petHurtRadius;
        internal int Count {get;private set;}
        internal Lane this[int index]=>pattern==Pattern.Rain?rain.At(index):
            index==0?first:index==1?second:index==2?third:index==3?fourth:extra[index-4];
        internal bool fromPet;
        internal Vector2 castPoint;
        internal bool tooFar,bloodColumn;
        internal Unit stoppedBy;

        static bool Same(Unit a,Unit b)=>a==b || a?.id!=null && a.id==b?.id;
        static bool Structure(Unit u)=>u.kind=="base" || u.kind=="tower" || u.kind=="building";
        static bool Mobile(Unit u)=>!Structure(u) && u.kind!="sentry" && u.kind!="trioMimic";
        static float MinionBody(Unit u)=>u.bodyRadius189>0?u.bodyRadius189:1.9f;
        static float BladeBody(Unit u)=>u.bodySize>0?u.bodySize:u.r172>0?u.r172:.75f;
        static Vector2 At(Unit u)=>new Vector2(u.x,u.z);

        internal bool Contains(Unit u)
        {
            if(u==null || u.chess23 || u.VisualCompanion)return false;
            if(bloodColumn && (u.kind=="hero"?!Same(u,stoppedBy):
                u.kind!="minion" && u.kind!="camp" && u.kind!="crab" && u.kind!="amber234" && u.kind!="spawn234"))return false;
            if(pattern==Pattern.Orb)return Same(u,stoppedBy);
            if(pattern==Pattern.Rain)return rain.Contains(u);
            if((pattern==Pattern.Card || pattern==Pattern.Drone) && !Mobile(u))return false;
            if(pattern==Pattern.Grenade && (Structure(u) || u.kind=="support1512"))return false;
            if(pattern==Pattern.Blade && Structure(u))return false;
            float body=fromPet?(u.kind=="hero"?1.35f:u.kind=="minion"?MinionBody(u):petHurtRadius):
                pattern==Pattern.Blade?BladeBody(u):0;
            var point=At(u);
            for(int i=0;i<Count;i++)
            {
                var lane=this[i];
                if(lane.Intercept!=null?Same(lane.Intercept,u):lane.Contains(point,body))return true;
            }
            return false;
        }

        void Add(Vector2 start,Vector2 end,float r,Vector2 impact=default,float blast=0,Unit intercept=null)
        {
            var lane=new Lane(start,end,r,impact,blast,intercept);
            if(Count==0)first=lane;
            else if(Count==1)second=lane;
            else if(Count==2)third=lane;
            else if(Count==3)fourth=lane;
            else
            {
                if(extra==null)extra=new Lane[4];
                else if(Count-4==extra.Length)System.Array.Resize(ref extra,extra.Length*2);
                extra[Count-4]=lane;
            }
            Count++;
        }

        static Vector2 Rotate(Vector2 dir,float angle)
        {
            float c=Mathf.Cos(angle),s=Mathf.Sin(angle);
            return new Vector2(c*dir.x-s*dir.y,s*dir.x+c*dir.y);
        }

        // The input and returned impact are offsets from the caster. Locked
        // targets still own the order even when a different unit blocks it.
        // The caller resolves terrain for the light projectile independently.
        internal static Unit FirstProjectileHit(Snapshot view,Unit me,int slot,Vector2 end,
            float radius,out Vector2 impact,SkillParameters parameters=null)
        {
            impact=end;
            if(view?.units==null || me==null)return null;
            bool light=me.hero=="viviana" && slot==2;
            bool rifle=me.hero=="ray" && slot==2;
            bool coin=me.hero=="swire2" && slot==2;
            bool axe=me.hero=="ceobe" && (slot==0 || slot==2);
            if(!light && !rifle && !coin && !axe)return null;

            // Ceobe and Swire already supply the effective half-width. The
            // two lock-on skills have projectile radii independent of the UI.
            if(light)radius=(float?)parameters?.Mechanism?["projectileRadius"]??.65f;
            if(rifle)radius=(float?)parameters?.Skill?["projectileRadius"]??.8f;
            var origin=At(me);
            float reach=end.magnitude;
            var axis=reach>.00001f?end*(1/reach):Vector2.right;
            float best=float.PositiveInfinity;
            Unit first=null;
            foreach(var u in view.units)
            {
                if(u==null || !u.alive || u.team==me.team || u.VisualCompanion || Structure(u))continue;
                if(!coin && u.chess23)continue;
                if((light || axe && slot==2) && u.kind!="hero")continue;
                if(axe && (u.kind=="support1512" || u.protectedObjective))continue;
                if(rifle && !Mobile(u))continue;

                var delta=At(u)-origin;
                float along=Vector2.Dot(delta,axis);
                float side=Mathf.Abs(delta.x*axis.y-delta.y*axis.x);
                float at;
                if(light || axe)
                {
                    // The axe and spear use the distance to the clamped
                    // segment. Light detonates at the first circle surface.
                    float r=light?radius+Mathf.Max(.6f,u.radius>0?u.radius:.75f):radius;
                    float excess=along-Mathf.Clamp(along,0,reach);
                    if(excess*excess+side*side>r*r+.00001f)continue;
                    at=light?Surface(along,side,r):along;
                }
                else if(rifle && reach<.00001f)
                {
                    if(delta.sqrMagnitude>radius*radius+.00001f)continue;
                    at=0;
                }
                else
                {
                    // Only the coin extends its strip by half a width at
                    // both ends. Ray's shot ends exactly at her chosen point.
                    float pad=coin?radius:0;
                    if(along< -pad-.00001f || along>reach+pad+.00001f || side>radius+.00001f)continue;
                    at=along;
                }
                if(at>best || at==best && (!(light || coin) || string.CompareOrdinal(u.id,first?.id)>=0))continue;
                best=at;
                first=u;
            }
            if(first!=null)impact=axis*Mathf.Clamp(best,0,reach);
            return first;
        }

        static float Surface(float along,float side,float radius)=>
            Mathf.Max(0,along-Mathf.Sqrt(Mathf.Max(0,radius*radius-side*side)));

        // Cards and blood columns are finite strips. Body size is not added.
        // A column stops at the first hero but pierces the units before it.
        void Intercept(Snapshot view,Unit me,Vector2 dir,float reach,float radius,bool column)
        {
            bloodColumn=column;
            var start=At(me);
            Unit blocker=null;
            if(view?.units!=null)
                foreach(var u in view.units)
                {
                    if(u==null || !u.alive || u.team==me.team || u.chess23 || u.VisualCompanion)continue;
                    if(column?(u.kind!="hero" || u.duke234?.guardRemaining>0 || u.duke234?.remaining>0):!Mobile(u))continue;
                    var delta=At(u)-start;
                    float along=Vector2.Dot(delta,dir);
                    if(along<0 || along>reach || blocker!=null && along==reach ||
                        Mathf.Abs(delta.x*dir.y-delta.y*dir.x)>radius+.00001f)continue;
                    reach=along;
                    blocker=u;
                }
            if(column)stoppedBy=blocker;
            Add(start,start+dir*reach,radius,intercept:column?null:blocker);
        }

        // W's Q detonates at first contact. D12 attaches to that unit's centre.
        void Grenade(Snapshot view,Unit me,Vector2 dir,float range,float r,float blast,bool sticky)
        {
            var from=At(me);
            float length=range;
            Unit firstHit=null;
            if(view?.units!=null)
                foreach(var u in view.units)
                {
                    if(u==null || !u.alive || u.team==me.team || Structure(u) ||
                        u.kind=="support1512" || u.chess23 || u.VisualCompanion)continue;
                    var delta=At(u)-from;
                    float along=Vector2.Dot(delta,dir);
                    float side=delta.x*dir.y-delta.y*dir.x;
                    if(along < -r || Mathf.Abs(side)>r)continue;
                    float contact=Surface(along,side,r);
                    if(contact>length+.00001f || contact==length && firstHit!=null &&
                        string.CompareOrdinal(u.id,firstHit.id)>=0)continue;
                    length=contact;
                    firstHit=u;
                }
            var end=from+dir*length;
            Add(from,end,r,sticky && firstHit!=null?At(firstHit):end,blast);
        }

        void Bombs(Snapshot view,Unit me,Vector2 dir,float length,bool sticky,SkillParameters parameters)
        {
            pattern=Pattern.Grenade;
            var rule=parameters?.Mechanism;
            float r=(float?)rule?["collisionRadius"]??1.25f;
            float blast=(float?)rule?["radius"]??(sticky?4.5f:4);
            if(parameters!=null)
            {
                blast=parameters.AdjustRange(blast);
                if((float?)rule?["range"] is float reach)
                {
                    reach=parameters.AdjustRange(reach);
                    length=sticky?reach:Mathf.Min(length,reach);
                }
            }
            var angles=sticky?rule?["angles"] as JArray:null;
            int count=sticky?angles?.Count??3:1;
            for(int i=0;i<count;i++)
            {
                float degrees=angles!=null?(float)angles[i]:sticky?(i-1)*18:0;
                Grenade(view,me,Rotate(dir,degrees*Mathf.Deg2Rad),length,r,blast,sticky);
            }
        }

        static bool OwnDrone(Unit drone,Unit me)=>drone?.kind=="drone" && drone.owner==me.id &&
            drone.team==me.team && !drone.returning;

        internal static bool LaserSource(Unit drone,Unit me,float reach=12)
        {
            return OwnDrone(drone,me) && drone.mode=="laser" &&
                (At(drone)-At(me)).sqrMagnitude<=reach*reach+.0001f;
        }

        void Drones(Snapshot view,Unit me,Vector2 dir,bool laser,JToken skill)
        {
            pattern=Pattern.Drone;
            var origin=At(me);
            float sync=(float?)skill?["laserSyncRange"]??12;
            float width=laser?(float?)skill?["laserRadius"]??.85f:(float?)skill?["returnRadius"]??1;
            var length=dir*((float?)skill?["range"]??16);
            if(laser)Add(origin,origin+length,width);
            if(view?.trioSummons209==null)return;
            foreach(var drone in view.trioSummons209)
            {
                if(laser?!LaserSource(drone,me,sync):!OwnDrone(drone,me))continue;
                var start=At(drone);
                Add(start,laser?start+length:origin,width);
            }
        }

        internal static Unit Companion(Snapshot view,Unit me)
        {
            if(view?.units==null || string.IsNullOrEmpty(me?.kaltsit201?.petId))return null;
            foreach(var u in view.units)
                if(u?.id==me.kaltsit201.petId && u.owner==me.id && u.alive && u.role=="kaltsit-mon3tr")return u;
            return null;
        }

        internal static bool PetTooFar(Unit pet,Vector2 destination,SkillParameters parameters=null)
        {
            float max=(float?)parameters?.Hero?["mechanics201"]?["pet"]?["dashMaxDistance"]??21;
            return pet!=null && (At(pet)-destination).sqrMagnitude>max*max+.0001f;
        }

        // Theresis Q aims every active shade at the original cursor, with
        // independent full-length paths even for a point close to the caster.
        void Blades(Snapshot view,Unit me,Vector2 dir,float reach,float radius)
        {
            pattern=Pattern.Blade;
            var start=At(me);
            Add(start,start+dir*reach,radius);
            if(view?.units==null)return;
            foreach(var u in view.units)
            {
                if(u?.kind!="theresisClone" || u.owner!=me.id || u.team!=me.team || !u.alive)continue;
                var origin=At(u);
                var aim=castPoint-origin;
                Add(origin,origin+(aim.sqrMagnitude<.000001f?dir:aim.normalized)*reach,radius);
            }
        }

        // The orb can also hit allied heroes. Clip to the visible segment
        // before checking body contact, including its two circular caps.
        void Orb(Snapshot view,Unit me,Vector2 dir,float reach,float radius)
        {
            pattern=Pattern.Orb;
            var start=At(me);
            float length=reach;
            if(view?.units!=null)
                foreach(var u in view.units)
                {
                    if(u==null || !u.alive || Same(u,me) || Structure(u) || u.kind=="theresisClone" ||
                        u.chess23 || u.VisualCompanion || u.team==me.team && u.kind!="hero")continue;
                    var delta=At(u)-start;
                    float along=Mathf.Clamp(Vector2.Dot(delta,dir),0,reach);
                    float width=radius+BladeBody(u);
                    if((delta-dir*along).sqrMagnitude>width*width+.0001f ||
                        along>length || along==length && stoppedBy!=null &&
                        string.CompareOrdinal(u.id,stoppedBy.id)>=0)continue;
                    length=along;
                    stoppedBy=u;
                }
            Add(start,start+dir*length,radius);
        }

        // The rain has a rectangular bound, but contact is a sequence of
        // offset columns. Their longitudinal lag shortens the final sweep.
        readonly struct RainColumns
        {
            readonly Vector2 origin,axis,side;
            readonly float width,length,radius,slots,patternSize,lag;
            internal readonly int Count;

            internal RainColumns(Vector2 origin,Vector2 dir,float reach,float halfWidth,JToken skill)
            {
                this.origin=origin;
                axis=dir;
                side=new Vector2(-dir.y,dir.x);
                width=(float?)skill?["width"]??2*halfWidth;
                length=(float?)skill?["range"]??reach;
                radius=(float?)skill?["impactRadius"]??2.05f;
                Count=(int?)skill?["columns"]??7;
                slots=Mathf.Max(1,(float?)skill?["columnSlots"]??13);
                patternSize=Mathf.Max(1,(float?)skill?["columnPatternSize"]??3);
                lag=(float?)skill?["columnLag"]??.35f;
            }

            internal Lane At(int index)
            {
                float slot=Count==1?(slots-1)*.5f:index*(slots-1)/(Count-1);
                float across=((slot+.5f)/slots-.5f)*width;
                var start=origin+side*across;
                float travel=Mathf.Max(0,length-(slot%patternSize)*lag);
                return new Lane(start,start+axis*travel,radius,default,0);
            }

            static float Body(Unit u)
            {
                switch(u.kind)
                {
                    case "hero":return 1.35f;
                    case "minion":return MinionBody(u);
                    case "crab":return 1.55f;
                    case "camp":return u.boss23 || !string.IsNullOrEmpty(u.epic163)?3.25f:2.15f;
                    default:return u.radius>0?u.radius:.6f;
                }
            }

            internal bool Contains(Unit u)
            {
                if(Structure(u) || u.kind=="construct")return false;
                var point=SkillPaths.At(u);
                var offset=point-origin;
                float along=Vector2.Dot(offset,axis);
                if(along<-.00001f || along>length+.00001f || Mathf.Abs(Vector2.Dot(offset,side))>width*.5f+.00001f)
                    return false;
                float body=Body(u);
                for(int i=0;i<Count;i++)
                    if(At(i).Contains(point,body))return true;
                return false;
            }
        }

        internal static SkillPaths For(Snapshot view,Unit me,int slot,Vector2 dir,Vector2 end,
            float radius=1.2f,SkillParameters parameters=null)
        {
            var p=new SkillPaths();
            var origin=At(me);
            var skill=parameters?.Skill;
            p.castPoint=origin+end;
            if(me.hero=="cqbw" && (slot==0 || slot==2))
                p.Bombs(view,me,dir,end.magnitude,slot==2,parameters);
            else if(me.hero=="duke234" && slot==2)
                p.Intercept(view,me,dir,(float?)skill?["range"]??end.magnitude,
                    (float?)skill?["width"]*.5f??radius,true);
            else if(me.hero=="lee" && slot==0)
            {
                p.pattern=Pattern.Card;
                var angles=skill?["anglesRadians"] as JArray;
                float reach=(float?)skill?["range"]??14;
                float r=(float?)skill?["projectileRadius"]??.85f;
                for(int i=0;i<(angles?.Count??3);i++)
                    p.Intercept(view,me,Rotate(dir,angles!=null?(float)angles[i]:(i-1)*.14f),reach,r,false);
            }
            else if(me.hero=="magallan" && (slot==0 || slot==2 && me.trio209?.mode=="laser"))
                p.Drones(view,me,dir,slot==2,skill);
            else if(me.hero=="chongyue" && slot==0)
                p.Add(p.castPoint,p.castPoint+dir*((float?)skill?["punchLength"]??3),
                    (float?)skill?["width"]*.5f??1.5f);
            else if(me.hero=="kaltsit" && (uint)slot<2 && Companion(view,me) is Unit pet)
            {
                p.fromPet=true;
                p.tooFar=PetTooFar(pet,p.castPoint,parameters);
                p.petHurtRadius=(float?)parameters?.Hero?["mechanics201"]?["pet"]?["hurtRadius"]??1.35f;
                p.Add(At(pet),p.castPoint,(float?)parameters?.Mechanism?["pathRadius"]??1.25f);
            }
            else if(me.hero=="theresis" && slot==0)
                p.Blades(view,me,dir,(float?)skill?["range"]??22,(float?)skill?["width"]*.5f??1.6f);
            else if(me.hero=="theresis" && slot==1 && me.AimRecast)
                p.Orb(view,me,dir,(float?)skill?["range"]??18,(float?)skill?["width"]*.5f??.55f);
            else if(me.hero=="talulah" && slot==2)
            {
                p.pattern=Pattern.Rain;
                p.rain=new RainColumns(origin,dir,end.magnitude,radius,skill);
                p.Count=p.rain.Count;
            }
            return p;
        }
    }
}
