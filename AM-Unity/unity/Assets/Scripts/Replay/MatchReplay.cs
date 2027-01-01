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
        GUIStyle timelineThumb;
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
        void OpenLibrary(string root=null)
        {
            root??=ReplayRoot;
            records=Directory.Exists(root)?Directory.GetDirectories(root)
                .Where(p=>File.Exists(Path.Combine(p,"meta.json"))).OrderByDescending(p=>p).ToArray():Array.Empty<string>();
            selectScroll=Vector2.zero;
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
                battlefield=new Battlefield(arenaCamera,map,arena.Texture){Overview=true,ReduceFlashes=LessFlash,MinimapMedia=media};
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
        void DrawReplayLibrary(float width,float height)
        {
            DeploymentStyles();
            BoardBackdrop(new Rect(0,0,width,height));
            float w=Mathf.Min(width-20,822);
            var panel=new Rect((width-w)*.5f,16,w,height-32);
            HallPanel(panel);
            var banner=new Rect(panel.x+1,panel.y+1,w-2,47);
            DeployFill(banner,HallInk);
            HallIcon(new Rect(panel.x+9,panel.y+4,38,38),4);
            SkyText(new Rect(panel.x+55,panel.y,w-375,46),"本机录像库   ·   "+records.Length+" 场",17,Ivory,LeftText);
            if(RuleSwitch(new Rect(panel.xMax-307,panel.y+5,160,36),"录制后续对局",options.record))ToggleRecording();
            if(DeployButton(new Rect(panel.xMax-127,panel.y+6,120,34),"返回大厅") || MenuEscape())
            {
                if(MenuEscape())Event.current.Use();
                library=false;
                return;
            }
            if(records.Length==0)
            {
                DrawMark(SkySquare(panel.center-Vector2.up*40,64),Mark.Replay,Muted);
                SkyText(new Rect(panel.x,panel.center.y+20,w,32),options.record?"暂无本机录像":"尚未启用录像",19,HallInk);
                SkyText(new Rect(panel.x,panel.center.y+59,w,24),options.record?
                    "录制已开启。本地对局或房主对局结束后，可在此回放。":
                    "打开右上角的录制开关，下次对局结束后即可在此回放。",13,HallGray,bold:false);
                return;
            }
            const float row=55;
            var list=new Rect(panel.x+11,panel.y+57,w-22,panel.height-68);
            var view=DeckScrollTrack(list,records.Length*row,ref selectScroll,12);
            selectScroll=GUI.BeginScrollView(view,selectScroll,new Rect(0,0,view.width,records.Length*row),
                false,false,GUIStyle.none,GUIStyle.none);
            for(int i=0;i<records.Length;i++)
            {
                var r=new Rect(0,i*row,view.width,row-5);
                if(!DeploymentRowVisible(r,selectScroll.y,view.height))continue;
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)) {LoadReplay(records[i]);break;}
                if(Event.current.type!=EventType.Repaint)continue;
                bool hover=!TouchInterface && r.Contains(Event.current.mousePosition);
                DeployFill(r,hover?new Color32(191,229,241,255):HallLine);
                SkyText(new Rect(0,r.y,54,r.height),(i+1).ToString("00"),14,HallBlue);
                string name=Path.GetFileName(records[i]);
                string title=name;
                if(name.Length>=15 && DateTime.TryParseExact(name.Substring(0,15),"yyyyMMdd-HHmmss",
                    System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.AssumeUniversal,out var start))
                    title=start.ToLocalTime().ToString("yyyy-MM-dd    HH:mm:ss");
                SkyText(new Rect(59,r.y+3,r.width-190,24),title,15,HallInk,LeftText);
                string subtitle=name==title?"本机录像":"录像编号   "+name.Substring(name.LastIndexOf('-')+1);
                SkyText(new Rect(59,r.y+25,r.width-190,20),subtitle,12,HallGray,LeftText,false);
                var play=new Rect(r.xMax-101,r.y+8,91,r.height-16);
                Glass(play,hover?Ink:CoolSelection,4);
                GUI.Label(play,"播放",depActive);
            }
            GUI.EndScrollView();
        }

        static string PlaybackTime(float t)
        {
            int seconds=Mathf.Max(0,Mathf.FloorToInt(t));
            return $"{seconds/60:00}:{seconds%60:00}";
        }

        float Timeline(Rect bar,float current,float duration)
        {
            if(duration<=0)return current;
            timelineThumb??=new GUIStyle(GUIStyle.none){fixedWidth=14,fixedHeight=18};
            float next=GUI.HorizontalSlider(bar,current,0,duration,GUIStyle.none,timelineThumb);
            var track=new Rect(bar.x+7,bar.center.y-2,bar.width-14,4);
            float ratio=Mathf.Clamp01(next/duration);
            Glass(track,Line,2);
            track.width*=ratio;
            Glass(track,DockMint,2);
            Glass(new Rect(track.xMax-6,bar.center.y-6,12,12),Color.white,6);
            return next;
        }

        void DrawReplay(float width,float height)
        {
            if(library){DrawReplayLibrary(width,height);return;}
            PrepareBattleStyles();
            var markers=replayInfo.markers;
            bool events=replayTeam=="all" && markers?.Length>0;
            float top=events?97:65;
            DeployFill(new Rect(0,0,width,top),BattlePaper);
            float step=(width-114)/8;
            Rect Button(int index,int slots=1)=>new Rect(6+index*step,5,step*slots-5,32);
            if(BattleButton(Button(0),pausedReplay?"播放":"暂停",true))
            {
                pausedReplay=!pausedReplay;
                if(pausedReplay)media.Reset();
                else if(replayTime>=replayInfo.duration)Seek(0);
                else media.Prime(localView,followId);
            }
            if(BattleButton(Button(1),"−10 秒"))Seek(replayTime-10);
            if(BattleButton(Button(2),"+10 秒"))Seek(replayTime+10);
            if(BattleButton(Button(3),ReplaySpeeds[replaySpeed]+"×"))replaySpeed=(replaySpeed+1)%ReplaySpeeds.Length;
            if(BattleButton(Button(4,2),replayTeam=="all"?"视野 · 全图":replayTeam=="A"?"视野 · 蓝方":"视野 · 红方"))
            {
                replayTeam=replayTeam=="all"?"A":replayTeam=="A"?"E":"all";
                Seek(replayTime);
            }
            if(BattleButton(new Rect(width-99,5,93,32),"返回大厅") || MenuEscape())
            {
                if(MenuEscape())Event.current.Use();
                CloseLocal();
                return;
            }
            if(localView==null)return;
            var followed=Array.Find(localView.units,u=>u.id==followId);
            string name=followed==null?null:BattleHero(followed.hero)?.name??followed.hero;
            if(BattleButton(Button(6,2),name==null?"镜头 · 全图":"跟随 · "+name))
            {
                var heroes=Array.FindAll(localView.units,u=>u.kind=="hero");
                int next=Array.FindIndex(heroes,u=>u.id==followId)+1;
                Follow(next<heroes.Length?heroes[next].id:"");
            }
            float time=Timeline(new Rect(6,39,width-140,24),replayTime,replayInfo.duration);
            if(Math.Abs(time-replayTime)>.001f)Seek(time);
            BattleLabel(new Rect(width-133,39,127,24),PlaybackTime(replayTime)+" / "+PlaybackTime(replayInfo.duration),battleKey,BattleGold);
            if(events && replayTeam=="all")
            {
                // The recording's marker index is an omniscient observer feature.
                var previous=Array.FindLast(markers,m=>m.time<replayTime-.1f);
                var next=Array.Find(markers,m=>m.time>replayTime+.1f);
                if(previous!=null && BattleButton(new Rect(6,64,width/2-9,27),"上一事件 · "+MarkerLabel(previous)))Seek(previous.time);
                if(next!=null && BattleButton(new Rect(width/2+3,64,width/2-9,27),"下一事件 · "+MarkerLabel(next)))Seek(next.time);
            }
            var area=new Rect(0,top,width,height-top-4);
            TrainingViewport(area);
            battlefield.Overlay(area,ColorTeam,followId,null,true,(_,unit)=>{
                if(unit?.kind=="hero")Follow(unit.id);
            },minimap:MiniRect(area));
        }
    }
}
