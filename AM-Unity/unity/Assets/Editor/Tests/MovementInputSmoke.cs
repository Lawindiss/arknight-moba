using System;
using AshLan;
using UnityEngine;

// Exercise the same latch used by both local engines, independent of a real keyboard.
public static class MovementInputSmoke
{
    static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        var type = typeof(LanClient).Assembly.GetType("AshLan.MovementInput",true);
        object latch = Activator.CreateInstance(type);
        var read = type.GetMethod("Read");
        var tick = type.GetMethod("AfterTick");
        bool Send(Vector2 dir, float now, bool local=true, bool cancel=false) =>
            (bool)read.Invoke(latch, new object[]{dir,now,local,cancel});
        bool Tick() => (bool)tick.Invoke(latch,null);
        bool Pending() => (bool)type.GetProperty("ReleasePending").GetValue(latch);
        var zero = Vector2.zero;
        var right = Vector2.right;
        for (int phase=0; phase<3; phase++)
        {
            int steps=0;
            var current=zero;
            for (int frame=0; frame<9; frame++)
            {
                var dir=frame==phase ? right : zero;
                if (Send(dir, frame/60f)) current=dir;
                if (frame%3==2)
                {
                    if (current==right) steps++;
                    if (Tick()) current=zero;
                }
            }
            Check(steps==1 && !Pending() && current==zero, "Lost or repeated tap at phase "+phase);
        }
        Check(Send(right,1) && !Send(zero,1.01f) && Pending(),"Missing buffered release");
        Check(Send(Vector2.left,1.02f) && !Pending() && !Tick(),"Stale release after reversal");
        Check(!Send(Vector2.left,1.03f) && Send(Vector2.left,1.2f),"Held order cadence");
        Check(Send(zero,1.21f) && !Tick(),"Delayed stop on held key");
        Check(Send(right,2) && !Send(zero,2.01f) && Send(zero,2.02f,true,true) &&
            !Pending() && !Tick(),"A menu or focus loss must cancel a tap");
        Check(Send(right,3,false) && Send(zero,3.01f,false) && !Pending(),"Guest waited for a local tick");
        for (int phase=0; phase<6; phase++)
        {
            float now=4+phase;
            Check(Send(right,now) && !Tick(),"Start held move");
            int backward=0;
            var current=right;
            for (int frame=0;frame<18;frame++)
            {
                var dir=frame<phase ? right : frame==phase ? Vector2.left : zero;
                if (Send(dir,now+frame/120f)) current=dir;
                if (frame%6==5)
                {
                    if (current==Vector2.left) backward++;
                    if (Tick()) current=zero;
                }
            }
            Check(backward==1 && current==zero && !Pending(),"Lost or repeated reversal at phase "+phase);
        }
        Check(Send(right,11) && !Tick() && Send(Vector2.left,11.01f) && Send(right,11.02f) &&
            Send(zero,11.03f) && !Tick(),"Superseded reversal delayed a stop");
        Check(Send(right,12) && !Tick() && Send(Vector2.left,12.01f) && !Send(zero,12.02f) &&
            Send(zero,12.03f,true,true) && !Tick(),"Focus loss must stop a pending reversal");
        Check(Send(new Vector2(1,1).normalized,13) && !Tick() && Send(right,13.01f) &&
            Send(zero,13.02f) && !Tick(),"Releasing a diagonal added movement");
        Check(Send(right,14,false) && Send(Vector2.left,14.01f,false) && Send(zero,14.02f,false) &&
            !Pending(),"Guest reversal waited for a local tick");
        Debug.Log("MOVEMENT_INPUT_PASS");
    }
}
