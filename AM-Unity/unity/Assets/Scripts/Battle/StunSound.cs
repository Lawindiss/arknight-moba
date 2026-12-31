#if UNITY_STANDALONE_WIN || UNITY_ANDROID
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    sealed partial class BattleMedia
    {
        const string StunKey = "status/stun";
        static readonly BattleCue StunCue = new BattleCue(StunKey,.39f);
        readonly CombatEvent stunContact = new CombatEvent();
        HashSet<string> readyForStun = new HashSet<string>();
        HashSet<string> nextStunReady = new HashSet<string>();
        float lastStunTone = float.NegativeInfinity;
        float lastCourtStun = float.NegativeInfinity;

        // A single damped metallic tap. Synthesize once at client setup, so that
        // the first group stun does not synchronously load or decode a sound bank.
        void PrepareStunTone()
        {
            const int rate = 24000;
            var pcm = new float[rate*31/100];
            double phase = 0, air = 0;
            uint seed = 4481;
            for (int i=0; i<pcm.Length; ++i)
            {
                double t = i/(double)rate;
                phase += (2*Math.PI/rate)*(1110+365*Math.Exp(-55*t)-475*t);
                seed = unchecked(seed*1664525u+1013904223u);
                double hiss = (seed>>8)/8388608d-1;
                double transient = .15*(hiss-air)*Math.Exp(-108*t);
                air = hiss;
                double ping = .39*Math.Sin(phase)*Math.Exp(-14*t)
                            + .19*Math.Sin(phase*1.029)*Math.Exp(-12*t)
                            + .16*Math.Sin(phase*2.37)*Math.Exp(-29*t)
                            + .24*Math.Sin(phase*.36)*Math.Exp(-32*t);
                pcm[i] = (float)((ping+transient)*Math.Min(1,t*600)*Math.Min(1,(.31-t)*20));
            }
            var tone = AudioClip.Create(StunKey,pcm.Length,1,rate,false);
            if (tone && tone.SetData(pcm,0)) clips[StunKey] = tone;
            else if (tone) UnityEngine.Object.Destroy(tone);
        }

        internal void ReleaseStunTone()
        {
            if (!clips.TryGetValue(StunKey,out var tone)) return;
            clips.Remove(StunKey);
            if (tone) UnityEngine.Object.Destroy(tone);
        }

        void ResetStunTone()
        {
            readyForStun.Clear();
            nextStunReady.Clear();
            lastStunTone = lastCourtStun = float.NegativeInfinity;
        }

        // Only actors present in successive projected frames can generate an edge.
        // A replay seek, reappearance from fog or unmute cannot replay old control.
        void ObserveStuns(Snapshot snapshot)
        {
            if (!string.IsNullOrEmpty(snapshot.winner)) { ResetStunTone(); return; }
            Unit best = null;
            float bestScore = 0;
            nextStunReady.Clear();
            foreach (var u in units.Values)
            {
                if (!StunFeedback.Eligible(u)) continue;
                if (!StunFeedback.HasTime(u)) { nextStunReady.Add(u.id); continue; }
                if (BattleLevel <= 0 || !readyForStun.Contains(u.id)) continue;
                float gain = Gain(u.x,u.z);
                if (gain <= 0) continue;
                float score = gain + (u == listener ? 4 : u.kind == "hero" ? 2 : 0);
                if (score > bestScore) { best = u; bestScore = score; }
            }
            var old = readyForStun;
            readyForStun = nextStunReady;
            nextStunReady = old;
            // Coalesce area hits. A nearby creep must not mask the local player's cue.
            if (best == null || (best != listener && clock-lastStunTone < .16f)) return;
            // The blood mist already has its own stun sound. Its event can arrive
            // one simulation tick before the unit sample.
            if (clock-lastCourtStun < .10f) return;
            stunContact.time = clock;
            Cue(stunContact,best.hero,StunKey,best,best.x,best.z,.08f,linked:true,
                level:best == listener ? 1 : best.kind == "hero" ? .78f : .43f,stage91:StunCue);
        }
    }
}
#endif
