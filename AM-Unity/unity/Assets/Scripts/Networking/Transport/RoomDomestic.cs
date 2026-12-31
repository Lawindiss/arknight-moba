using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

namespace AshLan
{
    // A private build can carry the public relay hostname and port. No account
    // material enters Unity. Clients only dial the operator provisioned endpoint.
    internal sealed partial class RoomTunnel
    {
        // The public address is shared with guests. The forwarding target
        // belongs only to the host and must match the tunnel's local port.
        sealed class RelayBindingException : IOException
        {
            internal RelayBindingException(string message,Exception inner=null):base(message,inner) {}
        }
        volatile string relayHost;
        int relayPort;
        static bool checkedRelay;
        static string endpointHost;
        static int endpointPort;
        internal bool Domestic=>relayHost!=null;
        internal static bool HasRelay
        {
            get
            {
                if(!checkedRelay)
                {
                    checkedRelay=true;
                    var asset=UnityEngine.Resources.Load<UnityEngine.TextAsset>("AMRelay");
                    if(asset!=null)
                    {
                        var fields=asset.text.Trim().Split(':');
                        if(fields.Length==2 && Uri.CheckHostName(fields[0])==UriHostNameType.Dns &&
                            int.TryParse(fields[1],out int port) && port>=1024 && port<=65535)
                        {
                            endpointHost=fields[0];
                            endpointPort=port;
                        }
                    }
                }
                return endpointHost!=null;
            }
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        static string Helper=>System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AMUnity","RoomRelay","SakuraRoomHost.exe");
        internal static bool CanHostDomestic=>HasRelay && File.Exists(Helper);

        static int ReadLocalRelayPort()
        {
            string file=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Helper),"am-relay.port");
            if(!File.Exists(file))return 48838; // Original installer, before per-host configuration.
            if(int.TryParse(File.ReadAllText(file).Trim(),out int port) && port>=1024 && port<=65535)
                return port;
            throw new RelayBindingException("国内中继本机端口配置无效，请检查 am-relay.port");
        }
#else
        internal static bool CanHostDomestic=>false;
#endif

        // On Windows this listener receives only loopback connections from
        // the official forwarding client. A successful authenticated round trip
        // through the external port is required before publishing the room code.
        async Task RunDomesticHost(System.Diagnostics.Process personal=null,int personalPort=0)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            bool testing=false;
#if UNITY_EDITOR
            testing=NativeRoom.TestRelayPort>0;
#endif
            int localPort=personal!=null?personalPort:testing?relayPort:ReadLocalRelayPort();
            var listener=new TcpListener(IPAddress.Loopback,localPort);
            try
            {
                listener.Server.ExclusiveAddressUse=true;
                listener.Start(ConnectionLimit);
            }
            catch(SocketException e)
            {
                listener.Stop();
                string reason=e.SocketErrorCode==SocketError.AccessDenied?"被系统保留或拒绝":
                    e.SocketErrorCode==SocketError.AddressAlreadyInUse?"已被占用":"无法监听";
                throw new RelayBindingException($"国内中继本机端口 {localPort} {reason}，请检查房主端口配置",e);
            }
            using var cancel=stop.Register(listener.Stop);
            var capacity=new SemaphoreSlim(ConnectionLimit);
            try
            {
                using var original=testing || personal!=null?null:System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Helper)
                {
                    UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true
                });
                var helper=personal??original;
                if(personal!=null)
                {
                    personal.StandardInput.WriteLine("start");
                    personal.StandardInput.Flush();
                }
                using var accepting=CancellationTokenSource.CreateLinkedTokenSource(stop);
                using var stopAccept=accepting.Token.Register(listener.Stop);
                var server=AcceptLoop();
                try
                {
                    for(int attempt=0;attempt<6;attempt++)
                    {
                        await Task.Delay(attempt==0?1200:900,stop);
                        if(helper?.HasExited==true || server.IsCompleted)throw new IOException("Relay client stopped");
                        try
                        {
                            await Dial(null,true);
                            Interlocked.Increment(ref slots);
                            while(helper?.HasExited!=true && !server.IsCompleted)await Task.Delay(500,stop);
                            throw new EndOfStreamException();
                        }
                        catch(Exception e) when(!stop.IsCancellationRequested && !Ready && !(e is RelayBindingException)) {}
                    }
                    throw new IOException("Relay unavailable");
                }
                finally
                {
                    accepting.Cancel();
                    original?.StandardInput.Close();
                    try {await server;}catch(Exception) when(accepting.IsCancellationRequested) {}
                }

                async Task AcceptLoop()
                {
                    while(!accepting.IsCancellationRequested)
                    {
                        var tcp=await listener.AcceptTcpClientAsync();
                        if(!capacity.Wait(0)){tcp.Dispose();continue;}
                        _=Serve(tcp);
                    }
                }

                async Task Serve(TcpClient tcp)
                {
                    try
                    {
                        using var close=accepting.Token.Register(tcp.Dispose);
                        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(accepting.Token);
                        deadline.CancelAfter(6000);
                        using var expire=deadline.Token.Register(tcp.Dispose);
                        tcp.NoDelay=true;
                        var stream=tcp.GetStream();
                        byte[] kind=new byte[1];
                        if(await stream.ReadAsync(kind,0,1,deadline.Token)!=1 || kind[0]>1)return;
                        using var ws=WebSocket.CreateFromStream(stream,true,null,TimeSpan.Zero);
                        await Authenticate(ws,true,deadline.Token);
                        if(kind[0]==0 || !Ready)return;
                        deadline.CancelAfter(Timeout.Infinite);
                        using var local=new TcpClient{NoDelay=true};
                        using var closeLocal=accepting.Token.Register(local.Dispose);
                        await local.ConnectAsync(IPAddress.Loopback,gamePort);
                        await Pump(local,ws);
                    }
                    catch(Exception) {}
                    finally {tcp.Dispose();capacity.Release();}
                }
            }
            finally {listener.Stop();}
#else
            await Task.Yield();
            throw new PlatformNotSupportedException();
#endif
        }

        // Raw TCP mapping carries binary WebSocket frames without the public
        // HTTP upgrade. The same mutual room challenge protects both transports.
        async Task Dial(TcpClient local,bool probe)
        {
            using var tcp=new TcpClient{NoDelay=true};
            using var cancel=stop.Register(tcp.Dispose);
            using var deadline=CancellationTokenSource.CreateLinkedTokenSource(stop);
            deadline.CancelAfter(probe?2800:5000);
            using var expire=deadline.Token.Register(tcp.Dispose);
            await tcp.ConnectAsync(relayHost,relayPort);
            var stream=tcp.GetStream();
            await stream.WriteAsync(new byte[]{(byte)(probe?0:1)},0,1,deadline.Token);
            using var ws=WebSocket.CreateFromStream(stream,false,null,TimeSpan.Zero);
            await Authenticate(ws,false,deadline.Token);
            if(probe)return;
            deadline.CancelAfter(Timeout.Infinite);
            Stage="正在同步席位";
            Interlocked.Increment(ref slots);
            try {await Pump(local,ws);}
            finally {Interlocked.Decrement(ref slots);}
        }

        async Task JoinDomestic()
        {
            bool joined=false;
            while(!stop.IsCancellationRequested)
            {
                using var local=await guest.AcceptTcpClientAsync();
                using var cancel=stop.Register(local.Dispose);
                local.NoDelay=true;
                for(int i=0;i<3;i++)
                {
                    Stage=i==0?"正在连接国内中继":"重试国内中继 "+(i+1)+"/3";
                    try {await Dial(local,false);joined=true;break;}
                    catch(Exception e) when(!stop.IsCancellationRequested && !(e is InvalidDataException))
                    {
                        if(i==2)
                        {
                            if(!joined)throw;
                            break;
                        }
                        await Task.Delay(300*(i+1),stop);
                    }
                }
            }
        }
    }
}
