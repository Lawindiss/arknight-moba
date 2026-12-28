// Build separately for the hosting PC. No credentials are part of the player,
// APK, command line, or this source. Read the official launcher's account at
// run time and give only the pinned official client its private environment.
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

internal static class SakuraRoomHost
{
    const string Expected="64234A5178AF28DF1A91D416D5CD26012447EB74D0856D06FEBFB1C8606B0B5F";
    static int Main(string[] args)
    {
        bool manual=args.Length==1 && args[0]=="--standby";
        if(args.Length!=0 && !manual)return 1;
        int result;
        try { result=Run(manual); }
        catch(Exception) { result=1; }
        if(manual && result!=0)
        {
            switch(result)
            {
                case 2: Console.WriteLine("隧道编号无效，请检查本机房主配置。"); break;
                case 3: Console.WriteLine("frpc 文件校验失败，已取消启动。"); break;
                case 4: Console.WriteLine("请先在樱花启动器登录。"); break;
                case 5: Console.WriteLine("穿透已在运行，请回到原窗口或游戏继续。"); break;
                case 6: Console.WriteLine("本地端口不可用，请检查是否已开房或端口被占用。"); break;
                case 7: Console.WriteLine("穿透客户端已退出，请检查樱花登录、隧道状态及剩余流量。"); break;
                default: Console.WriteLine("启动失败，请检查樱花登录和本机房主配置。"); break;
            }
        }
        return result;
    }

    static int Run(bool manual)
    {
        string folder=AppDomain.CurrentDomain.BaseDirectory;
        int tunnel;
        if(!int.TryParse(File.ReadAllText(Path.Combine(folder,"am-tunnel.id")).Trim(),out tunnel) || tunnel<=0)return 2;
        string name=@"Local\AMUnity.RoomRelay."+tunnel;
        using(var owner=new Mutex(false,name))
        {
            bool acquired;
            try { acquired=owner.WaitOne(0); }
            catch(AbandonedMutexException) { acquired=true; }
            if(!acquired)
            {
                if(manual)return 5;
                // Unity keeps its stdin pipe open for the lifetime of the room.
                // Attach to a manual session only, never to another automatic host.
                using(var joined=EventWaitHandle.OpenExisting(name+".joined"))
                using(var closed=EventWaitHandle.OpenExisting(name+".closed"))
                {
                    joined.Set();
                    try { return WaitHandle.WaitAny(new WaitHandle[]{ReadStop(),owner})==0 ? 0 : 7; }
                    finally { closed.Set(); }
                }
            }
            try
            {
                if(!manual)return StartClient(folder,tunnel,null,null);
                string path=Path.Combine(folder,"am-relay.port");
                int port=File.Exists(path)?int.Parse(File.ReadAllText(path).Trim()):48838;
                if(port<1024 || port>65535)return 6;
                var check=new TcpListener(IPAddress.Loopback,port);
                try { check.Server.ExclusiveAddressUse=true; check.Start(1); }
                catch(SocketException) { return 6; }
                finally { check.Stop(); }
                using(var joined=new EventWaitHandle(false,EventResetMode.ManualReset,name+".joined"))
                using(var closed=new EventWaitHandle(false,EventResetMode.ManualReset,name+".closed"))
                    return StartClient(folder,tunnel,joined,closed);
            }
            finally { owner.ReleaseMutex(); }
        }
    }

    static ManualResetEvent ReadStop()
    {
        var stop=new ManualResetEvent(false);
        ThreadPool.QueueUserWorkItem(delegate {
            try { Console.ReadLine(); } catch(IOException) {}
            finally { stop.Set(); }
        });
        return stop;
    }

    internal static bool VerifiedClient(string client)
    {
        using(var sha=SHA256.Create())
        using(var input=File.OpenRead(client))
            return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","")==Expected;
    }

    internal static int StartClient(string folder,int tunnel,EventWaitHandle joined,EventWaitHandle closed,string token=null)
    {
        string client=Path.Combine(folder,"frpc.exe");
        string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "SakuraFrpService","config.json");
        if(!VerifiedClient(client))return 3;
        if(token==null)token=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(file))["token"] as string;
        if(string.IsNullOrEmpty(token))return 4;
        var start=new ProcessStartInfo(client,"-n --disable_log_color --natfrp_tls --watch "+Process.GetCurrentProcess().Id)
        {
            WorkingDirectory=folder,UseShellExecute=false,CreateNoWindow=true,
            RedirectStandardInput=true,RedirectStandardError=true,RedirectStandardOutput=true
        };
        start.EnvironmentVariables["NATFRP_TARGET"]=tunnel.ToString();
        start.EnvironmentVariables["NATFRP_TOKEN"]=token;
        using(var child=Process.Start(start))
        {
            try
            {
                child.BeginErrorReadLine();
                child.BeginOutputReadLine();
                var ended=ReadStop();
                if(joined==null)
                {
                    while(!child.HasExited && !ended.WaitOne(250)) {}
                    return 0;
                }
                Console.WriteLine("已启动樱花穿透客户端。请保留此窗口。");
                Console.WriteLine("游戏内选择「联机大厅 → 公网房间 → 国内中继」，创建国内房间。");
                Console.WriteLine("等待建房中，按回车取消。5 分钟内未建房将自动停止。");
                var timer=Stopwatch.StartNew();
                while(!joined.WaitOne(200))
                {
                    if(child.HasExited)return 7;
                    if(ended.WaitOne(0) || timer.Elapsed.TotalMinutes>=5)return 0;
                }
                Console.WriteLine("游戏正在使用此隧道。看到 9 开头的 8 位房号后再邀请好友。");
                Console.WriteLine("请勿关闭窗口。退出房间后穿透会自动停止。");
                while(!closed.WaitOne(250))if(child.HasExited)return 7;
                return 0;
            }
            finally {if(!child.HasExited){child.Kill();child.WaitForExit(2000);}}
        }
    }
}
