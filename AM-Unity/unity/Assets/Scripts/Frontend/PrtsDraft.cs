using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static readonly Color DraftBlue = new Color32(46,205,255,255);
        static readonly Color DraftRed = new Color32(255,92,95,255);
        static readonly Color DraftBase = new Color32(17,23,30,255);
        static readonly Color DraftWhite = new Color32(232,237,240,255);
        static Color DraftTone(string side) => side=="E"?DraftRed:DraftBlue;
        readonly List<ContentEntry> draftRows=new List<ContentEntry>(48);
        string prtsDraftId,draftFocus;
        int draftFilter,draftRevision;
        Vector2 draftScroll;
        GUIStyle draftNumber,draftHeading,draftSub,draftName;
        ContentEntry DraftEntry(string key)
        {
            if(!string.IsNullOrEmpty(key))
                foreach(var op in (frontCatalog??BattleCatalog).heroes)
                    if(op.id==key)return op;
            return null;
        }
        static bool DraftContains(string[] entries,string key) => entries!=null && Array.IndexOf(entries,key)>=0;
        bool IsDraftEligible(ContentEntry entry)
        {
            if(entry==null || RoomLeaders.Excluded(nativeRoom?.NoLeaders==true,entry.id) || DraftContains(draftView.systemBans149x,entry.id))return false;
            if(draftView.available!=null)return DraftContains(draftView.available,entry.id);
            return draftView.phase=="ban" || !entry.unavailable;
        }

        void RefreshDraftFocus(DraftSeat mine)
        {
            bool first=prtsDraftId!=draftView.id;
            if(!first && draftRevision==draftView.revision)return;
            if(first)
            {
                prtsDraftId=draftView.id;
                draftFocus=null;
                draftFilter=0;
                draftScroll=Vector2.zero;
                supportSlot=0;
            }
            draftRevision=draftView.revision;
            if(draftView.phase=="confirm" || draftView.phase=="complete")
            {
                draftFocus=mine?.hero;
                return;
            }
            // A preview is local. Never submit a changed or stale selection
            // on the next turn just because a bot took our previous choice.
            if(IsDraftEligible(DraftEntry(draftFocus)))return;
            draftFocus=null;
            if(draftView.phase=="pick" && IsDraftEligible(DraftEntry(options.hero)))draftFocus=options.hero;
        }

        // Windows BP only. Use a packaged <id>.wav or a local index of the project's
        // existing 2.5.4 sounds. Neither source is used for in-match voice lines.
        [Serializable] sealed class DraftAudioIndex { public DraftAudioRow[] rows; }
        [Serializable] sealed class DraftAudioRow { public string id,path; }
        readonly Dictionary<string,string> draftFiles21B=new Dictionary<string,string>();
        bool draftFilesLoaded21B;
        string voiceDraft21B,voicePick21B,pendingLock21B;
        int voiceGeneration21B;
        AudioSource draftSpeaker21B;
        string DraftSoundPath21B(string hero)
        {
            if(string.IsNullOrEmpty(hero) || hero.Length>48)return null;
            foreach(char c in hero)if(!char.IsLetterOrDigit(c) && c!='_')return null;
            string dir=System.IO.Path.Combine(Application.streamingAssetsPath,"DraftVoices");
            string local=System.IO.Path.Combine(dir,hero+".wav");
            if(System.IO.File.Exists(local))return local;
            if(!draftFilesLoaded21B)
            {
                draftFilesLoaded21B=true;
                string file=System.IO.Path.Combine(dir,"index.json");
                if(System.IO.File.Exists(file))
                {
                    try
                    {
                        var index=JsonUtility.FromJson<DraftAudioIndex>(System.IO.File.ReadAllText(file));
                        foreach(var entry in index?.rows??Array.Empty<DraftAudioRow>())
                        {
                            if(string.IsNullOrEmpty(entry?.id) || string.IsNullOrEmpty(entry.path) ||
                               !entry.path.EndsWith(".wav",StringComparison.OrdinalIgnoreCase))continue;
                            if(!Uri.TryCreate(entry.path,UriKind.Absolute,out var source) || !source.IsFile || source.IsUnc)continue;
                            draftFiles21B[entry.id]=source.LocalPath;
                        }
                    }
                    catch(Exception e){Debug.LogWarning("Local draft audio index: "+e.Message);}
                }
            }
            return draftFiles21B.TryGetValue(hero,out var path) && System.IO.File.Exists(path)?path:null;
        }

        void StopDraftSound21B()
        {
            StopDraftVoice25B();
            StopDraftCue25B();
        }
        void StopDraftVoice25B()
        {
            voiceGeneration21B++;
            voicePick21B=null;
            pendingLock21B=null;
            voiceDraft21B=null;
            ReleaseDraftClip25B(draftSpeaker21B);
        }

        void DraftSound21B(string hero)
        {
            if(!DraftAudible25B || draftView==null || string.IsNullOrEmpty(hero))return;
            // Each seat picks once per draft. Ignore the lock echo of a preview click.
            if(voiceDraft21B==draftView.id && voicePick21B==hero)return;
            StopDraftVoice25B();
            voiceDraft21B=draftView.id;voicePick21B=hero;
            var file=DraftSoundPath21B(hero);
            if(file!=null)StartCoroutine(LoadDraftSound21B(file,voiceGeneration21B));
        }

        // The Windows build does not include UnityWebRequestAudio. Read the project's
        // mono introductions or stereo cues off-thread. Ignore unrelated RIFF chunks.
        static (float[] samples,int rate) ReadDraftWave21B(string file,int channels=1)
        {
            using var stream=System.IO.File.OpenRead(file);
            if(stream.Length<44 || stream.Length>8*1024*1024)return default;
            using var reader=new System.IO.BinaryReader(stream);
            if(reader.ReadUInt32()!=0x46464952)return default;
            if(reader.ReadUInt32()!=stream.Length-8)return default;
            if(reader.ReadUInt32()!=0x45564157)return default;
            int rate=0;
            while(stream.Position+8<=stream.Length)
            {
                uint chunk=reader.ReadUInt32();
                int bytes=reader.ReadInt32();
                long end=stream.Position+bytes;
                if(bytes<0 || end>stream.Length)return default;
                if(chunk==0x20746d66 && bytes>=16)
                {
                    if(reader.ReadUInt16()!=1 || reader.ReadUInt16()!=channels)return default;
                    rate=reader.ReadInt32();
                    if(rate<8000 || rate>96000 || reader.ReadUInt32()!=rate*channels*2 ||
                       reader.ReadUInt16()!=channels*2 || reader.ReadUInt16()!=16)return default;
                }
                else if(chunk==0x61746164 && rate>0 && bytes>0 && bytes%(channels*2)==0)
                {
                    var raw=reader.ReadBytes(bytes);
                    if(raw.Length!=bytes)return default;
                    var pcm=new float[bytes/2];
                    for(int i=0;i<pcm.Length;i++)pcm[i]=BitConverter.ToInt16(raw,i*2)/32768f;
                    return (pcm,rate);
                }
                stream.Position=end+(bytes&1);
            }
            return default;
        }

        System.Collections.IEnumerator LoadDraftSound21B(string file,int ticket,string cue=null)
        {
            int channels=cue==null?1:2;
            var load=System.Threading.Tasks.Task.Run(()=>ReadDraftWave21B(file,channels));
            while(!load.IsCompleted)yield return null;
            if(cue!=null && ticket==cueGeneration25B)cuePending25B=false;
            if(load.IsFaulted){Debug.LogWarning("BP audio: "+load.Exception.GetBaseException().Message);yield break;}
            if(!DraftAudible25B || battlefield!=null || localView!=null)yield break;
            if(cue==null)
            {
                if(ticket!=voiceGeneration21B || !CurrentSelectionSound)yield break;
            }
            else if(ticket!=cueGeneration25B || (draftView==null && cue!="finish" && cue!="cancel"))yield break;
            var wave=load.Result;
            if(wave.samples==null)yield break;
            var clip=AudioClip.Create("BP "+(cue??voicePick21B),wave.samples.Length/channels,channels,wave.rate,false);
            if(!clip)yield break;
            if(!clip.SetData(wave.samples,0)){Destroy(clip);yield break;}
            var source=cue==null?draftSpeaker21B:draftCue25B;
            if(!source)
            {
                source=gameObject.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.spatialBlend=0;
                source.loop=false;
                if(cue==null)draftSpeaker21B=source;
                else draftCue25B=source;
            }
            source.volume=cue==null?DraftVoiceLevel25B:UiLevel19A;
            source.clip=clip;
            source.Play();
            if(cue!=null)cuePlaying25B=true;
        }

        void SyncDraftSound21B()
        {
            SyncDraftCues25B();
            if(voicePick21B==null && pendingLock21B==null)return;
            if(!DraftAudible25B || !CurrentSelectionSound){StopDraftVoice25B();return;}
            if(voiceDraft21B==HallVoiceToken)return;
            if(draftSpeaker21B && draftSpeaker21B.clip)
            {
                if(draftSpeaker21B.isPlaying)draftSpeaker21B.volume=DraftVoiceLevel25B;
                else ReleaseDraftClip25B(draftSpeaker21B);
            }
            if(pendingLock21B==null || draftView.seats==null)return;
            foreach(var seat in draftView.seats)
            {
                if(seat.id!=LocalId || seat.hero!=pendingLock21B)continue;
                pendingLock21B=null;
                DraftSound21B(seat.hero);
                break;
            }
        }

        void SelectDraftPreview(ContentEntry entry)
        {
            if(!IsDraftEligible(entry))return;
            draftFocus=entry.id;
            if(draftView.phase=="pick" && draftView.turn?.seatId==LocalId && draftView.remainingMs>0 && !busy)
                DraftSound21B(entry.id);
            notice="";
            RequestPrts(entry.id);
        }

        void SubmitDraftAction()
        {
            if(draftView==null || busy || draftView.remainingMs<=0)return;
            if(draftView.phase=="confirm")
            {
                var seat=Array.Find(draftView.seats,row=>row.id==LocalId);
                if(seat==null || seat.confirmed || options.summons?.Length!=2 || options.summons[0]==options.summons[1])return;
                AdvanceDraft(new DraftChoice{player=LocalId,summons=options.summons});
                return;
            }
            if(draftView.turn?.seatId!=LocalId || !IsDraftEligible(DraftEntry(draftFocus)))return;
            if(DraftAudible25B && draftView.phase=="pick")
            {
                voiceDraft21B=draftView.id;
                pendingLock21B=draftFocus;
            }
            AdvanceDraft(new DraftChoice{player=LocalId,pick=draftFocus});
        }

        void DraftWing(Rect area,string side,bool confirming)
        {
            bool blue=side=="A";
            var tone=DraftTone(side);
            Color ink=blue?new Color32(22,50,71,255):new Color32(67,35,44,255);
            Color muted=blue?new Color32(26,39,53,255):new Color32(46,32,40,255);
            DeployFill(area,muted);
            DeployFill(new Rect(area.x,area.y,area.width,30),ink);
            DeployFill(new Rect(area.x,area.y,area.width,2),tone);
            GUI.Label(new Rect(area.x+8,area.y+2,area.width-14,28),blue?"蓝方    /    BLUE":"红方    /    RED",depWhite);
            float y=area.y+34;
            var bans=blue?draftView.bans?.A:draftView.bans?.E;
            int cap=Mathf.Max(1,draftView.banCount);
            float iconSize=Mathf.Clamp((area.width-36)/cap-3,14,26);
            GUI.Label(new Rect(area.x+7,y,26,iconSize),"禁用",prThin);
            for(int i=0;i<cap;i++)
            {
                var tile=new Rect(area.x+31+i*(iconSize+3),y,iconSize,iconSize);
                DeployFill(tile,DraftBase);
                if(bans!=null && i<bans.Length)
                {
                    var img=media.Icon(bans[i]);
                    if(img!=null)GUI.DrawTexture(tile,img,ScaleMode.ScaleToFit);
                    DeployFill(tile,new Color(0,0,0,.24f));
                    DeployFill(new Rect(tile.x,tile.yMax-2,tile.width,2),DraftRed);
                }
                else GUI.Label(tile,"—",prTab);
            }
            y+=iconSize+7;
            float step=Mathf.Min((area.yMax-y)/Mathf.Max(1,draftView.teamSize),Mathf.Max(76,area.width*.67f));
            int index=0;
            foreach(var seat in draftView.seats)
            {
                if(seat.team!=side)continue;
                bool current=seat.id==draftView.turn?.seatId,me=seat.id==LocalId;
                var row=new Rect(area.x,y+index*step,area.width,step-3);
                index++;
                DeployFill(row,current?ink:new Color(0,0,0,.19f));
                DeployFill(new Rect(blue?row.x:row.xMax-2,row.y,2,row.height),current?tone:new Color(tone.r,tone.g,tone.b,.22f));
                if(current)PrtsFrame(row,tone,1);
                var hero=DraftEntry(seat.hero);
                float dim=Mathf.Min(row.width*.36f,row.height-12);
                var icon=new Rect(row.x+6,row.center.y-dim*.5f,dim,dim);
                DeployFill(icon,new Color(0,0,0,.32f));
                if(hero!=null)
                {
                    var image=media.Icon(hero.id);
                    if(image!=null)GUI.DrawTexture(icon,image,ScaleMode.ScaleAndCrop);
                }
                else GUI.Label(icon,index.ToString("00"),current?prTeam:prTab);
                float tx=icon.xMax+5,tw=row.xMax-tx-4;
                string label=me?"我方席位":seat.bot?"AI   /   "+index:seat.name;
                if(me && !string.IsNullOrEmpty(terminalAlias))label=terminalAlias;
                GUI.Label(new Rect(tx,row.center.y-23,tw,13),me?"YOU  ·  "+label:label,prThin);
                string status=hero?.LobbyName??(current?(draftView.phase=="ban"?"禁用中":"选择中"):"待选择");
                GUI.Label(new Rect(tx,row.center.y-10,tw,18),status,prName);
                if(confirming && seat.summons?.Length==2)
                {
                    for(int i=0;i<2;i++)
                    {
                        string spell=me?options.summons[i]:seat.summons[i];
#if UNITY_STANDALONE_WIN
                        // Match.assignRoles38 replaces an AI's initial seat-index placeholder at spawn.
                        if(i==1 && !me && seat.bot && SoloDraft110 && draftView.teamSize==5 &&
                            !string.IsNullOrEmpty(seat.lane163))
                            spell=BotSecond115(seat.lane163);
#endif
                        var art=PrtsSpell(spell);
                        if(art!=null)GUI.DrawTexture(new Rect(tx+15*i,row.center.y+9,13,13),art);
                    }
                    GUI.Label(new Rect(tx+31,row.center.y+9,tw-31,13),seat.confirmed?"就绪":"待确认",prThin);
                }
                else if(hero!=null)GUI.Label(new Rect(tx,row.center.y+9,tw,13),hero.role,prThin);
                else if(current)DeployFill(new Rect(tx,row.center.y+14,tw*.65f,2),tone);
            }
        }

        // E2 artwork has its own draft framing. Seat and roster tiles always
        // use the dedicated avatar, including while a full image is loading.
        void DraftBackdrop(Rect box, ContentEntry entry, Color tone)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var tex=RequestPrts(entry.id)?.tex;
            DeployFill(box,new Color32(35,44,52,255));
            if(tex!=null)DrawPrtsBanner(box,entry.id,tex,false);
            PrtsShade(new Rect(box.x,box.y,box.width*.51f,box.height),DraftBase,true);
            DeployFill(new Rect(box.x,box.y,2,box.height),tone);
            float len=box.width*.41f;
            GUI.Label(new Rect(box.x+10,box.center.y-38,len,16),"OPERATOR    /    "+entry.role,draftSub);
            GUI.Label(new Rect(box.x+9,box.center.y-23,len,34),entry.LobbyName,draftHeading);
            GUI.Label(new Rect(box.x+10,box.center.y+10,len,20),entry.id.ToUpperInvariant(),depTag);
        }
        void DraftGrid(Rect box, Color tone)
        {
            float tab=box.width/RosterRoles.Length;
            DeployFill(new Rect(box.x,box.y,box.width,23),PrtsGrey);
            for(int i=0;i<RosterRoles.Length;i++)
            {
                var t=new Rect(box.x+i*tab,box.y,tab,23);
                if(GUI.Button(t,GUIContent.none,GUIStyle.none)){UiSound(UiCue.Toggle);draftFilter=i;draftScroll=Vector2.zero;}
                if(draftFilter==i)DeployFill(t,tone);
                else if(t.Contains(Event.current.mousePosition))DeployFill(t,new Color(1,1,1,.16f));
                GUI.Label(t,RosterRoles[i],draftFilter==i?prLight:prTab);
            }
            draftRows.Clear();
            foreach(var op in (frontCatalog??BattleCatalog).heroes)if(RosterHasRole(op.role,draftFilter))draftRows.Add(op);
            int columns=Mathf.Clamp(Mathf.FloorToInt((box.width-5)/51),4,11);
            float step=(box.width-5)/columns;

            Rect outer=new Rect(box.x,box.y+28,box.width,box.height-28);
            // Separate the caption from the square avatar, snap the grid
            // to complete rows and keep its hit bounds paired with the art.
            float rows=Mathf.Max(1,Mathf.Round((outer.height+4)/(step+12)));
            float stride=Mathf.Clamp((outer.height+4)/rows,step+8,step+15);
            float total=stride*((draftRows.Count+columns-1)/columns)-4;
            var view=DeckScrollTrack(outer,total,ref draftScroll,6);
            draftScroll=GUI.BeginScrollView(view,draftScroll,new Rect(0,0,view.width,total),false,false,GUIStyle.none,GUIStyle.none);
            for(int i=0;i<draftRows.Count;i++)
            {
                var entry=draftRows[i];
                var tile=new Rect((i%columns)*step,(i/columns)*stride,step-4,stride-4);
                bool available=IsDraftEligible(entry);
                if(GUI.Button(tile,GUIContent.none,GUIStyle.none) && available)DraftTile25B(entry);
                if(Event.current.type!=EventType.Repaint || !DeploymentRowVisible(tile,draftScroll.y,view.height))continue;
                bool selected=entry.id==draftFocus;
                DeployFill(tile,DraftWhite);
                var img=media.Icon(entry.id);
                if(img!=null)GUI.DrawTexture(new Rect(tile.x,tile.y,tile.width,tile.height-12),img,ScaleMode.ScaleToFit);
                var tag=new Rect(tile.x,tile.yMax-12,tile.width,12);
                DeployFill(tag,selected?tone:DraftBase);
                draftName.fontSize=Mathf.Clamp(Mathf.FloorToInt(tile.width/Mathf.Max(1,entry.LobbyName.Length)),7,9);
                GUI.Label(tag,entry.LobbyName,selected?prTag:draftName);
                if(selected || (available && tile.Contains(Event.current.mousePosition)))PrtsFrame(tile,selected?tone:Color.white,2);
                if(!available)
                {
                    bool banned=DraftContains(draftView.bans?.A,entry.id)||DraftContains(draftView.bans?.E,entry.id);
                    DeployFill(tile,new Color(.02f,.05f,.09f,.74f));
                    GUI.Label(tile,RoomLeaders.Excluded(nativeRoom?.NoLeaders==true,entry.id)?"房间禁用":banned?"禁用":entry.unavailable?"锁定":"已选",prTab);
                }
            }
            GUI.EndScrollView();
        }

#if UNITY_STANDALONE_WIN
        static readonly string[] LaneIds110={"auto","top","jungle","mid","bot","support"};
        static readonly string[] LaneNames110={"自动","上路","打野","中路","下路","辅助"};
        GUIStyle laneActive110;

        static Rect LaneStrip110(float width)
        {
            float right=width-79;
            float span=Mathf.Min(275,right-(width*.5f+120));
            return new Rect(right-span,7,span,26);
        }

        void DrawLane110(float width,DraftSeat mine)
        {
            if(!SoloDraft110 || draftView.teamSize!=5 || mine==null || mine.bot)return;
            var strip=LaneStrip110(width);
            if(strip.width<65)return;
            if(laneActive110==null)laneActive110=TerminalText(10,Ink,true,TextAnchor.MiddleCenter);
            int current=Math.Max(0,Array.IndexOf(LaneIds110,mine.lane163));
            bool locked=!string.IsNullOrEmpty(mine.hero);
            bool allow=!locked && !frontTransition && !busy && draftView.remainingMs>0 && GUI.enabled;
            var tone=DraftTone(mine.team);
            if(strip.width<194)
            {
                int next=(current+1)%LaneIds110.Length;
                bool clicked=allow && GUI.Button(strip,GUIContent.none,GUIStyle.none);
                DeployFill(strip,locked?DraftWhite:tone);
                GUI.Label(strip,(locked?"已锁定  ":"分路  ")+LaneNames110[current]+(locked?"":"  ›"),laneActive110);
                if(clicked && ChooseLane110(draftView.id,LaneIds110[next]))UiSound(UiCue.Select);
                return;
            }
            GUI.Label(new Rect(strip.x,strip.y,28,strip.height),locked?"锁定":"分路",prThin);
            float step=(strip.width-26)/LaneIds110.Length;
            for(int i=0;i<LaneIds110.Length;i++)
            {
                var r=new Rect(strip.x+26+i*step,strip.y,step-2,strip.height);
                bool selected=i==current;
                bool clicked=allow && !selected && GUI.Button(r,GUIContent.none,GUIStyle.none);
                DeployFill(r,selected?tone:allow && r.Contains(Event.current.mousePosition)?
                    new Color(tone.r,tone.g,tone.b,.25f):DraftBase);
                GUI.Label(r,LaneNames110[i],selected?laneActive110:prTab);
                if(clicked && ChooseLane110(draftView.id,LaneIds110[i]))UiSound(UiCue.Select);
            }
        }
#endif

        void DrawPrtsDraft(float width,float height)
        {
            DeploymentStyles();InitPrts();
            if(draftNumber==null)
            {
                draftNumber=TerminalText(23,Color.white,true,TextAnchor.MiddleCenter);
                draftHeading=TerminalText(20,Color.white,true);
                draftSub=TerminalText(9,PrtsPale,true);
                draftName=TerminalText(9,Color.white,true,TextAnchor.MiddleCenter);
            }
            var v=draftView;
            var mine=Array.Find(v.seats,row=>row.id==LocalId);
            RefreshDraftFocus(mine);
            bool confirm=v.phase=="confirm" || v.phase=="complete", ban=v.phase=="ban";
            bool mineNow=confirm?mine!=null && !mine.confirmed:v.turn?.seatId==LocalId;
            var tone=DraftTone(v.turn?.team??mine?.team);
            float wing=Mathf.Clamp(width*.17f,Mathf.Min(117,width*.2f),226),center=width-wing*2-16;
            float y=48;
            DeployFill(new Rect(0,0,width,height),DraftBase);
            DeployFill(new Rect(0,0,width,41),PrtsBlack);
            GUI.Label(new Rect(10,0,55,40),"PRTS",prLogo);
            GUI.Label(new Rect(65,0,85,40),"战术禁选",depWhite);
            if(width>715)GUI.Label(new Rect(139,0,110,40),"//   DRAFT",prSub);
            string phase=confirm?"阵容确认":ban?"禁用干员":"选择干员";
            string side=confirm?(mineNow?"最后准备":"等待中"):v.turn?.team=="E"?"红方":"蓝方";
            var clock=new Rect(width*.5f-93,3,46,34);
            DeployFill(clock,new Color(tone.r,tone.g,tone.b,.23f));
            GUI.Label(clock,Mathf.Clamp((Mathf.Max(0,v.remainingMs)+999)/1000,0,99).ToString("00"),draftNumber);
            GUI.Label(new Rect(clock.xMax+9,3,150,34),side+"   /   "+phase,depWhite);
#if UNITY_STANDALONE_WIN
            DrawLane110(width,mine);
#endif
            if(DraftExit25B(new Rect(width-68,7,61,26))){ExitBattle();return;}
            float time=Mathf.Clamp01((float)v.remainingMs/Mathf.Max(1,confirm?v.confirmMs:v.turnMs));
            DeployFill(new Rect(0,41,width*time,2),tone);
            DraftWing(new Rect(0,y,wing,height-y),"A",confirm);
            DraftWing(new Rect(width-wing,y,wing,height-y),"E",confirm);
            var selected=DraftEntry(draftFocus);
            var focus=selected??DraftEntry(mine?.hero)??DraftEntry(options.hero)??frontCatalog?.heroes[0];
            float x=wing+8;
            float head=confirm?height-y-106:Mathf.Clamp((height-y)*.32f,80,217);
            if(focus!=null)DraftBackdrop(new Rect(x,y,center,head),focus,tone);
            if(confirm)
            {
                bool prior=GUI.enabled;
                GUI.enabled=prior&&mineNow;
                DrawDeploySupport(new Rect(x,height-100,center,53),options.summons);
                GUI.enabled=prior;
            }
            else DraftGrid(new Rect(x,y+head+5,center,height-y-head-51),tone);
            var foot=new Rect(x,height-40,center,40);
            DeployFill(foot,new Color32(40,47,55,255));
            bool ready=mineNow && (confirm || IsDraftEligible(selected)) && !busy && v.remainingMs>0;
            float ctaW=Mathf.Min(140,center*.37f);
            var cta=new Rect(foot.xMax-ctaW,foot.y,ctaW,40);
            string action=confirm?"确认阵容":ban?"确认禁用":"锁定干员";
            string hint=confirm?(mineNow?"选择两个不同的携带技能":"阵容已确认"):mineNow?
                selected!=null?"已选择    /    "+selected.LobbyName:"轮到你了，点击头像预览":"等待"+side+(ban?"禁用":"选择")+"干员";
            if(!string.IsNullOrEmpty(notice))hint=notice;
            GUI.Label(new Rect(x+10,foot.y,center-ctaW-13,40),hint,prName);
            if(ready)
            {
                bool pressed=GUI.Button(cta,GUIContent.none,GUIStyle.none);
                DeployFill(cta,cta.Contains(Event.current.mousePosition)?Color.white:ban?DraftRed:tone);
                GUI.Label(cta,action,depButton);
                if(pressed){if(!PcSettingsSupported)UiSound(UiCue.Confirm);SubmitDraftAction();}
            }
            else
            {
                DeployFill(cta,new Color(1,1,1,.08f));
                GUI.Label(cta,mineNow?action:"等待中",prTab);
            }
        }
    }
}
