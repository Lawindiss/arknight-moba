#if UNITY_STANDALONE_WIN || UNITY_ANDROID
using System;
using System.Threading.Tasks;
using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        internal sealed partial class CrystalFinale
        {
            const int Rate=44100;
            Task<float[]> pending;
            AudioSource voice;
            AudioClip cue;
            float volume;
            void SoundStart(float level)
            {
                if(level<=0 || AudioListener.pause)return;
                volume=level;
                // Pure PCM, no access to the engine from the worker. The first 180 ms are silent.
                pending=Task.Run(()=>BreakSound(won));
            }

            void SoundTick()
            {
                if(pending==null || !pending.IsCompleted)return;
                var job=pending;pending=null;
                if(job.IsFaulted){Debug.LogWarning(job.Exception?.GetBaseException().Message);return;}
                if(job.IsCanceled || time>=Impact-.05f || AudioListener.pause)return;
                try
                {
                    var pcm=job.Result;
                    cue=AudioClip.Create("Core / rupture",pcm.Length/2,2,Rate,false);
                    if(!cue || !cue.SetData(pcm,0))return;
                    voice=cam.gameObject.AddComponent<AudioSource>();
                    voice.playOnAwake=false;voice.spatialBlend=0;voice.volume=volume;
                    voice.clip=cue;voice.timeSamples=(int)(time*Rate);
                    voice.Play();
                }
                catch(Exception e){SoundStop();Debug.LogWarning("Core sound unavailable: "+e.Message);}
            }

            void SoundStop()
            {
                pending=null;
                if(voice){voice.Stop();voice.clip=null;DestroyOwned(voice);}
                if(cue)DestroyOwned(cue);
            }

            // Air intake, sharp shear, low plinth impact, stereo slivers and the result stamp.
            // No external recording or background track. All times share the visual timeline.
            internal static float[] BreakSound(bool victory)
            {
                var pcm=new float[Rate*4*2];
                var rng=new System.Random(82371);
                const double tau=Math.PI*2;
                double Noise()=>rng.NextDouble()*2-1;
                void Hit(double at,double length,double gain,double pan,double f,double decay,double slope)
                {
                    int start=(int)(at*Rate),end=Math.Min((int)((at+length)*Rate),pcm.Length/2);
                    double phase=0,frequency=f*tau/Rate,rate=Math.Exp(slope/Rate);
                    double l=Math.Sqrt(.5-pan*.5)*gain,r=Math.Sqrt(.5+pan*.5)*gain;
                    double envelope=1,loss=Math.Exp(-decay/Rate);
                    for(int i=start;i<end;i++)
                    {
                        double a=envelope*Math.Min(1,(i-start)/41.0)*Math.Min(1,(end-i)/150.0);
                        double value=(Math.Sin(phase)+.23*Math.Sin(2.417*phase))*a;
                        pcm[2*i]+=(float)(l*value);pcm[2*i+1]+=(float)(r*value);
                        phase+=frequency;frequency*=rate;envelope*=loss;
                    }
                }
                double lo=0,low=0,high=0,breath=0,bend=0;
                for(int i=(int)(.18*Rate);i<pcm.Length/2;i++)
                {
                    double t=(double)i/Rate,dt=t-Impact;
                    double white=Noise();
                    lo+=.023*(white-lo);low+=.071*(white-low);high+=.38*(white-high);
                    breath+=.0065*(lo-breath);
                    double a=0;
                    if(dt<0)
                    {
                        double f=(t-.18)/(Impact-.18);
                        bend+=tau*(61+116*f*f*f)/Rate;
                        double rise=f*f*Math.Min(1,-dt*14);
                        a=rise*(.16*Math.Sin(bend)+.53*lo+.32*(high-low)+.90*breath);
                    }
                    else if(dt<2.4)
                    {
                        double weight=Math.Min(1,dt*670);
                        double bass=tau*(41*dt+9.3*(1-Math.Exp(-15*dt)));
                        a=weight*(.69*Math.Exp(-4.95*dt)*Math.Sin(bass)+
                            (.93*lo+1.77*breath)*Math.Exp(-2.27*dt)+
                            (high*.63+white*.18)*Math.Exp(-18*dt)+
                            .47*(high-low)*Math.Exp(-6*dt));
                    }
                    double k=t-Result;
                    if(k>-.23 && k<.45)
                        a+=(.61*lo+.32*(high-low))*Math.Exp(-Math.Abs(k-.04)*14);
                    pcm[i*2]=pcm[2*i+1]=(float)a;
                }
                for(int j=0;j<11;j++)
                {
                    double at=.39+.063*j+.046*rng.NextDouble();
                    Hit(at,.17,.032+.0048*j,Noise()*.77,1260+2390*rng.NextDouble(),33,-.22);
                    Hit(at,.06,.041,0,320+rng.NextDouble()*175,79,-7);
                }
                Hit(Impact,.7,.31,0,213,11,-4.7);
                Hit(Impact+.037,.83,.31,0,122,6.8,-2.47);
                Hit(Impact+.083,.78,.13,.13,306,10,-3.2);
                for(int i=0;i<93;i++)
                {
                    double age=rng.NextDouble();age=.006+age*age*1.43;
                    double f=740+3700*rng.NextDouble(),pan=Noise()*.92;
                    double gain=(.019+.049*rng.NextDouble())*Math.Exp(-.91*age);
                    Hit(Impact+age,.44,gain,pan,f,11+16*rng.NextDouble(),-.08);
                    Hit(Impact+age+.07,.16,gain*.27,-pan,f*.94,28,-.83);
                    if(i%4==0)Hit(Impact+age,.14,gain*1.4,-pan,f*.109,52,-2);
                }
                Hit(Result+.034,.96,.34,0,victory?104:80,5.8,-1.33);
                Hit(Result+.065,.48,.095,0,329,12,-2.41);
                Hit(Result+.043,.42,.071,-.29,1207,10,-.33);
                for(int i=0;i<8;i++)Hit(Result+.03+.027*i,.82,.031,Noise()*.65,
                    (victory?2140:730)+Noise()*410,7+2*rng.NextDouble(),victory?-.011:-.41);
                // A few quiet, unequal reflections soften the glass tail without metallic looping.
                for(int i=0;i<pcm.Length/2;i++)
                {
                    int j=2*i;
                    if(i>3599)pcm[j]+=pcm[j-7197]*.148f;
                    if(i>4133)pcm[j+1]+=pcm[j-8266]*.146f;
                    if(i>8457)
                    {
                        pcm[j]+=pcm[j-16914]*.128f;
                        pcm[j+1]+=pcm[j-16365]*.124f;
                    }
                }
                for(int i=0;i<pcm.Length;i++)pcm[i]=(float)(.79*Math.Tanh(pcm[i]*.85));
                return pcm;
            }
        }
    }
}
#endif
