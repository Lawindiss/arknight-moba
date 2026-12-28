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
        static string ReplayRoot => Path.Combine(Application.persistentDataPath,"replays");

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
            records=Directory.Exists(ReplayRoot)?Directory.GetDirectories(ReplayRoot)
                .Where(p=>File.Exists(Path.Combine(p,"meta.json"))).OrderByDescending(p=>p).ToArray():Array.Empty<string>();
            library=true;
        }
        void LoadReplay(string folder)
        {
            try
            {
                string meta=File.ReadAllText(Path.Combine(folder,"meta.json"));
                var info=JsonUtility.FromJson<ReplayInfo>(meta);
                var map=localMatch.OpenReplay(meta);
                if(info?.chunks==null||info.chunks.Length==0)throw new InvalidDataException("Empty replay");
                arena.Configure(map);
                battlefield=new Battlefield(arenaCamera,map,arena.Texture){Overview=true,MinimapMedia=media};
                replaySpeed=2;replayTeam="all";followId="";
                library=false;playingReplay=folder;replayInfo=info;activeChunk=-1;pausedReplay=false;Seek(0);
            }catch(Exception e){CloseLocal();notice=e.Message;}
        }
        int ChunkAt(float time) => Mathf.Max(0,Array.FindLastIndex(replayInfo.chunks,c=>c.start<=time+.00001f));
        void Seek(float t,bool continuous=false)
        {
            replayTime=Mathf.Clamp(t,0,replayInfo.duration);
            int target=ChunkAt(replayTime);
            int start=continuous?activeChunk+1:ChunkAt(replayInfo.chunks[target].start-6);
            // A seek within the same chunk can reuse its existing history.
            if(target!=activeChunk)
                for(int i=start;i<=target;i++)
                {
                    int index=replayInfo.chunks[i].index;
                    localMatch.ReadChunk(File.ReadAllText(Path.Combine(playingReplay,"chunk-"+index+".json")));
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
            battlefield.Sync(frame,ColorTeam,followId);
            if(continuous)media.Play(frame,followId);
            else if(pausedReplay)media.Reset();
            else media.Prime(frame,followId);
            if(replayTime>=replayInfo.duration){pausedReplay=true;media.Reset();}
        }
        void Follow(string id)
        {
            followId=id;
            battlefield.Overview=id.Length==0;
            battlefield.Sync(localView,ColorTeam,id);
            if(!pausedReplay)media.Prime(localView,id);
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
        void DrawReplay(float width,float height)
        {
            if(library)
            {
                GUILayout.Label("本机录像");
                if(GUILayout.Button("返回",GUILayout.Width(75)))library=false;
                selectScroll=GUILayout.BeginScrollView(selectScroll,GUILayout.Height(height-80));
                foreach(var folder in records)if(GUILayout.Button(Path.GetFileName(folder)))LoadReplay(folder);
                GUILayout.EndScrollView();return;
            }
            GUILayout.BeginHorizontal();
            if(GUILayout.Button(pausedReplay?"播放":"暂停",GUILayout.Width(55)))
            {
                pausedReplay=!pausedReplay;
                if(pausedReplay)media.Reset();
                else if(replayTime>=replayInfo.duration)Seek(0);
                else media.Prime(localView,followId);
            }
            if(GUILayout.Button("−10 秒"))Seek(replayTime-10);
            if(GUILayout.Button("+10 秒"))Seek(replayTime+10);
            if(GUILayout.Button(ReplaySpeeds[replaySpeed]+"×"))replaySpeed=(replaySpeed+1)%ReplaySpeeds.Length;
            if(GUILayout.Button(replayTeam=="all"?"视野 · 全图":replayTeam=="A"?"视野 · 蓝方":"视野 · 红方"))
            {
                replayTeam=replayTeam=="all"?"A":replayTeam=="A"?"E":"all";
                Seek(replayTime);
            }
            var followed=Array.Find(localView.units,u=>u.id==followId);
            if(GUILayout.Button(followed==null?"镜头 · 全图":"跟随 · "+followed.hero))
            {
                var heroes=Array.FindAll(localView.units,u=>u.kind=="hero");
                int next=Array.FindIndex(heroes,u=>u.id==followId)+1;
                Follow(next<heroes.Length?heroes[next].id:"");
            }
            GUILayout.Label(Mathf.FloorToInt(replayTime)+" / "+Mathf.CeilToInt(replayInfo.duration)+" s");
            if(GUILayout.Button("退出",GUILayout.Width(50)))CloseLocal();
            GUILayout.EndHorizontal();
            if(playingReplay==null)return;
            float time=GUILayout.HorizontalSlider(replayTime,0,replayInfo.duration);
            if(Math.Abs(time-replayTime)>.001f)Seek(time);
            float top=60;
            var markers=replayInfo.markers;
            if(markers!=null && markers.Length>0)
            {
                // The recording's marker index is an omniscient observer feature.
                if(replayTeam=="all")
                {
                    var previous=Array.FindLast(markers,m=>m.time<replayTime-.1f);
                    var next=Array.Find(markers,m=>m.time>replayTime+.1f);
                    GUILayout.BeginHorizontal();
                    if(previous!=null && GUILayout.Button("上一事件 · "+MarkerLabel(previous)))Seek(previous.time);
                    if(next!=null && GUILayout.Button("下一事件 · "+MarkerLabel(next)))Seek(next.time);
                    GUILayout.EndHorizontal();
                    top+=25;
                }
            }
            var area=new Rect(0,top,width,height-top-4);
            battlefield.Viewport(new Rect(14/(width+28),16/(height+24),width/(width+28),area.height/(height+24)));
            battlefield.Overlay(area,ColorTeam,followId,null,true,(_,unit)=>{
                if(unit?.kind=="hero")Follow(unit.id);
            },minimap:MiniRect(area));
        }
    }
}
