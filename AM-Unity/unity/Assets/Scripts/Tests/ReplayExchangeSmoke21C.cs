#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace AshLan
{
    sealed partial class BattleMedia
    {
        internal bool ReplayQuiet21C=>lastEvent==0 && clock<0 && loops.Count==0 && !source.isPlaying;
    }
    public sealed partial class LanClient
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartReplayTest21C()
        {
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,"-replayCheck21C");
            if(i<0 || i+1>=args.Length)return;
            var client=FindObjectOfType<LanClient>();
            if(!client){Debug.LogError("REPLAY21_FAIL no client");Application.Quit(1);return;}
            client.StartCoroutine(client.TestReplay21C(args[i+1]));
        }
        IEnumerator TestReplay21C(string inputs)
        {
            var test=ExerciseReplay21C(inputs);
            while(true)
            {
                try{if(!test.MoveNext())break;}
                catch(Exception e){Debug.LogError("REPLAY21_FAIL "+e);Application.Quit(1);yield break;}
                yield return test.Current;
            }
            Debug.Log("REPLAY21_PASS");
            Application.Quit(0);
        }
        IEnumerator ExerciseReplay21C(string inputs)
        {
            void Require(bool ok,string what)
            {
                if(!ok)throw new InvalidOperationException(what+" / "+replayMessage+" / "+notice);
            }
            string root=Path.GetDirectoryName(Application.consoleLogPath);
            replayTestRoot21C=Path.Combine(root,"test-library");
            Require(!Directory.Exists(replayTestRoot21C),"use a fresh test path");
            terminalKey="ash.smoke.21C.alias";controlPrefsKey="ash.smoke.21C.controls";
            terminalInitialized=false;
            RestoreTerminal();
            float end=Time.realtimeSinceStartup+80;
            while(!frontReady && loadFailure==null && Time.realtimeSinceStartup<end)yield return null;
            Require(frontReady,"load");
            terminalDraft="Dr. Replay";terminalRemember=false;EnterTerminal();
            SaveControls("ark");
            yield return null;
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(root,"01-entry");
            Require(EnsureLocalEngine(),"engine");
            OpenLibrary();
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(root,"02-library");
            int counter=0;
            foreach(var name in new[]{"localB/official.arkreplay","server02/host.arkreplay","objective.arkreplay","lan.arkreplay"})
            {
                string tag=(++counter).ToString("00")+"-"+Path.GetFileNameWithoutExtension(name);
                recentReplay=null;
                yield return StartCoroutine(ReplayTransfer(Path.Combine(inputs,name)));
                Require(recentReplay!=null && records.Length==counter,"import "+name);
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(root,tag+"-list");
                var folder=recentReplay;
                var meta=JObject.Parse(File.ReadAllText(Path.Combine(folder,"meta.json")));
                LoadReplay(folder);
                Require(playingReplay==folder && localView.units.Length>0,"open "+name);
                Require(replayInfo.chunks.Length>=3 && Mathf.Abs(replayInfo.duration-(float)meta["duration"])<.001f,"duration");
                ToggleReplayPause();
                Require(pausedReplay,"pause");
                Require(media.ReplayQuiet21C,"pause reset");
                Seek(11f);
                Require(activeChunk==2 && Mathf.Abs(localView.time-11)<.15f,"forward");
                Seek(1f);
                Require(activeChunk==0 && Mathf.Abs(localView.time-1)<.15f && media.ReplayQuiet21C,"backward without audio");
                var unit=localView.units.First(x=>x.kind=="hero");
                Follow(unit.id);
                Require(followId==unit.id,"follow");
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(root,tag+"-follow");
                Follow("");Seek(0);
                var first=JObject.Parse(File.ReadAllText(Path.Combine(folder,"chunk-0.json")))["frames"][0]["full"];
                foreach(var side in new[]{"A","E"})
                {
                    RotateReplayTeam();
                    Require(replayTeam==side,"team");
                    var allowed=first["visibleTeams165"][side].Values<string>().ToArray();
                    Require(localView.units.Length>0 && localView.units.All(x=>allowed.Contains(x.id)),"fog");
                    Require(localView.units.Concat(localView.roster).All(x=>string.IsNullOrEmpty(x.hex254?.token) &&
                        (x.hex254?.cards==null || x.hex254.cards.Length==0)),"offer leak");
                    Debug.Log("REPLAY21_VIEW "+name+" "+side+" units="+localView.units.Length+" of "+first["units"].Count());
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(root,tag+"-"+side);
                }
                RotateReplayTeam();Require(replayTeam=="all","all");
                if(name=="objective.arkreplay")
                {
                    var marks=replayInfo.markers;
                    Require(marks.Any(x=>x.type=="heroKill36") && marks.Any(x=>x.type=="towerDestroyed") && marks.Any(x=>x.type=="end"),"markers");
                    foreach(var group in marks.GroupBy(x=>new{x.type,x.time}))
                    {
                        var mark=group.First();
                        SeekMarker(mark);
                        Require(localView.events.Count(x=>x.type==mark.type && Mathf.Abs(x.time-mark.time)<.003f)==group.Count(),"event "+mark.type);
                        Debug.Log("REPLAY21_MARK "+mark.type+" "+mark.time+" count="+group.Count()+" seek="+replayTime);
                    }
                    Require(localView.winner=="A" && ReplayStatus21C()=="蓝方胜 · 00:12","winner");
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(root,tag+"-win");
                }
                Seek(4.7f);
                replaySpeed=3;
                ToggleReplayPause();
                float until=Time.realtimeSinceStartup+4;
                while(replayTime<5.35f && Time.realtimeSinceStartup<until && playingReplay!=null)yield return null;
                Require(playingReplay!=null && activeChunk>=1 && replayTime>=5.35f,"2x play");
                ToggleReplayPause();
                Seek(replayInfo.duration);
                Require(pausedReplay,"end");
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(root,tag+"-end");
                Debug.Log("REPLAY21_FILE "+name+" seconds="+replayInfo.duration+" winner="+localView.winner+" markers="+replayInfo.markers.Length);
                ReplayReturn();
                Require(library && records.Length==counter,"return");
                LoadReplay(folder);
                Require(playingReplay==folder && replayTime==0 && followId=="" && !pausedReplay,"reopen");
                ReplayReturn();
                yield return null;
            }
            // Failed imports must not change the published library or prevent selecting a good replay.
            string good=records[0];
            string sample=Path.Combine(inputs,"localB/official.arkreplay");
            string broken=Path.Combine(root,"missing-part.arkreplay");
            var testInput=JObject.Parse(File.ReadAllText(sample));
            testInput["chunks"].Last.Remove();
            File.WriteAllText(broken,testInput.ToString(Newtonsoft.Json.Formatting.None));
            yield return StartCoroutine(ReplayTransfer(broken));
            Require(replayMessage.Contains("分段") && records.Length==counter,"reject incomplete");
            yield return StartCoroutine(ReplayTransfer(sample));
            Require(replayMessage.Contains("已在") && records.Length==counter,"reject duplicate");
            testInput=JObject.Parse(File.ReadAllText(sample));
            string cancelled=Path.Combine(root,"cancel.arkreplay");
            File.WriteAllText(cancelled,testInput.ToString(Newtonsoft.Json.Formatting.Indented));
            var job=StartCoroutine(ReplayTransfer(cancelled));
            Require(replayTransfer!=null,"cancel handle");
            replayTransfer.Cancel();
            yield return job;
            Require(replayMessage.Contains("已取消"),"cancel transfer");
            OpenLibrary();
            Require(records.Length==counter && !Directory.EnumerateDirectories(Path.Combine(replayTestRoot21C,".incoming")).Any(),"rollback");
            LoadReplay(good);
            Require(playingReplay==good && localView.units.Length>0,"play good after rollback");
            ReplayReturn();
            Debug.Log("REPLAY21_ROLLBACK missing duplicate cancelled reopen");
            // Use Unity's real fixed-step rules, chunk drain, writer, final metadata and menu export.
            options.record=true;options.hero="chen";options.map="prts-duel149h";options.team="A";
            options.unlocked=false;options.training=false;options.trial=false;
            localMatch.Begin(options);
            StartRecording();
            var native=recording;
            for(int i=0;i<54;i++)
            {
                localMatch.Step(5);WriteReplayPart(5);
                if(i%8==0)yield return null;
            }
            FinishRecording();
            options.record=false;
            Require(File.Exists(Path.Combine(native,"meta.json")),"native save");
            string file=Path.Combine(root,"Unity-21C.arkreplay");
            yield return StartCoroutine(ReplayTransfer(file,native));
            Require(File.Exists(file),"export");
            OpenLibrary();LoadReplay(native);
            Require(playingReplay==native,"native play");
            Seek(11f);
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(root,"native");
            Debug.Log("REPLAY21_NATIVE seconds="+replayInfo.duration+" segments="+replayInfo.chunks.Length);
            ReplayReturn();
            yield return StartCoroutine(ReplayTransfer(file));
            Require(records.Length==counter+2,"roundtrip");
            LoadReplay(recentReplay);
            Require(playingReplay!=null,"roundtrip play");
            Seek(11f);
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(root,"roundtrip");
            ReplayReturn();
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(root,"final");
        }
    }
}
#endif
