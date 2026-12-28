using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using UnityEngine;

namespace AshLan
{
    [Serializable] class SeatUpdate
    {
        public string team,hero;
        public string[] summons;
        public bool ready;
    }

    public sealed partial class LanClient
    {
        bool editingSeat,leavePrompt,cancelPrompt,awaitingSeat,seatSaving;
        bool? lastRoomBp;
        bool waitingForReadyAgain;
        string editTeam,editHero,requestedTeam,requestedHero;
        string[] editSpells;
        float seatPendingUntil,copiedUntil;
        string[] localAddresses;
        int addressIndex;
        bool JoinedRoom => nativeRoom!=null || room!=null;
        bool LobbyHost => nativeRoom!=null?nativeRoom.Host:room!=null && room.host==id;
        bool LobbyBP => nativeRoom?.BpEnabled??room?.bpEnabled??false;
        bool LobbyWaiting => nativeRoom!=null?!nativeRoom.Playing && !nativeRoom.Drafting:room?.phase=="waiting";
        bool LobbyConnected => nativeRoom!=null?nativeRoom.PlayerId!=null && !nativeRoom.Reconnecting &&
            (nativeRoom.InternetCode==null || nativeRoom.TunnelReady):connected;
        bool LobbyCanEdit => !JoinedRoom || (LobbyWaiting && LobbyConnected && (nativeRoom?.CanEditLobby??true));
        bool FixedEdit => nativeRoom?.FixedTeams??(room==null && FixedLineup);
        bool SeatPending => busy || Time.realtimeSinceStartup<seatPendingUntil;
        int LobbyTeamSize => nativeRoom?.TeamSize??(room?.teamSize>0?room.teamSize:room?.mapId=="prts-duel149h"?1:5);
        Seat[] LobbyPlayers => nativeRoom?.Seats??room?.players??Array.Empty<Seat>();
        Seat LobbyMine => Array.Find(LobbyPlayers,s=>s.id==LocalId);

        void ResetLobby()
        {
            editingSeat=leavePrompt=cancelPrompt=trialPrompt=awaitingSeat=seatSaving=false;
            seatPendingUntil=draftPendingUntil=copiedUntil=0;
            editSpells=null;
            lastRoomBp=null;
            waitingForReadyAgain=false;
            addressIndex=0;
            localAddresses=null;
            supportSlot=0;
            shownNotice=null;
            ResetRosterBrowser();
        }

        void BeginLobbyJoin(bool host)
        {
            ResetLobby();
            requestedHero=options.hero;
            requestedTeam=options.team;
            awaitingSeat=!host;
            if(!host)options.scrim=null;
        }

        void ReceiveLobby(Seat me)
        {
            if(me==null)return;
            if(nativeRoom!=null)
            {
                if(!LobbyHost && lastRoomBp.HasValue && lastRoomBp.Value!=LobbyBP)notice="选人规则已更新，请重新准备";
                lastRoomBp=LobbyBP;
            }
            if(awaitingSeat)
            {
                awaitingSeat=false;
                if(me.team!=requestedTeam || me.hero!=requestedHero)
                    notice="原席位已占用，已分配到"+TeamName(me.team)+" · "+(RosterHero(me.hero)?.name??me.hero)+"，准备前可调整";
            }
            if(seatSaving && editingSeat && me.team==editTeam && me.hero==editHero &&
                me.summons?.Length==2 && me.summons[0]==editSpells[0] && me.summons[1]==editSpells[1])
            {
                EndSeatEdit();
                notice=LobbyHost && nativeRoom!=null?"出战配置已更新":"出战配置已更新，请准备";
            }
            if(!seatSaving)seatPendingUntil=0;
        }

        static string LobbyError(Exception e)
        {
            if(e is SocketException socket)
                return socket.SocketErrorCode==SocketError.AccessDenied?"系统拒绝了网络连接，请检查网络权限":
                    socket.SocketErrorCode==SocketError.AddressAlreadyInUse?"端口已被占用，请检查是否已创建房间":
                    "无法连接房主，请检查 IP、房间状态和局域网连接";
            if(e is TimeoutException || e.Message=="Disconnected from host")return "与房主的连接已断开，请重新加入";
            return e.GetBaseException().Message;
        }

        void BeginSeatEdit()
        {
            if(!LobbyCanEdit || SeatPending)return;
            var me=JoinedRoom?LobbyMine:null;
            if(JoinedRoom && me==null)return;
            editHero=me?.hero??options.hero;
            editTeam=me?.team??options.team;
            editSpells=(string[])(me?.summons??options.summons).Clone();
            editingSeat=true;
            seatSaving=false;
            supportSlot=0;
            notice="";
            ResetRosterBrowser();
        }

        void EndSeatEdit()
        {
            editingSeat=seatSaving=false;
            seatPendingUntil=0;
            supportSlot=0;
            ResetRosterBrowser();
            notice="";
        }

        string EditConflict(string hero)
        {
            if(string.IsNullOrEmpty(hero))return "请选择出战干员";
            if(UnsupportedInRoom(hero))return "该网页服没有此干员，请选择其他干员";
            if(FixedEdit && !Scrim.HasSeat(editTeam,hero))return "请选择该阵营的空闲席位";
            if(nativeRoom!=null)return nativeRoom.SeatConflict(LocalId,editTeam,hero);
            if(room==null)return null;
            int count=0;
            foreach(var row in room.players)
            {
                if(row.id==id || row.team!=editTeam)continue;
                if(row.hero==hero && !room.bpEnabled)return "同队已有这名干员";
                count++;
            }
            return count>=LobbyTeamSize?"该阵营已满":null;
        }

        void EditSide(string team)
        {
            if(team==editTeam)return;
            editTeam=team;
            inspectedHero=null;
            if(FixedEdit)
            {
                ResetRosterBrowser();
                var next=Array.Find(Scrim.Heroes,h=>EditConflict(h)==null);
                if(next!=null)editHero=next;
            }
            notice=EditConflict(editHero)??"";
        }

        void SaveSeat()
        {
            if(SeatPending || !LobbyCanEdit || !editingSeat)return;
            string problem=EditConflict(editHero);
            if(problem!=null){notice=problem;return;}
            if(RosterHero(editHero)?.unavailable!=false){notice="该干员尚未解锁";return;}
            if(!JoinedRoom)
            {
                options.team=editTeam;options.hero=editHero;options.summons=(string[])editSpells.Clone();
                EndSeatEdit();return;
            }
            var me=LobbyMine;
            if(me==null)return;
            if(me.team==editTeam && me.hero==editHero && editSpells.SequenceEqual(me.summons))
            {EndSeatEdit();return;}
            seatSaving=true;
            seatPendingUntil=Time.realtimeSinceStartup+3;
            notice="";
            if(room!=null)
            {
                var request=new SeatUpdate{team=editTeam,hero=editHero,summons=editSpells,ready=false};
                StartCoroutine(LobbyAction("ready",JsonUtility.ToJson(request)));
                return;
            }
            try
            {
                nativeRoom.ChangeSeat(editTeam,editHero,editSpells);
                if(nativeRoom.Host){ReceiveLobby(LobbyMine);WarmRoom(nativeRoom.Map,nativeRoom.Seats);}
            }
            catch(Exception e){seatPendingUntil=0;seatSaving=false;notice=LobbyError(e);}
        }

        void ReadyForBattle(bool ready)
        {
            if(SeatPending || !LobbyWaiting || !LobbyConnected)return;
            notice="";
            if(room!=null)StartCoroutine(LobbyAction("ready",ready?"{\"ready\":true}":"{\"ready\":false}"));
            else
            {
                seatPendingUntil=Time.realtimeSinceStartup+2;
                nativeRoom.SetReady(ready);
            }
        }

        string StartBlock(Seat[] players)
        {
            if(!LobbyWaiting || !LobbyConnected)return "等待连接";
            if(players.Length==0 || Array.Exists(players,s=>!s.ready))return "等待全员准备";
            if(room!=null && !room.fillAI && (!players.Any(p=>p.team=="A") || !players.Any(p=>p.team=="E")))
                return "双方至少各需一人";
            return null;
        }

        void ToggleLobbyBp()
        {
            if(!LobbyHost || SeatPending || !LobbyWaiting || !LobbyConnected)return;
            if(room!=null)
            {
                StartCoroutine(LobbyAction("options",room.bpEnabled?"{\"bpEnabled\":false}":"{\"bpEnabled\":true}"));
                return;
            }
            try
            {
                nativeRoom.SetBp(!LobbyBP);
                waitingForReadyAgain=true;
                notice="";
            }
            catch(Exception e){notice=LobbyError(e);}
        }

        void StartLobbyBattle()
        {
            if(!LobbyHost || SeatPending || StartBlock(LobbyPlayers)!=null)return;
            notice="";
            if(room!=null)StartCoroutine(LobbyAction("start","{}"));
            else Deploy();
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
