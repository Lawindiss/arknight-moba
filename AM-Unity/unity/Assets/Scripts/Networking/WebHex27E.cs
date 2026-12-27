using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AshLan
{
    // Web 2.5.4 supplies the authoritative offer and a cooldown dictionary.
    // Translate to the same private-seat DTO as ashHexSeat254 in LocalMatch.
    internal static class WebHex27E
    {
        internal static string Mode(bool enabled)=>enabled?"{\"hexMode206\":true}":"{\"hexMode206\":false}";

        internal static string Choice(string card,int round,string token)=>new JObject {
            ["type"]="hexSelect206", ["cardId"]=card, ["round"]=round, ["token"]=token
        }.ToString(Formatting.None);

        internal static string Active(string card,float x,float z)=>new JObject {
            ["type"]="hexActive206", ["cardId"]=card, ["x"]=x, ["z"]=z
        }.ToString(Formatting.None);

        static string[] Ids(JToken value)
        {
            if(!(value is JArray list) || list.Count==0)return Array.Empty<string>();
            var ids=new string[list.Count];
            for(int i=0;i<ids.Length;i++)ids[i]=(string)list[i];
            return ids;
        }

        static HexSeat254 Seat(JObject h,JObject combat,JObject offer)
        {
            var active=Ids(combat?["activeCards"]);
            var ready=active.Length==0?Array.Empty<float>():new float[active.Length];
            var times=combat?["activeCooldowns"] as JObject;
            for(int i=0;i<active.Length;i++)ready[i]=(float?)times?[active[i]]??0;
            var factor=(float?)h["shopMultiplier"]??1;
            return new HexSeat254 {
                round=(int?)h["round"]??0, selected=Ids(h["selected"]),
                shopMultiplier=factor>0?Math.Min(factor,10):1,
                guardUses=(int?)h["guardUses"]??0, survivorStacks=(int?)(h["stacks"] as JObject)?["UC04"]??0,
                activeCards=active,readyAt=ready,
                foxUntil=(float?)combat?["foxUntil"]??0, mirrorId=(string)combat?["mirrorId"],
                projectileId=(string)combat?["projectileId"], rejection=(string)(combat?["rejection"] as JObject)?["type"],
                token=(string)offer?["token"],cards=Ids(offer?["cards"])
            };
        }

        internal static void Project(Snapshot frame,JObject raw,string seat,string team)
        {
            if(frame==null || (bool?)(raw?["hex206"] as JObject)?["enabled"]!=true)return;
            frame.hexMode=true;
            if(!(raw["units"] is JArray rows) || frame.units?.Length!=rows.Count)
                throw new JsonException("Missing Web Hex units.");
            for(int i=0;i<rows.Count;i++)
            {
                var u=frame.units[i];
                var row=rows[i];
                if(u==null || u.id!=(string)row["id"])throw new JsonException("Web Hex seat mismatch.");
                if(u.kind!="hero" || !(row["hex206"] is JObject h))continue;
                // 2.5.4 sends the entire team's offers. Never copy teammates'
                // cards/tickets to the public inventory or to another seat.
                bool own=!string.IsNullOrEmpty(seat) && u.id==seat && (team=="A" || team=="E") &&
                    u.team==team && string.IsNullOrEmpty(frame.winner);
                var offer=own?h["offer"] as JObject:null;
                if(offer!=null && ((int?)offer["round"]!=(int?)h["round"] || (int?)h["round"]>=6))offer=null;
                u.hex254=Seat(h,row["hexCombat206"] as JObject,offer);
            }
        }
    }
}
