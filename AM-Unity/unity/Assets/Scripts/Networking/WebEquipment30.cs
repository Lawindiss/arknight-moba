#if UNITY_STANDALONE_WIN
using System;
using Newtonsoft.Json.Linq;

namespace AshLan
{
    internal static class WebEquipment30
    {
        // WebSync26E has already reconstructed this seat's full d41 snapshot.
        // Never consume an injected gear30 or alter the shared raw baseline.
        internal static void Project(Snapshot frame,JObject raw,string seat,string team)
        {
            if(frame==null)return;
            if(frame.roster!=null)foreach(var u in frame.roster)if(u!=null)u.gear30=null;
            if(frame.units==null)return;
            int own=-1;
            for(int i=0;i<frame.units.Length;i++)
            {
                var u=frame.units[i];if(u==null)continue;
                u.gear30=null;
                if(u.id==seat)own=own==-1?i:-2;
            }
            if(own<0 || string.IsNullOrEmpty(seat) || team!="A" && team!="E" ||
                !string.IsNullOrEmpty(frame.winner) || !(raw?["units"] is JArray rows) ||
                rows.Count!=frame.units.Length || !(rows[own] is JObject row))return;
            var me=frame.units[own];
            if(me.team!=team || me.kind!="hero" || (string)row["id"]!=seat ||
                (string)row["team"]!=team || (string)row["kind"]!="hero" || (bool?)row["visible"]==false ||
                !(row["equipment160"] is JObject e) || !(row["items"] is JArray bag) ||
                bag.Count>6 || bag.Count!=me.items?.Length)return;
            bool done=Seconds(e["quest"])>=1000;
            if(!done && bag.Count==0)return;
            var cd=e["cooldowns"] as JObject;
            var delay=new float[bag.Count];
            for(int k=0;k<delay.Length;k++)
            {
                var id=me.items[k];
                if(string.IsNullOrEmpty(id) || id!=(string)bag[k])return;
                delay[k]=Seconds(cd?[id]);
            }
            int refill=e["refill"]?.Type==JTokenType.Integer?(int)e["refill"]:-1;
            me.gear30=new EquipmentState30{delay=delay,stasis=Seconds(e["stasis"]),
                refill=refill>=0 && refill<=2?refill:-1,questDone=done};
        }

        static float Seconds(JToken n)
        {
            if(n?.Type!=JTokenType.Float && n?.Type!=JTokenType.Integer)return 0;
            float v=(float)n;
            return v>0 && float.IsFinite(v)?v:0;
        }
    }
}
#endif
