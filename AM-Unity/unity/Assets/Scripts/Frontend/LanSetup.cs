using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        bool editingSeat,leavePrompt,cancelPrompt,createWithoutLeaders;
        float seatPendingUntil;
        string editTeam,editHero;
        string[] editSpells,localAddresses=Array.Empty<string>();
        int addressIndex;
        bool SeatPending=>Time.realtimeSinceStartup<seatPendingUntil;
        bool JoinedRoom=>nativeRoom!=null || room!=null;
        bool LobbyHost=>nativeRoom?.Host==true;
        bool FixedEdit=>nativeRoom?.FixedTeams==true;
        bool LobbyCanEdit=>!JoinedRoom || nativeRoom!=null && !nativeRoom.Drafting && !nativeRoom.Playing &&
            !nativeRoom.Reconnecting && (LobbyHost?nativeRoom.CanEditOptions:nativeRoom.RoomOptionsSupported);
        Seat LobbyMine=>nativeRoom==null?null:Array.Find(nativeRoom.Seats,s=>s.id==LocalId);

        void ResetLobby()
        {
            editingSeat=leavePrompt=cancelPrompt=createWithoutLeaders=false;
            seatPendingUntil=0;
            options.noLeaders=false;
            editSpells=null;editHero=editTeam=null;
        }
        void PrepareLanSetup()
        {
            lanSetup=true;
            ResetLobby();
            options.training=options.trial=options.dukeTrial=false;
            options.scrim=null;
            options.hexMode=false;
            options.draft=false;
            options.team="A";
            if(options.map==null || options.map.StartsWith("custom-",StringComparison.Ordinal))
                options.map="sanctuary-forest-185";
        }
        void BeginSeatEdit()
        {
            if(!LobbyCanEdit || SeatPending)return;
            var me=LobbyMine;
            if(JoinedRoom && me==null)return;
            editHero=me?.hero??options.hero;
            editTeam=me?.team??options.team;
            editSpells=(string[])(me?.summons??options.summons).Clone();
            editingSeat=true;supportSlot=0;notice="";
            ResetRosterBrowser();
        }
        void EndSeatEdit()
        {
            editingSeat=false;seatPendingUntil=0;supportSlot=0;
            ResetRosterBrowser();StopDraftVoice25B();notice="";
        }
        void EditSide(string team)
        {
            if(team==editTeam)return;
            editTeam=team;inspectedHero=null;
            if(FixedEdit)
            {
                ResetRosterBrowser();
                var next=Array.Find(Scrim.Heroes,h=>EditConflict(h)==null);
                if(next!=null)editHero=next;
            }
            notice=EditConflict(editHero)??"";
        }
        string EditConflict(string hero)
        {
            if(string.IsNullOrEmpty(hero))return "请选择出战干员";
            if(RoomLeaders.Excluded(nativeRoom?.NoLeaders??createWithoutLeaders,hero))
                return RoomLeaders.Label;
            if(RosterHero(hero)?.unavailable!=false)return "该干员尚未解锁";
            if(FixedEdit && !Scrim.HasSeat(editTeam,hero))return "请选择本队固定席位";
            return nativeRoom?.SeatConflict(LocalId,editTeam,hero);
        }
        void SaveSeat()
        {
            if(!editingSeat || SeatPending || !LobbyCanEdit)return;
            string problem=EditConflict(editHero);
            if(problem!=null){notice=problem;return;}
            if(!JoinedRoom)
            {
                options.team=editTeam;options.hero=editHero;
                options.summons=(string[])editSpells.Clone();
                EndSeatEdit();return;
            }
            var err=nativeRoom.ChangeSeat(editTeam,editHero,editSpells);
            if(err!=null){notice=err;return;}
            if(LobbyHost)EndSeatEdit();
            else seatPendingUntil=Time.realtimeSinceStartup+3;
        }

        void ReceiveSeatList()
        {
            var own=LobbyMine;
            if(own==null)return;
            bool substituted=RoomLeaders.Excluded(nativeRoom.NoLeaders,options.hero) && own.hero!=options.hero;
            options.hero=own.hero;options.team=own.team;options.map=nativeRoom.Map;
            options.summons=(string[])own.summons.Clone();
            if(editingSeat && RoomLeaders.Excluded(nativeRoom.NoLeaders,editHero))
            {
                // A rule change may race an open picker or a pending seat request.
                editTeam=own.team;editHero=own.hero;seatPendingUntil=0;
                substituted=true;
            }
            else if(editingSeat && SeatPending && own.team==editTeam && own.hero==editHero && own.summons.SequenceEqual(editSpells))
                EndSeatEdit();
            if(substituted)notice=RoomLeaders.Label+"，已更换为"+RosterHero(own.hero)?.LobbyName+"，可重新选人。";
        }

        void StartLan(bool host,bool test=false,int port=-1)
        {
            StopDraftVoice25B();
            if(JoinedRoom || !EnsureLocalEngine())return;
            if(!host && (!IPAddress.TryParse(hostAddress.Trim(),out var addr) || addr.AddressFamily!=AddressFamily.InterNetwork))
            {notice="请输入房主的局域网 IPv4 地址。";return;}
            options.noLeaders=host && createWithoutLeaders;
            if(!host)options.hexMode=options.draft=false;
            options.scrim=null;options.trial=options.dukeTrial=options.training=false;
            options.seats=null;
            string before=options.hero;
            OpenRoom(host,test,port);
            if(nativeRoom==null){options.noLeaders=false;return;}
            if(host)
            {
                localAddresses=test?new[]{"127.0.0.1"}:LanAddresses();
                addressIndex=0;
                if(options.hero!=before)notice="本房间禁用领袖，已调整为"+RosterHero(options.hero)?.LobbyName;
            }
        }

        void DrawNetworkSetup(Rect area,Rect footer)
        {
            float gap=12,w=(area.width-gap)*.54f;
            var create=new Rect(area.x,area.y,w,area.height);
            var join=new Rect(create.xMax+gap,area.y,area.width-w-gap,area.height);
            SkySurface(create);SkySurface(join);
            OptionHeading(new Rect(create.x,create.y,w,38),"创建房间","局域网  /  HOST");
            OptionHeading(new Rect(join.x,join.y,join.width,38),"加入房间","同一网络  /  JOIN");
            float x=create.x+15,iw=w-30,y=create.y+47;
            SkyText(new Rect(x,y,iw,22),"作战区域",12,Body,LeftText);
            var maps=frontCatalog.maps.Where(m=>!m.id.StartsWith("custom-",StringComparison.Ordinal)).ToArray();
            float stride=(iw+6)/Math.Max(1,maps.Length);
            for(int i=0;i<maps.Length;i++)
            {
                var map=maps[i];
                if(DeployButton(new Rect(x+stride*i,y+25,stride-6,35),MapLabel(map.id),false,options.map==map.id))
                {
                    options.map=map.id;
                    if(map.teamSize!=5)options.hexMode=false;
                }
            }
            bool five=Array.Exists(maps,m=>m.id==options.map && m.teamSize==5);
            float slot=(iw+6)/(five?3:2);
            if(DeployButton(new Rect(x,y+71,slot-6,34),"自由选人",false,!options.draft && !options.hexMode))
                SelectMode(0);
            if(DeployButton(new Rect(x+slot,y+71,slot-6,34),"禁选 BP",false,options.draft))SelectMode(1);
            if(five && DeployButton(new Rect(x+2*slot,y+71,slot-6,34),"海克斯",false,options.hexMode))SelectMode(3);
            if(RuleSwitch(new Rect(x,y+118,iw,41),RoomLeaders.Label,createWithoutLeaders))
                createWithoutLeaders=!createWithoutLeaders;
            SkyText(new Rect(x,y+163,iw,25),createWithoutLeaders?"双队禁用特雷西斯、血魔大君、爱国者，含禁选和 AI。":"按每名玩家的试炼解锁进度选择领袖。",12,createWithoutLeaders?Gilt:Body,LeftText);
            if(SkyCommand(new Rect(x,create.yMax-55,iw,39),five?"创建 5V5 房间":"创建 1V1 房间"))StartLan(true);

            x=join.x+15;iw=join.width-30;
            SkyText(new Rect(x,y,iw,22),"房主 IPv4 地址",12,Body,LeftText);
            GUI.SetNextControlName("joint.lan.ip");
            hostAddress=GUI.TextField(new Rect(x,y+26,iw,35),hostAddress,15,terminalField);
            SkyText(new Rect(x,y+73,iw,22),"使用同版客户端，端口 "+NativeRoom.Port,12,Muted,LeftText);
            SkyText(new Rect(x,y+114,iw,22),"优先加入阵营",12,Body,LeftText);
            DrawTeamSwitch(new Rect(x,y+140,iw,35));
            if(SkyCommand(new Rect(x,join.yMax-55,iw,39),"连接房主"))StartLan(false);
            if(DeployButton(new Rect(footer.x,footer.y,150,footer.height),"更换干员与技能"))BeginSeatEdit();
            SkyText(new Rect(footer.x+168,footer.y,footer.width-168,footer.height),
                "出战   "+RosterHero(options.hero)?.LobbyName+"    /    "+SpellLabel(options.summons[0])+"    "+SpellLabel(options.summons[1]),14,Ivory,LeftText);
        }
        static string[] LanAddresses()
        {
            // Only enumerate this device's own unicast addresses. A machine
            // may have more than one LAN adapter, so allow cycling the result.
            var result=new List<string>();
            void Add(IPAddress ip)
            {
                if(ip.AddressFamily!=AddressFamily.InterNetwork || IPAddress.IsLoopback(ip))return;
                string value=ip.ToString();
                if(!result.Contains(value))result.Add(value);
            }
            try
            {
                foreach(var link in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if(link.OperationalStatus!=OperationalStatus.Up || link.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;
                    foreach(var row in link.GetIPProperties().UnicastAddresses)Add(row.Address);
                }
            }
            catch(Exception){ /* Mobile runtimes may only expose host addresses. */ }
            if(result.Count==0)
            {
                try{foreach(var ip in Dns.GetHostAddresses(Dns.GetHostName()))Add(ip);}
                catch(Exception){return Array.Empty<string>();}
            }
            return result.OrderBy(a=>a.StartsWith("192.168.")?0:a.StartsWith("10.")?1:a.StartsWith("169.254.")?3:2).ToArray();
        }
    }
}
