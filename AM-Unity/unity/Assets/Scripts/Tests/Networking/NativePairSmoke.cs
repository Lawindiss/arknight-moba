#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        internal Vector3 PairFoot => followedActor.root.transform.position;
        internal bool PairHasPing(int kind,Vector2 ground)=>mapPings.Exists(p=>p.kind==kind && (p.ground-ground).sqrMagnitude<.01f);
        internal bool PairCastingQ => followedActor.lastDrawnRow==followedActor.sheet.rows[3];
    }

    // A Windows host and an opt-in rendered guest on loopback. The host observes
    // the full E projection underlying the network frame, without consulting
    // the rules engine again or using any data from the guest process.
    public sealed partial class NativeRoom
    {
        internal Snapshot ReadPairPacket(ref int sequence)
        {
            byte[] packet;
            lock(enemyView)
            {
                if(enemyView.sequence<=sequence || enemyView.packet==null)return null;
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
            int tick=Mathf.RoundToInt(frame.time*EmbeddedMatch.RoomHz);
            bool terminal=!string.IsNullOrEmpty(frame.winner);
            // Always retain the trade, first disconnect, recovery and decisive
            // snapshot. Sample only the log during the subsequent lane push.
            if(untilWin && !terminal && tick>1200 && tick%20!=0)return false;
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
                sample.eventTicks=Array.ConvertAll(frame.events,e=>Mathf.RoundToInt(e.time*EmbeddedMatch.RoomHz));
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
            result.finalTick=Mathf.RoundToInt(frame.time*EmbeddedMatch.RoomHz);
            result.coreId=core.id;
            result.blueCoreHp100=PairNumber(blue.hp);result.redCoreHp100=PairNumber(red.hp);
            result.lastHitFrom=hit.from;result.lastHitId=hit.id;
            result.lastHitDamage100=PairNumber(hit.n);result.lastHitTick=Mathf.RoundToInt(hit.time*EmbeddedMatch.RoomHz);
            result.endId=end.id;result.endTick=Mathf.RoundToInt(end.time*EmbeddedMatch.RoomHz);
            result.tailId=tail.id;result.tailType=tail.type;result.tailTick=Mathf.RoundToInt(tail.time*EmbeddedMatch.RoomHz);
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
        IEnumerator VerifyNativePair(string[] args)
        {
            var run=RunNativePair(args);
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
            // Pair smoke bypasses physical input, including the neutral frame after deployment.
            if(!host)
            {
                cancelMovement=false;
                mobileTouches.Reset();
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
            // Check world clicks as well as the minimap on both room clients.
            var me=Array.Find(localView.units,u=>u.id==LocalId);
            PairCheck(me!=null,"missing spawn operator");
            foreach(var offset in new[]{Vector2.zero,new Vector2(2.5f,0),new Vector2(0,2.5f)})
            {
                var world=new Vector2(me.x,me.z)+offset;
                var screen=battlefield.GroundScreen(area,world.x,world.y);
                PairCheck(battlefield.TryGroundPoint(area,screen,out var hit) &&
                    Vector2.Distance(world,new Vector2(hit.x,hit.z))<.05f,"spawn ground pick "+world);
            }
            PairTrace("PAIR_GROUND_PASS points=3 role="+(host?"desktop":"touch"));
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
            int portArg=Array.IndexOf(args,"-pairPort")+1;
            if(portArg>0)PairCheck(!host && portArg<args.Length && int.TryParse(args[portArg],out guestPort) &&
                guestPort>0 && guestPort<=65535,"invalid loopback guest port");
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
            hostAddress=relay?"127.0.0.1":NativeRoom.LanEndpoint("127.0.0.1",guestPort);
            // A remembered terminal alias or a visited loadout screen must
            // not affect this test. Leave the persisted preferences alone.
            terminalAlias=null;
            options.summons=new[]{"flash","heal"};
            options.map="prts-duel149h";options.team=host?"A":"E";options.hero="chen";
            bool mapPings=Array.IndexOf(args,"-pairMapPings")>=0;
#if UNITY_STANDALONE_WIN
            bool crystal=Array.IndexOf(args,"-pairCrystalSmoke")>=0;
            if(crystal)
            {
                PairCheck(!relay && Array.IndexOf(args,"-internetPair")<0,"loopback crystal fixture only");
                options.map="sanctuary-forest-185";options.hero=host?"chen":"saria";
            }
#endif
            if(mapPings)
            {
                options.map="sanctuary-forest-185";options.team="A";
                options.hero=host?"chen":"saria";
            }
            options.training=options.trial=options.draft=options.record=false;
            string publicCode=null;
#if UNITY_STANDALONE_WIN
            int codeArg=Array.IndexOf(args,"-internetPair")+1;
            if(codeArg>0)
            {
                PairCheck(!relay && codeArg<args.Length && RoomTunnel.Valid(args[codeArg]),"internet pair code");
                publicCode=args[codeArg];
                tryDirect=Array.IndexOf(args,"-tryDirect")>=0;
                options.team="A"; // both defaults, host must assign the duel guest to red
            }
#endif
            double opening=Time.realtimeSinceStartupAsDouble,welcomed=0;
            bool optIn=Array.IndexOf(args,"-lobbyDirect")>=0;
#if UNITY_STANDALONE_WIN
            if(!host && Array.IndexOf(args,"-pairTouchHud")>=0)touchLayoutSmoke=true;
#endif
            OpenRoom(host,loopbackOnly:true,loopbackPort:mapPings && host && publicCode==null?0:relay?guestPort:-1,internetCode:publicCode);
            PairCheck(nativeRoom!=null && nativeRoom.Host==host,"open room "+notice);
            var peer=nativeRoom;
            if(!host && Array.IndexOf(Environment.GetCommandLineArgs(),"-mobileGuestDecoder")>=0)
                peer.EnableGuestDecoder();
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
            if(publicCode!=null)
            {
                guestPort=peer.RoomPort;
                while(!peer.TunnelReady)
                {
                    PairCheck(nativeRoom==peer && Time.realtimeSinceStartupAsDouble<deadline,"public tunnel "+notice);
                    yield return null;
                }
                PairTrace("ASH_PUBLIC_TUNNEL_READY");
            }
            if(host)PairTrace("ASH_PAIR_LISTEN port="+peer.RoomPort);
            deadline=Time.realtimeSinceStartupAsDouble+90;
            bool ready=false;
            while(localView==null)
            {
                PairCheck(nativeRoom==peer && failure==null && Time.realtimeSinceStartupAsDouble<deadline,"lobby "+failure+" "+notice);
                if(optIn && !peer.WantsDirect && (host?peer.Seats.Length==2:peer.PlayerId!=null))peer.EnableDirect();
                if(!host && !ready && peer.PlayerId!=null)
                {
                    welcomed=Time.realtimeSinceStartupAsDouble;
                    peer.Ready();ready=true;
                }
                if(host && !peer.Playing && peer.Seats.Length==2 && peer.CanStart)
                {
                    Deploy();
                    PairCheck(peer.Playing && localView!=null,"deployment "+notice);
                    break;
                }
                yield return null;
            }
#if UNITY_STANDALONE_WIN
            if(crystal)
            {
                PairCheck(peer.Playing && localView.roster.Length==10,"5v5 deployment");
                while(localView.time<6 && Time.realtimeSinceStartupAsDouble<deadline)yield return null;
                if(host)StageFinalAttack();
                while(string.IsNullOrEmpty(localView.winner) && Time.realtimeSinceStartupAsDouble<deadline)yield return null;
                PairCheck(localView.winner=="A" && finale257!=null,"expected terminal crystal on "+result.role);
                var first=finale257;
                var finalView=localView;
                while(finale257==first && !first.BurstVisible && Time.realtimeSinceStartupAsDouble<deadline)yield return null;
                PairCheck(first.BurstVisible && first==finale257,"missing burst");
                CaptureSimulation(Path.Combine(Path.GetDirectoryName(Application.consoleLogPath),"crystal-"+result.role+".png"),true);
                while(finale257!=null && Time.realtimeSinceStartupAsDouble<deadline)yield return null;
                PairCheck(finale257==null && localView==finalView && peer.Playing,"terminal state changed");
                PairTrace("CRYSTAL_PAIR_PASS "+result.role+" team="+options.team+" touch="+TouchInterface+" winner="+localView.winner);
                if(host)yield return new WaitForSecondsRealtime(2);
                yield break;
            }
#endif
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
            if(publicCode!=null && !host)
                PairTrace("ASH_ENTRY joinMs="+(int)((welcomed-opening)*1000)+" readyToPlayMs="+(int)((Time.realtimeSinceStartupAsDouble-welcomed)*1000));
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
            var initialFoot=battlefield.PairFoot;
            LocalPoint(new Point{x=0,z=0},null);
            if(!host)
            {
                yield return new WaitForEndOfFrame();
                var foot=battlefield.PairFoot;
                float shift=Vector2.Distance(new Vector2(foot.x,foot.z),new Vector2(initialFoot.x,initialFoot.z));
                PairCheck(shift>0 && Find(result.seat).x==origin.x && Find(result.seat).z==origin.z,
                    "expected visual movement before first authoritative change");
                PairTrace("ASH_PAIR_PREDICT firstFrameDistance="+shift+" frameMs="+Time.unscaledDeltaTime*1000);
#if UNITY_STANDALONE_WIN
                if(touchLayoutSmoke && !string.IsNullOrEmpty(Application.consoleLogPath))
                    ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(Application.consoleLogPath),"guest-hud.png"));
#endif
                if(relay)
                {
                    // Sample the rendered root before and after LateUpdate on the
                    // input frame. Keep server movement and hit tests unchanged.
                    for(int i=0;i<=4;i++)
                    {
                        yield return new WaitForSecondsRealtime(.18f);
                        float axis=i==4?0:(i%2==0?-1:1);
                        float before=battlefield.PairFoot.x;
                        Order(new BattleOrder{type="move",x=axis});
                        yield return new WaitForEndOfFrame();
                        float delta=battlefield.PairFoot.x-before;
                        PairTrace("ASH_PAIR_TURN axis="+axis+" delta="+delta+" frameMs="+Time.unscaledDeltaTime*1000);
                        PairCheck(axis==0?Mathf.Abs(delta)<.001f:delta*axis>0,"late turn or stop");
                    }
                    yield return null;
                    Order(new BattleOrder{type="learn",i=0});
                    float until=Time.unscaledTime+4;
                    while(Find(result.seat).skillLv[0]==0 && Time.unscaledTime<until)yield return null;
                    var caster=Find(result.seat);
                    PairCheck(caster.skillLv[0]>0,"learn Q");
                    Order(new BattleOrder{type="skill",i=0,p=new Point{x=caster.x-3,z=caster.z}});
                    yield return new WaitForEndOfFrame();
                    PairCheck(battlefield.PairCastingQ && Find(result.seat).skillCd[0]<=0,"missing predicted Q");
                    while(Find(result.seat).skillCd[0]<=0 && Time.unscaledTime<until)yield return null;
                    PairCheck(Find(result.seat).skillCd[0]>0,"Q not confirmed");
                    PairTrace("ASH_PAIR_CAST_PASS Q before authoritative cooldown");
                    yield return new WaitForSecondsRealtime(.5f);
                    LocalPoint(new Point{x=0,z=0},null);
                }
            }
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
            if(publicCode!=null && !host)PairTrace("ASH_STREAM rttMs="+peer.PingMs+" maxGapMs="+peer.MaxGapMs+
                " direct="+peer.DirectFrames+" relayMs="+peer.RelayMs+" presented="+peer.ViewsPresented+" deltas="+peer.DeltaReceived+" in="+peer.ReceivedBytes+" out="+peer.SentBytes);
            PairTrace("ASH_PAIR_TRANSPORT udpOnly="+peer.UdpOnlyFrames+" udpReceived="+peer.UdpFramesReceived+" delta="+peer.DeltaReceived);
            PairCheck(result.rendered>0 && result.tx>0 && result.rx>0 && result.restores==1,"render, transport or reconnect counters");
            PairTrace("ASH_PAIR_RESULT "+JsonUtility.ToJson(result));
        }
    }
}
#endif
