using UnityEngine;

namespace AshLan
{
    // Confirmed X/Z geometry. The same segments drive the ground overlay and
    // unit highlights, including offset emitters and the fist after a dash.
    internal struct SkillPaths
    {
        internal readonly struct Lane
        {
            internal readonly Vector2 start,end,impact;
            internal readonly float halfWidth,blast;
            internal Lane(Vector2 a,Vector2 b,float w,Vector2 impact,float blast)
            {start=a;end=b;halfWidth=w;this.impact=impact;this.blast=blast;}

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

        Lane first,second,third;
        internal int Count {get;private set;}
        internal Lane this[int index]=>index==0?first:index==1?second:third;
        internal bool fromPet;
        internal Vector2 castPoint;
        internal bool tooFar,bloodColumn;
        internal Unit stoppedBy;
        internal bool Contains(Unit u)
        {
            if(bloodColumn && (u.kind=="hero"?u!=stoppedBy:
                u.kind!="minion" && u.kind!="camp" && u.kind!="crab" && u.kind!="amber234" && u.kind!="spawn234"))return false;
            float body=fromPet?(u.kind=="minion"?1.9f:1.35f):0;
            for(int i=0;i<Count;i++)
                if(this[i].Contains(new Vector2(u.x,u.z),body))return true;
            return false;
        }
        void Add(Vector2 start,Vector2 end,float r,Vector2 impact=default,float blast=0)
        {
            var lane=new Lane(start,end,r,impact,blast);
            if(Count==0)first=lane;
            else if(Count==1)second=lane;
            else if(Count==2)third=lane;
            else return;
            Count++;
        }
        static Vector2 At(Unit u)=>new Vector2(u.x,u.z);

        // The first visible unit on a charm trajectory absorbs that card.
        // Lasers pierce and deliberately keep their full lengths.
        void Charm(Snapshot view,Unit me,Vector2 dir)
        {
            var origin=At(me);
            float length=14;
            if(view?.units!=null)
                foreach(var u in view.units)
                {
                    if(u==null || !u.alive || u.team==me.team || u.chess23 || u.VisualCompanion ||
                        u.kind=="tower" || u.kind=="base" || u.kind=="sentry" || u.kind=="trioMimic")continue;
                    var offset=At(u)-origin;
                    float along=Vector2.Dot(offset,dir);
                    if(along<0 || along>length || Mathf.Abs(offset.x*dir.y-offset.y*dir.x)>.85f)continue;
                    length=along;
                }
            Add(origin,origin+dir*length,.85f);
        }

        // The column goes through minions, then stops at the first hero's
        // projection onto its axis. Damage still resolves after the windup.
        void Column(Snapshot view,Unit me,Vector2 dir,float reach,float radius)
        {
            bloodColumn=true;
            var start=At(me);
            if(view?.units!=null)
                foreach(var u in view.units)
                {
                    if(u==null || u.team==me.team || u.kind!="hero" || !u.alive || u.chess23 ||
                        u.duke234?.guardRemaining>0 || u.duke234?.remaining>0)continue;
                    var delta=At(u)-start;
                    float along=Vector2.Dot(delta,dir);
                    if(along<0 || along>reach || stoppedBy!=null && along==reach ||
                        Mathf.Abs(delta.x*dir.y-delta.y*dir.x)>radius+.00001f)continue;
                    reach=along;
                    stoppedBy=u;
                }
            Add(start,start+dir*reach,radius);
        }

        // Stop at the leading surface of the first visible blocker, just as
        // cqbwUpdate1514 does. D12 then attaches to the centre of that unit.
        void Grenade(Snapshot view,Unit me,Vector2 dir,float range,bool sticky)
        {
            const float r=1.25f;
            var from=At(me);
            float length=range;
            Unit firstHit=null;
            if(view?.units!=null)
                foreach(var u in view.units)
                {
                    if(u==null || !u.alive || u.team==me.team || u.kind=="base" || u.kind=="tower" ||
                        u.kind=="support1512" || u.chess23 || u.VisualCompanion)continue;
                    var delta=At(u)-from;
                    float along=Vector2.Dot(delta,dir);
                    float side=delta.x*dir.y-delta.y*dir.x;
                    if(along < -r || Mathf.Abs(side)>r)continue;
                    float contact=Mathf.Max(0,along-Mathf.Sqrt(Mathf.Max(0,r*r-side*side)));
                    if(contact>length+.00001f || contact==length && firstHit!=null &&
                        string.CompareOrdinal(u.id,firstHit.id)>=0)continue;
                    length=contact;
                    firstHit=u;
                }
            var end=from+dir*length;
            Add(from,end,r,sticky && firstHit!=null?At(firstHit):end,sticky?4.5f:4);
        }
        internal static bool LaserSource(Unit drone,Unit me)
        {
            return drone?.kind=="drone" && drone.owner==me.id && drone.team==me.team &&
                !drone.returning && drone.mode=="laser" && (At(drone)-At(me)).sqrMagnitude<=144.0001f;
        }
        internal static Unit Companion(Snapshot view,Unit me)
        {
            if(view?.units==null || string.IsNullOrEmpty(me?.kaltsit201?.petId))return null;
            foreach(var u in view.units)
                if(u?.id==me.kaltsit201.petId && u.owner==me.id && u.alive && u.role=="kaltsit-mon3tr")return u;
            return null;
        }
        internal static SkillPaths For(Snapshot view,Unit me,int slot,Vector2 dir,Vector2 end,float radius=1.2f)
        {
            var p=new SkillPaths();
            var origin=At(me);
            p.castPoint=origin+end;
            if(me.hero=="cqbw" && slot!=1)
            {
                int spread=slot==2?1:0;
                for(int i=-spread;i<=spread;i++)
                {
                    float angle=18*i*Mathf.Deg2Rad,x=Mathf.Cos(angle),z=Mathf.Sin(angle);
                    p.Grenade(view,me,new Vector2(x*dir.x-z*dir.y,z*dir.x+x*dir.y),end.magnitude,slot==2);
                }
            }
            else if(me.hero=="duke234" && slot==2)
                p.Column(view,me,dir,end.magnitude,radius);
            else if(me.hero=="lee" && slot==0)
            {
                for(int i=-1;i<=1;i++)
                {
                    float x=Mathf.Cos(.14f*i),z=Mathf.Sin(.14f*i);
                    p.Charm(view,me,new Vector2(x*dir.x-z*dir.y,z*dir.x+x*dir.y));
                }
            }
            else if(me.hero=="magallan" && slot==2 && me.trio209?.mode=="laser")
            {
                var length=dir*16;
                p.Add(origin,origin+length,.85f);
                if(view?.trioSummons209!=null)
                    foreach(var drone in view.trioSummons209)
                        if(LaserSource(drone,me))p.Add(At(drone),At(drone)+length,.85f);
            }
            else if(me.hero=="chongyue" && slot==0)
                p.Add(p.castPoint,p.castPoint+dir*3,1.5f);
            else if(me.hero=="kaltsit" && (uint)slot<2 && Companion(view,me) is Unit pet)
            {
                p.fromPet=true;
                p.tooFar=(At(pet)-p.castPoint).sqrMagnitude>441.0001f;
                p.Add(At(pet),p.castPoint,1.25f);
            }
            return p;
        }
    }
}
