using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        [Serializable] class ChunkInfo { public int index; public float start,end; }
        [Serializable] class Marker { public string type; public float time; }
        [Serializable] class ReplayInfo { public float duration; public ChunkInfo[] chunks; public Marker[] markers; }
        string recording, playingReplay;
        int activeChunk;
        ReplayChunkWriter replayWriter;
        float replayTime;
        static readonly float[] ReplaySpeeds={.25f,.5f,1f,2f,4f};
        int replaySpeed;
        string replayTeam,followId;
        string ColorTeam => replayTeam=="E"?"E":"A";
        bool pausedReplay,library;
        string[] records=Array.Empty<string>();
        ReplayInfo replayInfo;
        static string replayTestRoot21C;
        static string ReplayRoot => replayTestRoot21C ?? Path.Combine(Application.persistentDataPath,"replays");

        void StartRecording()
        {
            if(!options.record)return;
            string root=ReplayRoot;
#if UNITY_STANDALONE_WIN
            // Player tests write to their own run directory and never populate the user's library.
            if(soakRecordingRoot!=null)root=soakRecordingRoot;
#endif
            recording=Path.Combine(root,DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,6));
            Directory.CreateDirectory(recording);
            replayWriter=new ReplayChunkWriter(recording);
        }
        // On Windows this runs on the VM owner, with no Unity object access.
        // FinishReplay waits behind its last queued step before the final drain.
        void WriteReplayPart(int budget)
        {
            string part=localMatch.DrainReplayPart(budget);
            if(part.Length!=0)replayWriter.Append(part);
        }
        void FinishRecording()
        {
            if(recording==null)return;
            try
            {
                using(var writer=replayWriter)
                {
                    string meta=localMatch.FinishReplay();
                    localMatch.ArchiveStep=null;
                    string part;
                    while((part=localMatch.DrainReplayPart(5)).Length!=0)writer.Append(part);
                    if(!string.IsNullOrEmpty(meta))writer.Complete(meta);
                }
            }catch(Exception e){Debug.LogError("Replay save: "+e.Message);}
            finally{recording=null;replayWriter=null;}
        }
        void OpenLibrary()
        {
            try
            {
                records=Directory.Exists(ReplayRoot)?Directory.GetDirectories(ReplayRoot)
                    .Where(p=>File.Exists(Path.Combine(p,"meta.json")))
                    .OrderByDescending(p=>p==recentReplay).ThenByDescending(Directory.GetCreationTimeUtc).ToArray():Array.Empty<string>();
            }
            catch(Exception e){records=Array.Empty<string>();replayMessage=ReplayIssue(e);}
            replayTitles=Array.ConvertAll(records,ReplayArchiveTitle);
            library=true;
        }
        void LoadReplay(string folder)
        {
            try
            {
                string meta=ReplayExchangeFile.ReadLocal(Path.Combine(folder,"meta.json"));
                var info=JsonUtility.FromJson<ReplayInfo>(meta);
                var map=localMatch.OpenReplay(meta);
                if(info?.chunks==null||info.chunks.Length==0)throw new InvalidDataException("缺少回放分段");
                for(int i=0;i<info.chunks.Length;i++)
                    if(info.chunks[i]==null || info.chunks[i].index!=i || !File.Exists(Path.Combine(folder,"chunk-"+i+".json")))
                        throw new InvalidDataException("回放分段缺失或错序");
                arena.Configure(map);
                battlefield=new Battlefield(arenaCamera,map,arena.Texture){Overview=true,MinimapMedia=media};
                replaySpeed=2;replayTeam="all";followId="";
                library=false;playingReplay=folder;replayInfo=info;activeChunk=-1;pausedReplay=false;Seek(0);
            }catch(Exception e){ReplayReturn(ReplayIssue(e));}
        }
        int ChunkAt(float time) => Mathf.Max(0,Array.FindLastIndex(replayInfo.chunks,c=>c.start<=time+.00001f));
        void Seek(float t,bool continuous=false)
        {
            try {ReadReplayAt(t,continuous);}
            catch(Exception e){ReplayReturn(ReplayIssue(e));}
        }
        void ReadReplayAt(float t,bool continuous)
        {
            replayTime=Mathf.Clamp(t,0,replayInfo.duration);
            int target=ChunkAt(replayTime);
            int start=continuous?activeChunk+1:ChunkAt(replayInfo.chunks[target].start-6);
#if UNITY_STANDALONE_WIN
            // ashReadChunk retains the previous six seconds for consecutive chunks.
            // On a forward jump, feed only the missing suffix of that window.
            if(!continuous && target>activeChunk && activeChunk>=start)start=activeChunk+1;
#endif
            // A seek within the same chunk can reuse its existing history.
            if(target!=activeChunk)
                for(int i=start;i<=target;i++)
                {
                    int index=replayInfo.chunks[i].index;
                    localMatch.ReadChunk(ReplayExchangeFile.ReadLocal(Path.Combine(playingReplay,"chunk-"+index+".json")));
                    activeChunk=i;
                }
            var frame=localMatch.ReplayFrame(replayTime,replayTeam,continuous?localView?.time??-1:-1);
            if(frame==null)
            {
                if(replayTime>=replayInfo.duration){pausedReplay=true;media.Reset();}
                return;
            }
            localView=frame;
            if(!continuous)battlefield.ResetPresentation();
            if(!Array.Exists(frame.units,u=>u.id==followId))followId="";
            battlefield.Overview=followId.Length==0;
            battlefield.SyncProjected57(frame,ColorTeam,followId,replayTeam);
            if(continuous)media.Play(frame,followId);
            else if(pausedReplay)media.Reset();
            else media.Prime(frame,followId);
            if(replayTime>=replayInfo.duration){pausedReplay=true;media.Reset();}
        }
        void Follow(string id)
        {
            followId=id;
            battlefield.Overview=id.Length==0;
            battlefield.SyncProjected57(localView,ColorTeam,id,replayTeam);
            if(!pausedReplay)media.Prime(localView,id);
        }
        // Official recordings can stamp events one simulation tick before the frame carrying them.
        // Advance only a marker jump; never skew the timeline, a normal seek or the end result.
        void SeekMarker(Marker mark)
        {
            Seek(mark.time);
            if(playingReplay==null || localView==null || mark.time>=replayInfo.duration)return;
            if(!Array.Exists(localView.events??Array.Empty<CombatEvent>(),e=>e.type==mark.type && Mathf.Abs(e.time-mark.time)<.003f))
                Seek(Mathf.Min(mark.time+.101f,replayInfo.duration));
        }
        static string MarkerLabel(Marker marker)
        {
            switch(marker.type)
            {
                case "heroKill36":return "击败干员";
                case "towerDestroyed":return "摧毁防御塔";
                case "end":return "对局结束";
                default:return "击败地图目标";
            }
        }
        // Commands act on the replay clock only. A seek reseeds effects and
        // audio through the same path as a click, without a second tick.
        bool ReplayKey54(Func<KeyCode,bool> pressed)
        {
            if(playingReplay==null || replayInfo==null || localView==null || battlefield==null ||
               !PcBattle53 || pcBlurred || library || ControlsOpen || settingsPage19A || frontTransition ||
               storeTextFocused || !string.IsNullOrEmpty(Input.compositionString))return false;
            if(pressed(KeyCode.Escape))
            {
                if(!string.IsNullOrEmpty(followId))Follow("");
                return true;
            }
            if(pressed(KeyCode.Space) && Plain53()){ToggleReplayPause();return true;}
            bool back=pressed(KeyCode.LeftBracket),ahead=pressed(KeyCode.RightBracket);
            if(back==ahead || !Plain53())return false;
            Seek(replayTime+(ahead?10:-10));
            return true;
        }
        void ToggleReplayPause()
        {
            pausedReplay=!pausedReplay;
            if(pausedReplay)media.Reset();
            else if(replayTime>=replayInfo.duration)Seek(0);
            else media.Prime(localView,followId);
        }
        void RotateReplayTeam()
        {
            replayTeam=replayTeam=="all"?"A":replayTeam=="A"?"E":"all";
            Seek(replayTime);
        }
        static string ReplayClock(float time)
        {
            int t=Mathf.FloorToInt(time+.00001f);
            return $"{t/60:D2}:{t%60:D2}";
        }
        string ReplayStatus21C()
        {
            string end=ReplayClock(replayInfo.duration);
            if(replayTime<replayInfo.duration)return ReplayClock(replayTime)+" / "+end;
            return (localView.winner=="A"?"蓝方胜":localView.winner=="E"?"红方胜":"回放结束")+" · "+end;
        }
        void DrawReplay(float width,float height)
        {
            if(library){DrawReplayArchive(height);return;}
            GUILayout.BeginHorizontal();
            bool pause=GUILayout.Button(pausedReplay?"播放":"暂停",GUILayout.Width(55));
            bool back=GUILayout.Button("−10 秒");
            bool ahead=GUILayout.Button("+10 秒");
            if(GUILayout.Button(ReplaySpeeds[replaySpeed]+"×"))replaySpeed=(replaySpeed+1)%ReplaySpeeds.Length;
            bool side=GUILayout.Button(replayTeam=="all"?"视野 · 全图":replayTeam=="A"?"视野 · 蓝方":"视野 · 红方");
            var followed=Array.Find(localView.units,u=>u.id==followId);
            if(GUILayout.Button(followed==null?"镜头 · 全图":"跟随 · "+followed.hero))
            {
                var heroes=Array.FindAll(localView.units,u=>u.kind=="hero");
                int next=Array.FindIndex(heroes,u=>u.id==followId)+1;
                Follow(next<heroes.Length?heroes[next].id:"");
            }
            GUILayout.Label(ReplayStatus21C(),GUILayout.Width(126));
            bool exit=GUILayout.Button("录像库",GUILayout.Width(70));
            GUILayout.EndHorizontal();
            if(exit){ReplayReturn();return;}
            if(side)RotateReplayTeam();
            else if(pause)ToggleReplayPause();
            else if(back || ahead)Seek(replayTime+(ahead?10:-10));
            if(playingReplay==null)return;
            float time=GUILayout.HorizontalSlider(replayTime,0,replayInfo.duration);
            if(Math.Abs(time-replayTime)>.001f)Seek(time);
            if(playingReplay==null)return;
            float top=60;
            var markers=replayInfo.markers;
            if(markers!=null && markers.Length>0)
            {
                // The recording's marker index is an omniscient observer feature.
                if(replayTeam=="all")
                {
                    var previous=Array.FindLast(markers,m=>m.time<replayTime-.12f);
                    var next=Array.Find(markers,m=>m.time>replayTime+.1f);
                    GUILayout.BeginHorizontal();
                    if(previous!=null && GUILayout.Button("上一事件 · "+MarkerLabel(previous)))SeekMarker(previous);
                    if(next!=null && GUILayout.Button("下一事件 · "+MarkerLabel(next)))SeekMarker(next);
                    GUILayout.EndHorizontal();
                    top+=25;
                }
            }
            if(playingReplay==null)return;
            var area=new Rect(0,top,width,height-top-4);
            battlefield.Viewport(new Rect(14/(width+28),16/(height+24),width/(width+28),area.height/(height+24)));
            battlefield.Overlay(area,ColorTeam,followId,null,true,(_,unit)=>{
                if(unit?.kind=="hero")Follow(unit.id);
            },minimap:MiniRect(area));
        }
    }
}
