#if UNITY_STANDALONE_WIN
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        string soakRecordingRoot;

        // Sample the two independent guest streams, not a fresh view requested
        // from the host. Hold only primitive unit data to avoid retaining full
        // snapshots and influencing long-run memory measurements.
        sealed class SoakRecording
        {
            public string Folder,Winner;
            public int Ticks;
            readonly List<Sample> samples=new List<Sample>();
            int nextA=2,nextE=2;

            struct VisibleUnit
            {
                public string id,team;
                public bool alive;
                public float hp,x,z;
                public int level;
            }
            sealed class Sample
            {
                public int tick;
                public string team,winner;
                public VisibleUnit[] units;
                public WorldEffect[] vision,fields,shots,charges;
            }

            public void Observe(string team,Snapshot frame)
            {
                int tick=Mathf.RoundToInt(frame.time*EmbeddedMatch.RoomHz);
                // Recordings capture at 10 Hz, plus the terminal frame even
                // when the final hit occurs between two normal capture times.
                if(string.IsNullOrEmpty(frame.winner) && (tick%4!=0 || tick<(team=="A"?nextA:nextE)))return;
                if(team=="A")nextA=tick+200;
                else nextE=tick+200;
                samples.Add(new Sample{
                    tick=tick,team=team,winner=frame.winner,vision=frame.vision,fields=frame.fields23,
                    shots=frame.flyingProjectiles195,charges=frame.vivianaProjectiles196,
                    units=Array.ConvertAll(frame.units,u=>new VisibleUnit{
                        id=u.id,team=u.team,alive=u.alive,hp=u.hp,x=u.x,z=u.z,level=u.level})
                });
            }

            static void Require(bool ok,string message)
            {
                if(!ok)throw new InvalidDataException("Room recording: "+message);
            }

            static void Compare(Sample live,Snapshot replay)
            {
                string key=live.team+" tick "+live.tick+" ";
                Require(replay!=null && Mathf.RoundToInt(replay.time*EmbeddedMatch.RoomHz)==live.tick &&
                    (live.winner??"")==(replay.winner??""),key+"clock or winner");
                Require(replay.units.Length==live.units.Length,key+"visible unit count");
                var index=new Dictionary<string,Unit>();
                foreach(var u in replay.units)index.Add(u.id,u);
                foreach(var u in live.units)
                {
                    Require(index.TryGetValue(u.id,out var v) && index.Remove(u.id),key+"missing "+u.id);
                    if(v.team!=u.team || v.hp!=u.hp || v.alive!=u.alive || v.x!=u.x || v.z!=u.z || v.level!=u.level)
                        throw new InvalidDataException("Room recording: "+key+u.id+
                            $" live={u.team},{u.hp:R},{u.alive},{u.x:R},{u.z:R},{u.level}"+
                            $" replay={v.team},{v.hp:R},{v.alive},{v.x:R},{v.z:R},{v.level}");
                }
                Require(SameEffects(live.vision,replay.vision),key+"vision");
                Require(SameEffects(live.fields,replay.fields23),key+"fields");
                Require(SameEffects(live.shots,replay.flyingProjectiles195),key+"projectiles");
                Require(SameEffects(live.charges,replay.vivianaProjectiles196),key+"charged shots");
            }

            [Serializable] sealed class RecordingMeta
            {
                public bool complete;
                public string winner,mode;
                public float duration;
                public Chunk[] chunks;
                public Seat[] roster;
            }
            [Serializable] sealed class Chunk
            {
                public int index,count;
                public float start,end;
            }

            public IEnumerable<int> Verify(int game)
            {
                string json=File.ReadAllText(Path.Combine(Folder,"meta.json"));
                var meta=JsonUtility.FromJson<RecordingMeta>(json);
                Require(meta.complete && meta.mode=="unity" && (meta.winner??"")==(Winner??"") &&
                    meta.roster?.Length==10 && Mathf.RoundToInt(meta.duration*EmbeddedMatch.RoomHz)==Ticks,"metadata");
                using var reader=new EmbeddedMatch();
                var map=reader.OpenReplay(json);
                Require(map.GardenSanctuary && map.brushes.Length==30,"map");
                samples.Sort((a,b)=>a.tick.CompareTo(b.tick));
                int frames=0,last=-1,next=0,blue=0,red=0,units=0;
                long bytes=0;
                for(int i=0;i<meta.chunks.Length;i++)
                {
                    var chunk=meta.chunks[i];
                    int first=Mathf.RoundToInt(chunk.start*EmbeddedMatch.RoomHz),end=Mathf.RoundToInt(chunk.end*EmbeddedMatch.RoomHz);
                    Require(chunk.index==i && chunk.count>0 && chunk.count<=50 &&
                        (i==0?first==0:first>=last && first-last<=4) && end>=first,"chunk "+i);
                    string path=Path.Combine(Folder,"chunk-"+i+".json");
                    bytes+=new FileInfo(path).Length;
                    reader.ReadChunk(File.ReadAllText(path));
                    frames+=chunk.count;
                    last=end;
                    while(next<samples.Count && samples[next].tick<=end)
                    {
                        var sample=samples[next++];
                        Require(sample.tick>=first,"sample outside chunk "+i);
                        // Query just inside the 100 ms frame to avoid rounding a
                        // long float timestamp down across an exact JS boundary.
                        Compare(sample,reader.ReplayFrame(sample.tick/(float)EmbeddedMatch.RoomHz+.002f,sample.team));
                        if(sample.team=="A")blue++;else red++;
                        units+=sample.units.Length;
                    }
                    yield return i;
                }
                Require(last==Ticks && next==samples.Count && blue>=Math.Max(1,Ticks/400) &&
                    red>=Math.Max(1,Ticks/400),"incomplete sample sequence");
                var final=reader.ReplayFrame(Ticks/(float)EmbeddedMatch.RoomHz+.002f);
                Require(Mathf.RoundToInt(final.time*EmbeddedMatch.RoomHz)==Ticks && (final.winner??"")==(Winner??""),"terminal state");
                if(!string.IsNullOrEmpty(Winner))
                {
                    string core=Winner=="A"?"baseE":"baseA";
                    Require(samples.Exists(s=>s.tick==Ticks && s.team=="A" && s.winner==Winner) &&
                        samples.Exists(s=>s.tick==Ticks && s.team=="E" && s.winner==Winner),"guest verdict");
                    Require(Array.Exists(final.units,u=>u.id==core && !u.alive && u.hp==0) &&
                        Array.FindAll(final.events,e=>e.type=="end").Length==1,"terminal core or end event");
                }
                string result=string.IsNullOrEmpty(Winner)?"open":Winner;
                Debug.Log($"SOAK_REPLAY_PASS game={game} layout={map.unityJungle} team={result} ticks={Ticks} "+
                    $"chunks={meta.chunks.Length} frames={frames} blue={blue} red={red} units={units} bytes={bytes}");
            }
        }
    }
}
#endif
