using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace AshLan
{
    // An outbound LocalTunnel allocation. Both ends bridge a single game
    // stream on loopback. No shell, arbitrary target or inbound LAN listener.
    internal sealed partial class RoomTunnel : IDisposable
    {
        const string Broker="localtunnel.me";
        const string Path="/ash-room-v1";
        const int Digits=8;
        internal const int MaxGuests=9;
        // Leave a handshake slot for a full-room response or a reconnect.
        internal const int ConnectionLimit=MaxGuests+1;
        internal int GuestLimit {get;private set;}=MaxGuests;
        readonly CancellationTokenSource lifetime=new CancellationTokenSource();
        readonly CancellationToken stop;
        readonly string name;
        readonly int gamePort;
        readonly TcpListener guest;
        int slots;
        volatile string failure;
        internal string Code {get;private set;}
        internal string Failure=>failure;
        internal const string MissingRelay="请安装含国内中继的版本";
        internal string JoinFailure=>Domestic?"国内房间连接失败，请核对房号和客户端版本":
            "普通中继可能已满或网络不可用，请核对房号和房间人数";
        internal volatile string Stage="正在连接中继";
        internal bool Ready=>Volatile.Read(ref slots)>0;
        internal int GuestPort=>((IPEndPoint)guest.LocalEndpoint).Port;

        internal static string NewCode(bool domestic=false,bool personal=false)
        {
            using var rng=RandomNumberGenerator.Create();
            var bytes=new byte[4];
            uint n;
            // The host expands its private 8-prefixed seed only after Sakura assigns a route.
            do {rng.GetBytes(bytes);n=BitConverter.ToUInt32(bytes,0);} while(n>=4200000000u);
            return (domestic?90000000u+n%10000000u:personal?80000000u+n%10000000u:10000000u+n%70000000u)
                .ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        internal static bool Valid(string code,bool hosting=false)
        {
            if(string.IsNullOrEmpty(code) || code[0]=='0')return false;
            bool directInvite=code[0]=='8' && !hosting;
            if(code.Length!=(directInvite?PersonalDigits:Digits))return false;
            foreach(char c in code)if(c<'0' || c>'9')return false;
            return !directInvite || TryPersonalRoute(code,out _,out _);
        }

        internal RoomTunnel(string code,int hostPort)
        {
            if(!Valid(code,hostPort!=0))throw new ArgumentException(InvalidCode);
            Code=code;
#if UNITY_EDITOR
            if(code[0]=='9' && NativeRoom.TestRelayPort>0)
            {
                relayHost=IPAddress.Loopback.ToString();
                relayPort=NativeRoom.TestRelayPort;
            }
            else
#endif
            if(code[0]=='9')
            {
                // Never send a domestic invite through the ordinary broker.
                if(!HasRelay)throw new InvalidOperationException(MissingRelay);
                if(hostPort!=0 && !CanHostDomestic)throw new InvalidOperationException("本机未配置国内节点");
                relayHost=endpointHost;
                relayPort=endpointPort;
            }
            else if(code[0]=='8')
            {
                if(hostPort==0)
                {
                    if(!TryPersonalRoute(code,out var host,out relayPort))
                        throw new ArgumentException(InvalidCode);
                    relayHost=host;
                }
            }
            else
            {
                using var hash=SHA256.Create();
                var digest=hash.ComputeHash(Encoding.ASCII.GetBytes("ash-lt-v1/"+code));
                name="ash-"+BitConverter.ToString(digest,0,10).Replace("-","").ToLowerInvariant();
            }
            stop=lifetime.Token;
            gamePort=hostPort;
            if(hostPort==0)
            {
                guest=new TcpListener(IPAddress.Loopback,0);
                guest.Start(1);
            }
            _=Task.Run(Run);
        }

        async Task Run()
        {
            try
            {
                if(PersonalHost)await RunPersonalHost();
                else if(Domestic)
                {
                    if(guest==null)await RunDomesticHost();
                    else await JoinDomestic();
                }
                else if(guest==null)await Host();
                else await Join();
            }
            catch(RelayBindingException e) when(!stop.IsCancellationRequested)
            {
                failure=e.Message;
            }
            catch(Exception e) when(!stop.IsCancellationRequested)
            {
                failure=guest!=null?JoinFailure:
                    PersonalHost?"个人中继建房失败，请检查樱花隧道和国内节点连接":
                    Domestic?"国内节点连接失败，请检查樱花隧道或改用普通中继":
                    "公网建房失败，请重建房间 ("+e.GetType().Name+")";
            }
            catch(Exception) when(stop.IsCancellationRequested) {}
            finally { guest?.Stop(); }
        }

        async Task Host()
        {
            using var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false});
            http.Timeout=TimeSpan.FromSeconds(12);
            http.MaxResponseContentBufferSize=4096;
            using var reply=await http.GetAsync("https://"+Broker+"/"+name,stop);
            reply.EnsureSuccessStatusCode();
            var result=JObject.Parse(await reply.Content.ReadAsStringAsync());
            int port=(int?)result["port"]??0;
            if((string)result["id"]!=name || (string)result["url"]!="https://"+name+".loca.lt" ||
                port<1024 || port>65535)throw new IOException("Room unavailable");
            int count=Math.Min(MaxGuests,Math.Max(1,(int?)result["max_conn_count"]??1));
            GuestLimit=count;
            var workers=new Task[count];
            for(int i=0;i<count;i++)workers[i]=Slot(port);
            await Task.WhenAll(workers);
            if(!stop.IsCancellationRequested)throw new IOException("Tunnel expired");
        }

        async Task Slot(int port)
        {
            int failures=0;
            while(!stop.IsCancellationRequested && failures<4)
            {
                using var remote=new TcpClient{NoDelay=true};
                using var cancel=stop.Register(remote.Dispose);
                bool connected=false;
                try
                {
                    using(var dial=CancellationTokenSource.CreateLinkedTokenSource(stop))
                    using(dial.Token.Register(remote.Dispose))
                    {
                        dial.CancelAfter(8000);
                        await remote.ConnectAsync(Broker,port);
                    }
                    var stream=remote.GetStream();
                    Interlocked.Increment(ref slots);
                    connected=true;
                    var first=new byte[1];
                    // An idle tunnel waits for a guest. Once the request begins,
                    // bound the time it may occupy this slot without authenticating.
                    if(await stream.ReadAsync(first,0,1,stop)!=1)throw new EndOfStreamException();
                    failures=0;
                    using var local=new TcpClient{NoDelay=true};
                    using var closeLocal=stop.Register(local.Dispose);
                    using var handshake=CancellationTokenSource.CreateLinkedTokenSource(stop);
                    handshake.CancelAfter(10000);
                    using var expire=handshake.Token.Register(remote.Dispose);
                    await Upgrade(stream,first[0],handshake.Token);
                    using var ws=WebSocket.CreateFromStream(stream,true,null,TimeSpan.Zero);
                    await Authenticate(ws,true,handshake.Token);
                    handshake.CancelAfter(Timeout.Infinite);
                    await local.ConnectAsync(IPAddress.Loopback,gamePort);
                    await Pump(local,ws);
                }
                catch(Exception) when(!stop.IsCancellationRequested) { failures++; }
                finally {if(connected)Interlocked.Decrement(ref slots);}
                await Task.Delay(failures==0?100:600,stop);
            }
        }

        // Only a WebSocket request for our game may reach the native room.
        static async Task Upgrade(NetworkStream stream,byte first,CancellationToken ct)
        {
            var buffer=new byte[8192];
            buffer[0]=first;
            int n=1;
            while(n<4 || buffer[n-4]!=13 || buffer[n-3]!=10 || buffer[n-2]!=13 || buffer[n-1]!=10)
            {
                if(n==buffer.Length)throw new InvalidDataException();
                int read=await stream.ReadAsync(buffer,n,buffer.Length-n,ct);
                if(read==0)throw new EndOfStreamException();
                n+=read;
            }
            var lines=Encoding.ASCII.GetString(buffer,0,n).Split(new[]{"\r\n"},StringSplitOptions.None);
            if(lines[0]!="GET "+Path+" HTTP/1.1")throw new InvalidDataException();
            string key=null;
            bool upgrade=false,version=false;
            foreach(string line in lines)
            {
                int i=line.IndexOf(':');
                if(i<1)continue;
                string value=line.Substring(i+1).Trim();
                switch(line.Substring(0,i).ToLowerInvariant())
                {
                    case "upgrade": upgrade=value.Equals("websocket",StringComparison.OrdinalIgnoreCase);break;
                    case "sec-websocket-key": key=value;break;
                    case "sec-websocket-version": version=value=="13";break;
                }
            }
            if(!upgrade || !version || key==null || Convert.FromBase64String(key).Length!=16)
                throw new InvalidDataException();
            using var sha=SHA1.Create(); // RFC 6455 switching-protocols response
            string accept=Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(key+"258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
            var response=Encoding.ASCII.GetBytes("HTTP/1.1 101 Switching Protocols\r\nConnection: Upgrade\r\nUpgrade: websocket\r\nSec-WebSocket-Accept: "+accept+"\r\n\r\n");
            await stream.WriteAsync(response,0,response.Length,ct);
        }

        async Task Join()
        {
            bool joined=false;
            while(!stop.IsCancellationRequested)
            {
                using var local=await guest.AcceptTcpClientAsync();
                local.NoDelay=true;
                using var closeLocal=stop.Register(local.Dispose);
                // Keep the native join buffered on loopback while the relay
                // becomes reachable. Never replay a partially forwarded stream.
                for(int attempt=0;attempt<3;attempt++)
                {
                    using var ws=new ClientWebSocket();
                    using var abort=stop.Register(ws.Abort);
                    try
                    {
                        ws.Options.Proxy=null;
                        using var handshake=CancellationTokenSource.CreateLinkedTokenSource(stop);
                        handshake.CancelAfter(7500);
                        using var expire=handshake.Token.Register(ws.Abort);
                        Stage=attempt==0?"正在连接中继":"正在重试连接 "+(attempt+1)+"/3";
                        await ws.ConnectAsync(new Uri("wss://"+name+".loca.lt"+Path),handshake.Token);
                        Stage="正在校验房间号";
                        await Authenticate(ws,false,handshake.Token);
                        Stage="正在同步席位";
                        handshake.CancelAfter(Timeout.Infinite);
                    }
                    catch(Exception e) when(!stop.IsCancellationRequested && !(e is InvalidDataException))
                    {
                        if(attempt==2)
                        {
                            if(!joined)throw;
                            break; // NativeRoom will reissue resume on a fresh socket.
                        }
                        await Task.Delay(500*(attempt+1),stop);
                        continue;
                    }
                    joined=true;
                    Interlocked.Increment(ref slots);
                    try {await Pump(local,ws);}
                    finally {Interlocked.Decrement(ref slots);}
                    break;
                }
            }
        }

        // The short code is an invitation, not a long-lived account credential.
        // Verify both directions before sending a nickname or resume ticket.
        async Task Authenticate(WebSocket ws,bool host,CancellationToken ct)
        {
            using var rng=RandomNumberGenerator.Create();
            using var mac=new HMACSHA256(Encoding.ASCII.GetBytes("ash-v1/"+Code));
            var nonce=new byte[32];
            rng.GetBytes(nonce);
            async Task<byte[]> Read()
            {
                var bytes=new byte[32];
                int at=0;
                while(true)
                {
                    var r=await ws.ReceiveAsync(new ArraySegment<byte>(bytes,at,32-at),ct);
                    if(r.MessageType!=WebSocketMessageType.Binary || r.Count==0)throw new InvalidDataException();
                    at+=r.Count;
                    if(r.EndOfMessage && at==32)return bytes;
                    if(r.EndOfMessage || at>=32)throw new InvalidDataException();
                }
            }
            Task Write(byte[] b)=>ws.SendAsync(new ArraySegment<byte>(b),WebSocketMessageType.Binary,true,ct);
            // Keep the first server frame separate from the HTTP upgrade.
            if(!host)await Write(nonce);
            byte[] other=await Read();
            if(host)await Write(nonce);
            byte[] Proof(bool fromHost)
            {
                byte[] input=new byte[65];
                input[0]=(byte)(fromHost?1:0);
                Buffer.BlockCopy(host?nonce:other,0,input,1,32);
                Buffer.BlockCopy(host?other:nonce,0,input,33,32);
                return mac.ComputeHash(input);
            }
            // The two direction-bound proofs depend on the nonces only. Send
            // ours immediately, but keep the game stream closed until verified.
            await Write(Proof(host));
            var received=await Read();
            if(!CryptographicOperations.FixedTimeEquals(received,Proof(!host)))throw new InvalidDataException();
        }

        async Task Pump(TcpClient local,WebSocket ws)
        {
            var stream=local.GetStream();
            async Task Send()
            {
                var bytes=new byte[16384];
                for(;;)
                {
                    int n=await stream.ReadAsync(bytes,0,bytes.Length,stop);
                    if(n==0)return;
                    await ws.SendAsync(new ArraySegment<byte>(bytes,0,n),WebSocketMessageType.Binary,true,stop);
                }
            }
            async Task Receive()
            {
                var bytes=new byte[16384];
                for(;;)
                {
                    var frame=await ws.ReceiveAsync(new ArraySegment<byte>(bytes),stop);
                    if(frame.MessageType!=WebSocketMessageType.Binary)return;
                    if(frame.Count>0)await stream.WriteAsync(bytes,0,frame.Count,stop);
                }
            }
            var sending=Send();
            var receiving=Receive();
            await Task.WhenAny(sending,receiving);
            local.Close();
            ws.Abort();
            try {await Task.WhenAll(sending,receiving);}
            catch(Exception) when(sending.IsCompleted && receiving.IsCompleted) {}
        }

        public void Dispose()
        {
            lifetime.Cancel();
            guest?.Stop();
        }
    }
}
