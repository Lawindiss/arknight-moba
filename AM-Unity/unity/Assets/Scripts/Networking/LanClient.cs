using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace AshLan
{
    public sealed partial class LanClient : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch() { if(FindObjectOfType<LanClient>()==null)new GameObject("灰烬交汇").AddComponent<LanClient>(); }

        string server = "http://127.0.0.1:8787", code = "", team = "E", endpoint, token, id;
        string notice = "", selected;
        Room room;
        Snapshot snapshot;
        readonly TacticalMap arena = new TacticalMap();
        bool busy, connected, loaded, sending;
        UnityWebRequest stream;
        WebSync26E webSync;
        int generation;
        float lastFrame;
        readonly System.Collections.Generic.Queue<string> pendingOrders=new System.Collections.Generic.Queue<string>();
        string lastQueuedMotion;
        bool orderedMoves;
        int motionSerial,activeMotions;
        const int MotionWindow=3;
        // Canonical key-up payload. One extra slot is reserved for a release
        // so a full movement window cannot keep the hero walking.
        const string StopMotion="{\"type\":\"move\",\"x\":0,\"z\":0}";
        bool webSetup,webAI=true,webHexMode;
        MapData webMap;
        void ExitBattle(){if(room!=null){if(!busy)StartCoroutine(LobbyAction("leave","{}"));}else CloseLocal();}
        [SerializeField] Camera arenaCamera;
        [SerializeField] ArenaArt sceneMap;
#if UNITY_EDITOR
        // A training shortcut applies to this Play session only, including older saved scenes.
        bool trainOnEditorPlay
        {
            get
            {
                const string key = "AshLan.PlayTrainingOnce";
                bool requested = UnityEditor.SessionState.GetBool(key, false);
                UnityEditor.SessionState.EraseBool(key);
                return requested;
            }
        }
#endif
        BattleMedia media;
        Font interfaceFont;

        void Awake()
        {
            Debug.Log($"ASH_CLIENT version={Application.version} platform={Application.platform} unity={Application.unityVersion}");
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            ApplyDesktopResolution();
            // Use the existing player budget on slow or virtualized swap chains.
            // Do not wait again for a monitor refresh after a long frame.
            if(Screen.currentResolution.refreshRateRatio.value<=60.1)QualitySettings.vSyncCount=0;
            Debug.Log($"ASH_PACING refresh={Screen.currentResolution.refreshRateRatio.value:F2} sync={QualitySettings.vSyncCount} target={Application.targetFrameRate}");
#endif
            if(sceneMap!=null){options.map=sceneMap.mapId;sceneMap.gameObject.SetActive(false);}
            var cam=arenaCamera!=null?arenaCamera:Camera.main;
            if(cam==null)cam=new GameObject("Battle Camera").AddComponent<Camera>();
            arenaCamera=cam;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.06f,.09f,.11f);
            if(cam.GetComponent<AudioListener>()==null)cam.gameObject.AddComponent<AudioListener>();
            media=new BattleMedia(gameObject);
            ReadSoundSettings();
            StartCoroutine(LoadFrontEnd());
#if UNITY_STANDALONE_WIN
            CheckFrontEndSmokeArgs();
            CheckSimulationSmokeArgs();
            CheckOperatorScaleSmokeArgs();
            CheckTowerArtSmokeArgs();
#endif
            interfaceFont=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Noto Sans CJK SC","Droid Sans Fallback","Arial"},16);
        }

        // Web room protocol paired with docs/releases/2.5.4-source.json.
        // Never adopt an arbitrary capability returned by a remote server.
        const string WebCapability21B="op250-v1-8df4dafc4f560401-94b37f22537b58b7";

        IEnumerator Post(string action, string body, Action<string> ok)
        {
            int session = generation;
            var ack = action=="heartbeat" || action=="command" ||
                action.StartsWith("command?",StringComparison.Ordinal) ? webSync : null;
            if(ack!=null)body=ack.WithAck(body);
            using (var request = new UnityWebRequest(endpoint + "/api/" + action, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("X-Ark-Client-Capabilities", WebCapability21B);
                if (token != null) request.SetRequestHeader("Authorization", "Bearer " + token);
                request.timeout = 8;
                if(webLobbyOpen28 || webRestricted28)request.redirectLimit=0;
                yield return request.SendWebRequest();
                if (session != generation) yield break;
                string json = request.downloadHandler.text;
                if (request.result == UnityWebRequest.Result.Success)
                {
                    if(ack!=null && ack==webSync)ack.CheckResync(json);
                    ok?.Invoke(json);
                }
                else
                {
                    if(webLobbyOpen28){notice=LobbyError28(request.responseCode);yield break;}
                    notice = request.error;
                    if (json.StartsWith("{")) notice = JsonUtility.FromJson<Packet>(json).error ?? notice;
                    if (request.responseCode == 401) ResetSession();
                }
            }
        }

        // A display name never replaces the server's player ID or reconnect ticket.
        internal static string RoomAlias(string raw,string fallback)
        {
            var alias=CleanAlias(raw??"");
            return string.IsNullOrWhiteSpace(alias)?fallback:alias;
        }

        IEnumerator Enter(bool create)=>Enter28(create,null,false,null);

        IEnumerator Enter28(bool create,string title,bool hidden,string password)
        {
            if(title!=null && (!webLobbyOpen28 || lobbyBase28!=WebLobby28E.LocalOrigin(server) ||
                !WebLobby28E.Title(title) || !create && !WebLobby28E.Code(code.Trim()) ||
                password==null || password.Length>128)){notice="请检查房间号和房间设置。";yield break;}
            if (!Uri.TryCreate(server.Trim(), UriKind.Absolute, out var uri) ||
                (uri.Scheme != "http" && uri.Scheme != "https"))
            { notice = "Enter a full http:// server address."; yield break; }
            endpoint = uri.GetLeftPart(UriPartial.Authority);
            busy = true;
            notice = "";
            var entry = new WebEntry26E {code=code.Trim(),team=webSetup?options.team:create?"A":team,hero=webSetup?options.hero:"chen",
                mapId=options.map,bpEnabled=webSetup && options.draft,fillAI=webSetup && webAI,
                hexMode206=create && webSetup && webHexMode,
                summons=options.summons,theresisTrialUnlocked=CanPickTheresis,dukeTrialUnlocked=CanPickDuke};
            entry.name=RoomAlias(TerminalAlias,entry.name);
            var body=JsonUtility.ToJson(entry);
            if(title!=null)body=WebLobby28E.Request(body,create,title,hidden,password);
            password=null;
            yield return Post(create ? "create" : "join", body, json =>
            {
                var p = JsonUtility.FromJson<Packet>(json);
                if(title!=null && (p?.room==null || string.IsNullOrEmpty(p.id) || string.IsNullOrEmpty(p.token)))
                {notice=LobbyError28(0);return;}
                webRestricted28=webLobbyOpen28;
                webLobbyOpen28=false;
                room = p.room; code = room.code; id = p.id; token = p.token;
                options.training=options.trial=false;
                StartCoroutine(Listen(generation));
                StartCoroutine(Maintain(generation));
            });
            busy = false;
        }

        IEnumerator Listen(int session)
        {
            while (session == generation)
            {
                orderedMoves=false;
                using (var req = new UnityWebRequest(endpoint + "/api/events?unity=1&roomElide199=1&cap202="+WebCapability21B, "GET"))
                {
                    stream = req;
                    if(webRestricted28)req.redirectLimit=0;
                    var sync=webSync=new WebSync26E(id);
                    req.SetRequestHeader("Authorization", "Bearer " + token);
                    req.downloadHandler = new RoomStream(json =>
                    {
                        if (session != generation || sync!=webSync || sync.Broken) return;
                        Packet p;
                        if(json.StartsWith("{\"unityPacked\":",StringComparison.Ordinal))
                        {
                            // Complete, team-filtered view. No V8 round-trip on the main thread.
                            var envelope=JsonUtility.FromJson<Packet>(json);
                            orderedMoves=envelope.orderedMoves;
                            var inner=RoomFrames.Unpack(Convert.FromBase64String(envelope.unityPacked));
                            p=JsonUtility.FromJson<Packet>(inner);
                        }
                        else
                        {
                            try { p=sync.Read(json); }
                            catch(Exception e)
                            {
                                // Let the coroutine reopen the stream outside the download callback.
                                connected=false;
                                Debug.LogWarning("Web snapshot resync: "+e.GetType().Name);
                                return;
                            }
                        }
                        if(p.room!=null)
                        {
                            room=p.room;
                            draftView=room.phase=="draft"?room.draft149s:null;
                            var seat=Array.Find(room.players,s=>s.id==id);
                            if(seat!=null)
                            {
                                options.team=seat.team;options.hero=seat.hero;
                                if(seat.summons?.Length==2)options.summons=seat.summons;
                            }
                        }
                        if(p.snapshot!=null)snapshot=p.snapshot;
                        connected = true;
                        lastFrame = Time.realtimeSinceStartup;
                    });
                    lastFrame = Time.realtimeSinceStartup;
                    var operation = req.SendWebRequest();
                    while (!operation.isDone && session == generation)
                    {
                        if (sync.Broken || Time.realtimeSinceStartup - lastFrame > 12) { req.Abort(); break; }
                        yield return null;
                    }
                    if (session != generation) yield break;
                    stream = null; webSync=null;
                    connected = false;
                }
                yield return new WaitForSecondsRealtime(1);
            }
        }

        IEnumerator Maintain(int session)
        {
            string configured = null;
            while (session == generation)
            {
                if (room.mapId != configured)
                {
                    string requested = room.mapId;
                    loaded=false;
                    configured=null;
                    yield return Post("config", "{\"unityView\":1}", json =>
                    {
                        webMap=JsonUtility.FromJson<Config>(json).map;
                        arena.Configure(webMap);
                        configured = requested;
                    });
                }
                if (session != generation) yield break;
                if(configured!=room.mapId && configured!=null)continue;
                string map=room.mapId;
                bool reporting=!loaded && room.phase=="loading" && configured==map;
                if(reporting)
                    yield return Post("loaded", "{\"progress\":100}", _ => loaded = room.mapId==map);
                else yield return Post("heartbeat", "{}", null);
                // A new map or the loading transition wakes this loop immediately.
                // Still back off failed requests instead of retrying every frame.
                float due=Time.realtimeSinceStartup+2;
                while(session==generation && Time.realtimeSinceStartup<due && room.mapId==map)
                {
                    if(!reporting && !loaded && configured==map && room.phase=="loading")break;
                    yield return null;
                }
            }
        }

        [Serializable] sealed class ReadySettings
        {
            public bool ready,theresisTrialUnlocked,dukeTrialUnlocked;
        }
        string ReadyBody(bool ready)=>JsonUtility.ToJson(new ReadySettings {
            ready=ready,theresisTrialUnlocked=CanPickTheresis,dukeTrialUnlocked=CanPickDuke
        });

        IEnumerator LobbyAction(string action, string body)
        {
            busy = true;
            yield return Post(action, body, _ => { if (action == "leave") ResetSession(); });
            busy = false;
        }

        void ResetSession()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(room!=null)replayTransfer?.Cancel();
#endif
            generation++;
            stream?.Abort(); stream = null; webSync=null;
            if(room!=null)CloseLocal();
            webSetup=false;webMap=null;webRestricted28=false;
            room = null; snapshot = null; token = null; id = null; selected = null;
            connected = false; loaded = false; sending = false; pendingOrders.Clear(); lastQueuedMotion=null;
            orderedMoves=false; motionSerial=activeMotions=0;
            arena.Clear();
        }

        static string WebCommandJson(BattleOrder order)
        {
            if(order.type=="hexSelect206")return WebHex27E.Choice(order.cardId,order.round,order.token);
            if(order.type=="hexActive206")return WebHex27E.Active(order.cardId,order.x,order.z);
            if(order.type=="move" && order.x==0 && order.z==0)return StopMotion;
            if(order.type=="move" || order.type=="moveTo")
                return JsonUtility.ToJson(new Move{type=order.type,x=order.x,z=order.z});
            if(order.type=="customBuild171" && order.op=="default")
                return "{\"type\":\"customBuild171\",\"items\":null}";
            return order.CommandJson();
        }

        bool CanOverlapMotion()
        {
            if(!orderedMoves || pendingOrders.Count==0)return false;
            // Inspect the head for a stop even if a skill has since been
            // enqueued behind it. Never bypass an earlier discrete action.
            if(pendingOrders.Peek()==StopMotion)return activeMotions<=MotionWindow;
            return activeMotions<MotionWindow && pendingOrders.Count==1 && lastQueuedMotion!=null;
        }

        IEnumerator SendOrders(int session)
        {
            sending = true;
            while (session == generation && pendingOrders.Count>0)
            {
                // On negotiated hosts, directional updates need not wait a full
                // HTTP round trip. A discrete action waits for all prior movement.
                if(CanOverlapMotion())
                    StartCoroutine(SendMotion(session,pendingOrders.Dequeue()));
                else if(activeMotions==0)
                {
                    string next=pendingOrders.Dequeue();
                    if(room?.hexMode206==true && next.StartsWith("{\"type\":\"hex",StringComparison.Ordinal))
                        yield return Post("command",next,WebHexResult);
                    else if(WebPlanTicket59(next,out int ticket))
                    {
                        yield return Post("command",next,json=>{
                            PlanAnswer59(ticket,JsonUtility.FromJson<Packet>(json).accepted);
                            WebOrderResult(json);
                        });
                    }
                    else yield return Post("command",next,WebOrderResult);
                }
                else yield return null;
            }
            if (session == generation) sending = false;
        }

        IEnumerator SendMotion(int session,string json)
        {
            int serial=++motionSerial;
            activeMotions++;
            try
            {
                yield return Post("command?moveSeq="+serial.ToString(System.Globalization.CultureInfo.InvariantCulture),json,
                    result=>{if(serial==motionSerial)WebOrderResult(result);});
            }
            finally {if(session==generation)activeMotions--;}
        }

        void WebHexResult(string json)
        {
            var result=JsonUtility.FromJson<Packet>(json);
            if(result.accepted)return; // Only a new snapshot commits cards and cooldowns.
            hexSent=null;
            notice=RejectedOrder;
            orderReason=string.IsNullOrEmpty(result.reason)?"强化未生效，请核对当前选项或技能状态":result.reason;
            orderNoticeUntil=Time.unscaledTime+2;
        }

        void WebOrderResult(string json)
        {
            var result=JsonUtility.FromJson<Packet>(json);
            notice=result.accepted ? "" : (result.reason ?? "Order rejected. Move closer to a visible enemy.");
        }

        void Issue(Point point, Unit enemy)
        {
            if(TouchInterface && enemy==null)return;
            selected = enemy?.id;
            QueueWeb(enemy == null ? JsonUtility.ToJson(new Move { x = point.x, z = point.z }) :
                JsonUtility.ToJson(new Attack { target = enemy.id, p = new Point {x = enemy.x, z = enemy.z} }), enemy==null?"moveTo":"attack");
        }
        void QueueWeb(string command,string type)
        {
            if(!connected)return;
            // Replace only adjacent, unsent motion. Never cross a cast, attack,
            // purchase, or a change between directional and ground targeting.
            bool motion=type=="move" || type=="moveTo";
            int count=pendingOrders.Count;
            if(motion && count>0 && lastQueuedMotion==type)
            {
                for(int i=1;i<count;i++)pendingOrders.Enqueue(pendingOrders.Dequeue());
                pendingOrders.Dequeue();
            }
            else if(count>=48)return;
            lastQueuedMotion=motion?type:null;
            pendingOrders.Enqueue(command);
            if (!sending) StartCoroutine(SendOrders(generation));
        }

        bool ShowBattleNotice => !string.IsNullOrEmpty(notice) && (notice!=RejectedOrder || Time.unscaledTime<orderNoticeUntil);

        void OnGUI()
        {
#if UNITY_STANDALONE_WIN
            var trace=openingTrace;
            if(trace==null){DrawClientGui();return;}
            bool paint=Event.current.type==EventType.Repaint;
            trace.Mark(paint?"paintBegin":"guiBegin");
            try { DrawClientGui(); }
            finally { trace.Mark(paint?"paintEnd":"guiEnd"); }
#else
            DrawClientGui();
#endif
        }
        void DrawClientGui()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // hotControl may only be released inside the GUI event loop.
            if(pcSliderRelease!=0)
            {
                if(GUIUtility.hotControl==pcSliderRelease)GUIUtility.hotControl=0;
                pcSliderRelease=0;
            }
            if(pcBlurred && (Event.current.isKey || Event.current.isMouse || Event.current.type==EventType.ScrollWheel))
            {Event.current.Use();return;}
#endif
            // Separate IMGUI actions can share a rendering frame.
            if(Event.current.rawType==EventType.MouseUp || Event.current.rawType==EventType.KeyDown)uiFrame19A=-1;
#if UNITY_STANDALONE_WIN
            if(stallTrace!=null)stallTrace.guiStart=StallTrace.Clock;
#endif
            float scale = InterfaceScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            if(interfaceFont!=null && GUI.skin.font!=interfaceFont)GUI.skin.font=interfaceFont;
            float width = Screen.width / scale, height = Screen.height / scale;
            if(webLobbyOpen28){DrawLobby28(width,height);return;}
            if (frontTransition || (rulesTraining == null && room == null && localView == null &&
                nativeRoom == null && draftView == null && rawMap == null && !library && playingReplay == null))
            {
                // Prime the two presentation passes while deployment is opaque.
                if(deployment!=null && Event.current.type==EventType.Repaint)
                {
                    PrepareBattleStyles();
                    PrepareDock();
                    battlefield?.PrepareHud(width);
#if UNITY_STANDALONE_WIN
                    openingTrace?.Mark("hudBegin");
#endif
                    PrepareOpeningHud(new Rect(0,0,width,height));
#if UNITY_STANDALONE_WIN
                    openingTrace?.Mark("hudEnd");
#endif
                }
                DrawFrontEnd(width, height);
#if UNITY_STANDALONE_WIN
                stallTrace?.EndGui();
#endif
                return;
            }
            bool battleUi=localMatch!=null || nativeRoom!=null || room!=null;
            bool onField=localView!=null && playingReplay==null && rulesTraining==null && battleUi &&
                !store && !score && !tactics && string.IsNullOrEmpty(localView.winner);
            bool touchScore=TouchInterface && score && localView!=null && string.IsNullOrEmpty(localView.winner);
            var pane=onField || touchScore ? new Rect(0,0,width,height) : BattlePanelBounds(width,height);
            GUILayout.BeginArea(pane);
            if (rulesTraining != null)
                DrawRulesTraining(pane.width, pane.height);
            else if (battleUi && (room==null || localView!=null || draftView!=null))
                DrawLocal(pane.width, pane.height);

            else
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("ROOM " + room.code + "    " + room.phase +
                    (room.hexMode206?"    海克斯":"") + (connected ? "" : "    Connecting..."));
                GUI.enabled = !busy && connected;
                if(!Application.isMobilePlatform && room.host==id && room.phase=="waiting" &&
                   GUILayout.Button(room.hexMode206?"切换标准":"切换海克斯",GUILayout.Width(115)))
                {
                    UiSound(UiCue.Confirm);
                    StartCoroutine(LobbyAction("options",WebHex27E.Mode(!room.hexMode206)));
                }
                GUI.enabled = !busy;
                if (GUILayout.Button("Leave", GUILayout.Width(70))) {UiSound(UiCue.Back);StartCoroutine(LobbyAction("leave", "{}"));}
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                var me = Array.Find(room.players, p => p.id == id);
                if (room.phase == "waiting" || room.phase == "draft")
                {
                    foreach (var p in room.players)
                        GUILayout.Label(p.team + "   " + p.name + "   /   " + p.hero + (p.ready ? "   READY" : ""));
                    GUI.enabled = !busy;
                    if (me != null && GUILayout.Button(me.ready ? "Cancel ready" : "Ready", GUILayout.Width(180)))
                        {UiSound(me.ready?UiCue.Back:UiCue.Confirm);StartCoroutine(LobbyAction("ready", ReadyBody(!me.ready)));}
                    if (room.host == id && GUILayout.Button("Start match", GUILayout.Width(180)))
                        {UiSound(UiCue.Confirm);StartCoroutine(LobbyAction("start", "{}"));}
                    GUI.enabled = true;
                }
                else if (snapshot?.units != null && me != null)
                {
                    GUILayout.Label((TouchInterface?"点敌人普攻":"Tap ground to move  /  Tap an enemy to attack") + "     |     " + (snapshot.winner ?? ""));
                    arena.Draw(new Rect(4, 92, width - 36, height - 130), snapshot.units, id, me.team,
                        selected, connected && room.phase == "playing", Issue);
                }
            }
            if(battleUi && localView!=null && playingReplay==null)
            {
                if(!touchScore && ShowBattleNotice && battleKey!=null && Event.current.type==EventType.Repaint)
                {
                    float y=onField ? BattleDock(pane).y-32 : pane.height-28;
                    DeployFill(new Rect((pane.width-320)/2,y,320,25),BattlePaper);
                    BattleLabel(new Rect((pane.width-320)/2,y,320,25),notice==RejectedOrder?orderReason:notice,battleKey,BattleGold);
                }
            }
            else if(room!=null || localMatch!=null)GUILayout.Label(notice);
            GUILayout.EndArea();
#if UNITY_STANDALONE_WIN
            if(stallTrace!=null)stallTrace.EndGui();
#endif
        }

        void OnApplicationQuit(){SaveSoundSettings();FinishRecording();PcPreferences64.Flush();}
        void OnDestroy() { if(observer28!=null)EndObservation28("");StopDraftSound21B();SaveSoundSettings();DisposeUiSounds19A();if(room!=null)ResetSession();else CloseLocal(); }
    }
}
