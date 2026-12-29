#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshLan
{
#if UNITY_STANDALONE_WIN
    public sealed partial class Battlefield
    {
        internal float PairActorX(string id) => actors[id].root.transform.position.x;
        internal bool PairHasPing(int kind,Vector2 ground)=>mapPings.Exists(p=>p.kind==kind && (p.ground-ground).sqrMagnitude<.01f);
    }
#endif

    // A Windows host and an opt-in rendered guest on loopback. The host observes
    // the exact E packet published by its normal VM worker, never an additional
    // call into the rules engine or any data from the guest process.
    public sealed partial class NativeRoom
    {
#if UNITY_STANDALONE_WIN
        float pairReadUntil;
        internal int PairSentOrder => sentOrder;
        internal void HoldPairReader(float seconds)
        {
            if(!ConnectedPairGuest(Port))throw new InvalidOperationException("Expected loopback guest");
            pairReadUntil=Time.realtimeSinceStartup+seconds;
        }
        internal void InterruptPairLobby()
        {
            if(Playing || Reconnecting || !ConnectedPairGuest(Port))throw new InvalidOperationException("Expected loopback lobby");
            peers[0].socket.Close();
        }
        internal void StalePairReady()=>SendAction(new RoomMessage {type="ready",modeRevision=modeRevision-1});
#endif
        internal Snapshot ReadPairPacket(ref int sequence)
        {
            byte[] packet;
            lock(enemyView)
            {
                if(enemyView.packet==null || enemyView.sequence<=sequence)return null;
                packet=enemyView.packet;
                sequence=enemyView.sequence;
            }
            var body=new byte[RoomFrames.Size(packet)];
            Buffer.BlockCopy(packet,4,body,0,body.Length);
            if(RoomFrames.Sequence(body)!=sequence)throw new InvalidDataException("Pair packet sequence");
            return JsonUtility.FromJson<Snapshot>(RoomFrames.Unpack(body));
        }

        internal bool ConnectedPairGuest(int port)
        {
            return !Host && peers.Count==1 &&
                peers[0].socket.Client.RemoteEndPoint is System.Net.IPEndPoint endpoint &&
                System.Net.IPAddress.IsLoopback(endpoint.Address) && endpoint.Port==port;
        }

        internal void InterruptPairGuest(int port)
        {
            if(!Playing || Reconnecting || !ConnectedPairGuest(port))
                throw new InvalidOperationException("Expected one loopback guest connection");
            peers[0].socket.Close();
        }
    }

    public sealed partial class LanClient
    {
        [Serializable] class PairFrame
        {
            public string source,winner;
            public int tick,sequence,hostHp,guestHp;
            public string[] units,vision,events;
            public int[] eventTicks;
        }

        [Serializable] class PairScore
        {
            public int level,kills,deaths,assists,cs,gold,totalGold;
            public string[] items;
        }

        [Serializable] class PairResult
        {
            public string role,version,seat,other,winner;
            public int sentHit,receivedHit,initialHp,damagedHp,cutSequence,resumeSequence,
                firstOrder,lastOrder,restores,samples,rendered;
            public bool moved,movedAfter,spawnHidden,relay;
            public long tx,rx;
            public bool untilWin;
            public string coreId,lastHitFrom,tailType;
            public int pushOrders,finalTick,endId,endTick,lastHitId,lastHitTick,lastHitDamage100,
                blueCoreHp100,redCoreHp100,tailId,tailTick;
            public PairScore blueScore,redScore;
        }

        static void PairCheck(bool ok,string reason)
        {
            if(!ok)throw new InvalidOperationException("Native pair: "+reason);
        }

        static int PairNumber(float value)=>Mathf.RoundToInt(value*100);

        static void PairTrace(string text)
        {
#if UNITY_ANDROID
            androidPairLog.WriteLine(text);
#else
            Debug.Log(text);
#endif
        }

        static bool RecordPairView(string source,Snapshot frame,string guest,int sequence,bool untilWin)
        {
            int tick=Mathf.RoundToInt(frame.time*20);
            bool terminal=!string.IsNullOrEmpty(frame.winner);
            // Always retain the trade, first disconnect, recovery and decisive
            // snapshot. Sample only the log during the subsequent lane push.
            if(untilWin && !terminal && tick>600 && tick%10!=0)return false;
            var units=frame.units;
            int Hp(string id)
            {
                var unit=Array.Find(units,u=>u.id==id);
                return unit==null?-1:PairNumber(unit.hp);
            }
            var sample=new PairFrame{
                source=source,tick=tick,sequence=sequence,winner=frame.winner,
                hostHp=Hp("local"),guestHp=Hp(guest),
                units=Array.ConvertAll(units,u=>$"{u.id}/{u.team}/{u.alive}/{PairNumber(u.hp)}/{PairNumber(u.x)}/{PairNumber(u.z)}"),
                vision=Array.ConvertAll(frame.vision??Array.Empty<WorldEffect>(),
                    v=>$"{PairNumber(v.x)}/{PairNumber(v.z)}/{PairNumber(v.r)}"),
                events=Array.ConvertAll(frame.events??Array.Empty<CombatEvent>(),
                    e=>$"{e.id}/{e.type}/{e.from}/{e.to}/{PairNumber(e.n)}")
            };
            if(untilWin && terminal)
                sample.eventTicks=Array.ConvertAll(frame.events,e=>Mathf.RoundToInt(e.time*20));
            PairTrace("ASH_PAIR_VIEW "+JsonUtility.ToJson(sample));
            return true;
        }

        // Decisions are made from the host's visible projection and travel
        // through the same order queue used by the HUD. Both clocks stay live.
        sealed class PairPush
        {
            int nextDecision,lastOrder;
            string last;
            static float Distance(Unit a,Unit b) => Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
            public BattleOrder Next(Snapshot view,Unit me)
            {
                int tick=Mathf.RoundToInt(view.time*20);
                if(tick<nextDecision)return null;
                nextDecision=tick+10;
                if(!me.alive){last=null;return null;}
                BattleOrder Issue(string key,BattleOrder order)
                {
                    if(key==last && tick-lastOrder<27)return null;
                    last=key;lastOrder=tick;return order;
                }
                BattleOrder MoveTo(float at)=>Issue("go"+at,new BattleOrder{type="moveTo",x=at,z=at});
                BattleOrder Hit(Unit u)=>Issue(u.id,new BattleOrder{type="attack",target=u.id,p=new Point{x=u.x,z=u.z}});
                var home=Array.Find(view.units,u=>u.id=="baseA");
                var tower=Array.Find(view.units,u=>u.id=="towerE0");
                var fort=tower?.alive==true?tower:Array.Find(view.units,u=>u.id=="baseE");
                PairCheck(home!=null && fort!=null,"duel structures");
                if(me.skillLv[0]==0 && me.points>0)return Issue("learn",new BattleOrder{type="learn",i=0});
                int count=me.items?.Length??0;
                if(Distance(me,home)<22 && count<6 && me.gold>=250)
                    return Issue("buy"+count,new BattleOrder{type="buy",id=me.gold>=350 && count%2==0?"arena_1036":"arena_1042"});
                if(me.attack188?.phase=="windup" || me.attackMoveUntil153>view.time || me.stun>0)return null;
                float front=-3,closest=float.PositiveInfinity;
                bool covered=false;
                Unit enemy=null;
                foreach(var u in view.units)
                {
                    if(!u.alive || u.kind!="minion")continue;
                    if(u.team==me.team)
                    {
                        front=Mathf.Max(front,(u.x+u.z)*.5f);
                        covered|=Distance(u,fort)<=17;
                    }
                    else
                    {
                        float d=Distance(me,u);
                        if(d<closest){closest=d;enemy=u;}
                    }
                }
                float range=Distance(me,fort);
                if(tower?.alive!=true || covered || fort.hp<700)
                    return range<23 ? Hit(fort) : MoveTo(tower?.alive==true?26:55);
                if(closest<8.8f && me.skillCd[0]<=0 && me.mp>=40)
                {
                    float x=Mathf.Round(enemy.x),z=Mathf.Round(enemy.z);
                    return Issue("q",new BattleOrder{type="skill",i=0,x=x,z=z,p=new Point{x=x,z=z}});
                }
                if(closest<23 && Distance(enemy,fort)>19)return Hit(enemy);
                float at=Mathf.Round(Mathf.Clamp(front-2.5f,-3,17));
                return Vector2.Distance(new Vector2(me.x,me.z),new Vector2(at,at))>4.5f || range<=17 ? MoveTo(at) : null;
            }
        }

        PairScore PairScoreFor(Unit u)=>new PairScore {
            level=u.level,kills=u.kills,deaths=u.deaths,assists=u.assists,cs=u.cs,
            gold=Mathf.FloorToInt(u.gold),totalGold=ScoreTotalGold(u),items=u.items??Array.Empty<string>()
        };

        void PairFinish(PairResult result)
        {
            var frame=localView;
            PairCheck(frame.winner=="A" || frame.winner=="E","duel winner");
            string defeated=frame.winner=="A"?"E":"A";
            Unit Find(string id)=>Array.Find(frame.units,u=>u.id==id);
            var blue=Find("baseA");var red=Find("baseE");
            var core=defeated=="A"?blue:red;
            var other=defeated=="A"?red:blue;
            var tower=Find("tower"+defeated+"0");
            PairCheck(core!=null && !core.alive && core.hp==0 && other?.alive==true && other.hp>0 &&
                tower!=null && !tower.alive,"standing defeated structures");
            var hit=Array.FindLast(frame.events,e=>e.type=="hit" && e.to==core.id && e.n>0);
            var end=Array.FindLast(frame.events,e=>e.type=="end");
            PairCheck(hit!=null && !string.IsNullOrEmpty(hit.from) && end!=null && hit.id<end.id,
                "missing last hit or end event");
            // An attack presentation event can follow end on this same tick.
            var tail=frame.events[frame.events.Length-1];
            result.finalTick=Mathf.RoundToInt(frame.time*20);
            result.coreId=core.id;
            result.blueCoreHp100=PairNumber(blue.hp);result.redCoreHp100=PairNumber(red.hp);
            result.lastHitFrom=hit.from;result.lastHitId=hit.id;
            result.lastHitDamage100=PairNumber(hit.n);result.lastHitTick=Mathf.RoundToInt(hit.time*20);
            result.endId=end.id;result.endTick=Mathf.RoundToInt(end.time*20);
            result.tailId=tail.id;result.tailType=tail.type;result.tailTick=Mathf.RoundToInt(tail.time*20);
            PairCheck(result.finalTick==result.lastHitTick && result.endTick==result.finalTick &&
                result.tailTick==result.finalTick && tail.id>=end.id,"terminal tick");
            result.blueScore=PairScoreFor(Array.Find(frame.roster,u=>u.team=="A"));
            result.redScore=PairScoreFor(Array.Find(frame.roster,u=>u.team=="E"));
            PairCheck(result.blueScore.items.Length>0 && Array.IndexOf(result.redScore.items,"arena_1036")>=0,
                "missing purchases on scoreboard");
        }

        bool PairIconsReady()
        {
#if UNITY_ANDROID
            foreach(var row in localView.roster)
                foreach(string key in row.items??Array.Empty<string>())
                    if(!string.IsNullOrEmpty(key) && media.VisibleIcon(key)==null)return false;
            return true;
#else
            return ScoreIconsReady(localView.roster);
#endif
        }

        static void SavePairScore(string[] args)
        {
#if UNITY_ANDROID
            string path=Path.ChangeExtension(((FileStream)androidPairLog.BaseStream).Name,".png");
            var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            try
            {
                image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
                image.Apply();
                using var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);
                var png=image.EncodeToPNG();
                output.Write(png,0,png.Length);
            }
            finally { Destroy(image); }
#else
            int at=Array.IndexOf(args,"-logFile");
            PairCheck(at>=0 && at+1<args.Length,"missing local log folder");
            SaveFrontFrame(Path.GetDirectoryName(Path.GetFullPath(args[at+1])),"host-finish");
#endif
        }

#if UNITY_STANDALONE_WIN
        [Serializable] sealed class PairMove
        {
            public int index,order,dir,fromSequence,feedbackSequence,fromTick,feedbackTick;
            public float fromX,feedbackX,actorStartX,actorX;
            public double snapshotMs,frameEndMs;
        }

        // Same guest clock throughout. ReceiveNative runs before our callback,
        // so this observes an applied, authoritative snapshot, not socket arrival.
        // The root transform at frame end is not a physical display timestamp.
        sealed class PairMotion
        {
            public const int Count=12;
            public int completed;
            public bool Pending => sample!=null;
            PairMove sample;
            double start;
            float warmUntil,stableSince;
            Vector2 anchor;

            public void Observe(Snapshot view,string seat,int sequence)
            {
                if(sample==null || sample.feedbackSequence!=0 || sequence<=sample.fromSequence)return;
                var at=Time.realtimeSinceStartupAsDouble;
                var unit=Array.Find(view.units,u=>u.id==seat);
                if(unit==null || !unit.alive || (unit.x-sample.fromX)*sample.dir<=.01f)return;
                sample.snapshotMs=(at-start)*1000;
                sample.feedbackX=unit.x;
                sample.feedbackSequence=sequence;
                sample.feedbackTick=Mathf.RoundToInt(view.time*20);
            }

            public void Advance(LanClient client,NativeRoom peer,int sequence)
            {
                float now=client.localView.time;
                if(completed==Count || now<8 || Pending)return;
                // A nonzero directional input cancels the post-resume moveTo.
                if(warmUntil==0)
                {
                    client.Order(new BattleOrder{type="move",z=1});
                    warmUntil=now+.25f;
                    return;
                }
                if(now<warmUntil)return;
                if(warmUntil>0)
                {
                    client.Order(new BattleOrder{type="move"});
                    warmUntil=-1;
                    return;
                }
                var unit=Array.Find(client.localView.units,u=>u.id==peer.PlayerId);
                PairCheck(unit!=null && unit.alive,"movement probe seat");
                var position=new Vector2(unit.x,unit.z);
                float x=client.battlefield.PairActorX(peer.PlayerId);
                if(stableSince==0 || Vector2.Distance(position,anchor)>.001f || Mathf.Abs(x-unit.x)>.001f)
                {
                    stableSince=now;anchor=position;
                    return;
                }
                if(now-stableSince<.3f)return;
                sample=new PairMove{index=completed+1,dir=completed%2==0?1:-1,fromX=unit.x,actorStartX=x,
                    fromSequence=sequence,fromTick=Mathf.RoundToInt(now*20),order=peer.PairSentOrder+1};
                var order=new BattleOrder{type="move",x=sample.dir};
                start=Time.realtimeSinceStartupAsDouble;
                client.Order(order);
                PairCheck(peer.PairSentOrder==sample.order,"motion command not sent");
            }

            public void FrameEnd(LanClient client,NativeRoom peer)
            {
                float x=client.battlefield.PairActorX(peer.PlayerId);
                double elapsed=(Time.realtimeSinceStartupAsDouble-start)*1000;
                PairCheck(elapsed<5000,"missing motion response "+sample.index);
                if(sample.feedbackSequence==0 || (x-sample.actorStartX)*sample.dir<=.01f)return;
                sample.actorX=x;sample.frameEndMs=elapsed;
                client.Order(new BattleOrder{type="move"});
                PairTrace("ASH_PAIR_MOVE "+JsonUtility.ToJson(sample));
                completed++;sample=null;stableSince=0;
            }
        }

        IEnumerator RunHexPair(string[] args)
        {
            int role=Array.IndexOf(args,"-nativePairSmoke")+1;
            PairCheck(role>0 && role<args.Length && (args[role]=="host" || args[role]=="guest"),"hex pair role");
            bool host=args[role]=="host",shot=Array.IndexOf(args,"-hexPairShot")>=0;
            double deadline=Time.realtimeSinceStartupAsDouble+60;
            while(!frontReady && loadFailure==null && Time.realtimeSinceStartupAsDouble<deadline)yield return null;
            PairCheck(frontReady && (host?EnsureLocalEngine():localMatch==null),"hex front end");
            soakActive=true;
            hostAddress="127.0.0.1";
            terminalAlias=host?"主机":"队员";
            options.map="sanctuary-forest-185";options.team="A";options.hero=host?"chen":"eyja";
            options.summons=new[]{"flash","heal"};
            options.training=options.trial=options.draft=options.record=options.hexMode=false;
            options.scrim=null;
            OpenRoom(host,loopbackOnly:true);
            var peer=nativeRoom;
            PairCheck(peer!=null && peer.Host==host,"hex open "+notice);
            bool weak=Array.IndexOf(args,"-hexWeakPair")>=0;
            bool latency=Array.IndexOf(args,"-hexPairLatency")>=0;
            var probe=latency && !host ? new PairMotion() : null;
            int receivedMoves=0;
            int restored=0,starts=0,welcomes=0,lost=0,sequence=0,orderHigh=0,duplicateStarts=0;
            bool held=false,stalled=false,blocked=false;
            float holdTime=0,resumeTime=0;int holdSequence=0,resumeSequence=-1;
            double holdStarted=0;
            string assigned=null,other=null;
            var staleReady=false;
            peer.LostSeat+=id=>lost++;
            bool postOrder=false;
            string error=null;
            peer.RestoredSeat+=id=>restored++;
            peer.Received+=msg=>{
                if(msg.type=="error")error=msg.error;
                if(msg.type=="welcome")
                {
                    if(assigned!=null && assigned!=msg.player)error="seat changed";
                    assigned=msg.player;welcomes++;
                }
                if(msg.type=="start"){starts++;if(msg.resumed)duplicateStarts++;}
                if(msg.type=="snapshot")
                {
                    if(msg.snapshotSequence<sequence)error="stale snapshot";
                    sequence=msg.snapshotSequence;
                    probe?.Observe(localView,peer.PlayerId,sequence);
                }
                if(msg.type=="order")
                {
                    if(msg.orderSequence<=orderHigh)error="stale command";
                    orderHigh=msg.orderSequence;
                    if(latency && host && msg.order.type=="move" && msg.order.x!=0)
                    {
                        if(!postOrder || restored!=(weak?2:1) || msg.player!=other)error="motion order seat or phase";
                        receivedMoves++;
                        PairTrace($"ASH_PAIR_ORDER index={receivedMoves} order={orderHigh} dir={Mathf.RoundToInt(msg.order.x)}");
                    }
                }
                if(msg.type=="order" && restored>0 && msg.order.type=="moveTo")postOrder=true;
            };
            if(host)PairTrace("ASH_PAIR_LISTEN");
            deadline=Time.realtimeSinceStartupAsDouble+65;
            bool first=false,second=false,switched=false;
            while(localView==null)
            {
                PairCheck(nativeRoom==peer && error==null && Time.realtimeSinceStartupAsDouble<deadline,"hex lobby "+error+" "+notice);
                if(!host && !first && peer.PlayerId!=null)
                {
                    PairCheck(!peer.SetRoomHex(true),"guest changed mode");
                    peer.Ready();first=true;
                }
                if(host && !switched && peer.Seats.Length==2 && peer.CanStart)
                {
                    PairCheck(peer.SetRoomHex(true) && !peer.CanStart,"changing mode must revoke readiness");
                    switched=true;
                }
                if(peer.HexMode && !second)
                {
                    PairCheck(options.hexMode && peer.Seats.Length==2,"mode sync");
                    if(shot)
                    {
                        yield return null;
                        yield return new WaitForEndOfFrame();
                        int log=Array.IndexOf(args,"-logFile");
                        SaveFrontFrame(Path.GetDirectoryName(Path.GetFullPath(args[log+1])),host?"lan-host":"lan-guest");
                    }
                    second=true;
                    if(!host && weak)
                    {
                        peer.StalePairReady();
                        yield return new WaitForSecondsRealtime(.38f);
                        PairCheck(!peer.Playing && !Array.Find(peer.Seats,q=>q.id==peer.PlayerId).ready,"stale ready accepted");
                        staleReady=true;
                        peer.InterruptPairLobby();
                    }
                    else if(!host)peer.Ready();
                }
                if(!host && staleReady && welcomes==2 && peer.Seats.Length==2 && !peer.Reconnecting)
                {
                    PairCheck(peer.PlayerId==assigned && peer.HexMode && !Array.Find(peer.Seats,q=>q.id==assigned).ready,"lobby restore");
                    peer.Ready();staleReady=false;
                    PairTrace("ASH_HEX_LOBBY_PASS stale=blocked ready=reset");
                }
                if(host && switched && peer.Seats.Length==2 && peer.CanStart && second)
                {
                    Deploy();
                    while(deployment!=null && Time.realtimeSinceStartupAsDouble<deadline)yield return null;
                    PairCheck(deployment==null && peer.Playing && localView!=null,"hex deploy "+notice);
                    break;
                }
                yield return null;
            }
            string id=peer.PlayerId;
            other=Array.Find(peer.Seats,z=>z.id!=id).id;
            PairCheck(peer.Playing && peer.HexMode && localView.hexMode && localView.roster.Length==10,"hex match start");
            string selected=null,offerToken=null,offerCards=null;
            var initialField=battlefield;
            int matches=weak?2:1;
            bool cut=false,after=false;
            float finish=0;
            while(true)
            {
                PairCheck(nativeRoom==peer && error==null && Time.realtimeSinceStartupAsDouble<deadline,"hex progress "+error+" "+notice);
                if(weak && !host && peer.Reconnecting && offerToken!=null && selected==null && !blocked)
                {
                    var pending=Array.Find(localView.units,z=>z.id==id)?.hex254;
                    PairCheck(HexRecovering && pending?.token==offerToken && HasOffer(pending),"offer unavailable during disconnect");
                    ToggleHex(false);
                    PairCheck(!hexPanel,"cannot collapse during disconnect");
                    ToggleHex(true);
                    PairCheck(hexPanel && !ChooseHex(pending,0) && !HexPending(pending),"queued offline choice");
                    blocked=true;
                    PairTrace("ASH_HEX_RECONNECT_UI_PASS toggle=1 submit=blocked");
                }
                if(peer.Reconnecting || localView==null){yield return null;continue;}
                PairCheck(id==peer.PlayerId && peer.HexMode && localView.hexMode,"hex seat continuity");
                foreach(var row in localView.units)
                    if(row.id!=id)PairCheck(string.IsNullOrEmpty(row.hex254?.token) && (row.hex254?.cards?.Length??0)==0,"foreign offer in seat frame");
                var me=Array.Find(localView.units,z=>z.id==id)?.hex254;
                var ally=Array.Find(localView.units,z=>z.id==other)?.hex254;
                PairCheck(me!=null && ally!=null,"missing allied units");
                if(weak && !host && selected==null)
                {
                    if(offerToken==null)
                    {
                        PairCheck(me.cards?.Length==3 && !string.IsNullOrEmpty(me.token),"missing initial offer");
                        offerToken=me.token;offerCards=string.Join(",",me.cards);
                        peer.InterruptPairGuest(NativeRoom.Port);
                        yield return null;continue;
                    }
                    if(starts<2){yield return null;continue;}
                    PairCheck(ReferenceEquals(initialField,battlefield) && duplicateStarts==1,"arena rebuilt on first rejoin");
                    PairCheck(me.token==offerToken && me.cards!=null && string.Join(",",me.cards)==offerCards,"lost private options");
                    PairCheck(me.round==0,"offer advanced before submission, round="+me.round);
                    if(!held)
                    {
                        // Recover can replay the last cached seat packet. While that
                        // seat was offline, simulation time advanced without its
                        // sequence advancing. Exclude that gap from the reader test.
                        if(resumeSequence<0)
                        {
                            resumeSequence=sequence;resumeTime=localView.time;
                        }
                        if(sequence<=resumeSequence || localView.time<=resumeTime){yield return null;continue;}
                        held=true;holdTime=localView.time;holdSequence=sequence;
                        PairTrace($"ASH_HEX_LAG_START resume={resumeSequence} live={holdSequence} resumeTick={Mathf.RoundToInt(resumeTime*20)} liveTick={Mathf.RoundToInt(holdTime*20)}");
                        holdStarted=Time.realtimeSinceStartupAsDouble;
                        peer.HoldPairReader(1.35f);
                        yield return null;continue;
                    }
                    if(localView.time<holdTime+1.1f){yield return null;continue;}
                    int gap=sequence-holdSequence;
                    int elapsedMs=Mathf.RoundToInt((float)((Time.realtimeSinceStartupAsDouble-holdStarted)*1000));
                    PairCheck(gap>1 && elapsedMs>=1350,$"delayed reader did not catch up gap={gap} elapsedMs={elapsedMs}");
                    stalled=true;
                    PairTrace($"ASH_HEX_LAG_PASS readerMs=1350 gap={gap} private=unchanged elapsedMs={elapsedMs} tick={Mathf.RoundToInt(localView.time*20)}");
                }
                if(selected==null && me.cards?.Length==3 && !string.IsNullOrEmpty(me.token))
                {
                    selected=me.cards[host?0:1];
                    var order=new BattleOrder{type="hexSelect206",cardId=selected,round=me.round,token=me.token};
                    Order(order);
                    Order(order); // A second copy of this offer must never grant a second card.
                }
                if(selected!=null && me.selected?.Length>0)
                {
                    PairCheck(me.selected.Length==1 && me.selected[0]==selected,"lost or duplicated choice");
                    if(!host && !cut && ally.selected?.Length==1)
                    {
                        peer.InterruptPairGuest(NativeRoom.Port);
                        cut=true;
                    }
                    if(!host && cut && !after && welcomes==(weak?4:2) && starts==matches+1)
                    {
                        PairCheck(localMatch==null,"guest opened local VM");
                        PairCheck(ReferenceEquals(initialField,battlefield) && duplicateStarts==matches,"arena rebuilt after choice");
                        Order(new BattleOrder{type="moveTo",x=0,z=0});
                        after=true;finish=localView.time+1;
                    }
                    if(after && localView.time>=finish && probe!=null)
                    {
                        probe.Advance(this,peer,sequence);
                        if(probe.Pending)
                        {
                            yield return new WaitForEndOfFrame();
                            probe.FrameEnd(this,peer);
                        }
                    }
                    if(ally.selected?.Length==1 && (host?restored==matches && postOrder && lost>=matches+1:
                        after && localView.time>=finish && (probe==null || probe.completed==PairMotion.Count)))break;
                }
                yield return null;
            }
            if(latency)PairCheck((host?receivedMoves:probe.completed)==PairMotion.Count,"motion sample count");
            if(weak)
            {
                PairCheck(host?orderHigh>0:stalled && blocked && !HexRecovering,"missing weak-network coverage");
                PairTrace($"ASH_HEX_WEAK_PASS role={args[role]} seat={id} reconnects={matches} monotonic=1");
            }
            PairTrace($"ASH_HEX_PAIR_PASS role={args[role]} seat={id} pick={selected} ally={other} private=1 duplicate=blocked resumed={matches}");
        }

        IEnumerator VerifyNativePair(string[] args)
        {
            var run=Array.IndexOf(args,"-hexPairSmoke")>=0?RunHexPair(args):RunNativePair(args);
            while(true)
            {
                try{if(!run.MoveNext())break;}
                catch(Exception exception){FailSmoke(exception.ToString());yield break;}
                yield return run.Current;
            }
            Application.Quit(0);
        }

#endif
        // Exercise both input paths, the real team relay and the receiving battlefield.
        IEnumerator PairMapPings(bool host)
        {
            var area=new Rect(0,0,Screen.width/InterfaceScale,Screen.height/InterfaceScale);
            var layout=TouchLayout(area);
            PairCheck(Array.Exists(localView.roster,u=>u.id!=LocalId && u.team==options.team),"team roster");
            Vector2 Target(float fraction)=>new Vector2(fraction*activeMap.halfX,0);
            void Touch(TouchPhase phase,Vector2 pixel)
            {
                ApplyMobileTouches(area,layout,new[]{new BattleTouch(37,phase,pixel)},1);
            }
            float deadline=Time.realtimeSinceStartup+(host?70:25);
            for(int kind=1;kind<=3;kind++)
            {
                float offset=(kind-2)*.4f;
                var at=layout.Mini.center+Vector2.right*(layout.Mini.width*.5f*offset);
                if(host && kind==2)
                {
                    PairCheck(battlefield.BeginMapPing(area,layout.Mini,at,true,Time.unscaledTime),"desktop wheel");
                    UpdatePingSelection(at+Vector2.down*60,false,Time.unscaledTime,false);
                }
                if(!host && kind!=2)
                {
                    if(kind==3)Touch(TouchPhase.Began,layout.Signal.center);
                    Touch(kind==1?TouchPhase.Began:TouchPhase.Moved,at);
                    yield return new WaitForSecondsRealtime(.36f);
                    Touch(TouchPhase.Stationary,at);
                    PairCheck(battlefield.ChoosingMapPing,"long press");
                    var to=new Vector2(kind==1?layout.Safe.x+16:at.x+62,Mathf.Max(at.y,layout.Safe.y+80));
                    Touch(TouchPhase.Moved,to);
                    yield return new WaitForSecondsRealtime(.45f);
                    Touch(TouchPhase.Ended,to);
                }
                while(!battlefield.PairHasPing(kind,Target(offset)))
                {
                    PairCheck(Time.realtimeSinceStartup<deadline,"missing ping "+kind);
                    yield return null;
                }
                PairTrace("PAIR_MAP_PING kind="+kind+" x="+Target(offset).x);
                yield return new WaitForSecondsRealtime(.35f);
            }
            yield return new WaitForSecondsRealtime(5);
            for(int i=1;i<=3;i++)PairCheck(!battlefield.PairHasPing(i,Target((i-2)*.4f)),"expired ping");
            PairTrace("PAIR_MAP_PASS role="+(host?"desktop":"touch"));
            if(host)yield return new WaitForSecondsRealtime(2);
        }

        IEnumerator RunNativePair(string[] args)
        {
            int arg=Array.IndexOf(args,"-nativePairSmoke")+1;
            PairCheck(arg<args.Length && (args[arg]=="host" || args[arg]=="guest"),"expected host or guest");
            PairCheck(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null,"real graphics device required");
            bool host=args[arg]=="host";
            bool relay=Array.IndexOf(args,"-pairRelay")>=0;
            PairCheck(!relay || !host,"relay is guest only");
            int guestPort=relay?48789:NativeRoom.Port;
            bool untilWin=Array.IndexOf(args,"-pairUntilWin")>=0;
            PairCheck(!untilWin || !relay,"finish test requires a direct pair");
            var result=new PairResult{role=args[arg],version=Application.version,relay=relay,untilWin=untilWin};
            double deadline=Time.realtimeSinceStartupAsDouble+60;
            while(!frontReady && loadFailure==null && Time.realtimeSinceStartupAsDouble<deadline)yield return null;
            PairCheck(frontReady && (host ? EnsureLocalEngine() : localMatch==null),"front end "+loadFailure);
            if(!host)PairTrace("ASH_GUEST_ENGINE managed");
#if UNITY_STANDALONE_WIN
            soakActive=true; // Keep the real input methods below isolated from physical input.
#else
            PairCheck(!host && !relay && androidPairLog!=null,"Android pair must be a local guest");
#endif
            hostAddress="127.0.0.1";
            // A remembered terminal alias or a visited loadout screen must
            // not affect this test. Leave the persisted preferences alone.
            terminalAlias=null;
            options.summons=new[]{"flash","heal"};
            options.map="prts-duel149h";options.team=host?"A":"E";options.hero="chen";
            bool mapPings=Array.IndexOf(args,"-pairMapPings")>=0;
            if(mapPings)
            {
                options.map="sanctuary-forest-185";options.team="A";
                options.hero=host?"chen":"saria";
            }
            options.training=options.trial=options.draft=options.record=false;
            int mapPortArg=Array.IndexOf(args,"-pairMapPort")+1;
            if(mapPings && mapPortArg>0) {
                PairCheck(mapPortArg<args.Length && int.TryParse(args[mapPortArg],out guestPort) &&
                    guestPort>1024 && guestPort<65536,"local map port");
            }
            OpenRoom(host,loopbackOnly:true,loopbackPort:mapPings?guestPort:relay?guestPort:-1);
            PairCheck(nativeRoom!=null && nativeRoom.Host==host,"open room "+notice);
            var peer=nativeRoom;
            int welcomes=0,starts=0,lost=0,lastPacket=0,sequence=0;
            bool postOrder=false,retrying=false;
            string failure=null;
            peer.LostSeat+=id=>lost++;
            peer.RestoredSeat+=id=>result.restores++;
            peer.Received+=m=>
            {
                if(m.type=="error")failure=m.error;
                if(m.type=="welcome")
                {
                    if(!peer.ConnectedPairGuest(guestPort))failure="unexpected loopback endpoint";
                    if(m.roomProtocol!=1 || (welcomes>0 && m.player!=result.seat))failure="changed resume identity";
                    welcomes++;
                    if(welcomes>1)result.restores++;
                }
                if(m.type=="start")starts++;
                if(m.type=="snapshot")sequence=m.snapshotSequence;
                if(m.type!="order")return;
                if(m.orderSequence<=result.lastOrder || m.player!=result.other)failure="order sequence or seat";
                if(result.firstOrder==0)result.firstOrder=m.orderSequence;
                result.lastOrder=m.orderSequence;
                if(result.restores>0 && m.order.type=="moveTo")postOrder=true;
            };
            if(host)PairTrace("ASH_PAIR_LISTEN port="+peer.RoomPort);
            deadline=Time.realtimeSinceStartupAsDouble+90;
            bool ready=false;
            while(localView==null)
            {
                PairCheck(nativeRoom==peer && failure==null && Time.realtimeSinceStartupAsDouble<deadline,"lobby "+failure+" "+notice);
                if(!host && !ready && peer.PlayerId!=null){peer.Ready();ready=true;}
                if(host && !peer.Playing && peer.Seats.Length==2 && peer.CanStart)
                {
                    Deploy();
                    // PC 5v5 commits the room after the asynchronous arena build.
                    while(deployment!=null)
                    {
                        PairCheck(nativeRoom==peer && failure==null && Time.realtimeSinceStartupAsDouble<deadline,
                            "deployment wait "+failure+" "+notice);
                        yield return null;
                    }
                    PairCheck(peer.Playing && localView!=null,"deployment "+notice);
                    break;
                }
                yield return null;
            }
            if(mapPings)
            {
                // A slow first render can coincide with a reconnect. Start the
                // gesture after the guest is receiving live snapshots again.
                if(!host)
                {
                    float since=Time.realtimeSinceStartup;
                    int first=sequence;
                    while(Time.realtimeSinceStartup-since<2 || sequence<=first || localView==null)
                    {
                        PairCheck(nativeRoom==peer && Time.realtimeSinceStartupAsDouble<deadline,"map stream");
                        if(peer.Reconnecting || localView==null)
                        {
                            since=Time.realtimeSinceStartup;
                            first=sequence;
                        }
                        yield return null;
                    }
                }
                var run=PairMapPings(host);
                while(run.MoveNext())yield return run.Current;
                yield break;
            }
            PairCheck(peer.Playing && localView.roster?.Length==2 && activeMap?.id==options.map,"duel roster or map");
            result.seat=peer.PlayerId;
            result.other=Array.Find(localView.roster,u=>u.id!=result.seat)?.id;
            PairCheck(!string.IsNullOrEmpty(result.other) && (host?result.seat:result.other)=="local","seat assignment");
            string guest=host?result.other:result.seat;
            Unit Find(string id)=>Array.Find(localView.units,u=>u.id==id);
            var origin=Find(result.seat);
            result.spawnHidden=origin!=null && origin.team==options.team && Find(result.other)==null;
            PairCheck(result.spawnHidden,"unexpected spawn visibility");
            result.initialHp=PairNumber(origin.hp);
            int renderStart=Time.renderedFrameCount;
            bool attacked=false,cut=false,resumed=false;
            bool settled=false,retreated=false;
            var push=new PairPush();
            float last=-1,resumeAt=-1;
            Vector2 after=default;
            LocalPoint(new Point{x=0,z=0},null);
            deadline=Time.realtimeSinceStartupAsDouble+(untilWin?1500:90);
            while(true)
            {
                PairCheck(nativeRoom==peer && failure==null && Time.realtimeSinceStartupAsDouble<deadline,
                    "combat timeout or session loss "+failure+" "+notice);
                if(host)
                {
                    var sent=peer.ReadPairPacket(ref lastPacket);
                    if(sent!=null)RecordPairView("authority",sent,guest,lastPacket,untilWin);
                    if(settled && lost>=2)break;
                }
                else retrying|=peer.Reconnecting;
                if(localView==null || localView.time<=last){yield return null;continue;}
                last=localView.time;
                var me=Find(result.seat);
                var other=Find(result.other);
                PairCheck(me!=null && peer.PlayerId==result.seat,"missing self or changed seat");
                if(RecordPairView(result.role,localView,guest,host?0:sequence,untilWin))result.samples++;
                if(untilWin && !string.IsNullOrEmpty(localView.winner))
                {
                    PairCheck(resumed && result.movedAfter && (host ? result.pushOrders>0 : retreated),
                        "missing post-recovery input");
                    PairFinish(result);
                    settled=true;
                    deadline=Time.realtimeSinceStartupAsDouble+35;
                    while(!PairIconsReady() && Time.realtimeSinceStartupAsDouble<deadline-15)yield return null;
                    PairCheck(PairIconsReady(),"missing scoreboard icons");
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    SavePairScore(args);
                    if(!host)break;
                    continue;
                }
                var position=new Vector2(me.x,me.z);
                result.moved|=Vector2.Distance(position,new Vector2(origin.x,origin.z))>3;
                if(!attacked && last>=12 && result.moved && other!=null &&
                    Vector2.Distance(position,new Vector2(other.x,other.z))<7)
                {
                    LocalPoint(new Point{x=other.x,z=other.z},other);
                    attacked=true;
                }
                if(attacked)foreach(var e in localView.events??Array.Empty<CombatEvent>())
                {
                    if(e.type!="hit" || !e.attackLaunched188 || e.audioSlot>=0 || e.n<=0)continue;
                    if(e.from==result.seat && e.to==result.other && result.sentHit==0)result.sentHit=e.id;
                    if(e.to==result.seat && e.from==result.other && result.receivedHit==0)
                    {
                        result.receivedHit=e.id;
                        result.damagedHp=PairNumber(me.hp);
                    }
                }
                bool traded=result.sentHit>0 && result.receivedHit>0 && result.damagedHp<result.initialHp;
                if(!host && !cut && traded && last>=14)
                {
                    result.cutSequence=sequence;
                    peer.InterruptPairGuest(guestPort);
                    cut=true;
                }
                if(!resumed && traded && result.restores>0 && (host?postOrder:
                    retrying && !peer.Reconnecting && starts>=2 && sequence>result.cutSequence))
                {
                    resumed=true;resumeAt=last;
                    result.resumeSequence=host?lastPacket:sequence;
                    var unit=Find(guest);
                    PairCheck(unit!=null,"guest hidden before post-resume movement");
                    after=new Vector2(unit.x,unit.z);
                    if(!host)LocalPoint(new Point{x=5,z=5},null);
                }
                if(resumed)
                {
                    var unit=Find(guest);
                    if(unit!=null && Vector2.Distance(after,new Vector2(unit.x,unit.z))>1.5f)result.movedAfter=true;
                    if(result.movedAfter && last>=resumeAt+3)
                    {
                        if(!untilWin){if(!host || lost>=2)break;}
                        else if(host)
                        {
                            var command=push.Next(localView,me);
                            if(command!=null){Order(command);result.pushOrders++;}
                        }
                        else if(!retreated)
                        {
                            LocalPoint(new Point{x=70,z=70},null);
                            result.pushOrders++;
                            retreated=true;
                        }
                        else if(result.pushOrders==1 && last>=36 && me.alive && me.x>65 && me.z>65 && me.gold>=350)
                        {
                            // One ordinary guest purchase after walking back to
                            // the shop. Both clients must see it on the scoreboard.
                            Order(new BattleOrder{type="buy",id="arena_1036"});
                            result.pushOrders++;
                        }
                    }
                }
                yield return null;
            }
            PairCheck(!untilWin || settled,"missing settlement");
            result.winner=localView.winner;
            result.rendered=Time.renderedFrameCount-renderStart;
            result.tx=peer.SentBytes;result.rx=peer.ReceivedBytes;
            PairCheck(result.rendered>0 && result.tx>0 && result.rx>0 && result.restores==1,"render, transport or reconnect counters");
            PairTrace("ASH_PAIR_RESULT "+JsonUtility.ToJson(result));
        }
    }
}
#endif
