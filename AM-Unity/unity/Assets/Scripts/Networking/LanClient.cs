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
        bool webSetup,webAI=true;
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
            if(sceneMap!=null){options.map=sceneMap.mapId;sceneMap.gameObject.SetActive(false);}
            var cam=arenaCamera!=null?arenaCamera:Camera.main;
            if(cam==null)cam=new GameObject("Battle Camera").AddComponent<Camera>();
            arenaCamera=cam;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.06f,.09f,.11f);
            if(cam.GetComponent<AudioListener>()==null)cam.gameObject.AddComponent<AudioListener>();
            media=new BattleMedia(gameObject);
            StartCoroutine(LoadFrontEnd());
#if UNITY_STANDALONE_WIN
            CheckFrontEndSmokeArgs();
            CheckSimulationSmokeArgs();
#endif
            interfaceFont=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Noto Sans CJK SC","Droid Sans Fallback","Arial"},16);
        }

        IEnumerator Post(string action, string body, Action<string> ok)
        {
            int session = generation;
            using (var request = new UnityWebRequest(endpoint + "/api/" + action, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                if (token != null) request.SetRequestHeader("Authorization", "Bearer " + token);
                request.timeout = 8;
                yield return request.SendWebRequest();
                if (session != generation) yield break;
                string json = request.downloadHandler.text;
                if (request.result == UnityWebRequest.Result.Success) ok?.Invoke(json);
                else
                {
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

        IEnumerator Enter(bool create)
        {
            if (!Uri.TryCreate(server.Trim(), UriKind.Absolute, out var uri) ||
                (uri.Scheme != "http" && uri.Scheme != "https"))
            { notice = "Enter a full http:// server address."; yield break; }
            endpoint = uri.GetLeftPart(UriPartial.Authority);
            busy = true;
            notice = "";
            var entry = new Entry {code=code.Trim(),team=webSetup?options.team:create?"A":team,hero=webSetup?options.hero:"chen",
                mapId=options.map,bpEnabled=webSetup && options.draft,fillAI=webSetup && webAI,
                summons=options.summons,theresisTrialUnlocked=PlayerPrefs.GetInt("theresisTrial")==1};
            entry.name=RoomAlias(TerminalAlias,entry.name);
            yield return Post(create ? "create" : "join", JsonUtility.ToJson(entry), json =>
            {
                var p = JsonUtility.FromJson<Packet>(json);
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
                using (var req = new UnityWebRequest(endpoint + "/api/events?unity=1", "GET"))
                {
                    stream = req;
                    req.SetRequestHeader("Authorization", "Bearer " + token);
                    req.downloadHandler = new RoomStream(json =>
                    {
                        if (session != generation) return;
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
                            // Older hosts ignore the query and omit audioSlot on combat events.
                            p=NetworkProjection.Web(json);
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
                        if (Time.realtimeSinceStartup - lastFrame > 12) { req.Abort(); break; }
                        yield return null;
                    }
                    if (session != generation) yield break;
                    stream = null;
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

        IEnumerator LobbyAction(string action, string body)
        {
            busy = true;
            yield return Post(action, body, _ => { if (action == "leave") ResetSession(); });
            busy = false;
        }

        void ResetSession()
        {
            generation++;
            stream?.Abort(); stream = null;
            if(room!=null)CloseLocal();
            webSetup=false;webMap=null;
            room = null; snapshot = null; token = null; id = null; selected = null;
            connected = false; loaded = false; sending = false; pendingOrders.Clear(); lastQueuedMotion=null;
            orderedMoves=false; motionSerial=activeMotions=0;
            arena.Clear();
        }

        static string WebCommandJson(BattleOrder order)
        {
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
                    yield return Post("command",pendingOrders.Dequeue(),WebOrderResult);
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
            float scale = InterfaceScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            if(interfaceFont!=null && GUI.skin.font!=interfaceFont)GUI.skin.font=interfaceFont;
            float width = Screen.width / scale, height = Screen.height / scale;
            if (frontTransition || (rulesTraining == null && room == null && localView == null &&
                nativeRoom == null && draftView == null && rawMap == null && !library && playingReplay == null))
            {
                // Prime the two presentation passes while deployment is opaque.
                if(deployment!=null && Event.current.type==EventType.Repaint)
                {
                    PrepareBattleStyles();
                    PrepareDock();
                    battlefield?.PrepareHud(width);
                    PrepareOpeningHud(new Rect(0,0,width,height));
                }
                DrawFrontEnd(width, height);
                return;
            }
            bool battleUi=localMatch!=null || nativeRoom!=null || room!=null;
            bool onField=localView!=null && playingReplay==null && rulesTraining==null && battleUi &&
                !store && !score && !tactics && string.IsNullOrEmpty(localView.winner);
            bool touchScore=TouchInterface && score && localView!=null && string.IsNullOrEmpty(localView.winner);
            var pane=onField || touchScore ? new Rect(0,0,width,height) : BattlePanelBounds(width,height);
            if((battlefield?.ChoosingMapPing==true || pingInputFrame==Time.frameCount) &&
                Event.current.type==EventType.MouseDown)Event.current.Use();
            GUILayout.BeginArea(pane);
            if (rulesTraining != null)
                DrawRulesTraining(pane.width, pane.height);
            else if (battleUi && (room==null || localView!=null || draftView!=null))
                DrawLocal(pane.width, pane.height);

            else
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("ROOM " + room.code + "    " + room.phase + (connected ? "" : "    Connecting..."));
                GUI.enabled = !busy;
                if (GUILayout.Button("Leave", GUILayout.Width(70))) StartCoroutine(LobbyAction("leave", "{}"));
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                var me = Array.Find(room.players, p => p.id == id);
                if (room.phase == "waiting" || room.phase == "draft")
                {
                    foreach (var p in room.players)
                        GUILayout.Label(p.team + "   " + p.name + "   /   " + p.hero + (p.ready ? "   READY" : ""));
                    GUI.enabled = !busy;
                    if (me != null && GUILayout.Button(me.ready ? "Cancel ready" : "Ready", GUILayout.Width(180)))
                        StartCoroutine(LobbyAction("ready", me.ready ? "{\"ready\":false}" : "{\"ready\":true}"));
                    if (room.host == id && GUILayout.Button("Start match", GUILayout.Width(180)))
                        StartCoroutine(LobbyAction("start", "{}"));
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
            if(onField || rulesTraining!=null)battlefield?.DrawMapPingWheel();
            GUILayout.EndArea();
        }

        void OnApplicationQuit(){FinishRecording();}
        void OnDestroy() { if(room!=null)ResetSession();else CloseLocal(); }
    }
}
