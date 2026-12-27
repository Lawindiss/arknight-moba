using System;
using System.Collections;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace AshLan
{
    public sealed partial class LanClient
    {
        bool webLobbyOpen28,webRestricted28;
        string lobbyBase28;
        WebLobby28E.Listing[] lobbyRows28=Array.Empty<WebLobby28E.Listing>();
        WebLobby28E.Feed observer28;
        UnityWebRequest watchRequest28;
        Battlefield watchStage28;
        Snapshot watchFrame28;
        string watchPass28,watchFocus28="";
        partial void DrawLobby28(float width,float height);

        static string LobbyError28(long status)
        {
            switch(status)
            {
                case 400:return "请检查房间设置、编成与服务器版本。";
                case 401:return "观战已过期，请重新进入。";
                case 403:return "无法进入，请检查密码及房间权限。";
                case 404:case 410:return "房间不存在或已关闭。";
                case 429:return "席位已满或操作频繁，请稍后重试。";
                default:return "无法连接兼容的 2.5.4 本机或局域网服务器。";
            }
        }

        void OpenLobby28()
        {
            if(!webSetup || busy || room!=null || nativeRoom!=null || localView!=null || token!=null)return;
            lobbyBase28=WebLobby28E.LocalOrigin(server);
            if(lobbyBase28==null){notice="请输入本机或局域网 IP 地址和端口。";return;}
            webLobbyOpen28=true;
            lobbyRows28=Array.Empty<WebLobby28E.Listing>();
            StartCoroutine(RefreshLobby28());
        }

        IEnumerator RefreshLobby28()
        {
            busy=true;
            notice="正在刷新公开房间…";
            using(var r=UnityWebRequest.Get(lobbyBase28+"/api/lobby"))
            {
                r.redirectLimit=0;r.timeout=8;
                yield return r.SendWebRequest();
                busy=false;
                if(!webLobbyOpen28)yield break;
                lobbyRows28=Array.Empty<WebLobby28E.Listing>();
                if(r.result!=UnityWebRequest.Result.Success){notice=LobbyError28(r.responseCode);yield break;}
                try
                {
                    lobbyRows28=WebLobby28E.Public(r.downloadHandler.text);
                    notice=lobbyRows28.Length==0?"暂无公开房间，可凭房间号进入私密房。":"选择房间后，可加入或延迟观战。";
                }
                catch(Exception){notice=LobbyError28(0);}
            }
        }

        // No POST can be substituted here by match input. A spectator ticket
        // exists only in memory and is never copied to the player token or URL.
        static IEnumerator ObserverPost28(string root,string path,string body,string ticket,Action<string> ok,Action<long> error)
        {
            if(ticket==null ? path!="spectate" : path!="spectator-config" &&
               path!="spectator-heartbeat" && path!="spectator-leave")throw new ArgumentException();
            using(var r=new UnityWebRequest(root+"/api/"+path,"POST"))
            {
                r.redirectLimit=0;r.timeout=8;
                r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                r.downloadHandler=new DownloadHandlerBuffer();
                r.SetRequestHeader("Content-Type","application/json");
                r.SetRequestHeader("X-Ark-Client-Capabilities",WebCapability21B);
                if(ticket!=null)r.SetRequestHeader("Authorization","Bearer "+ticket);
                yield return r.SendWebRequest();
                if(r.result!=UnityWebRequest.Result.Success){error?.Invoke(r.responseCode);yield break;}
                try{ok?.Invoke(r.downloadHandler.text);}
                catch(Exception){error?.Invoke(0);}
            }
        }

        IEnumerator StartObservation28(string target,string pass)
        {
            if(!webLobbyOpen28 || busy || observer28!=null || room!=null || !WebLobby28E.Code(target))yield break;
            busy=true;notice="正在申请观战席…";
            string name=RoomAlias(TerminalAlias,"PC");
            if(name.Length>24 || !WebLobby28E.Title(name))name="PC";
            var handshake=ObserverPost28(lobbyBase28,"spectate",WebLobby28E.Watch(target,name,pass),null,
                json=>{
                    if(!WebLobby28E.Ticket(json,target,out watchPass28)){notice=LobbyError28(0);return;}
                    observer28=new WebLobby28E.Feed(target);
                    notice="";
                },status=>notice=LobbyError28(status));
            pass=null;
            yield return handshake;
            busy=false;
            if(observer28==null)yield break;
            StartCoroutine(WatchStream28(observer28));
            StartCoroutine(WatchMaintenance28(observer28));
            StartCoroutine(AnimateObserver28(observer28));
        }

        void EndObservation28(string reason)
        {
            observer28=null;
            var old=watchPass28;
            watchPass28=null;
            watchRequest28?.Abort();watchRequest28=null;
            if(watchStage28!=null)
            {
                watchStage28.Dispose();watchStage28=null;
                arena.Clear();media.Reset();
            }
            watchFrame28=null;watchFocus28="";notice=reason;
            if(old!=null && isActiveAndEnabled)
                StartCoroutine(ObserverPost28(lobbyBase28,"spectator-leave","{}",old,null,null));
        }

        IEnumerator WatchMaintenance28(WebLobby28E.Feed feed)
        {
            string configured=null;
            while(observer28==feed)
            {
                if(feed.Map!=null && configured!=feed.Map)
                {
                    string requested=feed.Map;
                    yield return ObserverPost28(lobbyBase28,"spectator-config","{}",watchPass28,json=>{
                        if(observer28!=feed || requested!=feed.Map)return;
                        var map=JsonUtility.FromJson<Config>(json)?.map;
                        if(map==null || map.id!=requested)throw new FormatException();
                        watchStage28?.Dispose();watchStage28=null;
                        arena.Configure(map);
                        watchStage28=new Battlefield(arenaCamera,map,arena.Texture,null,true){Overview=true,SmoothMovement=true};
                        configured=requested;
                    },status=>{if(observer28==feed)EndObservation28(LobbyError28(status));});
                }
                if(observer28!=feed)yield break;
                if(feed.State=="ended"){notice="观战结束";yield break;}
                if(feed.Map==null){yield return new WaitForSecondsRealtime(.25f);continue;}
                // A healthy SSE connection refreshes the server's timeout on
                // every event. Heartbeat is only needed while reconnecting.
                if(watchRequest28==null)
                    yield return ObserverPost28(lobbyBase28,"spectator-heartbeat","{}",watchPass28,null,
                        status=>{if(observer28==feed && (status==401 || status==410))EndObservation28(LobbyError28(status));});
                yield return new WaitForSecondsRealtime(1);
            }
        }

        IEnumerator AnimateObserver28(WebLobby28E.Feed feed)
        {
            Snapshot drawn=null;
            while(observer28==feed)
            {
                if(watchStage28!=null)
                {
                    try
                    {
                        if(watchFrame28!=drawn)
                        {
                            PresentObservation28(drawn==null);
                            drawn=watchFrame28;
                        }
                        watchStage28.AnimateOperators(null);
                    }
                    catch(Exception){EndObservation28("无法显示当前地图，已退出观战。");}
                }
                yield return null;
            }
        }

        void PresentObservation28(bool first)
        {
            if(watchStage28==null || watchFrame28==null)return;
            watchStage28.Overview=watchFocus28.Length==0;
            watchStage28.Sync(watchFrame28,"A",watchFocus28);
            if(first)media.Prime(watchFrame28,watchFocus28);else media.Play(watchFrame28,watchFocus28);
        }

        IEnumerator WatchStream28(WebLobby28E.Feed feed)
        {
            int failures=0;
            while(observer28==feed && feed.State!="ended")
            {
                bool bad=false;
                float last=Time.realtimeSinceStartup;
                using(var r=new UnityWebRequest(lobbyBase28+"/api/spectator-stream?cap202="+WebCapability21B,"GET"))
                {
                    watchRequest28=r;
                    r.redirectLimit=0;
                    r.SetRequestHeader("Authorization","Bearer "+watchPass28);
                    r.downloadHandler=new RoomStream(json=>{
                        if(observer28!=feed || watchRequest28!=r || bad || feed.State=="ended")return;
                        try
                        {
                            var oldMap=feed.Map;
                            var frame=feed.Read(json);
                            last=Time.realtimeSinceStartup;
                            failures=0;notice="";
                            if(frame==null)return;
                            if(oldMap!=null && oldMap!=feed.Map)throw new FormatException();
                            var packet=NetworkProjection.Web(new JObject{["snapshot"]=frame}.ToString(Formatting.None),
                                frame["events"] as JArray);
                            watchFrame28=packet.snapshot;
                        }
                        catch(Exception){bad=true;}
                    });
                    var transfer=r.SendWebRequest();
                    while(observer28==feed && !transfer.isDone && !bad && feed.State!="ended" &&
                        Time.realtimeSinceStartup-last<12)yield return null;
                    if(observer28!=feed)yield break;
                    watchRequest28=null;
                    if(!transfer.isDone)r.Abort();
                    if(feed.State=="ended" && !bad){notice="观战结束";yield break;}
                    if(bad || r.responseCode==401 || r.responseCode==410 || ++failures>4)
                    {EndObservation28(bad?"收到不符合延迟观战协议的数据，已退出。":LobbyError28(r.responseCode));yield break;}
                }
                notice="正在重连延迟频道…";
                yield return new WaitForSecondsRealtime(1);
            }
        }
    }
}
