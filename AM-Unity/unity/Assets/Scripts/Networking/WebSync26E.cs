using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AshLan
{
    // The entry DTO is specific to the website. The native LAN protocol uses
    // independent numbered frames, and must never consume these patches.
    [Serializable] internal sealed class WebEntry26E : Entry { public bool d41 = true, hexMode206; }

    // One decoder per GET /api/events, including reconnects with the same ticket.
    // The raw baseline never escapes into rendering. In particular, sanitising
    // a hidden companion's owner must not erase the wire value for a later frame.
    internal sealed class WebSync26E
    {
        readonly string seat;
        readonly Dictionary<string,JObject> byId = new Dictionary<string,JObject>(StringComparer.Ordinal);
        string team, map, code, streamId;
        long sequence;
        JObject state;
        public bool Broken {get; private set;}

        public WebSync26E(string seat) { this.seat=seat; }
        public void Invalidate() { Broken=true; state=null; byId.Clear(); }

        static void Require(bool condition)
        {
            if(!condition)throw new InvalidDataException("Web snapshot needs a fresh baseline.");
        }

        // Only the acknowledgement issued on this live stream is returned.
        // The existing serialisation of moves, skill targets and nulls stays intact.
        public string WithAck(string body)
        {
            if(Broken || streamId==null || body.Length<2 || body[0]!='{' || body[body.Length-1]!='}')return body;
            return body.Substring(0,body.Length-1)+(body.Length==2?"":",")+
                "\"ack199\":{\"stream\":\""+streamId+"\",\"seq\":"+sequence.ToString(System.Globalization.CultureInfo.InvariantCulture)+"}}";
        }

        public void CheckResync(string response)
        {
            if(!Broken && streamId!=null && response.IndexOf("\"resync199\"",StringComparison.Ordinal)>=0 &&
               (string)JObject.Parse(response)["resync199"]?["stream"]==streamId)Invalidate();
        }

        void ReadSequence(JObject ack)
        {
            if(ack==null)return; // No sequence during deployment, or on legacy hosts.
            var id=(string)ack["stream"];
            Require(id!=null && id.Length==24 && ack["seq"]?.Type==JTokenType.Integer);
            foreach(char c in id)Require(c>='0' && c<='9' || c>='a' && c<='f');
            long n=(long)ack["seq"];
            Require((streamId==null || streamId==id) && n==sequence+1);
            streamId=id;
            sequence=n;
        }

        void CheckScope(JObject room)
        {
            if(room==null)return;
            string nextCode=(string)room["code"], nextMap=(string)room["mapId"], nextTeam=null;
            if(room["players"] is JArray players)
                foreach(var p in players)if((string)p["id"]==seat){nextTeam=(string)p["team"];break;}
            if(nextCode!=code || nextMap!=map || nextTeam!=team)
            {
                state=null;
                byId.Clear();
            }
            code=nextCode;map=nextMap;team=nextTeam;
        }

        static string Id(JToken unit)
        {
            var id=(string)unit["id"];
            Require(!string.IsNullOrEmpty(id));
            return id;
        }

        void Baseline(JObject frame)
        {
            byId.Clear();
            state=frame;
            if(frame==null)return;
            Require(frame["units"] is JArray);
            foreach(JObject row in (JArray)frame["units"])byId.Add(Id(row),row);
        }

        // d41 uses sparse unit patches, not recursive JSON merge. Whole nested
        // objects, explicit null, false, zero and [] all replace earlier values.
        // Events already contain the host's rolling, team-filtered window.
        // Replacing it mirrors full packets and avoids replaying stale events.
        void Apply(JObject patch)
        {
            Require(state!=null && (int?)patch["d41"]==1 &&
                patch["units"] is JArray && patch["removed"] is JArray && patch["events"] is JArray);
            var units=(JArray)state["units"];
            foreach(JObject row in (JArray)patch["units"])
            {
                var id=Id(row);
                if(byId.TryGetValue(id,out var known))
                {
                    foreach(var prop in row.Properties())
                        if(prop.Name!="id")known[prop.Name]=prop.Value;
                }
                else
                {
                    Require(!string.IsNullOrEmpty((string)row["kind"]));
                    var copy=(JObject)row.DeepClone();
                    units.Add(copy);
                    byId.Add(id,copy);
                }
            }
            foreach(var token in (JArray)patch["removed"])
            {
                var id=(string)token;
                if(byId.TryGetValue(id,out var removed))
                {
                    removed.Remove();
                    byId.Remove(id);
                }
            }
            foreach(var prop in patch.Properties())
            {
                switch(prop.Name)
                {
                    case "units":case "removed":case "d41":case "changed":break;
                    default:state[prop.Name]=prop.Value;break;
                }
            }
        }

#if UNITY_STANDALONE_WIN
        internal static void ProjectBrush34(Snapshot frame,JObject raw,string seat,string team)
        {
            if(frame==null)return;
            frame.brush34=0;
            if(string.IsNullOrEmpty(seat) || team!="A" && team!="E" || !string.IsNullOrEmpty(frame.winner) ||
                !(raw?["units"] is JArray rows) || rows.Count!=frame.units?.Length)return;
            for(int i=0;i<frame.units.Length;i++)
            {
                var me=frame.units[i];
                if(me?.id!=seat)continue;
                if(!me.alive || me.team!=team || me.kind!="hero" || !(rows[i] is JObject u) ||
                    (string)u["id"]!=seat || (string)u["team"]!=team || (bool?)u["visible"]==false)return;
                if(!(u["brushRevealedUntil"] is JValue stamp) ||
                    stamp.Type!=JTokenType.Integer && stamp.Type!=JTokenType.Float)return;
                double seconds=(double)stamp-((double?)raw["time"]??double.NaN);
                if(double.IsFinite(seconds))frame.brush34=seconds>0?(int)Math.Ceiling(seconds):-1;
                return;
            }
        }
#endif
        public Packet Read(string json)
        {
            Require(!Broken);
            try
            {
                // Do not convert ISO-looking nicknames to timestamps.
                JObject message;
                using(var text=new StringReader(json))
                using(var reader=new JsonTextReader(text){DateParseHandling=DateParseHandling.None,MaxDepth=64})
                {
                    message=JObject.Load(reader);
                    Require(!reader.Read());
                }
                CheckScope(message["room"] as JObject);
                ReadSequence(message["ack199"] as JObject);
                bool delta=(bool?)message["delta"]==true;
                var frame=message["snapshot"] as JObject;
                if(delta)
                {
                    Require(frame!=null);
                    Apply(frame);
                    // Reparent the accumulated object instead of deep-cloning it.
                    message["snapshot"]=state;
                    message.Remove("delta");
                    json=message.ToString(Formatting.None);
                    message["snapshot"]=null;
                }
                else if(frame!=null)
                {
                    // Includes resetOperator234, first delivery, and a new stream.
                    Require(frame["d41"]==null);
                    message["snapshot"]=null;
                    Baseline(frame);
                }
                else if(message["room"] is JObject)Baseline(null);
                var packet=NetworkProjection.Web(json,state?["events"] as JArray);
                Require(packet!=null);
                // Elided room and keepalive packets cannot reset the lobby or
                // overwrite the last snapshot, even if a serializer creates defaults.
                if(!(message["room"] is JObject))packet.room=null;
                if(frame==null)packet.snapshot=null;
                else
                {
                    WebHex27E.Project(packet.snapshot,state,seat,team);
#if UNITY_STANDALONE_WIN
                    WebEquipment30.Project(packet.snapshot,state,seat,team);
                    ProjectBrush34(packet.snapshot,state,seat,team);
#endif
                }
                return packet;
            }
            catch
            {
                Invalidate(); // Do not apply a later patch to a partially changed frame.
                throw;
            }
        }
    }
}
