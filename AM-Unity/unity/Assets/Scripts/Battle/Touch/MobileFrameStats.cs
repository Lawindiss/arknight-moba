#if UNITY_ANDROID || UNITY_EDITOR
using System;
using UnityEngine;

namespace AshLan
{
    // A single loading spike or a background pause must not reduce quality.
    // At most two downward steps per session. Never change the coordinate
    // system underneath a held stick, a drag or an open panel.
    internal struct MobileRenderBudget
    {
        int slowWindows,changes;
        bool pending;
        internal void ResetWindow(){slowWindows=0;pending=false;}

        internal void Observe(MobileFrameStats.Sample sample)
        {
            bool slow=sample.elapsedMs>=30000 && sample.updates>0 && sample.p95Ms>=33 &&
                sample.updates*1000L<44L*sample.elapsedMs;
            if(!slow){ResetWindow();return;}
            if(slowWindows<2)slowWindows++;
            pending=slowWindows>=2;
        }

        internal bool TryReduce(int width,int height,bool busy,out int nextWidth,out int nextHeight)
        {
            nextWidth=width;nextHeight=height;
            if(!pending || changes>=2 || busy || width<=height || height<=720)return false;
            int target=height>1000?900:720;
            nextHeight=target;
            nextWidth=2*(int)Math.Round(width*(double)target/(height*2));
            changes++;
            ResetWindow();
            return true;
        }
    }

    // Main-thread intervals and the Unity render counter are different
    // measurements. Neither is a timestamp from the physical display.
    internal sealed class MobileFrameStats
    {
        internal struct Sample
        {
            public int sequence,elapsedMs,rendered,updates,p95Ms,long50,touches,interruptions,resumes;
        }

        readonly int[] milliseconds=new int[1001];
        bool running;
        double start,last;
        int firstRender,sequence,updates,long50,touches,interruptions,resumes;

        public void EndBattle()
        {
            running=false;
            interruptions=resumes=0;
        }

        public void Activation(bool blocked)
        {
            running=false;
            if(blocked)interruptions++;
            else resumes++;
        }

        void Begin(double now,int rendered,int fingers)
        {
            running=true;
            start=last=now;
            firstRender=rendered;
            updates=long50=0;
            touches=fingers;
            Array.Clear(milliseconds,0,milliseconds.Length);
        }

        public bool Read(double now,int rendered,int fingers,out Sample sample)
        {
            sample=default;
            if(!running || now<last || rendered<firstRender)
            {
                Begin(now,rendered,fingers);
                return false;
            }
            touches=Math.Max(touches,fingers);
            if(now==last)return false;
            double ms=(now-last)*1000;
            last=now;
            milliseconds[(int)Math.Min(1000,Math.Ceiling(ms))]++;
            updates++;
            if(ms>=50)long50++;
            if(now-start<30)return false;
            int remaining=(updates*95+99)/100,p95=0;
            while(remaining>milliseconds[p95])remaining-=milliseconds[p95++];
            sample=new Sample{sequence=++sequence,elapsedMs=(int)Math.Round((now-start)*1000),
                rendered=rendered-firstRender,updates=updates,p95Ms=p95,long50=long50,touches=touches,
                interruptions=interruptions,resumes=resumes};
            Begin(now,rendered,fingers);
            return true;
        }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    public sealed partial class LanClient
    {
        readonly MobileFrameStats mobileFrames=new MobileFrameStats();
        MobileRenderBudget mobileBudget;

        void SampleMobileBattle()
        {
            if(localView==null || battlefield==null || playingReplay!=null || rulesTraining!=null ||
                !string.IsNullOrEmpty(localView.winner))
            {
                mobileFrames.EndBattle();
                mobileBudget.ResetWindow();
                return;
            }
            if(mobileGate.Blocked)return;
            int touches=Input.touchCount;
            bool panel=store || score || tactics || attributesOpen || dockMenu || MonitorOpen || ExitPromptOpen;
            if(mobileBudget.TryReduce(Screen.width,Screen.height,panel || touches>0 || aiming!=null ||
                mobileTouches.Attacking || mobileTouches.CapturingSkill || mobileTouches.Move!=Vector2.zero ||
                battlefield.ChoosingMapPing || touchPanning,out int width,out int height))
            {
                Screen.SetResolution(width,height,Screen.fullScreenMode);
                Debug.Log($"ASH_MOBILE resolution={width}x{height}");
                return;
            }
            if(!mobileFrames.Read(Time.realtimeSinceStartupAsDouble,
                Time.renderedFrameCount,touches,out var s))return;
            mobileBudget.Observe(s);
            // Android's local app log only. No seat, command, map, device ID,
            // coordinates or connection information are recorded.
            Debug.Log($"ASH_MOBILE sample={s.sequence} elapsedMs={s.elapsedMs} rendered={s.rendered} " +
                $"updates={s.updates} p95Ms={s.p95Ms} long50={s.long50} touches={s.touches} " +
                $"width={Screen.width} height={Screen.height} interruptions={s.interruptions} resumes={s.resumes}");
        }
    }
#endif
}
#endif
