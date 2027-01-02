using System;
using System.IO;
using Spine;

namespace AshLan
{
    // One shared skeleton definition per battlefield, one independent pose per actor.
    internal sealed class UlpianRig
    {
        static readonly string[] Motions = {
            "Idle", "1_行走衔接", "Attack", "Skill_1_Loop", "Skill_2_Loop", "Skill_3_Loop", "Die", "Idle"
        };

        internal readonly SkeletonData Data;
        internal readonly AnimationStateData Blends;
        internal readonly Spine.Animation[] Clips = new Spine.Animation[Motions.Length];

        sealed class Page : TextureLoader
        {
            readonly int width, height;

            public Page(int width, int height)
            {
                this.width = width;
                this.height = height;
            }

            public void Load(AtlasPage page, string path)
            {
                if (page.width != width || page.height != height || page.name != "char_4145_ulpia.png")
                    throw new InvalidDataException("Ulpian atlas and texture differ");
            }

            public void Unload(object texture) { }
        }

        internal UlpianRig(string json, string layout, int width, int height)
        {
            var atlas = new Atlas(new StringReader(layout), "", new Page(width, height));
            if (atlas.Pages.Count != 1) throw new InvalidDataException("Expected one Ulpian atlas page");
            atlas.FlipV();
            Data = new SkeletonJson(atlas).ReadSkeletonData(new StringReader(json));
            for (int i = 0; i < Motions.Length; i++)
            {
                var clip = Data.FindAnimation(Motions[i]);
                if (clip == null || !(clip.Duration > 0))
                    throw new InvalidDataException("Missing Ulpian clip " + Motions[i]);
                Clips[i] = clip;
            }

            // Mix locomotion and recovery only. Hits, cancels and death take effect immediately.
            Blends = new AnimationStateData(Data);
            Blends.SetMix(Clips[0], Clips[1], .10f);
            Blends.SetMix(Clips[1], Clips[0], .12f);
            for (int i = 2; i <= 5; i++)
            {
                Blends.SetMix(Clips[i], Clips[0], .08f);
                Blends.SetMix(Clips[i], Clips[1], .08f);
            }
        }
    }

    internal sealed class UlpianPose
    {
        readonly UlpianRig rig;
        readonly Spine.AnimationState state;
        internal readonly Skeleton Skeleton;
        int lastRow = -1;
        float lastTime, lastPhase;

        internal UlpianPose(UlpianRig rig)
        {
            this.rig = rig;
            Skeleton = new Skeleton(rig.Data);
            state = new Spine.AnimationState(rig.Blends);
        }

        internal void Reset()
        {
            state.ClearTracks();
            Skeleton.SetToSetupPose();
            lastRow = -1;
        }

        // The match owns action time. Spine only advances the mix between two authored poses.
        internal bool Sample(int row, float phase, float now)
        {
            float delta = now - lastTime;
            if (lastRow >= 0 && (delta < -.1f || delta > .31f || (lastRow == 6 && row != 6)))
                Reset();

            var clip = rig.Clips[row];
            var entry = state.GetCurrent(0);
            if (lastRow == row && phase == lastPhase && (delta <= 0 || entry.MixingFrom == null))
            {
                lastTime = now;
                return false;
            }

            if (lastRow >= 0) state.Update(Math.Max(0f, delta));
            if (entry == null || entry.Animation != clip)
            {
                entry = state.SetAnimation(0, clip, false);
                entry.TimeScale = 0;
            }
            entry.TrackTime = Math.Max(0f, Math.Min(phase, 1f)) * clip.Duration;
            state.Apply(Skeleton);
            Skeleton.UpdateWorldTransform();
            lastRow = row;
            lastTime = now;
            lastPhase = phase;
            return true;
        }
    }
}
