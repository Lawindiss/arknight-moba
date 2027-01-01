using System;
using UnityEngine;

namespace AshLan
{
    // The only input is a projected confirmation, never a unit, hit point or target count.
    internal sealed class BrushHitAudio : IDisposable
    {
        const int Rate=24000, Samples=Rate*41/100;
        const double Spacing=.09;
        const float Gain=.86f;
        static readonly string[] Kinds={"slash","heavy","shot","arts","fire","lightning","frost"};
        readonly GameObject bus;
        readonly AudioSource[] voices=new AudioSource[2];
        readonly float[] scales=new float[2];
        readonly AudioClip[] bank=new AudioClip[Kinds.Length*2];
        readonly System.Random variation=new System.Random();
        int marker=-1;
        double ready;
        float level=1;
        bool disposed;
        internal int Played { get; private set; }
        internal string LastKind { get; private set; }

        internal BrushHitAudio(GameObject root)
        {
            // Keep these channels separate from the battle mixer's root pool.
            bus=new GameObject("Brush hit");
            bus.transform.SetParent(root.transform,false);
            for(int i=0;i<voices.Length;i++)
            {
                var channel=voices[i]=bus.AddComponent<AudioSource>();
                channel.playOnAwake=false;
                channel.spatialBlend=0;
                channel.panStereo=0;
                channel.dopplerLevel=0;
                channel.priority=84;
                channel.bypassReverbZones=true;
            }
            var a=Unpack(ReedA);
            var b=Unpack(ReedB);
            for(int i=0;i<bank.Length;i++)
            {
                int take=i%2;
                string kind=Kinds[i/2];
                float[] pcm=Print(kind,take,take==0?a:b);
                var clip=AudioClip.Create("Brush/"+kind+"/"+take,Samples,1,Rate,false);
                if(clip && clip.SetData(pcm,0))bank[i]=clip;
                else if(clip)UnityEngine.Object.Destroy(clip);
            }
        }

        internal void SetLevel(float value)
        {
            level=Mathf.Clamp01(value);
            if(disposed)return;
            for(int i=0;i<voices.Length;i++)
            {
                if(!voices[i])continue;
                voices[i].volume=level*scales[i];
                if(level<=0)voices[i].Stop();
            }
        }

        internal bool Play(string kind,bool area)
        {
            if(disposed || level<=0)return false;
            double now=AudioSettings.dspTime;
            if(now<ready)return false;
            int slot=Array.IndexOf(Kinds,kind),free=-1;
            if(slot<0)return false;
            for(int i=0;i<voices.Length;i++)
                if(voices[i] && !voices[i].isPlaying){free=i;break;}
            if(free<0)return false;
            int index=slot*2+variation.Next(2);
            if(marker==index)index^=1;
            if(!bank[index])return false;
            marker=index;
            var ch=voices[free];
            bool overlap=voices[1-free] && voices[1-free].isPlaying;
            // Rebalance only our own pair when a second cue arrives.
            // Peak sample bound on this bus at full level: .86 * (.51 + .47).
            if(overlap)
            {
                scales[1-free]=.51f;
                voices[1-free].volume=level*.51f;
            }
            scales[free]=overlap?.47f:Gain;
            ch.volume=level*scales[free];
            ch.pitch=(float)(.964+variation.NextDouble()*.072)*(area?.934f:1f);
            ch.clip=bank[index];
            ch.Play();
            ready=now+Spacing;
            Played++;
            LastKind=kind;
            return true;
        }

        internal void Reset()
        {
            ready=0;
            marker=-1;
            Played=0;
            LastKind=null;
            foreach(var v in voices)if(v){v.Stop();v.clip=null;}
        }

        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            Reset();
            if(bus)UnityEngine.Object.Destroy(bus);
            foreach(var clip in bank)if(clip)UnityEngine.Object.Destroy(clip);
        }

        // All layers are printed to short mono clips at setup. Transients share
        // a dry stem snap; the pressure wave, surface and debris differ per hit.
        static float[] Print(string kind,int take,float[] reed)
        {
            var pcm=new float[Samples];
            uint seed=(uint)(194181+139*take);
            double detune=take==0?.976:1.027;
            void Resonance(int start,double ms,double level,double hz,double glide=0)
            {
                int off=start*24;
                double phase=0,g=level,loss=Math.Exp(-1/(24*ms));
                double f=hz*detune*(2*Math.PI/Rate),sweep=glide*(2*Math.PI/Rate);
                double relax=Math.Exp(-1/(24*ms*.41));
                for(int i=off;i<Samples && i<off+144*ms;i++)
                {
                    phase+=f+sweep;sweep*=relax;
                    pcm[i]+=(float)(Math.Sin(phase)*g*Math.Min(1,(i-off)/7.0));
                    g*=loss;
                }
            }
            // A resonant two-pole noise filter. Independent decays make the
            // leading edge, friction and debris occupy different time windows.
            void Friction(int start,double ms,double level,double hz,double width,double rise=.3)
            {
                int off=start*24;
                double angle=hz*detune*(2*Math.PI/Rate),alpha=Math.Sin(angle)*width;
                double feed=alpha/(1+alpha),a=2*Math.Cos(angle)/(1+alpha),b=(alpha-1)/(alpha+1);
                double y1=0,y2=0,x1=0,x2=0,g=level,loss=Math.Exp(-1/(24*ms));
                for(int i=off;i<Samples && i<off+144*ms;i++)
                {
                    seed=unchecked(seed*1664525u+1013904223u);
                    double x=(seed>>8)/8388608d-1;
                    double y=feed*(x-x2)+a*y1+b*y2;
                    x2=x1;x1=x;y2=y1;y1=y;
                    pcm[i]+=(float)(y*g*Math.Min(1,(i-off)/(24*rise)));
                    g*=loss;
                }
            }
            Friction(0,8,.77,2450,.38);
            Friction(2,15,.73,1030,.25);
            Friction(12+take,7,.37,4360,.28);
            Resonance(0,8,.20,520,640);
            Resonance(2,30,.33,104,140);
            Resonance(7,41,.42,89,202);
            Friction(9,30,1.18,780,.41);
            // Separate the foliage from the skill's own attack transient.
            // A bowed stalk breaks, then smaller loose stems crack in the wake.
            int offset=(take==0?121:112)*24;
            float low=0;
            for(int i=0;i<reed.Length;i++)
            {
                low+=.66f*(reed[i]-low);
                pcm[i+offset]+=.59f*low+.16f*reed[i];
            }
            switch(kind)
            {
                case "slash":
                    Friction(0,34,.71,3460,.24);
                    Friction(11,39,.88,1320,.18,8);
                    Resonance(1,33,.18,1250,1700);
                    Resonance(7,35,.099,2780,1490);
                    Resonance(15,53,.075,2023,-42);
                    Resonance(19,38,.047,2695,-38);
                    break;
                case "heavy":
                    Resonance(3,48,.46,64,164);
                    Resonance(9,28,.22,116,284);
                    Friction(6,48,1.38,345,.57);
                    Friction(27,19,.8,1310,.52);
                    Friction(62,36,.74,530,.4);
                    Friction(92,29,.63,795,.36);
                    Resonance(42,24,.165,180,105);
                    break;
                case "shot":
                    Friction(0,10,1.23,4490,.31);
                    Friction(8,23,1.15,1450,.17);
                    Resonance(1,15,.28,380,4270);
                    Friction(42,14,.67,2780,.46);
                    Resonance(22,21,.245,225,396);
                    Friction(30,24,.85,637,.61);
                    Friction(54,13,.53,3590,.28);
                    break;
                case "arts":
                    Resonance(4,34,.15,753,460);
                    Resonance(4,43,.11,1285,310);
                    Resonance(23,61,.059,2113,-120);
                    Resonance(26,52,.065,561,-187);
                    Resonance(18,56,.081,346,126);
                    Resonance(10,42,.22,185,95);
                    Friction(29,70,.83,1230,.13,14);
                    Friction(13,55,.55,2440,.17,20);
                    break;
                case "fire":
                    Friction(3,76,1.5,284,.81,14);
                    Friction(11,64,.67,1170,.44,9);
                    Resonance(8,55,.31,56,157);
                    for(int i=0;i<9;i++)Friction(20+i*16+(i*31)%9,3,.65,2100+i*313,.27);
                    break;
                case "lightning":
                    for(int i=0;i<7;i++)
                    {
                        int at=i*i*4+(i%2)*7;
                        Friction(at,4,1.17,1820+(i*1345)%3400,.39);
                        Resonance(at,7,.23,435+i*84,2850);
                    }
                    Friction(16,50,.47,3420,.21,3);
                    break;
                case "frost":
                    Friction(4,81,.31,4730,.53,12);
                    for(int i=0;i<6;i++)
                    {
                        int at=i*19+(i*37)%11;
                        double hz=1840+(i*1753)%2850;
                        Resonance(at,25,.11,hz,50);
                        Resonance(at,41,.064,hz*1.036,-80);
                        Friction(at,8,.49,hz,.27);
                    }
                    break;
            }
            int snap=127+7*take;
            Friction(snap-24,29,1.08,3360,.34,20);
            Friction(snap,11,1.75,1430,.26);
            Resonance(snap,17,.43,362,845);
            Resonance(snap+3,10,.23,1900,1050);
            Friction(snap+6,10,1.06,4320,.20);
            Friction(220-6*take,21,.79,2570,.31,5);
            Resonance(220-6*take,13,.25,665,680);
            Friction(239+3*take,8,.85,1870,.32);
            Friction(308-8*take,17,.46,3590,.26,4);
            // Early non-metallic reflections bind the layers without a
            // positional reverb. Offset taps avoid a regularly spaced echo.
            for(int i=Samples-1;i>=197;i--)
                pcm[i]+=.125f*pcm[i-197]-(i>=349?.087f*pcm[i-349]:0)+(i>=647?.053f*pcm[i-647]:0);

            // Soft saturation catches isolated stalk clicks. Preserve headroom
            // when a shorter contact lands during the previous cue's tail.
            float peak=.01f;
            for(int i=0;i<pcm.Length;i++)
            {
                pcm[i]=(float)Math.Tanh(pcm[i]*1.95)*Math.Min(1,(Samples-1-i)/940f);
                peak=Math.Max(peak,Math.Abs(pcm[i]));
            }
            for(int i=0;i<pcm.Length;i++)pcm[i]*=.86f/peak;
            return pcm;
        }

        // Two cropped Sound foliage takes. 24 kHz mono, 8-bit logarithmic
        // companding keeps the source self-contained in the embedded player.
        static float[] Unpack(string packed)
        {
            var input=Convert.FromBase64String(packed);
            var decoded=new float[input.Length];
            var table=new float[128];
            for(int j=0;j<table.Length;j++)table[j]=(float)((Math.Pow(256,j/127d)-1)/255);
            for(int j=0;j<input.Length;j++)decoded[j]=table[input[j]&127]*(input[j]<128?1:-1);
            return decoded;
        }
        const string ReedA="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";
        const string ReedB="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";
    }
}
