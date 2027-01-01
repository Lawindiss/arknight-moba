#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.Collections;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        IEnumerable VerifyLaneObservation()
        {
            foreach (string map in new[] { LaneObservation.Sanctuary, LaneObservation.Arena })
            {
                EnterLanes(map);
                bool sanctuary = map == LaneObservation.Sanctuary;
                RequireDuel(lanes?.MapId == map && lanes.Frame.Tick == 0 && lanes.View.units.Length == 24 &&
                    lanes.BlueTowers == 11 && lanes.RedTowers == 11 && lanes.BlueBase.Protected &&
                    lanes.RedBase.Protected && battlefield != null && localMatch == null,
                    "three-lane map, towers or protection " + notice);
                yield return null;
                StepLanes(144);
                RequireDuel(lanes.Frame.Wave == 1 && lanes.BlueMinions == 12 && lanes.RedMinions == 12 &&
                    lanes.View.units.Length == 48 && !Array.Exists(lanes.View.units,u=>u.kind=="hero"),
                    "natural first wave");
                int hit = sanctuary ? 533 : 439;
                StepLanes(hit - 145);
                RequireDuel(lanes.Frame.Tick == hit - 1 && lanes.Hits == 0, "early lane impact");
                StepLanes(1);
                RequireDuel(lanes.Hits > 0 && Array.Exists(lanes.View.events,e=>e.type=="hit" && e.n>0),
                    "real first impact");
                lanesPaused = true;
                lanesFollow = "mid"; lanesSide = "A";
                StepLanes(20);
                RequireDuel(lanes.Frame.Tick == hit + 20, "advance by one second");
                SyncLanes(true);
                foreach (var frame in CaptureDuel(sanctuary ? "21-sanctuary" : "22-arena")) yield return frame;
                var mini = new Rect(0,0,200,200);
                InspectLanes(mini, new Vector2(-5,0));
                RequireDuel(lanesFollow == "mid", "outside map tap");
                InspectLanes(mini, mini.center);
                RequireDuel(lanesFollow == null && !battlefield.CameraLocked, "minimap inspection");
                int a = lanes.BlueMinions, e = lanes.RedMinions;
                double next = lanes.Frame.NextWave;
                ReinforceLanes("E");
                RequireDuel(lanes.Frame.NextWave == next && lanes.BlueMinions == a && lanes.RedMinions == e + 12 &&
                    lanes.RedCalls == 1 && lanes.BlueCalls == 0 && !lanes.Reinforce("other"), "red reinforcement");
                if (!sanctuary)
                {
                    lanesSide = "E"; lanesFollow = "top"; SyncLanes(true);
                    foreach (var frame in CaptureDuel("23-reinforcements")) yield return frame;
                }
                ReinforceLanes("A");
                RequireDuel(lanes.BlueMinions == a+12 && lanes.Frame.NextWave == next, "blue reinforcement");
            }
            EnterLanes(LaneObservation.Arena);
            RequireDuel(lanes.Frame.Tick == 0 && lanes.RedCalls == 0 && lanes.BlueCalls == 0 &&
                lanes.View.units.Length == 24 && !lanesPaused, "practice restart");
            LeaveLanes();
            yield return null;
            Debug.Log("CSHARP_ARENA_PASS maps=2 towers=44 firstHits=533,439 natural=48 manual=48 reset=1");
        }
    }
}
#endif
