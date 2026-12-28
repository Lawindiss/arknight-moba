#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace AshLan
{
    // ASH_OPERATOR_FIXTURES=<path> node --test tools/tests/operator-migration.test.cjs
    // Then pass -operatorFixtures <path> to BuildLanClient.VerifiedWindows.
    internal static class OperatorPlaybackSmoke
    {
        [Serializable] sealed class Record { public string hero; public int slot; public Snapshot frame; }
        [Serializable] sealed class Samples { public Record[] effects; }

        static void Check(bool ok,string step)
        {
            if(!ok)throw new InvalidDataException("Operator playback "+step);
        }

        internal static void Verify(BattleMedia media,BattleAudioTable sounds)
        {
            var argv=Environment.GetCommandLineArgs();
            int arg=Array.IndexOf(argv,"-operatorFixtures");
            if(arg<0)return;
            var samples=JsonUtility.FromJson<Samples>(File.ReadAllText(argv[arg+1]));
            var seen=new HashSet<string>();
            var library=new SkillLibrary();
            var poses=new float[]{1,1,1,1,1,1,1,1};
            foreach(var item in samples.effects)
            {
                var key=item.hero+"."+item.slot;
                Check(seen.Add(key),"duplicate "+key);
                var style=library.Lookup(item.hero,item.slot);
                Check(SkillLibrary.Resolve(style?.cast)!=null && SkillLibrary.Resolve(style.hit)!=null,key+" missing atlas");
                var frame=item.frame;
                var routed=new List<SkillEventRouter.Cue>();
                var router=new SkillEventRouter();
                router.Sync(frame,routed.Add);
                router.Sync(frame,routed.Add);
                var casts=routed.FindAll(c=>!c.hit && c.hero==item.hero && c.slot==item.slot);
                Check(casts.Count==1,key+" expected one cast, got "+casts.Count);
                var cue=casts[0];
                var actor=Array.Find(frame.units,u=>u.id==cue.from);
                Check(actor!=null && actor.alive,key+" invisible origin");
                if(item.hero=="kaltsit")Check(actor.role=="kaltsit-mon3tr",key+" wrong origin");
                var pose=new OperatorMotion().Sample(actor,frame.events,frame.time,poses,.35f);
                int row=item.slot==3?(item.hero=="talulah"?3:7):item.slot+3;
                Check(pose.row==row,key+" wrong animation row "+pose.row);

                // Isolate the onset from secondary hits and any setup cast, e.g.
                // Ray deploying a sandbeast before the command to bite.
                frame.events=Array.FindAll(frame.events,e=>
                    (e.type=="skill"?e.slot:SkillEventRouter.OperatorCastSlot(e))==item.slot);
                media.Reset();
                int before=media.Played;
                media.Play(frame,actor.id);
                media.Play(frame,actor.id);
                var profile=Array.Find(sounds.heroes,h=>h.id==item.hero);
                Check(media.Played==before+1 && media.LastClip==profile.cast[item.slot],key+" missing or repeated cast sound");
                frame.units=Array.FindAll(frame.units,u=>u.id!=actor.id);
                router.Reset();
                routed.Clear();
                router.Sync(frame,routed.Add);
                Check(routed.Count==0,key+" hidden cast");
            }
            Check(seen.Count==36,"incomplete fixture");
            Debug.Log("OPERATOR_PLAYBACK_PASS 36 casts, poses, atlases, cast audio, deduplication and visibility");
        }
    }
}
#endif
