// Compiled with SakuraRoomHost.cs for Windows builds. Unity receives only a
// node number and two ports. Account data stays inside the helper and frpc.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Row=System.Collections.Generic.Dictionary<string,object>;

internal static class AshRoomHost
{
    static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
    static readonly Dictionary<int,string> Hosts=new Dictionary<int,string>{
        {218,"frp-way.com"},{217,"frp-top.com"},{210,"frp-net.com"},
        {203,"frp-oak.com"},{202,"frp-art.com"}
    };
    static string token;
    static string error="LOGIN";

    static T Request<T>(string path,object payload=null)
    {
        var req=(HttpWebRequest)WebRequest.Create("https://api.natfrp.com/v4/"+path);
        req.AllowAutoRedirect=false;
        req.Timeout=req.ReadWriteTimeout=8000;
        req.Headers[HttpRequestHeader.Authorization]="Bearer "+token;
        if(payload!=null)
        {
            req.Method="POST";
            req.ContentType="application/json";
            var bytes=Encoding.UTF8.GetBytes(Json.Serialize(payload));
            req.ContentLength=bytes.Length;
            using(var output=req.GetRequestStream())output.Write(bytes,0,bytes.Length);
        }
        using(var response=(HttpWebResponse)req.GetResponse())
        using(var reader=new StreamReader(response.GetResponseStream()))
        {
            if((int)response.StatusCode/100!=2)throw new IOException();
            return Json.Deserialize<T>(reader.ReadToEnd());
        }
    }

    static bool Allowed(Dictionary<string,Row> nodes,int id,bool create)
    {
        Row node;
        if(!Hosts.ContainsKey(id) || !nodes.TryGetValue(id.ToString(),out node) ||
            (string)node["host"]!=Hosts[id] || Convert.ToInt32(node["vip"])!=0)return false;
        int flags=Convert.ToInt32(node["flag"]);
        return (flags&2056)==2056 && (flags&1856)==0 && (!create || (flags&4)!=0);
    }

    static int Number(Row r,string key){return Convert.ToInt32(r[key]);}
    static bool Valid(Row row,Dictionary<string,Row> nodes)
    {
        int port=Number(row,"local_port");
        return (string)row["type"]=="tcp" && Number(row,"status")==0 &&
            (string)row["local_ip"]=="127.0.0.1" && (port==8838 || port==48787 || (port>=49152 && port<=65535)) &&
            String.IsNullOrWhiteSpace((string)row["extra"]) && Allowed(nodes,Number(row,"node"),false) &&
            Number(row,"remote")>=1024 && Number(row,"remote")<=65535;
    }

    static Row SelectTunnel()
    {
        error="API";
        var nodes=Request<Dictionary<string,Row>>("nodes");
        var tunnels=Request<Row[]>("tunnels");
        bool existing=false;
        foreach(string name in new[]{"AMUnity5v5","AshLAN","AMUnityRoom"})
        foreach(var row in tunnels)
        {
            if(!String.Equals((string)row["name"],name,StringComparison.OrdinalIgnoreCase))continue;
            if(name=="AMUnity5v5")existing=true;
            if(!Valid(row,nodes))continue;
            if((bool)row["online"]){error="BUSY";return null;}
            return row;
        }
        // Never retarget, stop or delete an existing tunnel, including system
        // ports selected by mistake in the official launcher.
        if(existing){error="CONFIG";return null;}
        var user=Request<Row>("user/info");
        if(tunnels.Length>=Number(user,"tunnels")){error="LIMIT";return null;}
        int node=0;
        foreach(int id in Hosts.Keys)if(Allowed(nodes,id,true)){node=id;break;}
        if(node==0){error="NODE";return null;}
        error="CREATE";
        var created=Request<Row>("tunnels",new {name="AMUnity5v5",type="tcp",node=node,
            local_ip="127.0.0.1",local_port=8838});
        foreach(var row in Request<Row[]>("tunnels"))
            if(Number(row,"id")==Number(created,"id") && (string)row["name"]=="AMUnity5v5" &&
                !(bool)row["online"] && Valid(row,nodes))return row;
        return null;
    }

    static int Fail(){Console.WriteLine(error);return 1;}
    static int Main()
    {
        try
        {
            if(!Console.IsInputRedirected || !Console.IsOutputRedirected || Console.ReadLine()!="prepare")return 1;
            string folder=AppDomain.CurrentDomain.BaseDirectory;
            string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "SakuraFrpService","config.json");
            token=Json.Deserialize<Row>(File.ReadAllText(file))["token"] as string;
            if(String.IsNullOrWhiteSpace(token))return Fail();
            error="CLIENT";
            if(!SakuraRoomHost.VerifiedClient(Path.Combine(folder,"frpc.exe")))return Fail();
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            using(var lease=new Mutex(false,@"Local\AMUnity.PersonalHost"))
            {
                try { if(!lease.WaitOne(0)){error="BUSY";return Fail();} }
                catch(AbandonedMutexException){}
                try
                {
                    var tunnel=SelectTunnel();
                    if(tunnel==null)return Fail();
                    Console.WriteLine("OK {0} {1} {2}",tunnel["node"],tunnel["remote"],tunnel["local_port"]);
                    Console.Out.Flush();
                    if(Console.ReadLine()!="start")return 0;
                    return SakuraRoomHost.StartClient(folder,Number(tunnel,"id"),null,null,token);
                }
                finally {lease.ReleaseMutex();}
            }
        }
        catch(Exception){return Fail();}
    }
}
