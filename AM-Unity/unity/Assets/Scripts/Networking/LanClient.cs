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
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            LoadMedals();
#endif
            StartCoroutine(LoadFrontEnd());
#if UNITY_STANDALONE_WIN
            StartCoroutine(media.WarmEquipment132());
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
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                    if(ack!=null && ack==webSync && !string.IsNullOrEmpty(json))
                    {
                        try{ack.CheckResync(json);}
                        catch(Newtonsoft.Json.JsonException){json=null;}
                    }
#else
                    if(ack!=null && ack==webSync)ack.CheckResync(json);
#endif
                    ok?.Invoke(json);
                }
                else
                {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                    if(action=="create" || action=="join")
                    {notice=EntryError257E(request.responseCode,json);yield break;}
#endif
                    if(webLobbyOpen28){notice=LobbyError28(request.responseCode);yield break;}
                    notice = request.error;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                    notice=ReadPacket257E(json)?.error??notice;
#else
                    if (json.StartsWith("{")) notice = JsonUtility.FromJson<Packet>(json).error ?? notice;
#endif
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

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // UNITY-FEEDBACK-257E/E-D. Keep the endpoint's protocol unchanged. The wider
        // edit buffer prevents a pasted leading space or seventh digit from silently
        // changing the requested room. A completely filled buffer can be truncated.
        const int RoomInputLimit257E=32;
        static bool RoomCode257E(string raw,bool lobby,out string normalized)
        {
            normalized=null;
            if(string.IsNullOrEmpty(raw) || raw.Length>=RoomInputLimit257E)return false;
            var text=new StringBuilder(6);
            foreach(var value in raw)
            {
                if(char.IsWhiteSpace(value) || value=='\u200B' || value=='\uFEFF')continue;
                char ch=value>='０' && value<='９'?(char)('0'+value-'０'):value;
                bool ascii=ch>='0' && ch<='9' || ch>='A' && ch<='Z' || ch>='a' && ch<='z';
                if(!ascii || text.Length>=6)return false;
                text.Append(ch);
            }
            if(text.Length!=6)return false;
            var candidate=text.ToString();
            // The restricted lobby accepts decimal codes only. A direct compatible
            // room can use a mixed case six-character code; never change its case.
            if(lobby && !WebLobby28E.Code(candidate))return false;
            normalized=candidate;
            return true;
        }

        static bool RoomInfo257E(Room row,string expected,string seat)
        {
            if(row==null || string.IsNullOrWhiteSpace(seat) || row.players==null)return false;
            // Do not allocate a normalisation buffer for every live update.
            if(expected!=null)
            {
                if(row.code!=expected)return false;
            }
            else if(!RoomCode257E(row.code,false,out var canonical) || canonical!=row.code)return false;
            bool found=false;
            foreach(var member in row.players)
            {
                if(string.IsNullOrWhiteSpace(member?.id))return false;
                if(member.id!=seat)continue;
                if(found)return false;
                found=true;
            }
            return found;
        }

        static Packet ReadPacket257E(string json)
        {
            if(string.IsNullOrWhiteSpace(json))return null;
            try{return JsonUtility.FromJson<Packet>(json);}
            catch(ArgumentException){return null;}
            catch(FormatException){return null;}
        }

        static Packet ReadCommand257E(string json)
        {
            // A lost acknowledgement must not grant success or cause a second cast.
            // Leave the queue free to send the next unrelated player action.
            return ReadPacket257E(json)??new Packet{accepted=false,reason="未收到有效操作回执，请核对对局状态。"};
        }

        static bool Welcome257E(string json,string expected,bool lobby,out Packet accepted)
        {
            accepted=null;
            var row=ReadPacket257E(json);
            if(row==null || string.IsNullOrWhiteSpace(row.token) || !RoomInfo257E(row.room,expected,row.id) ||
                lobby && !WebLobby28E.Code(row.room.code))return false;
            accepted=row;
            return true;
        }

        static string EntryError257E(long status,string json)
        {
            // Do not echo raw messages, room numbers, addresses or account information.
            string error=ReadPacket257E(json)?.error??"";
            if(error.Contains("中继"))return "中继连接失败，请确认房主在线并检查连接。";
            if(error.Contains("服务器房间数量已满"))return "服务器房间已满，请稍后再创建。";
            if(error.Contains("房间已满") || error.Contains("阵营已满") || error.Contains("席位已满"))
                return "房间或所选阵营已满，请检查空位。";
            if(error.Contains("已经开始") || error.Contains("已开始"))return "对局或禁选已开始，请等待下一局。";
            if(error.Contains("版本") || status==426)return "版本不兼容，请与房主核对游戏版本。";
            if(error.Contains("找不到房间") || error.Contains("房间已关闭") || status==404 || status==410)
                return "找不到房间或房间已关闭，请核对服务器与房间号。";
            if(status==401 || status==403)return "无法进入，请检查密码及房间权限。";
            if(status==429)return "操作频繁，请稍后重试。";
            if(status==0 || status==408 || status==504)return "连接未响应，请核对服务器地址及网络。";
            if(status>=500)return "服务器暂时不可用，请稍后重试。";
            if(status==400 || status==409)return "房间拒绝加入，请核对房间设置、编成和版本。";
            return "房间信息与请求不符或不完整，请核对服务器与房间号。";
        }

        static bool Packed257E(string json,out Packet packet,out bool ordered)
        {
            packet=null;
            ordered=false;
            var envelope=ReadPacket257E(json);
            if(string.IsNullOrWhiteSpace(envelope?.unityPacked))return false;
            try
            {
                var inner=RoomFrames.Unpack(Convert.FromBase64String(envelope.unityPacked));
                var result=ReadPacket257E(inner);
                if(result==null || result.room==null && result.snapshot==null)return false;
                packet=result;
                ordered=envelope.orderedMoves;
                return true;
            }
            catch(Exception e) when(e is FormatException || e is ArgumentException ||
                e is System.IO.InvalidDataException || e is System.IO.IOException){return false;}
        }
#endif

        IEnumerator Enter(bool create)=>Enter28(create,null,false,null);

        IEnumerator Enter28(bool create,string title,bool hidden,string password)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(!create)
            {
                if(!RoomCode257E(code,title!=null,out var requested257E))
                {notice="请输入完整的六位房间号。";yield break;}
                code=requested257E;
            }
#endif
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
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                // Match the code sent by this attempt, not the editable text field.
                if(!Welcome257E(json,create?null:entry.code,title!=null,out var p))
                {notice=EntryError257E(200,json);return;}
#else
                var p = JsonUtility.FromJson<Packet>(json);
                if(title!=null && (p?.room==null || string.IsNullOrEmpty(p.id) || string.IsNullOrEmpty(p.token)))
                {notice=LobbyError28(0);return;}
#endif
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
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                    bool invalidInfo257E=false;
#endif
                    req.SetRequestHeader("Authorization", "Bearer " + token);
                    req.downloadHandler = new RoomStream(json =>
                    {
                        if (session != generation || sync!=webSync || sync.Broken) return;
                        Packet p;
                        if(json.StartsWith("{\"unityPacked\":",StringComparison.Ordinal))
                        {
                            // Complete, team-filtered view. No V8 round-trip on the main thread.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                            if(!Packed257E(json,out p,out var orderFlag257E))
                            {
                                invalidInfo257E=true;
                                connected=false;
                                sync.Invalidate();
                                return;
                            }
                            orderedMoves=orderFlag257E;
#else
                            var envelope=JsonUtility.FromJson<Packet>(json);
                            orderedMoves=envelope.orderedMoves;
                            var inner=RoomFrames.Unpack(Convert.FromBase64String(envelope.unityPacked));
                            p=JsonUtility.FromJson<Packet>(inner);
#endif
                        }
                        else
                        {
                            try { p=sync.Read(json); }
                            catch(Exception e)
                            {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                                if(e is Newtonsoft.Json.JsonException || e is FormatException)
                                {
                                    invalidInfo257E=true;
                                    connected=false;
                                    sync.Invalidate();
                                    return;
                                }
#endif
                                // Let the coroutine reopen the stream outside the download callback.
                                connected=false;
                                Debug.LogWarning("Web snapshot resync: "+e.GetType().Name);
                                return;
                            }
                        }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                        // A room-elided frame is valid. A replacement roster must belong
                        // to this exact seat in the room accepted at join time.
                        if(p==null || p.room!=null && !RoomInfo257E(p.room,room?.code,id))
                        {
                            invalidInfo257E=true;
                            connected=false;
                            sync.Invalidate();
                            return;
                        }
#endif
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
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                    // Finish only the stream that reported the bad packet. Do not
                    // reset a newer session, retry a rejected seat or abort in a callback.
                    if(!ReferenceEquals(stream,req) || !ReferenceEquals(sync,webSync))yield break;
                    if(invalidInfo257E || req.responseCode==401 || req.responseCode==403 ||
                        req.responseCode==404 || req.responseCode==410)
                    {
                        stream=null;webSync=null;
                        ResetSession();
                        notice=invalidInfo257E?"房间数据异常，已退出本次连接。":"房间已关闭或席位失效，请重新加入。";
                        yield break;
                    }
#endif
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
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                            PlanAnswer59(ticket,ReadCommand257E(json).accepted);
#else
                            PlanAnswer59(ticket,JsonUtility.FromJson<Packet>(json).accepted);
#endif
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
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            var result=ReadCommand257E(json);
            if(result.accepted)return; // Only a new snapshot commits cards and cooldowns.
#else
            var result=JsonUtility.FromJson<Packet>(json);
            if(result.accepted)return; // Only a new snapshot commits cards and cooldowns.
#endif
            hexSent=null;
            notice=RejectedOrder;
            orderReason=string.IsNullOrEmpty(result.reason)?"强化未生效，请核对当前选项或技能状态":result.reason;
            orderNoticeUntil=Time.unscaledTime+2;
        }

        void WebOrderResult(string json)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            var result=ReadCommand257E(json);
            notice=result.accepted ? "" : (result.reason ?? "操作未生效，请核对目标和距离。");
#else
            var result=JsonUtility.FromJson<Packet>(json);
            notice=result.accepted ? "" : (result.reason ?? "Order rejected. Move closer to a visible enemy.");
#endif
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
            #if UNITY_STANDALONE_WIN
            if(selecting35){Canvas35(DrawContracts35);stallTrace?.EndGui();return;}
#endif
            if(webLobbyOpen28){DrawLobby28(width,height);return;}
            if(!frontTransition && nativeRoom!=null && localView==null && draftView==null && rulesTraining==null)
            {DrawRoomScreen(width,height);return;}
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
#if UNITY_STANDALONE_WIN
            if(finale257!=null && DrawCrystal257())
            {
                stallTrace?.EndGui();
                return;
            }
            if(report35!=null && !details35 && ink35!=null){Canvas35(DrawResult35);stallTrace?.EndGui();return;}
#if !UNITY_EDITOR
            if(ActiveMatch259 && !result259.legacy){ShowMatch259();stallTrace?.EndGui();return;}
#endif
#endif
            bool battleUi=localMatch!=null || nativeRoom!=null || room!=null;
            bool onField=localView!=null && playingReplay==null && rulesTraining==null && battleUi &&
                !store && !score && !tactics && string.IsNullOrEmpty(localView.winner);
            bool touchScore=TouchInterface && score && localView!=null && string.IsNullOrEmpty(localView.winner);
            var pane=onField || touchScore ? new Rect(0,0,width,height) : BattlePanelBounds(width,height);
            if((battlefield?.ChoosingMapPing==true || pingInputFrame==Time.frameCount) &&
                Event.current.type==EventType.MouseDown)Event.current.Use();
            #if UNITY_STANDALONE_WIN
            if(onField&&localView.contract35!=null)DrawWarnings35(pane);
#endif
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
            if(onField || rulesTraining!=null)battlefield?.DrawMapPingWheel();
            GUILayout.EndArea();
#if UNITY_STANDALONE_WIN
            if(details35)BackToReport35(width,height);
#if !UNITY_EDITOR
            else if(ActiveMatch259 && result259.legacy &&
                    Key35(new Rect(14,height-48,158,37),"返回评分",dark35,paper35,16,UiCue.Back))
                result259.legacy=false;
#endif
            if(stallTrace!=null)stallTrace.EndGui();
#endif
        }

        void OnApplicationQuit(){SaveSoundSettings();FinishRecording();PcPreferences64.Flush();}
        void OnDestroy()
        {
            if(touchAimMaterial)Destroy(touchAimMaterial);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (medalSheet != null) Destroy(medalSheet);
#if !UNITY_EDITOR
            ResetMatch259();
#endif
#endif
            if(observer28!=null)EndObservation28("");
            StopDraftSound21B();SaveSoundSettings();DisposeUiSounds19A();
            if(room!=null)ResetSession();else CloseLocal();
            media?.ReleaseBrushSound();
#if UNITY_STANDALONE_WIN
            media?.ReleaseStunTone();
#endif
        }
    }
}
