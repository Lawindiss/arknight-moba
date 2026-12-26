// Build separately for the hosting PC. No credentials are part of the player,
// APK, command line, or this source. Read the official launcher's account at
// run time and give only the pinned official client its private environment.
using System;
using System.IO;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

internal static class SakuraRoomHost
{
    const string Expected="64234A5178AF28DF1A91D416D5CD26012447EB74D0856D06FEBFB1C8606B0B5F";
    static int Main()
    {
        try
        {
            string folder=AppDomain.CurrentDomain.BaseDirectory;
            string client=Path.Combine(folder,"frpc.exe");
            string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "SakuraFrpService","config.json");
            int tunnel;
            if(!int.TryParse(File.ReadAllText(Path.Combine(folder,"am-tunnel.id")).Trim(),out tunnel) || tunnel<=0)return 2;
            using(var sha=SHA256.Create())
            using(var input=File.OpenRead(client))
                if(BitConverter.ToString(sha.ComputeHash(input)).Replace("-","")!=Expected)return 3;
            var cfg=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(file));
            string token=cfg["token"] as string;
            if(string.IsNullOrEmpty(token))return 4;
            var start=new ProcessStartInfo(client,"-n --disable_log_color --natfrp_tls")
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
                    // Closing the game's private stdin pipe also handles a game crash.
                    var ended=new ManualResetEvent(false);
                    ThreadPool.QueueUserWorkItem(delegate {try {Console.ReadLine();} finally {ended.Set();}});
                    while(!child.HasExited && !ended.WaitOne(250)) {}
                    return 0;
                }
                finally {if(!child.HasExited){child.Kill();child.WaitForExit(2000);}}
            }
        }
        catch(Exception){return 1;}
    }
}
