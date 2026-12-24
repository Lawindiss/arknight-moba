using System;
using AshRules;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace AshLan
{
    // Guests receive a completed team view. Reading the built-in map and the
    // legacy presentation fields must not create a local simulation or VM.
    public static class NetworkProjection
    {
        public static MapData Map(RuleCatalog catalog,string id)
        {
            var map=catalog.GetMap(id)["map"];
            return JsonUtility.FromJson<MapData>(map.ToString(Formatting.None));
        }

        public static AimShape Aim(JToken skill) => new AimShape {
            shape=(string)skill["shape"] ?? (string)skill["kind"],
            color=(string)skill["color"], range=(float?)skill["range"]??0,
            // Eyja E uses reach(6) in the shared core, not the older aoe hint.
            radius=(string)skill["kind"]=="eyje"?5.4f:(float?)skill["radius"]??0, angle=(float?)skill["angle"]??0
        };

        // Legacy guests can receive a visible companion belonging to an
        // unseen hero. Match the local bridge without consulting the roster.
        static void VisibleOwners(Snapshot frame)
        {
            if(frame==null)return;
            if(frame.roster!=null)foreach(var u in frame.roster)
                if(u?.eyjaSummon149f==true)u.owner=null;
            if(frame.units==null)return;
            foreach(var u in frame.units)
            {
                if(u?.eyjaSummon149f!=true || string.IsNullOrEmpty(u.owner))continue;
                bool found=false;
                foreach(var hero in frame.units)
                    if(hero?.id==u.owner && hero.kind=="hero" && hero.hero=="eyja" &&
                       hero.team==u.team && hero.alive){found=true;break;}
                if(!found)u.owner=null;
            }
        }

        public static Packet Web(string json)
        {
            var packet=JsonUtility.FromJson<Packet>(json);
            VisibleOwners(packet?.snapshot);
            if(packet?.snapshot?.events?.Length>0)
                SetLegacySlots(packet.snapshot,JObject.Parse(json)["snapshot"]?["events"] as JArray);
            return packet;
        }

        public static Snapshot Native(string json)
        {
            var frame=JsonUtility.FromJson<Snapshot>(json);
            VisibleOwners(frame);
            // Current hosts already supply audioSlot on every event. Keep this
            // path limited to a single JsonUtility pass at the network tick rate.
            if(frame?.events?.Length>0 && json.IndexOf("\"audioSlot\"",StringComparison.Ordinal)<0)
                SetLegacySlots(frame,JObject.Parse(json)["events"] as JArray);
            return frame;
        }

        static void SetLegacySlots(Snapshot frame,JArray events)
        {
            if(events==null || frame.events.Length!=events.Count)throw new JsonException("Event count mismatch");
            // JsonUtility maps both a missing slot and Q to zero. Legacy hosts
            // distinguish them by using absent/null and an actual zero.
            for(int i=0;i<frame.events.Length;i++)
            {
                var slot=events[i]?["slot"];
                var number=slot?.Type==JTokenType.Integer || slot?.Type==JTokenType.Float ? (double)slot : double.NaN;
                frame.events[i].audioSlot=number==Math.Truncate(number) && number>=int.MinValue && number<=int.MaxValue
                    ? (int)number : -1;
            }
        }
    }
}
