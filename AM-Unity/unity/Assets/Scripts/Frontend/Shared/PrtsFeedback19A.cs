using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Same order and wave parameters as buttonVoice224 in 2.5.4 moba_single.html.
        float UiLevel19A=>soundMuted?0:masterLevel*promptLevel;
        enum UiCue { Tap, Toggle, Select, Confirm, Back, Danger, Battle }

        sealed class UiVoice19A
        {
            readonly int ms, bass;
            readonly double click;
            readonly (int delay, int hz, int decay, double amp)[] partials;

            internal UiVoice19A(int ms, double click, int bass,
                params (int delay, int hz, int decay, double amp)[] partials)
            {
                this.ms=ms; this.click=click; this.bass=bass; this.partials=partials;
            }

            internal float[] Render(int rate, bool combat)
            {
                var wave=new float[(int)Math.Ceiling(ms*.001*rate)];
                const double tau=Math.PI*2;
                uint seed=74723;
                double low=0, mid=0;
                for(int i=0;i<wave.Length;i++)
                {
                    double t=(double)i/rate;
                    seed=unchecked(seed*1664525u+1013904223u);
                    double noise=seed/2147483648d-1;
                    mid+=.55*(noise-mid);
                    low+=.15*(mid-low);
                    double contact=(mid-low)*click*Math.Exp(-t*415)*1.9;
                    double thump=Math.Sin(tau*(bass*t+.94*(1-Math.Exp(-t*320))))*Math.Exp(-t*115);
                    wave[i]=(float)((contact+thump*(combat ? .12 : .23))*Math.Min(1,t*7500));
                }
                foreach(var p in partials)
                {
                    int start=(int)Math.Floor(p.delay*.001*rate+.5);
                    for(int i=start;i<wave.Length;i++)
                    {
                        double t=(double)(i-start)/rate;
                        wave[i]=(float)(wave[i]+p.amp*Math.Sin(tau*p.hz*t)*Math.Min(1,1250*t)*Math.Exp(-t*1000/p.decay));
                    }
                }
                int fade=(int)Math.Ceiling(rate*.004);
                for(int i=0;i<fade;i++)wave[wave.Length-1-i]=(float)(wave[wave.Length-1-i]*((double)i/fade));
                return wave;
            }
        }

        static readonly UiVoice19A[] uiVoices19A={
            new UiVoice19A(94,.20,270, (0,915,13,.22),(1,1837,8,.11),(4,1367,16,.067)),
            new UiVoice19A(118,.15,320, (0,766,11,.22),(7,1150,19,.20),(8,2308,9,.047)),
            new UiVoice19A(153,.15,297, (0,587,24,.20),(2,880,18,.096),(19,1318,23,.124),(27,1764,13,.046)),
            new UiVoice19A(236,.14,246, (0,440,26,.20),(3,661,27,.116),(44,880,37,.18),(46,1319,29,.102),(51,2207,13,.039)),
            new UiVoice19A(150,.13,211, (0,830,16,.18),(0,1245,11,.060),(26,554,24,.18),(27,277,24,.102)),
            new UiVoice19A(164,.19,196, (0,370,15,.23),(1,761,11,.125),(47,370,17,.18),(48,754,10,.077)),
            new UiVoice19A(55,.10,236, (0,666,9,.13),(0,1664,5,.052))
        };

        readonly AudioClip[] uiClips19A=new AudioClip[uiVoices19A.Length];
        readonly AudioSource[] uiPlayers19A=new AudioSource[5];
        GameObject uiBus19A;
        int uiNext19A, uiFrame19A=-1;
        int UiPlayCount19A { get; set; }
        UiCue LastUiCue19A { get; set; }

        AudioClip GetUiClip19A(UiCue cue)
        {
            int index=(int)cue;
            if(uiClips19A[index])return uiClips19A[index];
            int rate=AudioSettings.outputSampleRate;
            if(rate<=0)return null;
            var samples=uiVoices19A[index].Render(rate,cue==UiCue.Battle);
            var clip=AudioClip.Create("PRTS "+cue,samples.Length,1,rate,false);
            if(!clip)return null;
            if(!clip.SetData(samples,0)){Destroy(clip);return null;}
            return uiClips19A[index]=clip;
        }

        void SyncUiLevel19A()
        {
            float gain=Mathf.Clamp01(UiLevel19A)*.85f;
            foreach(var source in uiPlayers19A)
            {
                if(!source)continue;
                source.volume=gain;
                if(gain<=0)source.Stop();
            }
        }

        void UiSound(UiCue cue=UiCue.Tap)
        {
            // Only call from accepted input. A nested IMGUI handler must not
            // play a second cue for the same action on this frame.
            if(uiFrame19A==Time.frameCount || UiLevel19A<=0 || !isActiveAndEnabled)return;
            var clip=GetUiClip19A(cue);
            if(!clip)return;
            if(!uiBus19A)
            {
                uiBus19A=new GameObject("PRTS feedback");
                uiBus19A.transform.SetParent(transform,false);
            }
            var source=uiPlayers19A[uiNext19A];
            if(!source)
            {
                source=uiPlayers19A[uiNext19A]=uiBus19A.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.spatialBlend=0;
                source.ignoreListenerPause=true;
            }
            uiNext19A=(uiNext19A+1)%uiPlayers19A.Length;
            source.Stop();
            source.volume=Mathf.Clamp01(UiLevel19A)*.85f;
            source.clip=clip;
            source.Play();
            uiFrame19A=Time.frameCount;
            LastUiCue19A=cue;
            UiPlayCount19A++;
        }

        void DisposeUiSounds19A()
        {
            foreach(var source in uiPlayers19A)if(source)source.Stop();
            if(uiBus19A)Destroy(uiBus19A);
            foreach(var clip in uiClips19A)if(clip)Destroy(clip);
            Array.Clear(uiPlayers19A,0,uiPlayers19A.Length);
            Array.Clear(uiClips19A,0,uiClips19A.Length);
            uiBus19A=null;
            uiNext19A=0;
            uiFrame19A=-1;
        }
    }
}
