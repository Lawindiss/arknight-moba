#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.Collections;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AshLan
{
    public sealed partial class LanClient
    {
        // A hidden player has no screen backbuffer. Draw its actual battle
        // camera into a render target for the unattended player checks.
        bool SaveBattleView(string path,int width,int height)
        {
            var previous=arenaCamera.rect;
            var target=arenaCamera.targetTexture;
            var active=RenderTexture.active;
            var buffer=RenderTexture.GetTemporary(width,height,24);
            var image=new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                arenaCamera.targetTexture=buffer;
                battlefield.Viewport(new Rect(0,0,1,1));
                arenaCamera.Render();
                RenderTexture.active=buffer;
                image.ReadPixels(new Rect(0,0,width,height),0,0);
                image.Apply();
                System.IO.File.WriteAllBytes(path,image.EncodeToPNG());
                return BattlefieldDrawn(image);
            }
            finally
            {
                arenaCamera.targetTexture=target;
                battlefield.Viewport(previous);
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(buffer);
                Destroy(image);
            }
        }

        static bool BattlefieldDrawn(Texture2D frame)
        {
            int lit=0;
            for(int i=1;i<16;i++)
            for(int j=1;j<10;j++)
                if(frame.GetPixel(frame.width*i/16,frame.height*j/10).maxColorComponent>.17f)lit++;
            return lit>20;
        }

#if !(UNITY_STANDALONE_WIN && ASH_BALANCE_TRAINING && !UNITY_EDITOR)
        // The opt-in mixed test uses the normal session, map, order queue and
        // SSE stream. Its server and the actual browser run on this computer.
        IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            bool verifyLane=Array.IndexOf(args,"-sanctuaryLaneSmoke")>=0;
            bool playLane=Array.IndexOf(args,"-sanctuaryLanePractice")>=0;
            if(verifyLane || playLane)
            {
                // Standalone practice only. Use a normal walk from spawn and
                // advance the local simulation before the first camera sync.
                OpenLocal();
                if(localMatch==null){if(verifyLane)FailSmoke(notice);yield break;}
                options.map="sanctuary-forest-185";
                options.training=true;
                var map=localMatch.BeginSolo(options);
                var walk=new BattleOrder{type="moveTo",x=8,z=8};
                bool accepted=localMatch.Order(walk.CommandJson());
                var arrived=localMatch.Step(accepted?500:0);
                PrepareLocalField(map);
                CommitLocalView(arrived);
                if(!verifyLane)yield break;
                var eye=Array.Find(arrived.vision??Array.Empty<WorldEffect>(),e=>e.kind=="hero" &&
                    Mathf.Abs(e.x-walk.x)<1 && Mathf.Abs(e.z-walk.z)<1);
                if(eye?.sightRadii?.Length!=32 || eye.sightRadii[4]-eye.sightRadii[12]<80 || !map.GardenSanctuary)
                {FailSmoke("Missing lane contour in sanctuary practice");yield break;}
                string folder=System.IO.Path.GetDirectoryName(Application.consoleLogPath);
                yield return new WaitForSecondsRealtime(1);
                yield return new WaitForEndOfFrame();
                if(!SaveBattleView(System.IO.Path.Combine(folder,"sanctuary-lane.png"),1280,720))
                {FailSmoke("Missing rendered battlefield in sanctuary practice");yield break;}
                Debug.Log("SANCTUARY_LANE_PASS x="+eye.x+" z="+eye.z+" radii="+string.Join(",",eye.sightRadii));
                if(playLane)
                {
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"sanctuary-hud",image=>{
                        if(BattlefieldDrawn(image))Debug.Log("SANCTUARY_HUD_PASS");
                    });
                }
                else Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(args, "-csharpDuelPairSmoke") >= 0)
            {
                yield return VerifyRulesDuelPair(args);
                yield break;
            }
            if (Array.IndexOf(args, "-nativePairSmoke") >= 0)
            {
                yield return VerifyNativePair(args);
                yield break;
            }
#endif
            if (Array.IndexOf(args, "-combatParitySmoke") >= 0)
            {
                float readyDeadline = Time.realtimeSinceStartup + 60;
                while (!frontReady && loadFailure == null && Time.realtimeSinceStartup < readyDeadline)
                    yield return null;
                try
                {
                    if (!frontReady) throw new InvalidOperationException(loadFailure ?? "Roster timeout");
                    VerifyCombatParity();
                    Debug.Log("COMBAT_PARITY_PASS offline and TCP host");
#if UNITY_EDITOR
                    EditorApplication.Exit(0);
#else
                    Application.Quit(0);
#endif
                }
                catch (Exception e) { FailSmoke(e.ToString()); }
                yield break;
            }
            if (Array.IndexOf(args, "-csharpDuelSmoke") >= 0)
            {
                yield return VerifyRulesDuel();
                yield break;
            }
            if (Array.IndexOf(args, "-csharpTrainingSmoke") >= 0)
            {
                try
                {
                    VerifyRulesTraining();
                    Debug.Log("CSHARP_TRAINING_PASS");
#if UNITY_EDITOR
                    EditorApplication.Exit(0);
#else
                    Application.Quit(0);
#endif
                }
                catch (Exception e) { FailSmoke(e.ToString()); }
                yield break;
            }
            bool checkMotion=Array.IndexOf(args,"-sanctuaryMotionSmoke")>=0;
            if(checkMotion || Array.IndexOf(args,"-nativeGameSmoke")>=0)
            {
                OpenLocal();
                if(localMatch==null){FailSmoke(notice);yield break;}
                if(checkMotion)options.map="sanctuary-forest-185";
                options.training=true; BeginLocal();
                if(localView==null){FailSmoke(notice);yield break;}
                var initial=Array.Find(localView.units,u=>u.id=="local");
                var actor=checkMotion?GameObject.Find("local")?.GetComponent<SpriteRenderer>():null;
                if(checkMotion && (actor==null || activeMap.id!=options.map))
                {FailSmoke("Missing sanctuary player or map");yield break;}
                if(checkMotion)
                {
                    var eye=Array.Find(localView.vision??Array.Empty<WorldEffect>(),v=>v.kind=="hero" &&
                        initial!=null && Mathf.Abs(v.x-initial.x)<.05f && Mathf.Abs(v.z-initial.z)<.05f);
                    if(!(activeMap.sightWalls?.Length>0) || eye?.sightRadii?.Length!=32 ||
                       !Array.Exists(eye.sightRadii,r=>r!=eye.sightRadii[0]))
                    {FailSmoke("Missing sanctuary occluders or directional sight in the live player");yield break;}
                    Debug.Log("SANCTUARY_VISION_PASS walls="+activeMap.sightWalls.Length+" rays="+eye.sightRadii.Length);
                }
                Order(new BattleOrder{type="learn",i=0});
                Order(new BattleOrder{type="training176",action="dummyAdd",x=initial.x+4,z=initial.z+2});
                Order(new BattleOrder{type="skill",i=0,p=new Point{x=initial.x+4,z=initial.z+2}});
                float until=Time.realtimeSinceStartup+6;
                bool hit=false,cast=false;
                while(Time.realtimeSinceStartup<until && (!hit || checkMotion && !cast))
                {
                    var dummy=Array.Find(localView.units,u=>u.hero=="trainingDummy176");
                    hit|=dummy!=null && Array.Exists(localView.events??Array.Empty<CombatEvent>(),
                        e=>e.type=="hit" && e.from=="local" && e.to==dummy.id && e.n>0);
                    if(checkMotion && !cast && actor.sprite!=null && actor.sprite.name.StartsWith("Q_",StringComparison.Ordinal))
                    {
                        cast=true;
                        Debug.Log("SANCTUARY_POSE_PASS "+initial.hero+" "+actor.sprite.name);
                    }
                    yield return null;
                }
                if(!hit){FailSmoke("Missing authoritative skill hit on training dummy: "+notice);yield break;}
                if(checkMotion && !cast){FailSmoke("Skill failed to show the Q sprite on the player");yield break;}
#if UNITY_EDITOR
                var path=System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"../../.local/unity-smoke/native-scene.png"));
#else
                int logIndex=Array.IndexOf(args,"-logFile");
                var folder=logIndex>=0 && logIndex+1<args.Length?System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(args[logIndex+1])):Application.persistentDataPath;
                var path=System.IO.Path.Combine(folder,"native-player.png");
#endif
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                if(!SaveBattleView(path,960,540)){FailSmoke("Empty camera capture");yield break;}
                Debug.Log("NATIVE_PLAY_PASS source skill damaged training dummy; camera capture saved");
#if UNITY_EDITOR
                EditorApplication.Exit(0);
#else
                Debug.Log("NATIVE_PLAYER_PASS packaged V8, resources, skill damage and camera render");
                Application.Quit(0);
#endif
                yield break;
            }
            int flag = Array.IndexOf(args, "-smokeRoom");
            if (flag < 0)
            {
#if UNITY_EDITOR
                if(trainOnEditorPlay && sceneMap!=null){OpenLocal();if(localMatch!=null){options.training=true;BeginLocal();}}
#endif
                yield break;
            }
            if(flag+2>=args.Length || !Uri.TryCreate(args[flag+1],UriKind.Absolute,out var address) ||
                address.Scheme!="http" || address.Host!="127.0.0.1" || !string.IsNullOrEmpty(address.UserInfo))
            { FailSmoke("Expected local test server and room code"); yield break; }
            float opening=Time.realtimeSinceStartup+60;
            while(!frontReady && loadFailure==null && Time.realtimeSinceStartup<opening)yield return null;
            if(!frontReady){FailSmoke("web roster: "+loadFailure);yield break;}
            server = args[flag + 1]; code = args[flag + 2]; team = "E";
            bool managedRoom=Array.IndexOf(args,"-mixedCsharp")>=0;
            bool observeFinish=Array.IndexOf(args,"-mixedFinish")>=0;
            if(observeFinish && !managedRoom)
            { FailSmoke("Full spectator test requires the C# loopback room"); yield break; }
#if UNITY_STANDALONE_WIN
            if(observeFinish)soakActive=true;
#endif
            if(managedRoom)
            {
                webSetup=true;webAI=options.draft=false;
                options.map="prts-duel149h";options.team="E";options.hero="eyja";
                options.summons=new[]{"flash","heal"};
            }
            yield return Enter(false);
            if (room == null) { FailSmoke("join: " + notice); yield break; }
            yield return LobbyAction("ready", "{\"ready\":true}");
            float deadline = Time.realtimeSinceStartup + (observeFinish ? 1100 : 100);
            Unit origin = null;
            string target = null;
            CombatEvent dealt = null, taken = null;
            CombatEvent lastHit = null, endEvent = null;
            float viewedAt = -1;
            int viewed = 0;
            bool moved = false;
            float nextAttack = 0;
            int shopping = 0;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (room?.phase == "playing" && snapshot?.units != null)
                {
                    if (managedRoom != room.trainingShop)
                    { FailSmoke("Unexpected training shop for room authority"); yield break; }
                    var me = Array.Find(snapshot.units, u => u.id == id);
                    var peer = Array.Find(snapshot.units, u => u.kind == "hero" && u.id != id);
                    if (observeFinish)
                    {
                        if (me == null || me.hero!="eyja" || me.team!="E" || localMatch!=null || snapshot.time < viewedAt)
                        { FailSmoke("Invalid managed observer seat or clock"); yield break; }
                        if(snapshot.time>viewedAt){viewedAt=snapshot.time;viewed++;}
                        foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
                        {
                            if(e.type=="hit" && e.to=="baseE" && e.n>0 && (lastHit==null || e.id>lastHit.id))lastHit=e;
                            if(e.type=="end")endEvent=e;
                        }
                        if(string.IsNullOrEmpty(snapshot.winner) || localView?.winner!=snapshot.winner)
                        {yield return null;continue;}
                        var red=Array.Find(snapshot.units,u=>u.id=="baseE");
                        var blue=Array.Find(snapshot.units,u=>u.id=="baseA");
                        var roster=localView.roster ?? Array.Empty<Unit>();
                        var scoreA=Array.Find(roster,u=>u.team=="A");
                        var scoreE=Array.Find(roster,u=>u.team=="E");
                        int tick=Mathf.RoundToInt(snapshot.time*20);
                        if(webMap==null || webMap.id!="prts-duel149h" || activeMap!=webMap ||
                            snapshot.winner!="A" || red==null || red.alive || red.hp!=0 ||
                            blue==null || !blue.alive || blue.hp<=0 || lastHit==null || endEvent==null ||
                            (peer!=null && (peer.hero!="chen" || peer.team!="A")) ||
                            roster.Length!=2 || scoreA==null || scoreE==null || scoreA.level<1 || scoreA.cs<=0 ||
                            scoreE.level!=me.level || scoreE.gold!=me.gold || scoreA.items==null || scoreA.items.Length==0 ||
                            Mathf.RoundToInt(lastHit.time*20)!=tick || Mathf.RoundToInt(endEvent.time*20)!=tick ||
                            endEvent.id<=lastHit.id || viewed<100)
                        {FailSmoke($"Incomplete C# terminal view at {tick}, last hit {lastHit?.id}, end {endEvent?.id}");yield break;}
                        var result=new MixedFinish {
                            winner=snapshot.winner,tick=tick,coreId=red.id,coreHp100=Mathf.RoundToInt(red.hp*100),
                            blueCoreHp100=Mathf.RoundToInt(blue.hp*100),selfHp100=Mathf.RoundToInt(me.hp*100),
                            seenPeer=peer!=null,peerHp100=peer==null ? -1 : Mathf.RoundToInt(peer.hp*100),
                            blueScore=new MixedScore(scoreA),redScore=new MixedScore(scoreE),
                            blueTotalGold=ScoreTotalGold(scoreA),redTotalGold=ScoreTotalGold(scoreE),
                            lastHitId=lastHit.id,lastHitTick=Mathf.RoundToInt(lastHit.time*20),lastHitFrom=lastHit.from,
                            lastHitAmount100=Mathf.RoundToInt(lastHit.n*100),endId=endEvent.id,
                            endTick=Mathf.RoundToInt(endEvent.time*20),observedSnapshots=viewed };
                        Debug.Log("LAN_SMOKE_FINISH "+JsonUtility.ToJson(result));
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                        int screenshot=Array.IndexOf(args,"-mixedEvidence");
                        if(screenshot>=0 && screenshot+1<args.Length && !Application.isBatchMode)
                        {
                            // Give the score panel a chance to load the equipped item icons.
                            float limit=Time.realtimeSinceStartup+5;
                            while (!ScoreIconsReady(roster) && Time.realtimeSinceStartup<limit)
                                yield return null;
                            if (!ScoreIconsReady(roster))
                            {FailSmoke("Equipment icons missing at the end of the game");yield break;}
                            yield return null;
                            yield return new WaitForEndOfFrame();
                            SaveFrontFrame(args[screenshot+1],"unity");
                        }
#endif
                        Debug.Log($"LAN_SMOKE_PASS map={webMap.id} layout={webMap.unityJungle} C# mixed victory");
                        yield return new WaitForSecondsRealtime(3);
#if UNITY_EDITOR
                        EditorApplication.Exit(0);
#else
                        Application.Quit(0);
#endif
                        yield break;
                    }
                    if (me != null && origin == null)
                    {
                        if (managedRoom)
                        {
                            if (shopping == 0)
                            {
                                if (localView == null) { yield return null; continue; }
                                if (me.gold != 650 || TrainingQuote("arena_3114",me.items).Cost != 600)
                                { FailSmoke("Initial training shop balance or quote"); yield break; }
                                Order(new BattleOrder { type="buy", id="arena_1004" });
                                shopping = 1;
                            }
                            if (shopping == 1 && me.items?.Length == 1 && me.items[0] == "arena_1004")
                            {
                                if (me.gold != 450 || TrainingQuote("arena_3114",me.items).Cost != 400)
                                { FailSmoke("Missing component discount"); yield break; }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                                int shopEvidence = Array.IndexOf(args, "-mixedEvidence");
                                if (shopEvidence >= 0 && shopEvidence + 1 < args.Length && !Application.isBatchMode)
                                {
                                    SwitchPanel(BattlePanel.Store);
                                    query = "活玫瑰";
                                    yield return null;
                                    yield return new WaitForEndOfFrame();
                                    if (!store || shopCatalog.matches.Count != 1 || shopCatalog.matches[0].entry.id != "arena_3114")
                                    { FailSmoke("C# guest search failed"); yield break; }
                                    SaveFrontFrame(args[shopEvidence + 1],"upgrade");
                                    query = "";
                                    SwitchPanel(BattlePanel.None);
                                }
#endif
                                Order(new BattleOrder { type="buy", id="arena_3114" });
                                shopping = 2;
                            }
                            if (shopping < 2 || me.items?.Length != 1 || me.items[0] != "arena_3114")
                            { yield return null; continue; }
                            if (me.gold != 50 || TrainingQuote("arena_3114",me.items).Cost != 600)
                            { FailSmoke("Training shop retained the consumed component"); yield break; }
                            Debug.Log("LAN_SMOKE_UPGRADE item=arena_3114 gold=650,450,50 discount=200");
                        }
                        origin = me; Issue(new Point(), null);
                    }
                    if (me != null && origin != null && Mathf.Abs(me.x-origin.x) > 2) moved = true;
                    if (moved && me != null && peer != null && Time.realtimeSinceStartup >= nextAttack &&
                        Vector2.Distance(new Vector2(peer.x,peer.z),new Vector2(me.x,me.z)) < 20)
                    {
                        target = peer.id; Issue(null, peer);
                        nextAttack = Time.realtimeSinceStartup + 1;
                    }
                    if (moved && target != null && snapshot.events != null)
                    {
                        foreach (var e in snapshot.events)
                        {
                            if (e.type != "hit" || e.n <= 0) continue;
                            if (dealt == null && e.from == id && e.to == target) dealt = e;
                            if (taken == null && e.from == target && e.to == id) taken = e;
                        }
                    }
                    if (dealt != null && taken != null && me != null && peer != null &&
                        me.hp < me.maxHp && peer.hp < peer.maxHp)
                    {
                        if(webMap==null || webMap.id!=room.mapId || activeMap!=webMap)
                        {FailSmoke("Expected the server map in live play");yield break;}
                        if(localMatch!=null || me.team!="E" || peer.team!="A" ||
                            (managedRoom && (me.hero!="eyja" || peer.hero!="chen" || webMap.id!="prts-duel149h")))
                        {FailSmoke("Unexpected client-side simulation or mixed-room lineup");yield break;}
                        Debug.Log($"ASH_WEB_GUEST managed seat={me.team} hero={me.hero} peer={peer.hero}");
                        string EventKey(CombatEvent e) =>
                            $"{e.id}/{Mathf.RoundToInt(e.time*20)}/{Mathf.RoundToInt(e.n*100)}";
                        Debug.Log($"LAN_SMOKE_TRADE outgoing={EventKey(dealt)} incoming={EventKey(taken)} hp100={Mathf.RoundToInt(me.hp*100)}");
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                        int evidence = Array.IndexOf(args, "-mixedEvidence");
                        if (evidence >= 0 && evidence + 1 < args.Length && !Application.isBatchMode)
                        {
                            yield return new WaitForEndOfFrame();
                            SaveFrontFrame(args[evidence + 1], "unity");
                        }
#endif
                        Debug.Log($"LAN_SMOKE_PASS map={webMap.id} layout={webMap.unityJungle} moved={Mathf.Abs(me.x-origin.x):F2} both heroes damaged");
                        yield return new WaitForSecondsRealtime(2);
#if UNITY_EDITOR
                        EditorApplication.Exit(0);
#else
                        Application.Quit(0);
#endif
                        yield break;
                    }
                }
                yield return null;
            }
            FailSmoke("timeout phase=" + room?.phase + " moved=" + moved + " target=" + target + " " + notice);
            yield break;
        }
#endif
        bool ScoreIconsReady(Unit[] rows)
        {
            foreach(var row in rows)
                foreach(string key in row.items??Array.Empty<string>())
                    if(!string.IsNullOrEmpty(key) && media.VisibleIcon(key)==null)return false;
            return true;
        }
        [Serializable] sealed class MixedScore
        {
            public int level,kills,deaths,cs,gold;
            public string[] items;
            public MixedScore(Unit u)
            {
                level=u.level;kills=u.kills;deaths=u.deaths;cs=u.cs;gold=(int)u.gold;
                items=u.items??Array.Empty<string>();
            }
        }
        [Serializable] sealed class MixedFinish
        {
            public string winner,coreId,lastHitFrom;
            public MixedScore blueScore,redScore;
            public int blueTotalGold,redTotalGold;
            public bool seenPeer;
            public int tick,coreHp100,blueCoreHp100,selfHp100,peerHp100,lastHitId,lastHitTick,lastHitAmount100,endId,endTick,
                observedSnapshots;
        }

        static void FailSmoke(string why)
        {
            Debug.LogError("LAN_SMOKE_FAIL "+why);
#if UNITY_EDITOR
            EditorApplication.Exit(1);
#else
            Application.Quit(1);
#endif
        }
    }
}
#endif
