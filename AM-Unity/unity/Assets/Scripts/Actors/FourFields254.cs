#if UNITY_STANDALONE_WIN
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    [Serializable] public struct FourSlash254 { public float x,z,ex,ez; }
    [Serializable] public struct FourMark254 { public string id; public int n; }
    [Serializable] public sealed class FourMist254 { public float x,z,r; }

    public partial class CombatEvent { public FourSlash254[] slashes; }
    public partial class Unit { public FourMist254[] smokeAreas250; }

    // Only current, public snapshot data drives persistent effects. A delayed
    // event or a previous view must never reconstruct a concealed owner.
    internal sealed partial class SkillPresentation
    {
        readonly List<Unit> fourHosts=new List<Unit>(10);
        // Only retain timing between consecutive public snapshots. No caster
        // lookup: a visible field need not have a visible owner.
        struct MistView
        {
            public float x,z,r,opened;
            public int serial;
        }
        List<MistView> fourMists=new List<MistView>(10), previousMistViews=new List<MistView>(10);
        int mistSerial;
        readonly List<(Unit target,int petals)> fourMarks=new List<(Unit,int)>(16);
        bool hasFourFields=>fourHosts.Count!=0 || fourMists.Count!=0 || fourMarks.Count!=0;

        void ResetFourFields()
        {
            fourHosts.Clear();
            fourMists.Clear();
            previousMistViews.Clear();
            fourMarks.Clear();
        }

        void AddFourMist(FourMist254 mist)
        {
            if(mist==null || mist.r<=0)return;
            foreach(var old in fourMists)
                if(old.x==mist.x && old.z==mist.z)return;
            foreach(var prior in previousMistViews)
                if(prior.x==mist.x && prior.z==mist.z && prior.r==mist.r &&
                   prior.opened<=snapshot.time && snapshot.time-prior.opened<=5.01f)
                {
                    fourMists.Add(prior);
                    return;
                }
            fourMists.Add(new MistView{x=mist.x,z=mist.z,r=mist.r,opened=snapshot.time,serial=++mistSerial});
        }

        void SyncFourFields()
        {
            var swap=previousMistViews;
            previousMistViews=fourMists;
            fourMists=swap;
            fourMists.Clear();
            fourHosts.Clear();
            fourMarks.Clear();
            foreach(var u in snapshot.units??Array.Empty<Unit>())
            {
                if(u?.kind!="hero")continue;
                // The witness may be dead. This field contains no caster id.
                if(u.smokeAreas250!=null)
                    foreach(var mist in u.smokeAreas250)AddFourMist(mist);
                var state=u.op250;
                if(!u.alive || state==null)continue;
                switch(u.hero)
                {
                    case "crownslayer":
                        AddFourMist(state.smoke);
                        if(state.activeQ>0 && state.count<3)fourHosts.Add(u);
                        continue;
                    case "hellagur":
                        if(state.activeE>0)fourHosts.Add(u);
                        continue;
                    case "qiubai":
                        if(state.activeR>0 || state.slashes?.Length>0)fourHosts.Add(u);
                        break;
                    case "chongyue":
                        if(state.activeE>0 || state.empower)fourHosts.Add(u);
                        break;
                    default:continue;
                }
                if(state.marks==null)continue;
                foreach(var mark in state.marks)
                {
                    if(mark.n<=0 || string.IsNullOrEmpty(mark.id))continue;
                    var target=Visible(mark.id);
                    if(target!=null && target.alive)
                        fourMarks.Add((target,u.hero=="qiubai"?0:Mathf.Min(5,mark.n)));
                }
            }
        }

        static readonly Vector4 FourFieldShape=new Vector4(-2,0,1,1);
        void FourDisc(string key,Vector3 center,float size,float radians,int order,float alpha=1)
        {
            var image=FourTexture(key);
            if(!image)return;
            var rotation=Quaternion.AngleAxis(-radians*Mathf.Rad2Deg,Vector3.up)*Horizontal;
            pool.Draw(center,rotation,new Vector2(size,size),FourFieldShape,new Color(1,1,1,alpha),image,fixedOrder:order);
        }

        // In quiet frames the frost lines follow each dash only. Sheathing
        // also connects every end to the following start, including the last.
        void DrawFourPaths(FourSlash254[] slashes,float opacity,bool sheath)
        {
            if(slashes==null || slashes.Length==0 || opacity<=0)return;
            var blade=FourTexture("qiubai-blade");
            if(!blade)return;
            for(int i=0;i<slashes.Length;i++)
            {
                var a=slashes[i];
                Line(a.x,a.z,a.ex,a.ez,sheath ? .50f : .14f);
                if(!sheath || slashes.Length==1)continue;
                var b=slashes[(i+1)%slashes.Length];
                Line(a.ex,a.ez,b.x,b.z,.32f);
            }

            void Line(float x,float z,float ex,float ez,float width)
            {
                var delta=new Vector2(ex-x,ez-z);
                float length=delta.magnitude;
                if(length<=.08f)return;
                var center=Ground(new Vector2(x,z)+delta*.5f);
                if(!OnScreen(center,length*.5f+width))return;
                var turn=Quaternion.AngleAxis(-Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,Vector3.up);
                pool.Draw(center,turn*Horizontal,new Vector2(length,4*Mathf.Max(.72f,width*3.7f)),FourFieldShape,
                    new Color(1,1,1,opacity),blade,fixedOrder:sheath?-16980:-16999);
            }
        }

        void DrawFourFields(float now)
        {
            if(!hasFourFields)return;
            const float circle=2*Mathf.PI;
            foreach(var mist in fourMists)
            {
                var p=Ground(new Vector2(mist.x,mist.z));
                if(!OnScreen(p,mist.r))continue;
                if(fog20!=null)
                {
                    float age=Mathf.Clamp(now-mist.opened,0,5);
                    // Keep the authored curls grounded and phase them off the public
                    // mist serial. No enemy or owner is queried to draw this layer.
                    float flow=Mathf.SmoothStep(0,1,age/.31f);
                    if(smokeRim)
                        pool.Draw(p,Quaternion.AngleAxis(-26*age,Vector3.up)*Horizontal,
                            Vector2.one*(mist.r*(1.68f+.32f*flow)),new Vector4(21,0,0,0),
                            new Color(1,1,1,.28f*flow),smokeRim,fixedOrder:-16989);
                    fog20.Draw("crosly_skill_03_range",mist.serial,p,Horizontal,Vector3.one*(mist.r/3f),
                        age+.001f,age,1);
                    continue;
                }
                float spin=now*.27f,size=2*mist.r;
                FourDisc("crownslayer-fog",p,size,-spin,-17003);
                FourDisc("crownslayer-veil",p,size,spin,-17002);
                FourDisc("crownslayer-wisp",p,size,1.8f*spin,-17001);
            }
            float elapsed=Mathf.Max(0,now-snapshot.time);
            foreach(var u in fourHosts)
            {
                var state=u.op250;
                if(u.hero=="qiubai")DrawFourPaths(state.slashes,.53f,false);
                var p=Ground(new Vector2(u.x,u.z));
                if(!OnScreen(p,4))continue;
                switch(u.hero)
                {
                    case "qiubai":
                        if(state.activeR>elapsed)
                        {
                            if(NativeAutumn)AutumnAura(u,p,now,elapsed);
                            else FourDisc("qiubai-snow",p,7.5f,now*2,-16998);
                        }
                        break;
                    case "hellagur":
                        if(state.activeE>elapsed)
                        {
                            if(native19.ContainsKey(u.hero))
                            {
                                // E holds the stance for one second. Avoid adding the
                                // ultimate windup when only the guard is active.
                                float remaining=state.activeE-elapsed;
                                FourDisc("hellagur-crescent",p,6.08f,now*2.15f,-16998,
                                    .77f*Mathf.Clamp01(remaining*8));
                            }
                            else FourDisc("hellagur-crescent",p,6.6f,now*3,-16998);
                        }
                        break;
                    case "chongyue":
                        if(state.activeE>elapsed || state.empower)FourDisc("chongyue-seal",p,6,now*2,-16998);
                        break;
                    case "crownslayer":
                        if(state.activeQ>elapsed)
                            for(int i=0;i<3-state.count;i++)
                                FourDisc("crownslayer-stock",p,5.4f,now*1.6f+i*circle/3,-16998);
                        break;
                }
            }
            foreach(var (target,petals) in fourMarks)
            {
                var p=Ground(new Vector2(target.x,target.z));
                if(!OnScreen(p,2.4f))continue;
                if(petals==0)FourDisc("qiubai-mark",p,4.4f,now*.55f,-16997);
                else for(int i=0;i<petals;i++)
                    FourDisc("chongyue-mark",p,4.8f,now*.55f+i*circle/5,-16997);
            }
        }
    }
}
#endif
