using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AshLan;
using UnityEngine;
using UnityEditor.SceneManagement;

// Run in Windows editor batch mode. The synchronous VM is the control.
public static class ScheduledMatchSmoke
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Check(bool pass,string message)
    {
        if(!pass)throw new InvalidOperationException(message);
    }
    static void Seed(EmbeddedMatch match)
    {
        typeof(EmbeddedMatch).GetMethod("Call",Flags).Invoke(match,new object[]{null,
            "Math.random=(()=>{let seed=42205;return ()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);})();"});
    }

    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Requires batch mode");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var options=new MatchOptions {map="sanctuary-forest-185",hero="chen",training=true,record=true};
        using var original=new EmbeddedMatch();
        using var scheduled=new EmbeddedMatch(true);
        Check(scheduled.CanSchedule,"Windows worker not running");
        Seed(original);Seed(scheduled);
        var map=original.Begin(options);
        scheduled.Begin(options);
        using var recording=new ReplayWriterSmoke(scheduled);
        var step=typeof(EmbeddedMatch).GetMethod("ScheduleStep",Flags);
        var order=typeof(EmbeddedMatch).GetMethod("ScheduleOrder",Flags);
        Task<Snapshot> Submit(int count,Action drain=null) =>
            (Task<Snapshot>)step.Invoke(scheduled,new object[]{count,drain});
        Task<bool> Input(string json) =>
            (Task<bool>)order.Invoke(scheduled,new object[]{json});
        int main=Thread.CurrentThread.ManagedThreadId,worker=0,checks=0;
        Action checkOwner=()=>{
            int id=Thread.CurrentThread.ManagedThreadId;
            Check(id!=main && (worker==0 || worker==id),"VM owner changed");
            worker=id;checks++;
        };
        string[] commands={
            "{\"type\":\"training176\",\"action\":\"respawnJungle\"}",
            "{\"type\":\"learn\",\"i\":0}",
            "{\"type\":\"moveTo\",\"x\":0,\"z\":0}",
            "{\"type\":\"unknown\"}"
        };
        for(int i=0;i<100;i++)
        {
            int n=i%5==0?2:1;
            var inFlight=Submit(n,checkOwner);
            var cmd=i%25==0?commands[i/25]:null;
            var queued=cmd==null?null:Input(cmd);
            var control=original.Step(n);
            var actual=inFlight.GetAwaiter().GetResult();
            Check(JsonUtility.ToJson(control)==JsonUtility.ToJson(actual),"Snapshot mismatch "+i);
            if(queued!=null)Check(original.Order(cmd)==queued.GetAwaiter().GetResult(),"Order mismatch "+i);
        }
        Check(checks==100,"Incomplete worker callbacks");
        foreach(string team in new[]{"A","E",""})
            Check(original.TeamView(team)==scheduled.TeamView(team),"Team view mismatch "+team);
        recording.Verify(original);
        var last=Submit(1);
        scheduled.Dispose();
        Check(last.IsCompleted && last.GetAwaiter().GetResult()!=null,"Disposed before pending step");
        CheckMovement(map);
        Debug.Log("SCHEDULED_MATCH_PASS 100 snapshots, order FIFO, teams, replay, shutdown, camera and actor");
    }

    static void CheckMovement(MapData map)
    {
        var camera=new GameObject("Camera").AddComponent<Camera>();camera.aspect=16f/9;
        using var field=new Battlefield(camera,map,Texture2D.whiteTexture){SmoothMovement=true};
        Snapshot Frame(float t,float x)=>new Snapshot{time=t,events=Array.Empty<CombatEvent>(),
            units=new[]{new Unit{id="smooth-test",hero="chen",team="A",kind="hero",alive=true,hp=200,maxHp=200,speed=10,x=x,z=0,anim="move"}}};
        field.Sync(Frame(1,0),"A","smooth-test");
        var actor=GameObject.Find("smooth-test").transform;
        var origin=camera.transform.position;
        var next=Frame(1.05f,.5f);
        field.Sync(next,"A","smooth-test");
        if(Time.unscaledDeltaTime<.04f)
        {
            field.AnimateOperators(1.06f);
            Check(actor.position.x>0 && actor.position.x<.5f,"No intermediate pose");
            Check(Mathf.Abs(camera.transform.position.x-origin.x-actor.position.x)<.001f,"Camera lost actor");
        }
        field.AnimateOperators(1.12f);
        Check(Mathf.Abs(actor.position.x-.5f)<.001f && next.units[0].x==.5f,"Wrong end position");
        field.Sync(Frame(1.1f,23),"A","smooth-test");
        Check(actor.position.x==23,"Teleport interpolated");
        field.Sync(Frame(.9f,22.6f),"A","smooth-test");
        Check(actor.position.x==22.6f,"Rewind interpolated");
    }
}
