using System;
using System.Collections.Generic;
using AshCrossroads.RedCourt;
using UnityEngine;

namespace AshLan
{
    public partial class CombatEvent { public string audio250,hexProjectile206; }
    public partial class Unit { public string ownerId; }

    public sealed partial class Battlefield
    {
        sealed class RedPose
        {
            public DukeActor model;
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            public string rig;
#endif
            public MeshRenderer renderer;
            public float height,visualHeight,birth,started;
            public string action;
            public bool stunned;
            public float stunStart;
            public int interruptedAttack=-1;
            public int last;
            public bool travelling;
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            public MeshRenderer ink;
            public Material originalInk;
            public float fireAt;
            public bool columnActive;
#endif
            public void Reset(){action=null;last=0;birth=float.NaN;interruptedAttack=-1;stunned=travelling=false;}
            public void Dispose(){model.Dispose();}
        }

        static string RedRig(Unit u) => u.kind=="hero" && u.hero=="duke234"?"lord":
            u.kind=="amber234"?"amber":u.kind=="spawn234"?"spawn":null;

        Actor SpawnRed(Unit u,string art,string rig)
        {
            var a=new Actor {art=art,root=new GameObject(u.id),baseScale=Vector3.one};
            a.root.transform.SetParent(scene.transform,false);
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            // Create the shared material with the roster, never on a first cast.
            redDetails??=new RedDetails(this);
#endif
            var pose=a.red=new RedPose {height=rig=="lord"?5.75f:rig=="spawn"?3.1f:2.7f};
            // Match the sprite body band without moving attack anchors or resizing summons.
            pose.visualHeight=pose.height;
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            if(rig=="lord")pose.visualHeight=LordVisualHeight;
#endif
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            pose.rig=rig;
            if(redReserve.TryGetValue(rig,out var cached))
            {
                redReserve.Remove(rig);
                cached.root.SetParent(a.root.transform,false);
                cached.root.gameObject.SetActive(true);
                pose.model=cached;
            }
            else
#endif
            pose.model=new DukeActor(a.root.transform,rig,pose.visualHeight);
            pose.renderer=pose.model.root.GetComponent<MeshRenderer>();
            pose.Reset();
            return a;
        }

#if UNITY_STANDALONE_WIN || UNITY_ANDROID
        // DukeActor releases its decoded rig and atlas with the last instance.
        // Keep at most one anonymous, invisible model per rig on this battlefield.
        // Actor, RedPose, movement, team, ownership and commands are never pooled.
        readonly Dictionary<string,DukeActor> redReserve=new Dictionary<string,DukeActor>(3);
        void ParkRedModel(RedPose pose)
        {
            if(redReserve.ContainsKey(pose.rig)){pose.Dispose();return;}
            var model=pose.model;
            model.root.gameObject.SetActive(false);
            model.root.SetParent(scene.transform,false);
            model.Show(Vector3.zero,Quaternion.identity,"idle",0,false,0);
            pose.renderer.sortingOrder=0;
            redReserve.Add(pose.rig,model);
            pose.model=null;
        }
        void DisposeRedReserve()
        {
            foreach(var item in redReserve.Values)item.Dispose();
            redReserve.Clear();
            if(spareCourt!=null){spareCourt.Dispose();spareCourt=null;}
        }

        // This spare contains no world state. In particular, release the owner
        // resolver and undo a temporary R material before lending the layers again.
        CourtPresenter spareCourt;
        MeshRenderer spareInk;
        Material spareBase;
        readonly Dictionary<CourtPresenter, (MeshRenderer ink,Material original)> strokeLayers=
            new Dictionary<CourtPresenter,(MeshRenderer,Material)>();
        CourtPresenter NewCourt()
        {
            int first=scene.transform.childCount;
            var fx=new CourtPresenter(scene.transform);
            for(int i=first;i<scene.transform.childCount;i++)
            {
                var layer=scene.transform.GetChild(i);
                if(layer.name!="Crimson" || !layer.TryGetComponent<MeshRenderer>(out var ink))continue;
                var mat=ink.sharedMaterial;
                if(mat && mat.shader.name=="AshCrossroads/RedCourt/Filament" && mat.renderQueue==3005)
                    strokeLayers.Add(fx,(ink,mat));
                break;
            }
            return fx;
        }
        void RecycleCourt(CourtPresenter fx)
        {
            strokeLayers.TryGetValue(fx,out var layer);
            strokeLayers.Remove(fx);
            if(layer.ink)layer.ink.sharedMaterial=layer.original;
            if(spareCourt!=null){fx.Dispose();return;}
            fx.ResolveVisible=null;
            fx.Reset();
            spareCourt=fx;spareInk=layer.ink;spareBase=layer.original;
        }
        const float LordVisualHeight=6.5f;
        bool mistPrepared;
        internal void PrepareTrialLord()
        {
            if(current!=null || mistPrepared || !camera || redReserve.ContainsKey("lord"))return;
            // The public roster confirms this art key, not a visible actor.
            // Move atlas decoding and the first pose upload into deployment.
            // Reuse the existing one-rig reserve and normal teardown path.
            var model=new DukeActor(scene.transform,"lord",LordVisualHeight);
            model.root.gameObject.SetActive(false);
            redReserve.Add("lord",model);
        }
        void PrepareMist()
        {
            if(mistPrepared || !camera)return;
            PrepareTrialLord();
            mistPrepared=true;
            // Prime geometry on an isolated renderer for a confirmed lineup.
            // No IDs, combat log, orders, audio, actors or frames escape this call.
            var fx=NewCourt();
            try
            {
                var space=new CourtSpace(Vector3.zero,Vector3.right,Vector3.forward,Vector3.up);
                fx.Push(new CourtEvent{id=1,time=0,type="duke234",action="q",radius=6,duration=3,from="warm"},space);
                fx.Sample(camera,.34);
            }
            finally { RecycleCourt(fx); }
        }
        CourtPresenter RentCourt(RedPose pose)
        {
            var fx=spareCourt;
            if(fx==null)fx=NewCourt();
            else
            {
                if(spareInk)strokeLayers.Add(fx,(spareInk,spareBase));
                spareCourt=null;spareInk=null;spareBase=null;
            }
            strokeLayers.TryGetValue(fx,out var layer);
            pose.ink=layer.ink;pose.originalInk=layer.original;
            pose.columnActive=false;pose.fireAt=float.NegativeInfinity;
            fx.ResolveVisible=VisibleRedFoot;
            return fx;
        }
#endif

        // Isolate each caster, including pending E waves, across visibility boundaries.
        readonly Dictionary<string,CourtPresenter> courts=new Dictionary<string,CourtPresenter>();
        readonly List<Actor> redActors=new List<Actor>();
        readonly List<string> lostCourts=new List<string>();
        float redClock=float.NegativeInfinity;
        void ResetRed()
        {
            foreach(var fx in courts.Values)fx.Dispose();
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            strokeLayers.Clear();
#endif
            courts.Clear();
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            redDetails?.Dispose();
            redDetails=null;
#endif
            redActors.Clear();
            redClock=float.NegativeInfinity;
        }

        bool VisibleRedFoot(string id,out Vector3 foot)
        {
            foot=default;
            if(string.IsNullOrEmpty(id) || !seen.Contains(id) || !actors.TryGetValue(id,out var a)
                || !a.unit.alive || !a.root.activeSelf)return false;
            foot=a.root.transform.position;
            return true;
        }

        // Ground rings span several relief triangles. Sample their footprint once
        // at cast time, without lifting projectiles, the caster or the hit zones.
        float RedSurface(CombatEvent e)
        {
            if(e.action!="q" && e.action!="e")return Height(e.tx,e.tz);
            float x=e.action=="e"?e.x:e.tx, z=e.action=="e"?e.z:e.tz;
            float floor=Height(x,z),top=floor;
            if(relief!=null)for(int n=0;n<16;n++)
            {
                float t=n*(Mathf.PI/8);
                top=Mathf.Max(top,Height(x+Mathf.Cos(t)*e.radius,z+Mathf.Sin(t)*e.radius));
            }
            return Mathf.Min(top,floor+.55f)+.04f;
        }

        void SyncRed(Snapshot frame,float previous)
        {
            lostCourts.Clear();
            foreach(var pair in courts)
                if(!VisibleRedFoot(pair.Key,out _))lostCourts.Add(pair.Key);
            foreach(var id in lostCourts)
            {
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                RecycleCourt(courts[id]);
#else
                courts[id].Dispose();
#endif
                courts.Remove(id);
            }
            redActors.Clear();
            foreach(var a in actors.Values)
            {
                if(a.red==null)continue;
                if(!a.unit.alive){a.red.Reset();continue;}
                if(float.IsNaN(a.red.birth))a.red.birth=frame.time;
                redActors.Add(a);
                if(a.unit.kind=="hero" && !courts.ContainsKey(a.unit.id))
                {
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                    courts.Add(a.unit.id,RentCourt(a.red));
#else
                    courts.Add(a.unit.id,new CourtPresenter(scene.transform){ResolveVisible=VisibleRedFoot});
#endif
                }
            }
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            bool haveWave=false;
            if(courts.Count!=0 || redDetails!=null)
#else
            if(courts.Count!=0)
#endif
            foreach(var e in frame.events??Array.Empty<CombatEvent>())
            {
                if(e==null || (e.type!="duke234" && (e.type!="attack" || string.IsNullOrEmpty(e.hexProjectile206))))continue;
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                // The snapshot independently filters amber breaks by visibility
                // at death. Its source is gone, so this precedes live-unit checks.
                if(e.type=="duke234" && e.action=="amberBreak")
                {
                    if(e.time<=frame.time+.001f && e.time>=previous-.001f)AddRedDetail(e);
                    continue;
                }
#endif
                if(e.time>frame.time+.001f || e.time<previous-.001f || !VisibleRedFoot(e.from,out _))continue;
                if(!string.IsNullOrEmpty(e.to) && !seen.Contains(e.to) && e.action!="take")continue;
                var source=actors[e.from];
                string id=source.unit.kind=="spawn234"?source.unit.ownerId:e.from;
                if(string.IsNullOrEmpty(id) || !courts.TryGetValue(id,out var fx))continue;
                var space=new CourtSpace(Vector3.up*RedSurface(e),Vector3.right,Vector3.forward,Vector3.up);
                fx.Push(new CourtEvent{id=e.id,type=e.type,action=e.action,time=e.time,from=e.from,to=e.to,
                    x=e.x,z=e.z,tx=e.tx,tz=e.tz,duration=e.duration,radius=e.radius,audio250=e.audio250,
                    attackDuration153=e.attackDuration153,hexProjectile206=e.hexProjectile206},space);
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                if(e.type=="duke234")
                {
                    AddRedDetail(e);
                    if(e.action=="e" || e.action=="spawn")haveWave=true;
                }
#endif
                var p=source.red;
                if(p!=null && e.id>p.last && e.type=="duke234" &&
                    (e.action=="attack" || e.action=="q" || e.action=="e" || e.action=="r"))
                {
                    p.last=e.id;p.started=e.time;p.action=e.action;
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                    if(e.action=="r")p.fireAt=e.time+e.duration;
#endif
                }
            }
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            // E emits spawn records before its wave, while R emits separate
            // births for each unit hit. Only E has its own pooled birth art.
            if(haveWave && redDetails!=null)
                foreach(var e in frame.events??Array.Empty<CombatEvent>())
                    if(e!=null && e.type=="duke234" && e.action=="e" && !string.IsNullOrEmpty(e.from)
                        && courts.TryGetValue(e.from,out var owner))
                        redDetails.MarkWave(e,owner.E);
#endif
            DrawRed(frame.time);
        }

        void DrawRed(float now)
        {
            redClock=Mathf.Max(redClock,now);
            foreach(var fx in courts.Values)fx.Sample(camera,redClock);
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            redDetails?.Sample(redClock);
#endif
            foreach(var a in redActors)
            {
                var u=a.unit;var p=a.red;
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                // CourtLance draws its seven strips for .51 s after windup.
                // Keep the attack, warning, fog, wave and glow materials intact.
                bool firing=redClock>=p.fireAt && redClock<p.fireAt+.51f;
                if(firing!=p.columnActive && p.ink && redDetails!=null && redDetails.columnInk)
                {
                    p.ink.sharedMaterial=firing?redDetails.columnInk:p.originalInk;
                    p.columnActive=firing;
                }
#endif
                float age=now-p.birth;
                bool hero=u.kind=="hero";
                bool predicted=hero && a==followedActor && guestMotion?.Active==true && guestMotion.Direction.sqrMagnitude>.000001f;
                bool move=u.anim=="move" || a.blendDuration>0 || p.travelling || predicted;
                string clip=move?"move":"idle";
                float progress=Mathf.Repeat(age*(move?1.25f:.63f),1);
                var attack=u.attack188;
                if(hero && attack?.phase=="recovery" && (p.travelling || predicted ||
                    (u.anim=="move" && current.time>attack.launchAt+.001f)))p.interruptedAttack=attack.id;
                var angle=camera.transform.rotation;
                bool controlled=u.kind=="hero" && StunFeedback.Active(u);
                if(controlled)
                {
                    if(!p.stunned || now<p.stunStart)p.stunStart=now;
                    p.action=null;
                    if(attack!=null && attack.id>0)p.interruptedAttack=attack.id;
                    clip="idle";
                    progress=Mathf.Repeat((now-p.stunStart)*.31f,1);
                    angle*=StunFeedback.Sway(now-p.stunStart,u.stun-Mathf.Max(0,now-current.time),u.face<0);
                }
                else if(u.kind=="amber234" && age<.5f){clip="start";progress=age*2;}
                else if(p.action!=null && p.action!="attack" && now-p.started<.85f)
                {clip=p.action;progress=(now-p.started)/.85f;}
                else if(attack!=null && attack.id!=p.interruptedAttack && attack.endAt>attack.startedAt &&
                    now>=attack.startedAt && now<attack.endAt && attack.phase!="cancelled")
                {
                    clip="attack";
                    // The lord extends his hand about a quarter into this clip.
                    // Match that gesture to release instead of the whole cooldown.
                    if(hero && attack.launchAt>attack.startedAt && attack.launchAt<attack.endAt)
                        progress=attack.phase=="windup" || now<attack.launchAt
                            ? .26f*Mathf.InverseLerp(attack.startedAt,attack.launchAt,now)
                            : Mathf.Lerp(.26f,1,Mathf.InverseLerp(attack.launchAt,attack.endAt,now));
                    else progress=(now-attack.startedAt)/(attack.endAt-attack.startedAt);
                }
                else if(u.anim=="attack" && u.kind=="spawn234")
                {clip="attack";progress=Mathf.Repeat(age*2,1);}
                else if(p.action=="attack" && now-p.started<.35f && (attack==null || attack.id==0))
                {clip="attack";progress=(now-p.started)/.35f;}
                int order=BodyOrder(u);
                if(a.sortOrder!=order)p.renderer.sortingOrder=a.sortOrder=order;
                p.stunned=controlled;
                p.model.Show(a.root.transform.position,angle,clip,progress,u.face<0);
            }
        }
    }
}
