#if UNITY_STANDALONE_WIN || UNITY_ANDROID
using System;
using System.Collections.Generic;
using UnityEngine;
using Cue=AshLan.SkillEventRouter.Cue;

namespace AshLan
{
    // 2.5.4 eventFx and shot. Slots identify the skill, not the art.
    internal static class TrioEvent32
    {
        internal static bool Supported(string hero)=>hero=="lee" || hero=="ray" || hero=="magallan";
        internal static bool Owns(Cue c)=>Supported(c.hero) &&
            (c.evt?.type=="trio209" || c.hit && c.evt?.type=="hit" && c.evt.audioSlot<0);
        internal static bool Attached(CombatEvent e)=>e.mode=="attach" || e.mode==null && !string.IsNullOrEmpty(e.to);
        internal static int Slot(CombatEvent e)
        {
            switch(e.action)
            {
                case "leeCharm":case "leeBurst":case "magRecall":case "magMode":case "rayDeploy":case "rayRoll":case "rayRecall":return 0;
                case "leeBlink":case "magDeploy":case "magFrost":case "magLaser":case "magBomb":
                case "rayMimic":case "rayBite":return 1;
                case "leeChannel":case "leeField":case "leeWave":case "magUltimate":
                case "rayAim":case "rayFire":case "rayHit":return 2;
                default:return -1;
            }
        }
        internal static float Life(Cue c)
        {
            if(c.hit)return .21f;
            var e=c.evt;
            switch(e.action)
            {
                case "leeCharm":return Attached(e)?.3f:Mathf.Clamp(Vector2.Distance(c.origin,c.target)/36,.1f,1.1f);
                case "leeBurst":return .4f;
                case "leeBlink":return e.mode=="leave"?.28f:.35f;
                case "leeChannel":return e.mode=="cancel"?0:.6f;
                case "leeField":return .9f;
                case "leeWave":return .2f;
                case "rayFire":return Mathf.Clamp(Vector2.Distance(c.origin,c.target)/48,.09f,1.1f);
                case "rayHit":return .34f;
                case "rayAim":return .6f;
                case "rayBite":return .28f;
                case "rayRoll":return .35f;
                case "magFrost":return .65f;
                case "magLaser":return .23f;
                case "magBomb":return .38f;
                case "magRecall":case "rayRecall":return .33f;
                default:return .48f;
            }
        }
    }

    internal sealed partial class SkillPresentation
    {
        readonly Dictionary<string,SkillLibrary.Clip> trioArt32=new Dictionary<string,SkillLibrary.Clip>(11);
        // Only contacts actually submitted to the texture pool in this presentation pass.
        // Several Lee hits at the same instant intentionally share one visible contact.
        readonly List<Cue> contacts46=new List<Cue>(4);
        internal bool HasContact46(string hero,string source,string victim,int slot,float time)
        {
            foreach(var c in contacts46)
                if(c.hero==hero && c.from==source && c.to==victim && c.slot==slot &&
                   Mathf.Abs(c.time-time)<.0001f)return true;
            return false;
        }

        void PrepareTrio32(string hero)
        {
            void Add(string key)
            {
                if(trioArt32.ContainsKey(key))return;
                var c=new SkillLibrary.Clip{name="Trio32/"+key};
                trioArt32.Add(key,c);
                library.QueuePresentationClip(c);
            }
            switch(hero)
            {
                case "lee":Add("leeTalisman");Add("leeHit");Add("leeCircle");break;
                case "ray":Add("rayHit");Add("raySniper");Add("raySniperHit");break;
                case "magallan":Add("magallanHit");Add("magallanFrost");Add("magallanLaser");
                    Add("magallanSplash");Add("magallanProjectile");break;
            }
        }

        bool PairedTrio32(Cue c)
        {
            // Keep the generic impact when the dedicated contact is absent.
            foreach(var e in snapshot.events)
                if(e!=null && e.type=="trio209" && e.from==c.from && e.to==c.to && e.hero==c.hero &&
                    Mathf.Abs(e.time-c.time)<.0001f && (e.action=="rayHit" || e.action=="leeBurst" ||
                    e.action=="rayBite" || e.action=="magBomb" || e.action=="magLaser"))return true;
            return false;
        }

        bool ConsumeTrio32(Cue c)
        {
            PrepareTrio32(c.hero);
            var e=c.evt;
            if(c.hit)return false;
            bool attach=e.action=="leeCharm" && TrioEvent32.Attached(e);
            bool retire=e.action=="rayHit" || e.action=="rayFire";
            if(!attach && !retire && e.action!="leeBurst")return false;
            // Resolve each attachment to one moving card. Coalesce flashes
            // at a single recipient without losing the other directions.
            int nearest=-1;
            float best=float.PositiveInfinity;
            bool duplicate=false;
            for(int i=bursts.Count-1;i>=0;i--)
            {
                var prev=bursts[i].cue;
                if(prev.from!=c.from || prev.hero!=c.hero || prev.evt?.type!="trio209" || prev.time>c.time)continue;
                var action=prev.evt.action;
                if(retire && action=="rayFire"){bursts.RemoveAt(i);continue;}
                if(attach && action=="leeCharm" && !TrioEvent32.Attached(prev.evt))
                {
                    var v=c.origin-prev.origin;
                    float offset=(v-prev.direction*v.magnitude).sqrMagnitude;
                    if(offset<best){best=offset;nearest=i;}
                }
                else if(!retire && prev.time==c.time && action==e.action && prev.to==c.to &&
                        (prev.target-c.target).sqrMagnitude<.0001f)duplicate=true;
            }
            if(nearest>=0)bursts.RemoveAt(nearest);
            return duplicate;
        }

        internal Func<CombatEvent,float,float?> laserHeight51;
        void DrawTrio32(Cue c,float age,float life)
        {
            var e=c.evt;
            var a=c.origin;
            var b=c.target;
            float t=Mathf.Clamp01(age/life);
            Color ink=c.hero=="lee"?new Color32(237,174,77,255):c.hero=="ray"?new Color32(242,189,100,255):new Color32(121,230,236,255);
            var facing=camera.transform.rotation;
            var rgba=new Vector4(21,0,0,0);
            void Ring(Vector2 loc,float radius,float duration,float width=.12f)
            {
                if(age>=duration)return;
                float u=age/duration;
                var ground=Ground(loc);
                if(!OnScreen(ground,radius))return;
                var color=ink;
                color.a=.72f*(1-u);
                pool.Draw(ground,Horizontal,radius*2*(.68f+.32f*u),new Vector4(1,width/radius,0,0),color);
            }
            void Beam(float thickness,Color color,float duration,float lift,float? y=null)
            {
                if(age>=duration)return;
                var axis=b-a;
                if(axis.sqrMagnitude<.001f)return;
                var mid=Ground((a+b)*.5f)+Vector3.up*lift;
                if(y.HasValue)mid.y=y.Value;
                if(!OnScreen(mid,axis.magnitude*.5f))return;
                color.a=.85f*(1-age/duration);
                var rot=Quaternion.AngleAxis(-Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg,Vector3.up)*Horizontal;
                pool.Draw(mid,rot,new Vector2(axis.magnitude,thickness),new Vector4(2,0,0,0),color);
            }
            void Layer(string key,Vector2 at,float scale,bool floor=false,float? y=null)
            {
                Vector3 pos=Ground(at)+Vector3.up*(floor?0:2.28f);
                if(y.HasValue)pos.y=y.Value;
                if(!OnScreen(pos,scale*.6f))return;
                var texture=SkillLibrary.Resolve(trioArt32[key]);
                var color=texture?Color.white:ink;
                color.a=(1-t*t)*.84f;
                if(texture)
                {
                    pool.Draw(pos,floor?Horizontal:facing,scale*(.85f+.28f*t),rgba,color,texture);
                    if(!c.hit && ((e.action=="rayHit" && key=="raySniperHit") ||
                                  (e.action=="leeBurst" && key=="leeHit")))contacts46.Add(c);
                }
                else pool.Draw(pos,floor?Horizontal:facing,scale,new Vector4(6,t,0,0),color);
            }
            void Shot(string key,float flight)
            {
                if(age>=flight)return;
                var pos=Ground(Vector2.Lerp(a,b,age/flight))+Vector3.up*2.28f;
                if(!OnScreen(pos,2))return;
                var texture=SkillLibrary.Resolve(trioArt32[key]);
                if(texture)pool.Draw(pos,Billboard(c.direction),new Vector2(2.1f,1.25f),rgba,Color.white,texture);
                else pool.Draw(pos,facing,1.05f,new Vector4(2,0,0,0),ink);
            }

            if(c.hit)
            {
                Layer(c.hero=="lee"?"leeHit":c.hero=="ray"?"rayHit":"magallanHit",b,2.8f);
                return;
            }
            switch(e.action)
            {
                case "leeCharm":
                    if(TrioEvent32.Attached(e))Layer("leeTalisman",b,1.15f);
                    else Shot("leeTalisman",life);
                    break;
                case "leeBurst":Layer("leeHit",b,3.6f);break; // Same source image as leeBurst.
                case "leeBlink":if(e.mode=="leave")Ring(a,1.05f,life);else Ring(b,3.5f,life);break;
                case "leeChannel":Ring(a,2.4f,life);break;
                case "leeField":Layer("leeCircle",b,16,true);break;
                case "leeWave":Beam(.16f,ink,life,2.28f);break;
                case "rayDeploy":case "rayMimic":case "magDeploy":Ring(b,1.6f,life);break;
                case "rayRecall":case "magRecall":Beam(.08f,ink,life,0);break;
                case "rayRoll":Ring(a,1.05f,.28f);Ring(b,1.2f,life);break;
                case "rayBite":Ring(b,1.15f,life);break;
                case "rayAim":Ring(b,1.45f,life,.1f);break;
                case "rayFire":Shot("raySniper",life);break;
                case "rayHit":Layer("raySniperHit",b,4);break;
                case "magFrost":
                    float radius=e.radius>0?e.radius:8;
                    Ring(a,radius,life,.16f);Layer("magallanFrost",a,radius*1.8f,true);break;
                case "magLaser":
                    var y51=laserHeight51?.Invoke(e,age);
                    Layer("magallanLaser",a,2.2f,y:y51);
                    Beam(.22f,ink,.23f,2.28f,y51);Beam(.08f,Color.white,.14f,2.28f,y51);break;
                case "magBomb":Shot("magallanProjectile",.18f);Layer("magallanSplash",b,3);break;
                case "magMode":case "magUltimate":Ring(a,3,life);break;
            }
        }
    }
}
#endif
