using System;
using System.IO;
using System.Threading.Tasks;
using System.Diagnostics;

namespace AshLan
{
    internal sealed partial class RoomTunnel
    {
        internal const int PersonalDigits=14;
        internal const string InvalidCode="个人房号为 14 位，其他公网房号为 8 位";
        bool PersonalHost=>Code[0]=='8' && guest==null;

        // Wire format: 8 + one stable node slot + five port digits + seven random digits.
        // Keep slot numbers stable across releases. Never dial a host supplied by a guest.
        static readonly (int Id,string Host)[] PersonalNodes={
            (202,"frp-art.com"),(203,"frp-oak.com"),(210,"frp-net.com"),
            (217,"frp-top.com"),(218,"frp-way.com")
        };

        // Valid has already checked length and ASCII digits.
        static bool TryPersonalRoute(string code,out string host,out int port)
        {
            host=null;
            port=0;
            int slot=code[1]-'1';
            if(slot<0 || slot>=PersonalNodes.Length)return false;
            for(int i=2;i<7;i++)port=10*port+code[i]-'0';
            if(port<1024 || port>65535)return false;
            host=PersonalNodes[slot].Host;
            return true;
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        static readonly string PersonalHelper=System.IO.Path.Combine(
            System.IO.Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName),"RoomRelay","AshRoomHost.exe");
        internal static bool PersonalInstalled=>File.Exists(PersonalHelper) && File.Exists(System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"SakuraFrpService","config.json"));
#else
        internal static bool PersonalInstalled=>false;
#endif
        async Task RunPersonalHost()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(!PersonalInstalled)throw new RelayBindingException("请安装并登录樱花启动器，或关闭个人中继");
            Stage="正在准备个人隧道";
            using var helper=Process.Start(new ProcessStartInfo(PersonalHelper)
            {
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,
                WorkingDirectory=System.IO.Path.GetDirectoryName(PersonalHelper)
            });
            try
            {
                helper.StandardInput.WriteLine("prepare");
                helper.StandardInput.Flush();
                var read=helper.StandardOutput.ReadLineAsync();
                if(await Task.WhenAny(read,Task.Delay(30000,stop))!=read)
                    throw new RelayBindingException("樱花响应超时，请重试或改用普通中继");
                stop.ThrowIfCancellationRequested();
                var fields=((await read)??"").Split(' ');
                if(fields.Length!=4 || fields[0]!="OK" || !int.TryParse(fields[1],out int node) ||
                    !int.TryParse(fields[2],out int port) || !int.TryParse(fields[3],out int local) ||
                    local<1024 || local>65535)
                    throw new RelayBindingException(fields[0] switch
                    {
                        "LOGIN"=>"请先登录樱花启动器，再重建房间",
                        "BUSY"=>"游戏隧道已在线，请先关闭樱花中的游戏隧道",
                        "LIMIT"=>"樱花无可用免费名额，请检查游戏隧道或改用普通中继",
                        "NODE"=>"暂无可用的免费游戏节点，请改用普通中继",
                        "CREATE"=>"免费隧道创建失败，请检查实名和账号状态",
                        "CLIENT"=>"房主组件校验失败，请重新解压完整电脑版",
                        "CONFIG"=>"请检查樱花游戏隧道的本地地址和端口",
                        _=>"樱花连接失败，请检查登录与网络或改用普通中继"
                    });
                int slot=Array.FindIndex(PersonalNodes,item=>item.Id==node);
                if(slot<0 || port<1024 || port>65535)
                    throw new RelayBindingException("樱花游戏节点或端口不可用，请检查游戏隧道");
                relayHost=PersonalNodes[slot].Host;
                relayPort=port;
                // Set the final invitation before the host authenticates its loopback probe.
                Code=Code.Insert(1,((slot+1)*100000+port).ToString(System.Globalization.CultureInfo.InvariantCulture));
                Stage="正在校验国内节点";
                await RunDomesticHost(helper,local);
            }
            finally
            {
                try { helper.StandardInput.Close(); } catch(IOException) {}
                if(!helper.HasExited && !helper.WaitForExit(1500))helper.Kill();
            }
#else
            await Task.Yield();
            throw new PlatformNotSupportedException();
#endif
        }
    }
}
