#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using UnityEngine;
using System.IO;
using System.Collections.Generic;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {

        // Re-sampled from the project's verified 2.5.4 MLYNAR32 effect graph.
        // Index -2 is the neutral premultiplied atlas branch (no blade retouch).
        // One live channel per visible caster, even when an elimination extends R.
        enum Phase124 { Cast, Hold, Loop, Attack, Hit, End }
        static readonly string[] files124={"cast","hold","loop","attack","hit","end"};
        static readonly int[] tile124={240,240,168,448,144,240};
        // Orthographic spans and centre offsets of the cropped optical frames.
        // Keep the original projected sizes. Avoid sampling the old empty margins.
        static readonly Vector3[] framing124={
            new Vector3(54f/11,4f/11,240f/11),new Vector3(54f/11,4f/11,240f/11),
            new Vector3(-.25f,1.1f,7),new Vector3(0,0,26),
            new Vector3(.25f,0,6.75f),new Vector3(54f/11,4f/11,240f/11)};
        readonly Texture2D[] dawn124=new Texture2D[6];
        bool ready124,attempt124;
        sealed class DawnState124
        {
            public float born,stop=-1;
            public Unit caster;
        }
        readonly Dictionary<string,DawnState124> dawnStates124=new Dictionary<string,DawnState124>(2);
        void PrepareDawn124()
        {
            if(attempt124)return;
            attempt124=true;
            try
            {
                for(int i=0;i<files124.Length;i++)
                {
                    string path=Path.Combine(Application.streamingAssetsPath,"Dawn124",files124[i]+".png");
                    var tex=dawn124[i]=new Texture2D(2,2,TextureFormat.RGBA32,false)
                        {name="Dawn | "+files124[i],filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                    if(!ImageConversion.LoadImage(tex,File.ReadAllBytes(path),true) ||
                       tex.width!=tile124[i]*6 || tex.height!=tile124[i]*4)
                        throw new InvalidDataException(path);
                }
                ready124=true;
            }
            catch(Exception e)
            {
                DisposeDawn124();
                Debug.LogWarning("Dawn124 load failed. Preserving built-in clips. "+e.Message);
            }
        }
        void DisposeDawn124()
        {
            for(int i=0;i<dawn124.Length;i++)
                if(dawn124[i]){Battlefield.DestroyOwned(dawn124[i]);dawn124[i]=null;}
            ready124=false;
        }
        void SyncDawn124(float now)
        {
            foreach(var state in dawnStates124.Values)state.caster=null;
            if(snapshot.solo102?.enabled==true)
            {
                foreach(var f in snapshot.solo102.fields??Array.Empty<Channel102>())
                {
                    if(f==null || !f.dawn || string.IsNullOrEmpty(f.owner) || f.end<=now || f.end>now+17.1f)continue;
                    var u=Visible(f.owner);
                    if(u?.hero!="mlynar" || u.team!=f.team || !u.alive || u.kind!="hero")continue;
                    PrepareDawn124();
                    if(!ready124)continue;
                    if(!dawnStates124.TryGetValue(u.id,out var state))
                        dawnStates124[u.id]=state=new DawnState124{born=now};
                    if(state.stop>=0){state.born=now;state.stop=-1;}
                    state.caster=u;hasInk124=true;
                }
            }
            foreach(var item in dawnStates124)
            {
                var state=item.Value;
                if(state.caster!=null)continue;
                var u=Visible(item.Key);
                if(u?.alive!=true || u.hero!="mlynar"){state.stop=0;continue;}
                if(state.stop<0)state.stop=now;
                if(state.stop>0 && now-state.stop<1){state.caster=u;hasInk124=true;}
            }
        }
        void Atlas124(Phase124 phase,Vector3 at,Quaternion facing,float time,float opacity,int order)
        {
            if(time<0 || time>=1 || opacity<=0)return;
            var tex=dawn124[(int)phase];
            var frame=framing124[(int)phase];
            var center=at+facing*new Vector3(frame.x,frame.y,0);
            pool.Draw(center,facing,Vector2.one*frame.z,new Vector4(-2,Mathf.Min(23,(int)(24*time)),6,4),
                new Color(1,1,1,opacity),tex,fixedOrder:order);
        }
        void DrawDawnState124(float now)
        {
            if(!ready124)return;
            foreach(var state in dawnStates124.Values)
            {
                var u=state.caster;
                if(u==null)continue;
                var p=Place124(u)+Vector3.up*.78f;
                if(!OnScreen(p,12))continue;
                var rot=camera.transform.rotation;
                float alpha=u.id==viewer?1:.8f;
                if(state.stop>=0)
                {
                    Atlas124(Phase124.End,p,rot,now-state.stop,1.65f*alpha,8095);
                    continue;
                }
                float age=now-state.born;
                if(age<1)Atlas124(Phase124.Cast,p,rot,age,1.24f*alpha,8095);
                else Atlas124(Phase124.Hold,p,rot,Mathf.Repeat((age-1)/1.6f,1),1.24f*alpha,8095);
                Atlas124(Phase124.Loop,p,rot,Mathf.Repeat(age/1.6f,1),alpha,8096);
            }
        }
        bool DawnContact124(Burst b,float age)
        {
            if(!ready124)return false;
            if(b.cue.hit)
            {
                var p=Ground(b.cue.target)+Vector3.up*1.78f;
                if(OnScreen(p,4))Atlas124(Phase124.Hit,p,camera.transform.rotation,age/.54f,
                    b.cue.from==viewer?1:.85f,BattleEffectPool.ImpactOrder);
            }
            return true;
        }
        void DawnSweep124(Strike s,float age)
        {
            var p=Ground(s.start)+Vector3.up*.78f;
            if(!OnScreen(p,13))return;
            // Source attack is a caster-centred crescent. The particle graph
            // supplies the sweep; moving the quad to the victim would overshoot.
            Atlas124(Phase124.Attack,p,Billboard(s.axis),age/.58f,
                s.launch.from==viewer?.74f:.65f,BattleEffectPool.ImpactOrder-2);
        }
    }
}
#endif
