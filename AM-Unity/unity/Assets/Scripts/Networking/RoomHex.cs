using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AshLan
{
    public sealed partial class NativeRoom
    {
        // A reconnect retains the last packet of that particular seat, not its
        // allies' offers. The VM thread sees only frozen Audience references.
        readonly Dictionary<string,LatestView> seatViews=new Dictionary<string,LatestView>();
        LatestView PrivateView(string id)
        {
            if(!seatViews.TryGetValue(id,out var view))seatViews.Add(id,view=new LatestView());
            return view;
        }

        // Vacate the lobby immediately so a deliberate leave cannot block
        // starting a match. Brief interruptions can reclaim only a still-free
        // slot, never somebody else's slot or the old ready flag.
        sealed class LobbyReturn
        {
            public Seat seat;
            public string ticket;
            public int watermark;
            public float expires;
        }
        readonly List<LobbyReturn> lobbyReturns=new List<LobbyReturn>();
        void RememberLobbySeat(string id)
        {
            var seat=seats.Find(s=>s.id==id);
            if(seat==null || !tickets.TryGetValue(id,out var key) || !lastOrders.TryGetValue(id,out int order))return;
            if(lobbyReturns.Count>=16)lobbyReturns.RemoveAt(0);
            lobbyReturns.Add(new LobbyReturn{seat=seat,ticket=key,watermark=order,expires=Time.realtimeSinceStartup+30});
        }
        string ReclaimLobbySeat(string key)
        {
            var item=lobbyReturns.Find(q=>q.ticket==key);
            if(item==null)return null;
            lobbyReturns.Remove(item);
            var old=item.seat;
            if(Time.realtimeSinceStartup>item.expires ||
                seats.Any(q=>q.id==old.id || q.hero==old.hero && (FixedTeams || q.team==old.team)) ||
                seats.Count(q=>q.team==old.team)>=Math.Max(1,catalog.maps.First(m=>m.id==Map).teamSize))
                return null;
            if(RoomLeaders.Excluded(NoLeaders,old.hero))old.hero=FreeOrdinaryHero(old.team,old.id);
            old.ready=false;
            seats.Add(old);
            tickets.Add(old.id,item.ticket);
            lastOrders.Add(old.id,item.watermark);
            return old.id;
        }

        int modeRevision;
        public bool HexMode { get; private set; }
        internal bool CanUseHex=>!trainingDuel && catalog?.maps!=null &&
            Array.Exists(catalog.maps,m=>m.id==Map && m.teamSize==5);
        internal bool CanSetHex=>Host && !Playing && !Drafting && CanUseHex &&
            peers.All(p=>p.id==null || p.hexCapable);

        internal bool SetRoomHex(bool enabled)
        {
            if(!CanSetHex || (enabled && choice.draft))return false;
            if(enabled==HexMode)return true;
            modeRevision++;
            HexMode=choice.hexMode=enabled;
            foreach(var seat in seats)seat.ready=seat.id==PlayerId;
            Lobby();
            return true;
        }

        void ApplyRoomMode(RoomMessage message)
        {
            modeRevision=message.modeRevision;
            if(!trainingDuel && message.leaderRuleCapable)
            {
                RoomOptionsSupported=true;
                NoLeaders=choice.noLeaders=message.noLeaders;
                choice.draft=message.draftEnabled;
            }
            if(!trainingDuel)HexMode=choice.hexMode=message.hexMode;
        }

        // The VM rechecks offer membership, round, token, active slot,
        // cooldown, targeting and player life state against authoritative data.
        bool ValidHexOrder(BattleOrder order)
        {
            if(!HexMode || string.IsNullOrEmpty(order.cardId) || order.cardId.Length>96)return false;
            if(order.type=="hexSelect206")return order.round>=0 && order.round<6 &&
                !string.IsNullOrEmpty(order.token) && order.token.Length<=256;
            return order.type=="hexActive206" && Mathf.Abs(order.x)<=2048 && Mathf.Abs(order.z)<=2048;
        }
    }

    public sealed partial class LanClient
    {
        // PC room uses the established terminal palette and independent head
        // icons. Other platforms and nonstandard boards retain their room UI.
        bool DrawRoomHex(float w,float h)
        {
            var lan=nativeRoom;
            if(Application.isMobilePlatform || lan==null || w<560 || h<320)return false;
            DeploymentStyles();
            InitPrts();
            PrtsGround(w,h);
            float margin=Mathf.Clamp(w*.034f,14,48),left=margin,right=w-margin;
            var seats=lan.Seats;
            var level=Array.Find(BattleCatalog.maps,m=>m.id==lan.Map);
            int slots=level?.teamSize==1?1:5;
            var accent=lan.HexMode?(Color)new Color32(255,198,85,255):PrtsCyan;
            DeployFill(new Rect(0,0,w,54),PrtsBlack);
            DeployFill(new Rect(left,10,3,33),accent);
            GUI.Label(new Rect(left+12,6,68,25),"PRTS",prLogo);
            GUI.Label(new Rect(left+12,27,115,16),"LAN  /  "+NativeRoom.Port,prThin);
            GUI.Label(new Rect(left+119,0,w-360,54),level?.name??"正在连接房主",depWhite);
            if(PrtsButton(new Rect(right-98,11,98,32),"离开房间"))
            {
                lan.Dispose();nativeRoom=null;options.seats=null;
                return true;
            }

            bool canChoose=lan.CanSetHex;
            bool enabled=GUI.enabled;
            GUI.enabled=enabled && canChoose;
            if(PrtsButton(new Rect(left,66,88,30),"标准对局",!lan.HexMode) && lan.HexMode)
                lan.SetRoomHex(false);
            if(lan.CanUseHex && PrtsButton(new Rect(left+92,66,88,30),"海克斯",lan.HexMode) && !lan.HexMode)
                lan.SetRoomHex(true);
            GUI.enabled=enabled;
            GUI.Label(new Rect(left+(lan.CanUseHex?192:102),66,right-left-192,30),
                lan.HexMode?"开局三选一  ·  每 3 分钟一次  /  最多 6 次":
                lan.FixedTeams?"5V5  /  固定阵容":slots==1?"1V1  /  单挑":"5V5  /  标准作战",depHeading);
            float col=(right-left-12)/2, top=108;
            float step=Mathf.Min(80,(h-top-94)/5);
            for(int team=0;team<2;team++)
            {
                bool blue=team==0;
                string side=blue?"A":"E";
                float x=left+team*(col+12);
                var tint=blue?PrtsCyan:(Color)new Color32(251,91,107,255);
                var group=Array.FindAll(seats,s=>s.team==side);
                DeployFill(new Rect(x,top,col,25),PrtsBlack);
                DeployFill(new Rect(x,top,4,25),tint);
                GUI.Label(new Rect(x+12,top,col-24,25),(blue?"蓝方   /   BLUE":"红方   /   RED")+"       "+group.Length+" / "+slots,prName);
                for(int i=0;i<slots;i++)
                {
                    int k=5*team+i;
                    Seat seat=lan.FixedTeams?Array.Find(group,z=>z.hero==Scrim.Heroes[k]):i<group.Length?group[i]:null;
                    string hero=seat?.hero??(lan.FixedTeams?Scrim.Heroes[k]:null);
                    float y=top+28+i*step, size=Mathf.Min(54,step-7);
                    bool mine=seat!=null && lan.PlayerId==seat.id;
                    DeployFill(new Rect(x,y,col,step-3),seat==null?(Color)new Color32(35,41,47,215):PrtsGrey);
                    DeployFill(new Rect(x,y,3,step-3),mine?tint:PrtsBlack);
                    var tile=new Rect(x+7,y+(step-size-3)/2,size,size);
                    var icon=hero==null?null:media?.Icon(hero);
                    if(icon!=null)GUI.DrawTexture(tile,icon,ScaleMode.ScaleAndCrop);
                    else GUI.Label(tile,(i+1).ToString("00"),prTab);
                    float tx=tile.xMax+8,tw=col-105-size;
                    var name=hero==null?"待加入":BattleHero(hero)?.name??hero;
                    string title=seat==null?name:seat.name+(mine?"   /  我":"");
                    if(step>=37)
                    {
                        GUI.Label(new Rect(tx,y+step*.5f-18,tw,17),title,prName);
                        GUI.Label(new Rect(tx,y+step*.5f-2,tw,15),
                            seat!=null?name:(lan.FixedTeams?ScrimLanes[i]:"空闲席位"),prThin);
                    }
                    else GUI.Label(new Rect(tx,y,tw,step-3),title,prName);
                    var flag=new Rect(x+col-77,y+(step-21)/2,68,18);
                    bool ready=seat?.ready==true;
                    if(ready)DeployFill(flag,tint);
                    GUI.Label(flag,seat==null?"AI 补位":seat.id=="local"?"房主":ready?"已就绪":"等待准备",ready?prLight:prTab);
                }
            }
            float bottom=h-58;
            DeployFill(new Rect(0,bottom,w,58),PrtsBlack);
            string info=!string.IsNullOrEmpty(notice)?notice:lan.Reconnecting?"正在恢复连接":
                lan.PlayerId==null?"正在连接房主":lan.Host?(lan.CanUseHex && !canChoose?"队员版本不支持海克斯":
                    lan.CanUseHex?"房主可切换模式，切换后队员需重新准备":"等待队员准备"):
                "由房主选择对局模式，准备后等待房主开始";
            GUI.Label(new Rect(left,bottom+6,right-left-155,46),info,prName);
            var mineSeat=Array.Find(seats,z=>z.id==lan.PlayerId);
            bool start=lan.Host?lan.CanStart:mineSeat!=null && !mineSeat.ready && !lan.Reconnecting;
            GUI.enabled=enabled && start;
            if(PrtsButton(new Rect(right-144,bottom+10,144,38),
                lan.Host?(lan.CanStart?"开始作战":"等待队员"):mineSeat?.ready==true?"已就绪":"准备",start))
            {
                if(lan.Host)Deploy();else lan.Ready();
            }
            GUI.enabled=enabled;
            return true;
        }
    }
}
