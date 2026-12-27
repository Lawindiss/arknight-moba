using System;
using System.Collections.Generic;
using System.Net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AshLan
{
    // PC web host v2.5.4. Keep the spectator protocol independent of the player
    // session, its incremental snapshots, and the native LAN transport.
    internal static class WebLobby28E
    {
        internal const int Delay=10;
        internal sealed class Listing
        {
            internal string Code, Name, Map, Phase;
            internal int Count, Capacity, Watchers;
            internal bool Protected, Started;
        }

        internal static string LocalOrigin(string raw)
        {
            if(!Uri.TryCreate((raw??"").Trim(),UriKind.Absolute,out var uri) ||
               (uri.Scheme!="http" && uri.Scheme!="https") || uri.UserInfo!="" ||
               uri.Query!="" || uri.Fragment!="" || uri.AbsolutePath!="/")return null;
            if(!uri.IsLoopback)
            {
                if(!IPAddress.TryParse(uri.Host,out var ip))return null;
                var b=ip.GetAddressBytes();
                if(b.Length!=4 || !(b[0]==10 || b[0]==192 && b[1]==168 ||
                    b[0]==172 && b[1]>=16 && b[1]<=31))return null;
            }
            return uri.GetLeftPart(UriPartial.Authority);
        }

        internal static bool Code(string s)
        {
            if(s?.Length!=6)return false;
            foreach(char c in s)if(c<'0'||c>'9')return false;
            return true;
        }

        internal static bool Title(string s)
        {
            if(s==null || s.Length>32)return false;
            foreach(char c in s)if(c<' '||c=='<'||c=='>')return false;
            return true;
        }

        internal static string Request(string entry,bool create,string title,bool hidden,string pass)
        {
            var obj=JObject.Parse(entry);
            if(pass==null || pass.Length>128)throw new ArgumentException();
            if(create)
            {
                if(!Title(title))throw new ArgumentException();
                obj["visibility"]=hidden?"private":"public";
                obj["roomName"]=title.Trim();
            }
            else if(!Code((string)obj["code"]))throw new ArgumentException();
            if(pass.Length>0)obj["password"]=pass;
            return obj.ToString(Formatting.None);
        }

        internal static string Watch(string code,string name,string pass)
        {
            return Request(new JObject {["code"]=code,["name"]=name}.ToString(Formatting.None),false,"",false,pass);
        }

        internal static Listing[] Public(string json)
        {
            var root=JObject.Parse(json);
            if(!(root["rooms"] is JArray rows) || (int?)root["limits"]?["delaySeconds"]!=Delay ||
               rows.Count>16)throw new FormatException();
            var list=new List<Listing>();
            foreach(JObject r in rows)
            {
                var code=(string)r["code"];
                if((string)r["visibility"]!="public" || !Code(code) || !Title((string)r["name"]))continue;
                list.Add(new Listing {Code=code,Name=(string)r["name"],Map=(string)r["mapName"],
                    Phase=(string)r["phase"],Started=(bool)r["started"],Protected=(bool)r["passwordProtected"],
                    Count=(int)r["count"],Capacity=(int)r["capacity"],Watchers=(int)r["spectators"]});
            }
            return list.ToArray();
        }

        internal static bool Ticket(string json,string code,out string value)
        {
            value=null;
            var p=JObject.Parse(json);
            string key=(string)p["token"];
            if(!Code(code) || (string)p["role"]!="spectator" || (string)p["code"]!=code ||
               (string)p["room"]?["code"]!=code || (int?)p["delaySeconds"]!=Delay || key?.Length!=64)return false;
            foreach(char c in key)if(!Uri.IsHexDigit(c))return false;
            value=key;
            return true;
        }

        internal sealed class Feed
        {
            internal readonly string Code;
            internal string State {get;private set;}="waiting";
            internal string Map {get;private set;}
            internal long Last {get;private set;}
            internal Feed(string code)
            {
                if(!WebLobby28E.Code(code))throw new ArgumentException();
                Code=code;
            }

            // The original server stamps both times in milliseconds. No local
            // clock, fast channel or synthetic team vision is used as a fallback.
            internal JObject Read(string json)
            {
                var p=JObject.Parse(json);
                string state=(string)p["state"];
                if((string)p["role"]!="spectator" || !true.Equals((p["spectator"] as JValue)?.Value) ||
                   !true.Equals((p["delayed"] as JValue)?.Value) || (int?)p["delaySeconds"]!=Delay ||
                   p["delta"]!=null || p["unityPacked"]!=null || p["token"]!=null ||
                   (p["room"]!=null && (string)p["room"]?["code"]!=Code))throw new FormatException();
                if(p["snapshot"]==null)
                {
                    if(state!="waiting" && state!="buffering" && state!="ended")throw new FormatException();
                    State=state;
                    return null;
                }
                if((state!="playing" && state!="ended") || p["serverTime"]?.Type!=JTokenType.Integer ||
                   p["sourceTime"]?.Type!=JTokenType.Integer || (string)p["room"]?["code"]!=Code ||
                   !(p["snapshot"] is JObject frame) || !(frame["units"] is JArray) ||
                   !(frame["vision"] is JArray))throw new FormatException();
                long at=(long)p["sourceTime"], now=(long)p["serverTime"];
                string map=(string)p["room"]["mapId"];
                if(string.IsNullOrEmpty(map) || at<=0 || now<=at || now-at<Delay*1000L)throw new FormatException();
                if(at<=Last)return null;
                Last=at;State=state;Map=map;
                return frame;
            }
        }
    }
}
