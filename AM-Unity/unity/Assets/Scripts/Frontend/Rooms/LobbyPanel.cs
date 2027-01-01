using System;
using System.Linq;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        void DrawLobby(float width,float height)
        {
            float edge=MenuEdge(width),w=width-edge*2;
            bool waiting=LobbyWaiting;
            bool connectedNow=LobbyConnected;
            bool host=LobbyHost;
            var session=nativeRoom;
            bool lan=session!=null && session.InternetCode==null;
            if(CanMonitor && !leavePrompt && Event.current.type==EventType.KeyDown && Event.current.keyCode==KeyCode.F8)
            {
                ToggleLobbyMonitor();
                Event.current.Use();
            }
            if(MonitorOpen)
            {
                if(MenuEscape()){ToggleLobbyMonitor();Event.current.Use();}
                else DrawHostMonitor(new Rect(0,0,width,height));
                return;
            }
            string title=lan?"局域网房间":room!=null?"网页房间":"公网房间";
            DeployFill(new Rect(0,0,width,54),HallInk);
            DrawMark(new Rect(edge+2,11,28,28),Mark.Squad,Gilt);
            SkyText(new Rect(edge+36,0,113,53),title,18,Ivory,LeftText,shadow:true);
            bool opening=host && session?.InternetCode!=null && !session.TunnelReady;
            string address=opening?null:room?.code??session?.InternetCode;
            if(lan && host)
            {
                localAddresses??=LanAddresses();
                if(localAddresses.Length!=0)address=NativeRoom.LanEndpoint(localAddresses[addressIndex],session.RoomPort);
            }
            else if(lan)address=hostAddress;
            float codeW=lan || address?.Length==RoomTunnel.PersonalDigits?218:133;
            var roomCode=new Rect(edge+149,8,codeW,37);
            bool copy=GUI.Button(roomCode,GUIContent.none,GUIStyle.none);
            SkySurface(roomCode);
            GUI.Label(new Rect(roomCode.x+9,roomCode.y,codeW-10,37),opening?"建房中…":address??("本机 IP  ·  端口 "+session?.RoomPort),address==null || address.Length>16?depWhite:depTitle);
            if(!string.IsNullOrEmpty(address))
            {
                string text=Time.realtimeSinceStartup<copiedUntil?"已复制":lan?"复制地址":"复制房号";
                if(DeckTab(new Rect(roomCode.xMax+4,8,82,37),text,true) || copy)
                {
                    GUIUtility.systemCopyBuffer=address;
                    copiedUntil=Time.realtimeSinceStartup+1.6f;
                }
                if(room!=null && DeckTab(new Rect(roomCode.xMax+90,8,88,37),"复制邀请"))
                {
                    string invitation=WebInviteText();
                    if(invitation!=null)
                    {
                        GUIUtility.systemCopyBuffer=invitation;
                        notice="已复制服务器地址和房间号";
                    }
                    else notice="当前是本机地址，请使用好友可访问的网页服务器地址";
                }
                if(lan && host && localAddresses.Length>1 && DeckTab(new Rect(roomCode.xMax+90,8,88,37),"切换地址"))
                {addressIndex=(addressIndex+1)%localAddresses.Length;copiedUntil=0;}
            }
            if(CanMonitor)
            {
                if(DeckTab(new Rect(width-edge-195,8,92,37),"网络监控"))ToggleLobbyMonitor();
            }
            else GUI.Label(new Rect(width-edge-187,0,83,53),host?"房主":"队员",depTag);
            if(DeckTab(new Rect(width-edge-99,8,99,37),"离开房间") || (MenuEscape() && !leavePrompt))
            {
                if(MenuEscape())Event.current.Use();
                if(!host && session!=null && session.PlayerId==null){CloseLocal();return;}
                ShowLeave(false);return;
            }

            var players=LobbyPlayers;
            int size=LobbyTeamSize;
            string key=session?.Map??room?.mapId??options.map;
            var strip=new Rect(edge,61,w,34);
            DeployFill(strip,HallInk);
            string mode=LobbyBP?"禁选 BP":session?.FixedTeams==true?"固定阵容":"自由选人";
            int capacity=session?.RoomLimit??size*2;
            string summary=MapLabel(key)+" "+size+"v"+size+"  ·  "+mode+
                "  ·  "+(room!=null && !room.fillAI?"不补 AI":"AI 补位");
            if(connectedNow || session?.InternetCode==null)
                summary+=(session?.NoLeaders==true?"  ·  禁领袖":"")+"  ·  真人 "+players.Length+"/"+capacity;
            bool change=host && waiting && connectedNow && (session?.CanSwitchBp??true);
            bool direct=session!=null && !lan && waiting && connectedNow && !session.WantsDirect;
            float rulesW=change?96:0;
            float infoW=direct?154:0;
            float summaryW=Mathf.Clamp(w*.44f,330,485);
            GUI.Label(new Rect(edge+9,61,summaryW-10,34),summary,sideName);
            if(change)
            {
                var enabled=GUI.enabled;
                GUI.enabled=enabled && !SeatPending;
                if(DeployButton(new Rect(edge+summaryW,63,rulesW-4,30),LobbyBP?"改为自由选人":"开启禁选 BP"))ToggleLobbyBp();
                GUI.enabled=enabled;
            }
            if(session?.CanEditOptions==true && w-summaryW-rulesW-infoW>250)
            {
                if(DeployButton(new Rect(edge+summaryW+rulesW,63,110,30),session.NoLeaders?"允许领袖":"禁用领袖"))
                    session.SetNoLeaders(!session.NoLeaders);
                rulesW+=114;
            }
            string signal=connectedNow?(room!=null?"网页服务器已连接":lan?"局域网已连接":session.RouteStatus):
                session?.Reconnecting==true?"正在重连":"正在连接";
            if(connectedNow && host && session?.InternetCode!=null && capacity<size*2)
                signal=players.Length>=capacity?"普通中继已满":"普通中继上限 "+capacity+" 人";
            if(session!=null && !host && session.PingMs>0)signal+="  "+session.PingMs+" ms";
            GUI.Label(new Rect(edge+summaryW+rulesW,61,w-summaryW-rulesW-infoW-3,34),signal,depTab);
            if(direct && DeployButton(new Rect(strip.xMax-infoW,63,infoW-2,30),"启用直连 · 分享公网 IP"))session.EnableDirect();

            if(size==5)
            {
                var side=new Rect(edge,102,w,(height-185)*.5f);
                DrawTeamCards(side,players,"A");
                side.y+=side.height+11;
                DrawTeamCards(side,players,"E");
            }
            else
            {
                float teamWidth=(w-10)*.5f;
                var body=new Rect(edge,103,teamWidth,height-175);
                DrawLobbyTeam(body,players,"A",size);
                body.x+=teamWidth+10;
                DrawLobbyTeam(body,players,"E",size);
            }
            var footer=new Rect(edge,height-53,w,42);
            DeployFill(new Rect(0,height-61,width,61),HallInk);
            SkyRule(new Rect(edge,height-63,w,3),HallBlue);
            var me=Array.Find(players,s=>s.id==LocalId);
            if(!waiting || !connectedNow || me==null)
            {
                string state=session?.Reconnecting==true?"正在尝试重连房主…":room?.phase=="countdown"?"倒计时结束后进入战场":
                    room?.phase=="loading"?(loaded?"载入完成，等待其他玩家":"正在加载地图…"):
                    !waiting?"正在进入战场…":host?"正在连接中继，连接成功后可邀请好友":session?.JoinStage??"正在连接房间…";
                GUI.Label(footer,state,depWhite);
                return;
            }
            DrawLobbyActions(footer,players,me);
        }

        void DrawLobbyActions(Rect footer,Seat[] players,Seat me)
        {
            bool host=LobbyHost,web=room!=null;
            bool enabled=GUI.enabled;
            bool edit=LobbyCanEdit;
            GUI.enabled=enabled && !SeatPending;
            if(edit)
            {
                if(DeckTab(new Rect(footer.x,footer.y,129,footer.height),"更换干员 / 技能",true))BeginSeatEdit();
                string other=me.team=="A"?"E":"A";
                bool full=players.Count(s=>s.team==other)>=LobbyTeamSize;
                GUI.enabled=enabled && !SeatPending && !full;
                if(DeckTab(new Rect(footer.x+137,footer.y,101,footer.height),full?TeamName(other)+"已满":"换到"+TeamName(other)))
                {BeginSeatEdit();EditSide(other);}
            }
            else GUI.Label(new Rect(footer.x+4,footer.y,210,footer.height),"当前房主版本仅支持准备",depTag);
            var start=new Rect(footer.xMax-180,footer.y,180,footer.height);
            var ready=new Rect(host?start.x-117:start.x,footer.y,host?110:180,footer.height);
            int count=players.Count(p=>p.ready);
            if(count==players.Length)waitingForReadyAgain=false;
            string hint=waitingForReadyAgain?"队员需重新准备    "+count+" / "+players.Length:
                host && players.Length==1?
                    (nativeRoom!=null && nativeRoom.InternetCode==null && nativeRoom.RoomPort!=NativeRoom.Port?
                        "地址含端口，请完整复制":"复制房间信息，邀请好友加入"):
                "已准备   "+count+" / "+players.Length+(LobbyBP?"   ·   开始后禁选":"");
            GUI.Label(new Rect(footer.x+244,footer.y,ready.x-footer.x-251,footer.height),hint,depTag);
            if(web || !host)
            {
                GUI.enabled=enabled && !SeatPending && (!me.ready || edit);
                bool hit=host || me.ready?DeckTab(ready,me.ready?(edit?"取消准备":"已准备"):"准备",!me.ready):
                    SkyCommand(ready,SeatPending?"正在同步":"准备");
                if(hit)ReadyForBattle(!me.ready);
            }
            if(host)
            {
                string block=StartBlock(players);
                GUI.enabled=enabled && !SeatPending && block==null;
                if(HallButton(start,block??(LobbyBP?"开始禁选":"开始对局"),GUI.enabled?HallOrange:Paper,Color.white,14))StartLobbyBattle();
            }
            GUI.enabled=enabled;
        }

        // Fixed matches and open rooms must resolve the same player for
        // rendering, changing sides and editing a seat.
        void DrawTeamCards(Rect r,Seat[] players,string team)
        {
            var members=Array.FindAll(players,p=>p.team==team);
            bool fixedLine=nativeRoom?.FixedTeams==true;
            bool blue=team=="A";
            bool allies=options.team==team;
            string host=room!=null?room.host:"local";
            float label=Mathf.Clamp(r.width*.104f,76,110);
            var banner=new Rect(r.x,r.y,label-6,r.height);
            var tint=blue?PickBlue:PickRed;
            DeployFill(banner,HallInk);
            Fade(banner,Opacity(TeamColor(team),.75f),true,true);
            Glass(banner,Opacity(tint,.65f),1,1);
            float cx=banner.center.x;
            DrawMark(SkySquare(new Vector2(cx,r.y+r.height*.28f),Mathf.Min(39,r.height*.31f)),Mark.Squad,tint);
            SkyText(new Rect(r.x,r.y+r.height*.46f,banner.width,25),TeamName(team),16,Ivory,shadow:true);
            SkyText(new Rect(r.x,r.y+r.height*.65f,banner.width,19),(allies?"我方":"对方")+" "+members.Length+"/5",12,tint);
            DeployFill(new Rect(banner.x,banner.yMax-3,banner.width,3),tint);
            float stride=(r.width-label+6)/5;
            for(int i=0;i<5;i++)
            {
                string slot=fixedLine?Scrim.Heroes[(blue?0:5)+i]:null;
                var member=fixedLine?Array.Find(members,p=>p.hero==slot):i<members.Length?members[i]:null;
                bool mine=member!=null && member.id==LocalId;
                var hero=RosterHero(member?.hero??slot);
                var card=new Rect(r.x+label+i*stride,r.y,stride-6,r.height);
                bool selectable=LobbyCanEdit && !SeatPending && (mine || member==null && (!allies || fixedLine));
                if(selectable && GUI.Button(card,GUIContent.none,GUIStyle.none))
                {
                    BeginSeatEdit();
                    EditSide(team);
                    if(slot!=null && hero!=null)InspectCard(hero);
                }
                if(Event.current.type!=EventType.Repaint)continue;
                bool hover=selectable && SkyOver(card);
                DeployFill(card,Opacity(DeepBlue,.77f));
                DeployFill(card,HallInk);
                var role=fixedLine?ScrimLanes[i]:"";
                if(hero==null)
                {
                    Fade(card,Opacity(TeamColor(team),hover?.54f:.22f),true,true);
                    Glass(card,hover?Gilt:Bevel,1,1);
                    var center=new Vector2(card.center.x,card.center.y-14);
                    Glass(SkySquare(center,29),Opacity(tint,.49f),16,1);
                    SkyText(SkySquare(center,24),selectable?"+":(i+1).ToString("00"),selectable?18:11,tint);
                    SkyText(new Rect(card.x,card.center.y+7,card.width,22),selectable?"点击换边":"等待加入",13,hover?Ivory:Body);
                    SkyText(new Rect(card.x,card.yMax-25,card.width,21),room==null || room.fillAI?"AI 补位":"空位",11,Muted,bold:false);
                    continue;
                }
                var art=new Rect(card.x+1,card.y+1,card.width-2,card.height-21);
                var portrait=PortraitOf(hero)??media.Icon(hero.id);
                if(portrait!=null)GUI.DrawTexture(art,portrait,ScaleMode.ScaleAndCrop);
                if(member==null)DeployFill(art,Opacity(DeepBlue,.49f));
                Fade(new Rect(card.x,card.center.y-13,card.width,card.height*.5f+13),DeepBlue,true);
                Fade(new Rect(card.x,card.y,card.width,34),Opacity(DeepBlue,.77f),true,true);
                Glass(card,mine?Gilt:hover?Ivory:tint,1,mine?2:1);
                string state=member==null?"可入座":member.ready?"已准备":"未准备";
                SkyText(new Rect(card.x+6,card.y+2,card.width-12,20),state,11,member?.ready==true?ReadyGreen:Ivory,RightText,shadow:true);
                string owner=member?.id==host?(mine?"我 · 房主":"房主"):mine?"我":role;
                SkyText(new Rect(card.x+6,card.y+2,card.width-12,20),owner,11,Gilt,LeftText,shadow:true);
                if(member?.summons?.Length==2)
                    for(int j=0;j<2;j++)
                    {
                        var spell=new Rect(card.x+6,card.yMax-84+j*19,18,18);
                        SpellIcon(spell,Array.IndexOf(summonerIds,member.summons[j]));
                    }
                SkyText(new Rect(card.x+4,card.yMax-47,card.width-8,22),member?.name??"AI 补位",13,mine?Gilt:Ivory,shadow:true);
                SkyText(new Rect(card.x+4,card.yMax-23,card.width-8,19),fixedLine?role+" · "+hero.name:hero.name,11,tint);
            }
        }

        void DrawLobbyTeam(Rect r,Seat[] players,string team,int size)
        {
            var rows=Array.FindAll(players,s=>s.team==team);
            bool fixedLine=nativeRoom?.FixedTeams==true;
            var color=TeamColor(team);
            string host=room!=null?room.host:"local";
            DeployFill(r,Card);
            DeployFill(new Rect(r.x,r.y,r.width,32),color);
            GUI.Label(new Rect(r.x+12,r.y,135,32),TeamName(team)+"     "+rows.Length+" / "+size,depWhite);
            GUI.Label(new Rect(r.xMax-94,r.y,92,32),options.team==team?"我的阵营":"对方阵营",sideLabel);
            float step=(r.height-36)/size;
            for(int i=0;i<size;i++)
            {
                string slot=fixedLine?Scrim.Heroes[(team=="A"?0:5)+i]:null;
                var player=fixedLine?Array.Find(rows,s=>s.hero==slot):i<rows.Length?rows[i]:null;
                bool mine=player!=null && player.id==LocalId;
                string heroId=player?.hero??slot;
                var hero=RosterHero(heroId);
                var line=new Rect(r.x+4,r.y+34+i*step,r.width-8,step-3);
                bool selectable=LobbyCanEdit && !SeatPending && (mine || player==null && team!=options.team || player==null && fixedLine);
                if(selectable && GUI.Button(line,GUIContent.none,GUIStyle.none))
                {
                    BeginSeatEdit();
                    EditSide(team);
                    if(slot!=null && hero!=null)InspectCard(hero);
                }
                bool hover=selectable && line.Contains(Event.current.mousePosition);
                DeployFill(line,mine?WarmSelection:hover?Line:Paper);
                bool ai=room==null || room.fillAI;
                if(size==1)
                {
                    float banner=Mathf.Clamp(line.height*.61f,73,205);
                    if(hero!=null)
                    {
                        OperatorBanner(new Rect(line.x,line.y,line.width,banner),hero,
                            mine?"我的干员":LobbyBP?"预选干员":"出战干员");
                        line.yMin+=banner;
                    }
                    else
                    {
                        GUI.Label(new Rect(line.x,line.center.y-33,line.width,32),ai?"等待好友  ·  空位将由 AI 补齐":"等待好友加入",depButton);
                        GUI.Label(new Rect(line.x,line.center.y+3,line.width,29),selectable?"点击空位换边":"",depActive);
                        continue;
                    }
                }
                if(mine)DeployFill(new Rect(line.x,line.y,3,line.height),Signal);
                float side=Mathf.Min(45,line.height-4);
                var icon=new Rect(line.x+6,line.center.y-side/2,side,side);
                if(player==null && hero==null)
                {
                    DeployFill(icon,Line);
                    GUI.Label(icon,"+",depButton);
                    GUI.Label(new Rect(icon.xMax+11,line.y,line.width-side-110,line.height),
                        selectable && hover?"点击空位换边":"等待好友加入",depFine);
                    GUI.Label(new Rect(line.xMax-92,line.y,89,line.height),ai?"AI 补位":"空位",depTab);
                    continue;
                }
                var image=media.Icon(heroId);
                if(image!=null)GUI.DrawTexture(icon,image,ScaleMode.ScaleAndCrop);
                float x=icon.xMax+9;
                string name=player==null?"AI 补位":player.name;
                if(mine)name="我  ·  "+name;
                float details=Mathf.Max(94,line.xMax-x-159);
                GUI.Label(new Rect(x,line.center.y-20,details,21),name,sideName);
                string label=(fixedLine?ScrimLanes[i]+"  ·  ":"")+(hero?.name??"等待选择");
                GUI.Label(new Rect(x,line.center.y,details,19),label,depFine);
                float sx=line.xMax-146;
                if(player?.summons?.Length==2)
                    for(int j=0;j<2;j++)
                    {
                        int n=Array.IndexOf(summonerIds,player.summons[j]);
                        if(n<0)continue;
                        var spell=supportIcons[n]??(supportIcons[n]=Resources.Load<Texture2D>("FrontEnd/"+summonerIds[n]));
                        if(spell!=null)GUI.DrawTexture(new Rect(sx+j*30,line.center.y-13,26,26),spell,ScaleMode.ScaleToFit);
                    }
                bool ready=player?.ready==true;
                string status=player==null?"可入座":player.id==host?"房主  ·  "+(ready?"已备":"未备"):ready?"已准备":"未准备";
                GUI.Label(new Rect(line.xMax-89,line.y,87,line.height),status,ready?readyText:depTab);
            }
        }

        void DrawSeatEditor(float width,float height)
        {
            float edge=MenuEdge(width),w=width-edge*2;
            DeployFill(new Rect(0,0,width,45),Ink);
            GUI.Label(new Rect(edge,0,170,45),JoinedRoom?"调整房间席位":"调整出战配置",depTitle);
            bool enabled=GUI.enabled;
            GUI.enabled=enabled && !SeatPending;
            DrawTeamSwitch(new Rect(edge+180,6,201,33),editSeat:true);
            if(DeckTab(new Rect(width-edge-105,6,105,33),"取消修改") || MenuEscape() && GUI.enabled)
            {
                if(MenuEscape())Event.current.Use();
                EndSeatEdit();GUI.enabled=enabled;return;
            }
            DrawOperatorPicker(new Rect(edge,53,w,height-165));
            DrawDeploySupport(new Rect(edge,height-104,w,43),editSpells);
            DeployFill(new Rect(0,height-53,width,53),Ink);
            string problem=EditConflict(editHero);
            var selection=RosterHero(editHero);
            string tip=FixedEdit?"固定阵容 · "+ScrimLanes[Mathf.Max(0,Array.IndexOf(Scrim.Heroes,editHero))%5]:
                JoinedRoom && (room!=null || !LobbyHost)?"修改后需重新准备":"确认后应用配置";
            GUI.Label(new Rect(edge, height-53,228,53),TeamName(editTeam)+"   /   "+selection?.name,depWhite);
            GUI.Label(new Rect(edge+227,height-53,w-433,53),problem??tip,depTag);
            GUI.enabled=enabled && !SeatPending && LobbyCanEdit && problem==null;
            if(SkyCommand(new Rect(width-edge-194,height-46,194,39),SeatPending?"正在同步…":"确认配置"))SaveSeat();
            GUI.enabled=enabled;
        }

        void ShowLeave(bool cancel)
        {
            if(cancel && !MayCancelDraft)return;
            cancelPrompt=cancel;
            leavePrompt=true;
            GUI.FocusControl(null);
        }

        void DrawLeavePrompt(float width,float height)
        {
            DeployFill(new Rect(0,0,width,height),new Color(0,0,0,.58f));
            var box=new Rect(width*.5f-184,height*.5f-78,368,156);
            Glass(box,BattlePaper,6);
            Glass(box,DockEdge,6,1);
            bool solo=!JoinedRoom;
            bool disband=LobbyHost && nativeRoom!=null;
            string title=cancelPrompt?"取消本次禁选？":solo?"退出禁选？":disband?"解散房间？":"离开房间？";
            OptionHeading(new Rect(box.x,box.y,box.width,36),title,"");
            string warning=cancelPrompt?"取消后所有玩家会返回房间，需要重新准备。":solo?"将返回大厅，本轮禁选不会保留。":
                disband?"你是房主，离开后房间将解散。":"离开后将返回联机大厅。";
            GUI.Label(new Rect(box.x+15,box.y+44,338,50),warning,depText);
            if(DeployButton(new Rect(box.x+188,box.yMax-51,166,37),draftView!=null?"继续禁选":"留在房间",true) || MenuEscape())
            {
                if(MenuEscape())Event.current.Use();
                leavePrompt=false;
                return;
            }
            GUI.enabled=!busy && (!cancelPrompt || MayCancelDraft);
            if(LeaveButton(new Rect(box.x+14,box.yMax-51,164,37),cancelPrompt?"确认取消":disband?"确认解散":"确认离开"))
            {
                leavePrompt=false;
                if(!cancelPrompt)ExitBattle();
                else if(MayCancelDraft)BackToLobby();
            }
            GUI.enabled=true;
        }
    }
}
