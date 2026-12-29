#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.Reflection;
using System.Threading;
using UnityEngine;

namespace AshLan
{
    // Opt in with -combatParitySmoke. Use the menu's actual V8 input, the
    // client's joystick latch and auto-attack button, and a real TCP peer.
    public sealed partial class LanClient
    {
        void VerifyCombatParity()
        {
            void Check(bool ok, string label)
            {
                if (!ok) throw new InvalidOperationException("Combat parity: " + label);
            }

            Check(matchSettings != null, "missing menu configuration");
            using var engine = new EmbeddedMatch(true, false, matchSettings);
            Check(engine.Map("sanctuary-forest-185").unityJungle == MapData.SanctuaryLayout, "layout");
            localMatch = engine;

            // Only the controlled fixture knows precise launch coordinates and
            // can inspect hidden authoritative state. Never forward it to a peer.
            var call = typeof(EmbeddedMatch).GetMethod("Call", BindingFlags.NonPublic | BindingFlags.Instance);
            string Probe(string script) => (string)call.Invoke(engine, new object[] {null,
                "(()=>{const p=battle.players.find(x=>x.team==='A'),u=battle.units.find(x=>x.trainingDummy176);" +
                "const hits=()=>battle.events.filter(e=>e.type==='hit'&&e.from===p.id&&e.to===u.id&&e.n>0);" +
                script + "})()"});
            void Expect(string test, string stage) => Check(Probe("return String(" + test + ");") == "true", stage);

            try
            {
                foreach (bool remote in new[] { false, true })
                foreach (string scenario in new[] { "turn", "release", "hold", "cursor", "overlap" })
                {
                    bool overlap = scenario == "overlap";
                    var player = new MatchOptions { team = "A", hero = overlap ? "wisdel" : "chen", training = true };
                    var hostOptions = new MatchOptions { team = "E", hero = "chen", training = true };
                    using var host = remote ? new NativeRoom(hostOptions, engine.Catalog, true, "", loopbackOnly:true, loopbackPort:0) : null;
                    using var guest = remote ? new NativeRoom(player, engine.Catalog, false, "127.0.0.1", loopbackOnly:true, loopbackPort:host.RoomPort) : null;
                    nativeRoom = guest;
                    scheduledBattle = !remote;
                    bool? accepted = null;
                    Snapshot received = null;
                    void Wait(Func<bool> until)
                    {
                        var stop = DateTime.UtcNow.AddSeconds(8);
                        while (!until())
                        {
                            if (DateTime.UtcNow >= stop) throw new TimeoutException("TCP parity " + scenario);
                            host.Pump();
                            guest.Pump();
                            Thread.Sleep(1);
                        }
                    }
                    if (remote)
                    {
                        host.RejectedConnection = error => throw new InvalidOperationException("Handshake "+scenario,error);
                        host.Received = message => {
                            if (message.type == "order")
                                accepted = engine.ScheduleRemoteOrder(message.player, message.order).GetAwaiter().GetResult();
                        };
                        guest.Received = message => {
                            if (message.type == "error") throw new InvalidOperationException(message.error);
                            if (message.type == "snapshot") received = engine.GuestSnapshot(message.view);
                        };
                        Wait(() => guest.PlayerId != null);
                        guest.Ready();
                        Wait(() => host.Seats.Length == 2 && host.CanStart);
                        hostOptions.seats = host.Seats;
                        engine.BeginRoom(hostOptions);
                        host.StartMatch();
                        Wait(() => guest.Playing);
                    }
                    else engine.Begin(player);

                    void Step(int count)
                    {
                        var view = engine.Step(count);
                        if (remote)
                        {
                            received = null;
                            host.Publish(engine);
                            Wait(() => received != null && Mathf.Abs(received.time - view.time) < .001f);
                        }
                        localView = remote ? received : view;
                    }
                    void Submit(Action input)
                    {
                        accepted = null;
                        input();
                        if (remote) Wait(() => accepted.HasValue);
                        else
                        {
                            Check(orderResults.Count == 1, "local command count");
                            accepted = orderResults.Dequeue().result.GetAwaiter().GetResult();
                        }
                        if (accepted != true)
                            throw new InvalidOperationException("Rejected " + scenario + " input " +
                                Probe("return JSON.stringify({hero:p.hero,at:[p.x,p.z],target:u&&[u.id,u.team,u.x,u.z,u.alive,battle.visible(p.team,u)],cd:p.cd,stun:p.stun,walk:p.walkAttackTick153,tick:battle.tickNo,phase:p.attack188?.phase});"));
                    }

                    Step(0);
                    Unit Me() => Array.Find(localView.units, unit => unit.id == LocalId);
                    var me = Me();
                    Check(me != null && me.hero == player.hero, "own roster slot");
                    // Training setup on the authority only. Guests may not
                    // submit training actions over NativeRoom.
                    Check(engine.RemoteOrder(LocalId, new BattleOrder { type = "training176", action = "dummyAdd",
                        x = me.x, z = me.z + (overlap ? 0 : 2) }), "spawn dummy");
                    if (overlap)
                    {
                        // Remove even sub-float spawn error. A released shot
                        // must acquire a direction again after leaving overlap.
                        Probe("u.x=p.x;u.z=p.z;u.home={x:u.x,z:u.z};");
                        Step(0);
                        Submit(AutoAttack);
                        // At zero distance the projectile is live for exactly
                        // its release tick. Observe the actual swing at 20/40 Hz.
                        for(int tick=0;tick<16;tick++)
                        {
                            Step(1);
                            if(Me().attack188?.phase=="recovery")break;
                        }
                        Expect("u.x===p.x&&u.z===p.z&&battle.ewProjectiles195.some(q=>q.alive&&q.actor===p.id&&q.toID===u.id)&&!hits().length",
                            "shot at zero distance");
                        Probe("Object.assign(u,battle.nav.resolve(30,30));u.home={x:u.x,z:u.z};");
                        Expect("!battle.visible('A',u)", "target must leave team vision");
                        Step((remote?88:44)-1);
                        Expect("!hits().length", "impact before flight time");
                        Step(1);
                        Expect("hits()[0]?.n===92&&battle.events.filter(e=>e.type==='ew195'&&e.from===p.id&&e.action==='hit'&&e.target===u.id).length===1",
                            "tracking projectile hit");
                    }
                    else
                    {
                        movement = default;
                        void Stick(float x, float time)
                        {
                            Check(movement.Read(new Vector2(x,0), time, !remote, false), "joystick transition");
                            Submit(() => Order(new BattleOrder { type = "move", x = x }));
                        }
                        Stick(1, 0);
                        Step(1);
                        movement.AfterTick();
                        float start = Me().x;
                        if(scenario=="cursor")
                        {
                            var dummy=Array.Find(localView.units,u=>u.trainingDummy176);
                            Check(dummy!=null,"missing target for walking A");
                            Submit(()=>AttackTarget(dummy,true));
                            Stick(-1,.05f);
                            Expect("p.attack188?.phase==='windup' && p.attack188.cursorShot && !p.pendingAutoAttack199",
                                "ready walking A must start before the turn");
                            for(int tick=0;tick<16;tick++)
                            {
                                Step(1);
                                movement.AfterTick();
                                Check(Mathf.Abs(Me().x-start)<.01f,"moved before release");
                                if(Me().attack188?.phase=="recovery")break;
                            }
                            Expect("hits().length===1 && !p.autoAttackChase200 && Math.abs(p.attack188.launchAt-p.attack188.startedAt-.1)<1e-7",
                                "one hit at 100 ms before turning");
                            Step(remote?5:2);
                            Check(Mathf.Abs(Me().x-start)<.01f,"retreat cut off follow-through");
                            Step(1);
                            Check(Me().x<start-.01f,"retreat missed the first free tick");
                            Stick(0,.4f);
                            Step(8);
                            Expect("hits().length===1 && hits()[0].n===88 && !p.pendingAutoAttack199","walking damage");
                        }
                        else
                        {
                            Submit(AutoAttack);
                            Expect("p.pendingAutoAttack199?.target===u.id", "missing queued attack");
                            if (scenario == "turn") Stick(-1, .05f);
                            else
                            {
                                Stick(1, .11f);
                                Stick(0, .12f);
                                Expect("p.pendingAutoAttack199?.target===u.id", "repeat or release cancelled attack");
                                if (scenario == "release") Stick(1, .13f);
                            }
                            Step(1);
                            if (scenario == "hold")
                                Expect("p.attack188?.phase==='windup'", "release must keep buffered attack");
                            else
                            {
                                Expect("!p.pendingAutoAttack199&&!p.autoAttackChase200&&!p.basicOrder&&!p.attack188", "fresh movement");
                                Check((Me().x - start) * (scenario == "turn" ? -1 : 1) > 0, "movement direction");
                            }
                            Step(10);
                            Expect(scenario == "hold" ? "hits().length===1&&hits()[0].n===88" :
                                "!hits().length&&!battle.events.some(e=>e.type==='attackWindup188'&&e.from===p.id)", "damage");
                        }
                    }
                    string events = Probe("return JSON.stringify(hits().map(e=>[e.id,Math.round(e.time*20),e.n]));");
                    Debug.Log($"COMBAT_PARITY route={(remote ? "tcp" : "local")} case={scenario} hits={events}");
                    nativeRoom = null;
                }
            }
            finally
            {
                nativeRoom = null;
                localMatch = null;
                localView = null;
                scheduledBattle = false;
                orderResults.Clear();
                movement = default;
            }
        }
    }
}
#endif
