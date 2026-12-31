using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    [Serializable] public sealed class TrioSummon209
    {
        public string id,owner,team,kind,mode,camp,target;
        public float x,z,face,start;
        public bool returning;
    }
    [Serializable] public sealed class ShadeSpawn254 { public float spawnAt; }
    public partial class Unit { public ShadeSpawn254 theresisClone; }
    public partial class Snapshot { public TrioSummon209[] displayTokens254; }
    public partial class CombatEvent { public bool meltdown; public float windup; }

    public sealed partial class Battlefield
    {
        const string PetArt="Units/kaltsitpet201";
        const string ShadeArt="Units/theresisshade";
        internal static void QueueCompanions(string hero,List<ResourceRequest> queue)
        {
            void Queue(string key)
            {
                queue.Add(Resources.LoadAsync<TextAsset>(key));
                queue.Add(Resources.LoadAsync<Texture2D>(key));
            }
            if(hero=="kaltsit")Queue(PetArt);
            if(hero=="theresis")Queue(ShadeArt);
            if(hero=="cqbw")Queue("Units/wbox1514");
            if(hero=="silence2")Queue("Units/silenceDrone1512");
            if(hero=="dionysus")Queue("Units/instinct24");
            if(hero=="ray")Queue("Units/raysand209");
            if(hero=="magallan")
            {
                Queue("Units/magfrost209");Queue("Units/maglaser209");Queue("Units/magarmed209");
            }
        }

        sealed class SummonPose
        {
            public Unit next;
            public int row,eventId;
            public float start,rate;
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            public bool tokenLeft46;
            public float attackDx46;
            public bool Left46(OperatorMotion.Pose pose,float elapsed) =>
                pose.row==2 && pose.At(elapsed)<1 && Mathf.Abs(attackDx46)>.001f ? attackDx46<0 : tokenLeft46;
#endif
            public float castAt=float.NegativeInfinity;
            public bool active;
            public void Play(int clip,float time,float speed=1)
            {
                row=clip;start=time;rate=speed;active=true;
            }
            public OperatorMotion.Pose Sample(Sheet sheet,float time)
            {
                if(active)
                {
                    float speed=rate/sheet.sourceDurations[row];
                    float phase=Mathf.Max(0,time-start)*speed;
                    if(phase<1)return new OperatorMotion.Pose(row,phase,speed);
                    active=false;
                }
                float idle=1/sheet.sourceDurations[0];
                return new OperatorMotion.Pose(0,Mathf.Repeat(time*idle,1),idle,1,true);
            }
        }

        // The doctor and Mon3tr are different actors. Filter by the pet ID, including
        // the generation suffix, so a rebuilt pet never inherits a previous hit.
        static void SamplePet(Actor a,Snapshot frame,float previous)
        {
            var track=a.companion??(a.companion=new SummonPose());
            foreach(var e in frame.events??Array.Empty<CombatEvent>())
            {
                if(e.type!="kaltsit201" || e.from!=a.unit.id || e.id<=track.eventId ||
                    e.time<previous || e.time>frame.time)continue;
                track.eventId=e.id;
                switch(e.action)
                {
                    case "petSpawn":track.Play(1,e.time);break;
                    case "petAttack":
                        float marker=e.meltdown ? .6666667f : .23333333f;
                        track.Play(e.meltdown?4:2,e.time,e.windup>0?marker/e.windup:1);break;
                    case "eCast":track.Play(3,e.time);break;
                }
            }
            a.pose=track.Sample(a.sheet,frame.time);
        }

        static void SampleShade(Actor a,Snapshot frame,float previous)
        {
            var track=a.companion??(a.companion=new SummonPose());
            foreach(var e in frame.events??Array.Empty<CombatEvent>())
                if(e.id>track.eventId && e.time>=previous && e.time<=frame.time && e.from==a.unit.id &&
                    e.type=="theresisQ" && e.phase=="cast"){track.eventId=e.id;track.castAt=e.time;}
            float t=frame.time-track.castAt;
            if(t>=0 && t<.8f)
            {
                // Q contact at 0.45s spans the end of Begin and the first part of End.
                float rate=t<.45f?3.233333f/.45f:2.266667f/.35f;
                float native=t<.45f?t*rate:3.233333f+(t-.45f)*rate;
                int row=native<a.sheet.sourceDurations[2]?2:3;
                if(row==3)native-=a.sheet.sourceDurations[2];
                float d=a.sheet.sourceDurations[row];
                a.pose=new OperatorMotion.Pose(row,native/d,rate/d);
            }
            else
            {
                float age=frame.time-(a.unit.theresisClone?.spawnAt??-100);
                a.pose=age>=0 && age<1?new OperatorMotion.Pose(1,age,1):track.Sample(a.sheet,frame.time);
            }
        }

        bool FinishPetDeath(Actor a,Snapshot frame,float previous)
        {
            if(float.IsNegativeInfinity(a.troopDeathAt))
            {
                foreach(var e in frame.events??Array.Empty<CombatEvent>())
                {
                    if(e.type!="kaltsit201" || e.action!="petDeath" || e.from!=a.unit.id ||
                        e.time<previous || e.time>frame.time)continue;
                    a.troopDeathAt=e.time;
                    a.blendDuration=0;
                    a.companion.Play(5,e.time);
                    break;
                }
            }
            float age=frame.time-a.troopDeathAt;
            if(age<0 || age>=a.sheet.sourceDurations[5] || !CorpseVisible(a.unit,frame.vision))return false;
            a.pose=a.companion.Sample(a.sheet,frame.time);
            DrawPose(a,0);return true;
        }

        // These entries are already filtered by server vision. Do not add them to actors,
        // which would make a cosmetic projection targetable or reveal a hidden mimic.
        readonly Dictionary<string,Actor> companions=new Dictionary<string,Actor>();
        readonly HashSet<string> companionIds=new HashSet<string>();
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
        // maglaser209 Attack, 24 cells of 160px. Last opaque pixel at the centre
        // nozzle in each frame, measured offline at alpha > 128. No CPU texture reads.
        static readonly byte[] laserEdge51={75,72,68,64,71,82,80,77,78,78,77,78,78,78,77,78,82,85,84,82,80,78,77,76};
        float? LaserHeight51(CombatEvent e,float age)
        {
            // The operator beam has no companion. Never infer a hidden drone from an event.
            if(string.IsNullOrEmpty(e.actor) || !companions.TryGetValue(e.actor,out var a) ||
               a.art!="Units/maglaser209" || a.companion.eventId!=e.id || a.pose.row!=2 ||
               !a.image || !a.image.enabled || !a.image.sprite || !a.root.activeInHierarchy ||
               a.sheet.columns!=laserEdge51.Length || a.sheet.rows[2]!=2 ||
               a.sheet.clips==null || current?.displayTokens254==null)return null;
            foreach(var token in current.displayTokens254)
            {
                if(token==null || token.id!=e.actor || token.owner!=e.from || token.kind!="drone" ||
                   token.mode!="laser" || token.returning ||
                   Mathf.Abs(token.x-e.x)>.15f || Mathf.Abs(token.z-e.z)>.15f)continue;
                float elapsed=Mathf.Max(0,age-(current.time-e.time));
                float phase=a.pose.At(elapsed);
                if(phase>=1)return null;
                int index=Mathf.FloorToInt(phase*a.sheet.columns);
                var clip=a.sheet.clips[2];
                float height=((159.5f-laserEdge51[index])/160f-clip.pivotY)*clip.scale*a.baseScale.y;
                // Sprites are camera-facing. Move only in world Y, keeping the event XZ.
                var up=camera.transform.up;
                if(up.y<=.1f)return null;
                return a.root.transform.position.y+height*Vector3.Dot(a.root.transform.up,up)/up.y;
            }
            return null;
        }
#endif
        void SyncCompanions(Snapshot frame,float previous,float span)
        {
            if(frame.displayTokens254==null || frame.displayTokens254.Length==0)
            {
                if(companions.Count>0)ClearCompanions();
                return;
            }
            companionIds.Clear();
            foreach(var v in frame.displayTokens254)
            {
                if(v==null || string.IsNullOrEmpty(v.id))continue;
                bool deployable=v.kind=="instinct24" || v.kind=="wbox1514";
                if(!deployable && v.kind!="sandbeast" && v.kind!="mimic" && v.kind!="drone" && v.kind!="silenceDrone1512")continue;
                string kind=v.kind=="mimic"?"trioMimic":v.kind=="sandbeast"?"trioSandbeast":v.kind;
                if(companions.TryGetValue(v.id,out var a) &&
                    (a.unit.kind!=kind || a.unit.camp!=v.camp || kind=="drone" && a.unit.role!=v.mode))
                {
                    RemoveActor(a);companions.Remove(v.id);a=null;
                }
                if(a==null)
                {
                    var u=new Unit{id=v.id,team=v.team,kind=kind,role=v.mode,camp=v.camp,x=v.x,z=v.z,alive=true};
                    var art=UnitArt(u);
                    if(art==null || Load(art)==null)continue;
                    a=Spawn(u,v.team);
                    a.unit=u;a.companion=new SummonPose{next=new Unit{id=u.id,team=u.team,kind=kind,role=v.mode,camp=v.camp,alive=true}};
                    if(kind=="trioMimic")a.baseScale*=.82f;
                    if(deployable)a.companion.Play(1,v.start);
                    companions.Add(v.id,a);
                }
                companionIds.Add(v.id);
                // Keep the prior position for the normal movement interpolator.
                var next=a.companion.next;
                next.x=v.x;next.z=v.z;next.speed=v.returning?27:10;
                PlaceActor(a,next,span,false);
                a.companion.next=a.unit;a.unit=next;
                a.root.transform.rotation=viewAngle;
                a.image.sortingOrder=5000-Mathf.RoundToInt(v.z*10);
                var track=a.companion;
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                if(kind=="drone")track.tokenLeft46=v.face<0;
                else
#endif
                a.image.flipX=v.face<0;
                if(kind=="trioSandbeast" || kind=="drone")foreach(var e in frame.events??Array.Empty<CombatEvent>())
                {
                    if(e.type!="trio209" || e.id<=track.eventId || e.time<previous || e.time>frame.time)continue;
                    if(e.action=="rayDeploy" || e.action=="magDeploy")
                    {
                        if(e.from!=v.owner || Mathf.Abs(e.tx-v.x)>.2f || Mathf.Abs(e.tz-v.z)>.2f)continue;
                        track.Play(1,e.time);
                    }
                    else if((e.action=="magLaser" || e.action=="magBomb") && e.actor==v.id && a.sheet.names[2]=="Attack")
                    {
                        // These events describe contact, not the beginning of the wind-up.
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                        // The contact carries its own direction. A token often keeps its idle face.
                        track.attackDx46=e.tx-e.x;
#endif
                        track.Play(2,e.time-a.sheet.attackPoint*a.sheet.sourceDurations[2]);
                    }
                    else continue;
                    track.eventId=e.id;
                }
                a.pose=track.Sample(a.sheet,frame.time);
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                if(kind=="drone")a.image.flipX=track.Left46(a.pose,0);
#endif
                DrawPose(a,0);
            }
            removed.Clear();
            foreach(var p in companions)if(!companionIds.Contains(p.Key))removed.Add(p.Key);
            foreach(var id in removed){RemoveActor(companions[id]);companions.Remove(id);}
        }

        void AnimateCompanions(float elapsed,float poseElapsed)
        {
            foreach(var a in companions.Values)
            {
                if(a.blendDuration>0)BlendActor(a,elapsed+firstFrame);
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                if(a.unit.kind=="drone")
                {
                    bool left=a.companion.Left46(a.pose,poseElapsed);
                    if(a.image.flipX!=left)a.image.flipX=left;
                }
#endif
                DrawPose(a,poseElapsed);
            }
        }

        void ClearCompanions()
        {
            foreach(var a in companions.Values)RemoveActor(a);
            companions.Clear();companionIds.Clear();
        }
    }
}
