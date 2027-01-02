using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using AshLan;
using UnityEngine;

// Exercises the real command queue without opening a room or sending packets.
public static class HandlingAimSmoke
{
    const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

    static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Desktop aim: " + message);
    }

    public static void Run()
    {
        var root = new GameObject("Aim probe");
        root.SetActive(false);
        var client = root.AddComponent<LanClient>();
        var camera = new GameObject("Aim camera").AddComponent<Camera>();
        var type = typeof(LanClient);
        object Get(string name) => type.GetField(name, Hidden).GetValue(client);
        void Set(string name, object value) => type.GetField(name, Hidden).SetValue(client, value);
        object Call(string name, params object[] args) => type.GetMethod(name, Hidden).Invoke(client, args);
        var queue = (Queue<string>)Get("pendingOrders");
        var area = new Rect(0, 100, 772, 348);
        int frame = Time.frameCount;
        void Poll(bool left, bool right, Vector2 cursor) =>
            Call("PollDesktopButtons", left, right, area, cursor, frame);
        BattleOrder Single(string command)
        {
            Check(queue.Count == 1, "expected one " + command + ", got " + queue.Count);
            var order = JsonUtility.FromJson<BattleOrder>(queue.Dequeue());
            Check(order.type == command, "expected " + command + ", got " + order.type);
            return order;
        }
        try
        {
            using var field = new Battlefield(camera, new MapData {half=80}, Texture2D.whiteTexture);
            var enemy = new Unit {id="aim-target", kind="tower", team="E", x=5, z=4, hp=100, maxHp=100, alive=true};
            var view = new Snapshot {time=1, units=new[]{enemy}};
            Set("battlefield", field);
            Set("localView", view);
            Set("room", new Room());
            Set("connected", true);
            Set("sending", true);
            ((MatchOptions)Get("options")).summons = new[]{"ignite","flash"};
            field.Sync(view, "A", "local");
            field.Viewport(new Rect(0,0,1,1));
            var actors = (IDictionary)typeof(Battlefield).GetField("actors", Hidden).GetValue(field);
            var cursor = (Vector2)typeof(Battlefield).GetMethod("ActorPoint", Hidden)
                .Invoke(field, new object[]{area, actors[enemy.id], 1f});

            Set("controlScheme", "lol");
            Call("BattleHotkey", "summon", 0);
            Check(queue.Count==0,"Ignite fired without left confirmation");
            Poll(true, false, cursor);
            Check(Single("summon").target == enemy.id, "targeted confirmation");
            Check(!(bool)Call("ClaimDesktopPress", 0, false, frame), "IMGUI double fire");
            frame++;
            Poll(false, true, cursor);
            Check(Single("attack").target == enemy.id, "right click after spell confirmation");
            var edge = cursor + Vector2.right * 23;
            Unit expected = null;
            Check(field.IssuePoint(area, edge, "A", true, (p,u)=>expected=u, true, false), "cursor outside ground");
            Call("BattleHotkey", "summon", 0);
            frame++;
            Poll(true,false,edge);
            Check((Single("summon").target ?? "") == (expected?.id ?? ""), "desktop hit range");
            Call("BattleHotkey", "summon", 1);
            frame++;
            Poll(true,false,cursor);
            Check(string.IsNullOrEmpty(Single("summon").target), "flash snapped to a unit");
            frame++;
            Poll(true, false, cursor);
            Check(Single("attack").target == enemy.id, "next-frame click swallowed");

            Set("controlScheme", "ark");
            Call("BattleHotkey", "skill", 0);
            Call("BattleHotkey", "skill", 1);
            Poll(true, false, cursor);
            Check(Single("skill").i == 1 && Get("aiming") == null, "manual skill switch and confirmation");
            frame++;
            Call("BattleHotkey", "skill", 0);
            Poll(true, true, cursor);
            Check(Get("aiming")==null,"Right move failed to cancel");
            Single("moveTo");
            Check(!(bool)Call("ClaimDesktopPress", 0, false, frame), "IMGUI attack after right cancel");
            frame++;
            Call("BattleHotkey", "summon", 1);
            Poll(false, true, new Vector2(area.center.x, 50));
            Check(Get("aiming") == null && queue.Count == 0, "right cancel above battlefield");

            frame = Time.frameCount;
            Call("BattleHotkey", "skill", 2);
            Check((bool)Call("CancelDesktopInput", true), "Escape failed to block shortcuts");
            Set("controlScheme", "lol");
            Poll(true, true, cursor);
            Check(Get("aiming") == null && queue.Count == 0, "Escape leaked an attack or move");
            frame++;
            Poll(false, true, cursor);
            Check(Single("attack").target == enemy.id, "right click on the frame after Escape");
            Debug.Log("HANDLING_AIM_PASS manual switch, cancel, confirmation, desktop target, independent movement");
        }
        finally
        {
            Set("battlefield", null);
            Set("room", null);
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }
    }
}
