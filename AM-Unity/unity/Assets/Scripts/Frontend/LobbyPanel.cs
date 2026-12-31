using System;
using System.Linq;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        void DrawLobby(float width,float height)
        {
            var session=nativeRoom;
            if(session==null)return;
            float edge=MenuEdge(width),w=width-edge*2;
            bool host=LobbyHost;
            var players=session.Seats;
            int size=session.TeamSize;
            var me=Array.Find(players,s=>s.id==LocalId);
            if(MenuEscape()){ShowLeave(false);Event.current.Use();return;}
            DeployFill(new Rect(0,0,width,49),Graphite);
            SkyText(new Rect(edge,0,227,48),"联机组队   /   "+MapLabel(session.Map),16,Ivory,LeftText);
            if(host && localAddresses.Length!=0)
            {
                string address=localAddresses[addressIndex];
                if(DeckTab(new Rect(width-edge-417,7,197,35),address+(localAddresses.Length>1?"  ›":"")))
                    addressIndex=(addressIndex+1)%localAddresses.Length;
                if(DeckTab(new Rect(width-edge-217,7,99,35),"复制地址"))
                {GUIUtility.systemCopyBuffer=address;notice="已复制房间地址";}
            }
            if(DeployButton(new Rect(width-edge-115,7,115,35),host?"解散房间":"离开房间"))
                ShowLeave(false);
            var rule=new Rect(edge,54,w,40);
            SkySurface(rule);
            float sw=Mathf.Min(w*.33f,268);
            SkyText(new Rect(edge+10,54,w-sw-250,40),players.Length+" / "+size*2+" 人  ·  "+
                (session.HexMode?"海克斯":session.UsesDraft?"禁选 BP":"自由选人")+"  ·  空位 AI 补齐",12,Ivory,LeftText);
            bool enabled=GUI.enabled;
            if(host)
            {
                GUI.enabled=enabled && session.CanEditOptions && !session.HexMode && !session.FixedTeams;
                if(DeployButton(new Rect(rule.xMax-sw-239,58,112,32),session.UsesDraft?"关闭禁选":"开启禁选",false,session.UsesDraft))
                    session.SetRoomDraft(!session.UsesDraft);
                GUI.enabled=enabled && session.CanSetHex && !session.UsesDraft && !session.FixedTeams;
                if(DeployButton(new Rect(rule.xMax-sw-122,58,110,32),"海克斯",false,session.HexMode))
                    session.SetRoomHex(!session.HexMode);
                GUI.enabled=enabled && session.CanEditOptions;
                if(RuleSwitch(new Rect(rule.xMax-sw,55,sw-7,38),RoomLeaders.Label,session.NoLeaders))
                {
                    bool hadLeader=players.Any(s=>RoomLeaders.Excluded(true,s.hero));
                    if(session.SetNoLeaders(!session.NoLeaders))
                        notice=(session.NoLeaders && hadLeader?"已替换领袖。":"规则已更新。")+
                            (players.Length>1?"队员需重新准备。":"");
                }
                GUI.enabled=enabled;
            }
            else SkyText(new Rect(rule.xMax-sw-102,54,sw+91,40),session.NoLeaders?"房主设置  /  "+RoomLeaders.Label:"领袖可根据试炼进度出战",14,session.NoLeaders?Gilt:Body,RightText);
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
            Fade(new Rect(0,height-73,width,73),Ink,true);
            SkyRule(new Rect(edge,height-66,w,3),Gilt);
            if(me==null || session.Reconnecting || session.Playing || session.Drafting)
            {
                GUI.Label(footer,session.Reconnecting?"房主连接已中断":session.Playing?"等待战场数据…":"正在连接房间…",depWhite);
                return;
            }
            GUI.enabled=enabled && LobbyCanEdit && !SeatPending;
            if(DeployButton(new Rect(edge,footer.y,150,42),"更换干员与技能"))BeginSeatEdit();
            GUI.enabled=enabled;
            string hint=!host && me.ready?"已准备，等待房主开始":host && !session.CanEditOptions?"有队员版本较旧，无法更改房间规则":
                "已准备  "+players.Count(s=>s.ready)+" / "+players.Length+"     "+(host?"修改规则后队员需重新准备":"更换干员后须重新准备");
            SkyText(new Rect(edge+164,footer.y,w-374,42),hint,12,Body,LeftText);
            GUI.enabled=enabled && (host?session.CanStart:(!me.ready || session.RoomOptionsSupported));
            if(SkyCommand(new Rect(footer.xMax-193,footer.y,193,42),
                host?(session.CanStart?session.UsesDraft?"开始禁选":"开始对战":"等待队员"):me.ready?"取消准备":"准 备"))
            {
                if(host)Deploy();else session.SetReady(!me.ready);
            }
            GUI.enabled=enabled;
        }

        void DrawTeamCards(Rect r,Seat[] players,string team)
        {
            var members=Array.FindAll(players,p=>p.team==team);
            bool fixedLine=nativeRoom?.FixedTeams==true;
            bool blue=team=="A";
            bool allies=options.team==team;
            string host=room!=null?room.host:"local";
            float label=Mathf.Clamp(r.width*.104f,76,110);
            var banner=new Rect(r.x,r.y,label-6,r.height);
            var tint=blue?Frost:BattleRed;
            DeployFill(banner,Card);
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
                var role=fixedLine?ScrimLanes[i]:"";
                if(hero==null)
                {
                    Fade(card,Opacity(TeamColor(team),hover?.54f:.22f),true,true);
                    Glass(card,hover?Gilt:Bevel,1,1);
                    var center=new Vector2(card.center.x,card.center.y-14);
                    Glass(SkySquare(center,29),Opacity(tint,.49f),16,1);
                    SkyText(SkySquare(center,24),selectable?"+":(i+1).ToString("00"),selectable?18:11,tint);
                    SkyText(new Rect(card.x,card.center.y+7,card.width,22),selectable?"点击换边":"等待加入",13,hover?Ivory:Body);
                    SkyText(new Rect(card.x,card.yMax-25,card.width,21),room==null?"AI 补位":"空位",11,Muted,bold:false);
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
                string owner=member?.id==host?"房主":mine?"我":role;
                SkyText(new Rect(card.x+6,card.y+2,card.width-12,20),owner,11,Gilt,LeftText,shadow:true);
                if(member?.summons?.Length==2)
                    for(int j=0;j<2;j++)
                    {
                        var spell=new Rect(card.x+6,card.yMax-84+j*19,18,18);
                        SpellIcon(spell,Array.IndexOf(summonerIds,member.summons[j]));
                    }
                SkyText(new Rect(card.x+4,card.yMax-47,card.width-8,22),member?.name??"AI 补位",13,mine?Gilt:Ivory,shadow:true);
                SkyText(new Rect(card.x+4,card.yMax-23,card.width-8,19),fixedLine?role+" · "+hero.LobbyName:hero.LobbyName,11,tint);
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
                bool ai=room==null;
                if(size==1)
                {
                    float banner=Mathf.Clamp(line.height*.61f,73,205);
                    if(hero!=null)
                    {
                        OperatorBanner(new Rect(line.x,line.y,line.width,banner),hero,
                            mine?"我的干员":nativeRoom.UsesDraft?"预选干员":"出战干员");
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
                string label=(fixedLine?ScrimLanes[i]+"  ·  ":"")+(hero?.LobbyName??"等待选择");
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
            GUI.Label(new Rect(edge, height-53,228,53),TeamName(editTeam)+"   /   "+selection?.LobbyName,depWhite);
            GUI.Label(new Rect(edge+227,height-53,w-433,53),problem??tip,depTag);
            GUI.enabled=enabled && !SeatPending && LobbyCanEdit && problem==null;
            if(SkyCommand(new Rect(width-edge-194,height-46,194,39),SeatPending?"正在同步…":"确认配置"))SaveSeat();
            GUI.enabled=enabled;
        }

        void ShowLeave(bool cancel)
        {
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
            GUI.enabled=!busy;
            if(DeployButton(new Rect(box.x+14,box.yMax-51,164,37),cancelPrompt?"确认取消":disband?"确认解散":"确认离开"))
            {
                leavePrompt=false;
                ExitBattle();
            }
            GUI.enabled=true;
        }
    }
}
