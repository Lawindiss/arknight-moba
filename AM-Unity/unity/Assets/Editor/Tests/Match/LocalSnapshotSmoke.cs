using System;
using System.Reflection;
using System.Threading.Tasks;
using AshLan;
using UnityEngine;

// Uses the production V8 owner and JsonUtility, including the retry after a skipped response.
public static class LocalSnapshotSmoke
{
    static void Check(bool pass, string message)
    {
        if (!pass) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        using var vm = new EmbeddedMatch(true);
        var step = typeof(EmbeddedMatch).GetMethod("ScheduleStep", flags);
        var call = typeof(EmbeddedMatch).GetMethod("Call", flags);
        Snapshot Next(int count) =>
            ((Task<Snapshot>)step.Invoke(vm, new object[]{count,null})).GetAwaiter().GetResult();
        void Compare(Snapshot frame)
        {
            Check(JsonUtility.ToJson(frame) == JsonUtility.ToJson(vm.Step(0)), "Delta differs from a full local view");
        }

        var options = new MatchOptions {map="sanctuary-forest-185",hero="chen",team="A"};
        vm.Begin(options);
        var first = Next(0);
        string original = JsonUtility.ToJson(first);
        // All units receive initial runtime state on the very first rule tick.
        var started = Next(1);
        var second = Next(1);
        Check(Array.Exists(second.units, u=>Array.IndexOf(started.units,u)>=0),
            "No unchanged unit was shared, or every delta fell back to a full frame");
        call.Invoke(vm,new object[]{"ashDeltaStep","1"}); // skip one response before the C# decoder
        var recovered = Next(1);
        Check(Mathf.Abs(recovered.time-second.time-.1f)<.0001f, "A missing baseline advanced extra time");
        Compare(recovered);
        Next(2);
        Compare(Next(1));
        Check(original == JsonUtility.ToJson(first), "Expanding a new response changed a published frame");

        options.map = "prts-duel149h";
        options.team = "E";
        vm.Begin(options);
        var rematch = Next(1);
        Check(Mathf.Abs(rematch.time-.05f)<.0001f, "Rematch retained previous clock");
        Compare(rematch);
        Debug.Log("LOCAL_SNAPSHOT_PASS shared rows, immutable history, dropped response, recovery, full step and rematch");
    }
}
