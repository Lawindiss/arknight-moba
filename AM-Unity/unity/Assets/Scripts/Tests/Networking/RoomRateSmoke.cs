#if UNITY_EDITOR
using System;
using System.Diagnostics;
using UnityEngine;

namespace AshLan
{
    public static class RoomRateSmoke
    {
        const int Count=240;
        static void Require(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException("Room rate: "+message);
        }

        public static void Verify()
        {
            var slow=RunCombat(false);
            var fast=RunCombat(true);
            UnityEngine.Debug.Log($"ROOM_COMPARISON 20Hz={slow} 40Hz={fast}");
            Require(Math.Abs(slow.travel-fast.travel)<.25f && slow.travel>1,"travel");
            Require(Math.Abs(slow.cooldown-fast.cooldown)<.05f,"cooldown");
            Require(Math.Abs(slow.damage-fast.damage)<.01f && slow.damage>0,"skill damage");
            VerifyDelta();
        }

        static (float travel,float cooldown,float damage) RunCombat(bool fast)
        {
            using var vm=new EmbeddedMatch();
            var options=new MatchOptions{hero="chen",training=true,record=true};
            if(fast)vm.BeginRoom(options);else vm.Begin(options);
            int hz=fast?EmbeddedMatch.RoomHz:20;
            Unit Me(Snapshot s)=>Array.Find(s.units,u=>u.id=="local");
            void Send(BattleOrder o)=>Require(vm.Order(o.CommandJson()),o.type);
            var initial=Me(vm.Step(0));
            Send(new BattleOrder{type="move",x=1});
            var moved=Me(vm.Step(hz/2));
            Send(new BattleOrder{type="move"});
            var me=Me(vm.Step(hz*4));
            var aim=new Point{x=me.x+3,z=me.z+1};
            Send(new BattleOrder{type="learn",i=0});
            Send(new BattleOrder{type="training176",action="dummyAdd",x=aim.x,z=aim.z});
            var target=Array.Find(vm.Step(hz/20).units,u=>u.hero=="trainingDummy176");
            Send(new BattleOrder{type="skill",i=0,p=aim,target=target.id});
            var end=vm.Step(hz);
            Require(Math.Abs(end.time-5.55f)<.001f,"clock");
            vm.OpenReplay(vm.FinishReplay());
            string chunk;
            while(!string.IsNullOrEmpty(chunk=vm.DrainReplay()))vm.ReadChunk(chunk);
            var replay=vm.ReplayFrame(end.time,"A",4);
            Require(Math.Abs(replay.time-end.time)<.001f,"replay time");
            float damage=0;
            foreach(var e in replay.events)
                if(e.type=="hit" && e.from=="local" && e.to==target.id && e.audioSlot==0)damage+=e.n;
            return (moved.x-initial.x,Me(end).skillCd[0],damage);
        }

        public static void VerifyDelta()
        {
            var encoders=new[]{new RoomDelta(),new RoomDelta()};
            var readers=new[]{new RoomDelta(),new RoomDelta()};
            int deltas=0;
            long wire=0,encode=0;
            using var match=new EmbeddedMatch();
            var options=new MatchOptions{team="A",hero="chen",map="sanctuary-forest-185",grandSanctuary=true};
            match.BeginRoom(options);
            match.Step(35*EmbeddedMatch.RoomHz);
            long fullBytes=0,raw=0,packTicks=0;
            for(int i=1;i<=Count;i++)
            {
                match.Step(2);
                for(int j=0;j<teams.Length;j++)
                {
                    string view=match.RoomView(teams[j],true);
                    long before=Stopwatch.GetTimestamp();
                    var packet=RoomFrames.Pack(view,i);
                    packTicks+=Stopwatch.GetTimestamp()-before;
                    fullBytes+=packet.Length;
                    raw+=System.Text.Encoding.UTF8.GetByteCount(view);
                    before=Stopwatch.GetTimestamp();
                    var data=System.Text.Encoding.UTF8.GetBytes(view);
                    bool key=RoomDelta.Key(i);
                    if(key)encoders[j].Set(i,data,true);
                    var delta=key?null:encoders[j].Encode(data,i);
                    var frame=delta??RoomFrames.PackBytes(data,data.Length,i);
                    encode+=Stopwatch.GetTimestamp()-before;
                    wire+=frame.Length;
                    var inflated=RoomFrames.Inflate(frame[4..]);
                    if(key)readers[j].Set(i,inflated,false);
                    if(delta!=null)
                    {
                        if(new RoomDelta().Restore(inflated)!=null)throw new Exception("Missing key accepted");
                        inflated=readers[j].Restore(inflated);
                        deltas++;
                    }
                    if(System.Text.Encoding.UTF8.GetString(inflated)!=view)throw new Exception("Projection mismatch "+i);
                }
            }
            if(deltas==0 || wire>=fullBytes)throw new Exception("No bandwidth improvement");
            UnityEngine.Debug.Log($"ROOM_DELTA_PASS frames={Count*2} raw={raw} full={fullBytes} averagePackMs={packTicks*500.0/Count/Stopwatch.Frequency:F3} deltaBytes={wire} patches={deltas} deltaMs={encode*500.0/Count/Stopwatch.Frequency:F3}");
        }
        static readonly string[] teams={"A","E"};
    }
}
#endif
