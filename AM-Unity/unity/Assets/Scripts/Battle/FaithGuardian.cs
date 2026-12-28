#if UNITY_STANDALONE_WIN
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        GuardianGeometry guardianGeometry;
        GuardianGeometry.Decoded preparedGuardian;
        internal void StageGuardian(GuardianGeometry.Decoded data)=>preparedGuardian=data;
        Material guardianMaterial;
        readonly List<Watchman> watchmen=new List<Watchman>();
        readonly MaterialPropertyBlock joints=new MaterialPropertyBlock();
        static readonly int ArmPose=Shader.PropertyToID("_Joint");
        static readonly int GunFire=Shader.PropertyToID("_Fire");

        sealed class Watchman
        {
            public MeshRenderer armour;
            public Transform mount;
            public float idle,heading,shotAt=float.NegativeInfinity;
            public string victim;
            public int lastId,hand;
            public bool moving;
            public float reach;
        }

        Watchman AddWatchman(Transform parent,bool blue)
        {
            if(!guardianMaterial)
            {
                var shader=Resources.Load<Shader>("FaithGuardian");
                if(!shader || !shader.isSupported)return null;
                var data=preparedGuardian;
                preparedGuardian=null;
                if(data==null)
                {
                    var asset=Resources.Load<TextAsset>("Guardian");
                    if(!asset)return null;
                    data=new GuardianGeometry.Decoded(asset.bytes);
                }
                guardianGeometry=new GuardianGeometry(data);
                guardianMaterial=new Material(shader){name="Faith / all equipment"};
                guardianMaterial.SetTexture("_Vision",fog);
                guardianMaterial.SetVector("_Extent",new Vector4(halfX,halfZ,0,0));
                guardianMaterial.SetVector("_Left",guardianGeometry.barrels[0]);
                guardianMaterial.SetVector("_Right",guardianGeometry.barrels[1]);
                skills.TowerLaunch=TowerLaunchPoint;
            }
            var body=new GameObject("Guardian / Faith");
            body.transform.SetParent(parent,false);
            body.transform.localPosition=Vector3.up*1.48f;
            body.transform.localScale=new Vector3(1.21f,1.36f,1.15f);
            body.AddComponent<MeshFilter>().sharedMesh=guardianGeometry.mesh;
            var renderer=body.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.sharedMaterial=guardianMaterial;
            joints.Clear();
            joints.SetFloat("_Blue",blue?1:0);
            renderer.SetPropertyBlock(joints);
            var w=new Watchman{mount=body.transform,armour=renderer,idle=blue?-28:28};
            watchmen.Add(w);
            Rest(w,true);
            return w;
        }

        void Rest(Watchman w,bool reset)
        {
            if(reset){w.lastId=0;w.hand=0;}
            w.heading=w.idle;w.victim=null;w.shotAt=float.NegativeInfinity;
            w.moving=false;
            Pose(w,2);
        }

        // Only read visible authoritative attack events. Repeated event tails
        // are common on LAN. A hit or damage callback is not a second launch.
        void SyncWatchmen(Snapshot view,int skip)
        {
            if(guardianGeometry==null)return;
            if(view.events!=null)
            for(int i=skip;i<view.events.Length;i++)
            {
                var e=view.events[i];
                if(e.type!="attack" || e.from==null || view.time-e.time>1.6f ||
                   !actors.TryGetValue(e.from,out var a) || a.unit.kind!="tower" || !a.unit.alive ||
                   !spireSites.TryGetValue(a.root,out var site) || site.guard==null)continue;
                var w=site.guard;
                if(e.id<=w.lastId)continue;
                var d=new Vector2(e.x-a.unit.x,e.z-a.unit.z);
                if(e.to!=null && actors.TryGetValue(e.to,out var dest) && dest.unit.alive)
                    d=new Vector2(dest.unit.x-a.unit.x,dest.unit.z-a.unit.z);
                if(d.sqrMagnitude<.0001f)continue;
                w.hand=w.lastId==0?0:1-w.hand;
                w.lastId=e.id;w.shotAt=e.time;w.victim=e.to;
                w.reach=d.magnitude;
                w.heading=Mathf.Atan2(-d.x,-d.y)*Mathf.Rad2Deg;
                w.moving=true;
            }
            foreach(var w in watchmen)
            {
                if(!w.moving)continue;
                if(!w.mount.gameObject.activeInHierarchy || view.time-w.shotAt>=1.67f){Rest(w,false);continue;}
                if(w.victim!=null && view.time-w.shotAt>.18f && actors.TryGetValue(w.victim,out var target) && target.unit.alive)
                {
                    var p=w.mount.position;
                    w.heading=Mathf.Atan2(p.x-target.unit.x,p.z-target.unit.z)*Mathf.Rad2Deg;
                }
                Pose(w,Mathf.Max(0,view.time-w.shotAt));
            }
        }
        void AnimateWatchmen(float now)
        {
            foreach(var w in watchmen)
                if(w.moving)Pose(w,Mathf.Max(0,now-w.shotAt));
        }
        void Pose(Watchman w,float age)
        {
            float hold=1-Mathf.SmoothStep(0,1,(age-1.21f)/.45f);
            w.mount.localRotation=Quaternion.Euler(0,Mathf.LerpAngle(w.idle,w.heading,hold),0);
            float pitch=(14+58*hold)*Mathf.Deg2Rad;
            float spin=Mathf.Clamp01(age/.62f);
            float turn=(1-(1-spin)*(1-spin))*Mathf.PI*5;
            float flash=Mathf.Clamp01(1-age/.15f);
            float kick=.24f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.21f));
            w.armour.GetPropertyBlock(joints);
            joints.SetVector(ArmPose,new Vector4(Mathf.Cos(pitch),Mathf.Sin(pitch),Mathf.Cos(turn),Mathf.Sin(turn)));
            joints.SetVector(GunFire,w.hand==0?new Vector4(flash,0,kick,0):new Vector4(0,flash,0,kick));
            w.armour.SetPropertyBlock(joints);
        }

        // Project the visible sample from the firing hand into the unmodified
        // trajectory. Never spawn, extend or retarget a projectile here.
        (Vector3 point,Vector3 muzzle)? TowerLaunchPoint(string owner,Vector3 point)
        {
            if(owner==null || !actors.TryGetValue(owner,out var actor) || actor.unit.kind!="tower" ||
                !actor.unit.alive || !spireSites.TryGetValue(actor.root,out var site) || site.guard==null)return null;
            var w=site.guard;
            if(!w.moving || current.time-w.shotAt>.55f)return null;
            var feet=actor.root.transform.position;
            float d=new Vector2(point.x-feet.x,point.z-feet.z).magnitude;
            float reach=Mathf.Max(1,w.reach);
            var pivot=new Vector3(0,5.48f,-.09f);
            var tip=pivot+Quaternion.Euler(72,0,0)*(guardianGeometry.barrels[w.hand]-pivot);
            var muzzle=w.mount.TransformPoint(tip);
            var origin=new Vector3(feet.x,feet.y+1.68f,feet.z);
            return (point+(muzzle-origin)*Mathf.Clamp01(1-d/reach),muzzle);
        }
        void ReleaseWatchmen()
        {
            if(guardianMaterial)DestroyOwned(guardianMaterial);
            if(guardianGeometry!=null)DestroyOwned(guardianGeometry.mesh);
            preparedGuardian=null;guardianGeometry=null;watchmen.Clear();
        }
    }
}
#endif
