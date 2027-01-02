using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using AshLan;
using UnityEngine;

public static class DesktopBattlePointerSmoke
{
    const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

    static void Check(bool passed, string message)
    {
        if (!passed) throw new InvalidOperationException(message);
    }

    // This entry does not instantiate a renderer, so it also works on the
    // headless command line. Run() additionally exercises the real actor path.
    public static void CheckBuildingLocks()
    {
        var selectable=typeof(Battlefield).GetMethod("EnemyTarget",BindingFlags.Static | BindingFlags.NonPublic);
        bool Enemy(Unit u) => (bool)selectable.Invoke(null,new object[]{u,"A",false});
        var legacy=JsonUtility.FromJson<Snapshot>("{\"units\":[{\"kind\":\"tower\",\"team\":\"E\",\"alive\":true}]}");
        Check(!legacy.balanceP0 && Enemy(legacy.units[0]),"Legacy replay inherited the new building lock");
        foreach(var kind in new[]{"tower","base"})
        for(int reason=0;reason<=3;reason++)
        {
            string json="{\"balanceP0\":true,\"units\":[{\"kind\":\""+kind+
                "\",\"team\":\"E\",\"alive\":true,\"structureLockP0\":"+reason+"}]}";
            foreach(var frame in new[]{NetworkProjection.Native(json),NetworkProjection.Web("{\"snapshot\":"+json+"}").snapshot})
            {
                var u=frame.units[0];
                Check(frame.balanceP0 && u.structureLockP0==reason && Enemy(u)==(reason==0),
                    "Incorrect building target decision "+kind+" "+reason);
            }
        }
        var decoderType=typeof(Battlefield).Assembly.GetType("AshLan.LocalSnapshotDecoder",true);
        var decoder=Activator.CreateInstance(decoderType,true);
        Snapshot Decode(int step,int basis,string slots,string rows)
        {
            string packet="{\"sequence\":"+step+",\"basis\":"+basis+",\"units\":["+slots+
                "],\"events\":[],\"roster\":[],\"frame\":{\"balanceP0\":true,\"units\":["+rows+
                "],\"events\":[],\"roster\":[]}}";
            return (Snapshot)decoderType.GetMethod("Decode").Invoke(decoder,new object[]{packet});
        }
        const string row="{\"id\":\"towerE4\",\"kind\":\"tower\",\"team\":\"E\",\"alive\":true,\"structureLockP0\":";
        var initial=Decode(1,0,"",row+"1}");
        var opened=Decode(2,1,"0",row+"0}");
        var same=Decode(3,2,"1","");
        Check(!Enemy(initial.units[0]) && Enemy(opened.units[0]) && Enemy(same.units[0]) &&
            same.balanceP0 && ReferenceEquals(same.units[0],opened.units[0]),
            "The local frame decoder retained a stale lock or overwrote an earlier frame");
        Debug.Log("P0_BUILDING_LOCKS_PASS");
    }

    public static void Run()
    {
        CheckBuildingLocks();
        var root = new GameObject("Desktop pointer probe");
        root.SetActive(false);
        var camera = new GameObject("Desktop pointer camera").AddComponent<Camera>();
        var client = root.AddComponent<LanClient>();
        var clientType = typeof(LanClient);
        void Set(string name, object value) => clientType.GetField(name, Hidden).SetValue(client, value);
        object Get(string name) => clientType.GetField(name, Hidden).GetValue(client);
        object Call(string name, params object[] args) => clientType.GetMethod(name, Hidden).Invoke(client, args);
        var area = new Rect(0, 0, 800, 480);
        int frame = Time.frameCount + 30;
        void Press(int button, Vector2 cursor) => Call("DispatchBattlePress", button, area, cursor, ++frame);
        var queue = (Queue<string>)Get("pendingOrders");
        BattleOrder Next(string type)
        {
            Check(queue.Count == 1, "Expected exactly one " + type + " order");
            var order = JsonUtility.FromJson<BattleOrder>(queue.Dequeue());
            Check(order.type == type, "Expected " + type + ", got " + order.type);
            return order;
        }
        try
        {
#if UNITY_EDITOR_WIN
            int savedRate=Application.targetFrameRate;
            try
            {
                Set("frontReady",true);
                Call("UpdateEditorFrameRate",true,false);
                Check(Application.targetFrameRate==20,"Stale Game view focus defeated background throttling");
                Call("UpdateEditorFrameRate",false,true);
                Check(Application.targetFrameRate==60,"Returning to the editor did not restore the menu");
                Set("frontTransition",true);
                Call("UpdateEditorFrameRate",false,false);
                Check(Application.targetFrameRate==60,"Deployment was throttled");
                Set("frontTransition",false);
                Set("room",new Room());
                Call("UpdateEditorFrameRate",false,false);
                Check(Application.targetFrameRate==60,"Lobby was throttled");
            }
            finally
            {
                Application.targetFrameRate=savedRate;
                Set("frontReady",false);Set("room",null);
            }
#endif
            using (var field = new Battlefield(camera, new MapData {half=80}, Texture2D.whiteTexture))
            {
                var enemy = new Unit {id="pointer-target", kind="tower", team="E", x=5, z=4, hp=100, maxHp=100, alive=true};
                var view = new Snapshot {time=1, units=new[]{enemy}};
                Set("battlefield", field);
                Set("localView", view);
                Set("controlScheme", "lol");
                var options = (MatchOptions)Get("options");
                options.summons = new[]{"flash", "heal"};
                // Capture commands at the real web-room queue without starting a send or opening a connection.
                Set("room", new Room()); Set("connected", true); Set("sending", true);
                field.Sync(view, "A", "local");
                Set("cameraPreference",0);
                Call("ConfigureBattleCamera");
                field.Viewport(new Rect(0,0,1,1));
                var actors = (IDictionary)typeof(Battlefield).GetField("actors", Hidden).GetValue(field);
                var top = (Vector2)typeof(Battlefield).GetMethod("ActorPoint", Hidden).Invoke(field,
                    new object[]{area, actors[enemy.id], 1f});
                var cursor = top + Vector2.right * 10;
                Point ground = null;
                Check(field.IssuePoint(area, cursor, "A", false, (p,u)=>ground=p, true, true), "Ground ray missed");

                var attacker = new Unit {id="local",kind="hero",team="A",hero="chen",alive=true,range=12};
                Unit TouchTower()=> (Unit)typeof(Battlefield).GetMethod("TouchAttackTarget",Hidden)
                    .Invoke(field,new object[]{attacker,2,Vector2.zero,enemy.id});
                Unit Locked()=> (Unit)typeof(Battlefield).GetMethod("LockedEnemy",Hidden)
                    .Invoke(field,new object[]{attacker,enemy.id});
                enemy.structureLockP0=1;
                Press(0,cursor);
                Check(queue.Count==0 && TouchTower()==null && Locked()==null,
                    "Locked tower accepted a desktop click, mobile tower button or existing touch lock");
                Press(1,cursor);
                var walk = Next("moveTo");
                Check(Mathf.Abs(walk.x-ground.x)<.002f && Mathf.Abs(walk.z-ground.z)<.002f,
                    "Right click on a locked tower should move to the ground");
                enemy.structureLockP0=0;
                Check(TouchTower()?.id==enemy.id && Locked()?.id==enemy.id,
                    "The mobile tower button did not recover after the predecessor fell");

                Press(1, cursor);
                Check(Next("attack").target == enemy.id && Get("pointerDrag").ToString()=="None",
                    "Right click should attack the enemy without starting a move drag");
                Check(!(bool)Call("ClaimDesktopPress",1,false,frame), "IMGUI repeated polled press");
                Check((bool)Call("ClaimDesktopPress",1,false,frame), "Second IMGUI click in same frame swallowed");
                Press(0, cursor);
                Check(Next("attack").target == enemy.id, "Ordinary left click missed the enemy");
                var open = area.center + new Vector2(-92, 20);
                Check(field.IssuePoint(area, open, "A", false, (p,u)=>ground=p, true, true), "Open ground ray missed");
                Press(0,open);
                Check(queue.Count==0 && (string)Get("selected")==enemy.id,"Left ground click changed movement or target");
                Check(!(bool)Call("ClaimDesktopPress",0,false,frame), "IMGUI duplicated left click");
                float later = Time.unscaledTime;
                void Drag(Vector2 p, float delay=.12f, bool left=false, bool right=true) =>
                    Call("ContinuePointerDrag",area,p,left,right,later+=delay,false);
                // Update can miss the ground even though MouseDown still has a valid click.
                var rotation=camera.transform.rotation;
                camera.transform.rotation=Quaternion.LookRotation(Vector3.up,Vector3.forward);
                Press(1,open);
                camera.transform.rotation=rotation;
                Check(queue.Count==0 && (bool)Call("ClaimDesktopPress",1,false,frame),
                    "Missed ground pick swallowed the matching MouseDown");
                Call("ApplyBattlePress",1,ground,null);
                Next("moveTo");
                Call("PollDesktopButtons",false,true,area,open,frame);
                Check(queue.Count==0 && Get("pointerDrag").ToString()=="Move",
                    "Duplicate poll cancelled the drag captured by MouseDown");
                Press(1,open);
                Next("moveTo");
                Drag(cursor,.04f);
                Check(queue.Count==0,"Right hold flooded the order queue");
                Drag(cursor);
                walk=Next("moveTo");
                field.IssuePoint(area,cursor,"A",false,(p,u)=>ground=p,true,true);
                Check(Mathf.Abs(walk.x-ground.x)<.002f && Mathf.Abs(walk.z-ground.z)<.002f,"Held right snapped to enemy");
                Drag(cursor);
                Drag(cursor+Vector2.one*.1f);
                Drag(open,right:false);
                Drag(open);
                Check(queue.Count==0,"Stationary, jittering or released pointer sent another order");
                foreach(var stop in new[]{"focus","shop","cancel","skill","attack","recall","dock","minimap"})
                {
                    Press(1,open);Next("moveTo");
                    switch(stop)
                    {
                        case "focus": Call("OnApplicationFocus",false);Call("OnApplicationFocus",true);Set("cancelMovement",false);break;
                        case "shop": Call("ReadPanelKeys",false,false,true);Call("ReadPanelKeys",false,false,true);break;
                        case "cancel": Call("DismissDesktopAim",frame);break;
                        case "skill": Call("Aim","skill",0);Press(1,cursor);Next("moveTo");break;
                        case "attack": Press(0,cursor);Next("attack");break;
                        case "recall": Call("Order",new BattleOrder{type="recall"});Next("recall");break;
                        case "dock": Drag(new Vector2(400,449));break;
                        case "minimap": Drag(new Vector2(55,55));break;
                    }
                    Drag(cursor);
                    Check(queue.Count==0,"Right hold resumed after "+stop);
                }

                Set("controlScheme", "ark");
                Press(1,cursor);
                Check(Next("attack").target==enemy.id,"PRTS right click missed the enemy");
                Press(0,open);
                Press(1,open);
                Next("moveTo");
                Set("aiming", "skill"); Set("slot", 0);
                Press(0, cursor);
                Check(Next("skill").target == enemy.id, "PRTS left confirmation missed");
                Set("aiming", "skill"); Press(1, cursor);
                Check(Get("aiming")==null,"Right move retained aim");
                Next("moveTo");

                var mini = (Rect)clientType.GetMethod("MiniRect",BindingFlags.Static|BindingFlags.NonPublic)
                    .Invoke(null,new object[]{area});
                Check(mini.width==mini.height && mini.width>0 && mini.height<=area.height/4 &&
                    area.Contains(mini.min) && area.Contains(mini.max),"Minimap out of bounds");
                var nw=field.MinimapPoint(mini,mini.min);
                var se=field.MinimapPoint(mini,mini.max);
                Check(nw.x==-80 && nw.z==80 && se.x==80 && se.z==-80,"Minimap corners changed orientation");
                var peek = mini.center+Vector2.right*12;
                var fixedPosition=camera.transform.position;
                var fixedSize=camera.orthographicSize;
                void StillFollowing() => Check(field.CameraLocked && !field.Overview &&
                    camera.transform.position==fixedPosition && Mathf.Approximately(camera.orthographicSize,fixedSize),
                    "Live player camera moved or zoomed");
                void CameraStep(Vector2 p,bool left=false,bool space=false,bool middle=false,bool down=false,bool pan=true)
                    => Call("UpdateCameraGesture",area,mini,p,left,down,middle,space,pan,.03f);
                var edge = new Vector2(area.xMax-1,area.center.y);
                CameraStep(edge);
                StillFollowing();
                Press(0,peek);
                Check(queue.Count==0 && !field.CameraLocked && camera.transform.position.x>0,"PRTS minimap peek failed");
                CameraStep(open,true);
                Check(!field.CameraLocked,"Leaving the minimap while held ended the peek");
                CameraStep(open);
                StillFollowing();
                Set("aiming","skill");
                Press(0,mini.center);
                Check(Next("skill").i==0,"Minimap skill confirmation lost");
                Set("controlScheme","lol"); Press(1,mini.center);
                walk=Next("moveTo");
                Check(Mathf.Abs(walk.x)<.002f && Mathf.Abs(walk.z)<.002f,"Right minimap click used camera ground");
                Press(0,peek);
                Check(!(bool)Call("ClaimDesktopPress",0,false,frame),"IMGUI duplicated minimap press");
                CameraStep(mini.center-Vector2.right*10,true);
                Check(!field.CameraLocked && camera.transform.position.x<0 && queue.Count==0,"Minimap drag failed");
                CameraStep(open);
                StillFollowing();
                Set("cameraPreference",1);
                Call("ConfigureBattleCamera");
                Press(0,peek);
                CameraStep(peek);
                var parked=camera.transform.position;
                Check(parked.x>0 && !field.CameraLocked,"Free minimap release recentered");
                CameraStep(open);
                CameraStep(edge,pan:false);
                Check(camera.transform.position==parked,"Idle view drifted or panned through UI");
                CameraStep(edge);
                Check(camera.transform.position.x>parked.x,"Edge did not pan");
                CameraStep(area.center,middle:true,down:true);
                CameraStep(area.center+Vector2.right*60,middle:true);
                Check(camera.transform.position.x<parked.x,"Middle drag did not pan");
                CameraStep(edge,space:true);
                StillFollowing();
                CameraStep(area.center);
                Check(!field.CameraLocked && camera.transform.position==fixedPosition && queue.Count==0,
                    "Space release moved the view or issued a command");
                Set("cameraPreference",0);
                Call("ConfigureBattleCamera");
                Press(0,peek);
                Call("OnApplicationFocus",false);
                Set("cancelMovement",false);
                StillFollowing();
                Press(1,mini.center);
                Next("moveTo");
                Drag(cursor);
                Check(queue.Count==0,"Right minimap click became a world drag");
                StillFollowing();
                Call("BattleHotkey","summon",0);
                Check(queue.Count==0,"Flash fired on key down");
                Call("BattleHotkey","summon",1);
                Check(Next("summon").i==1 && Get("aiming")==null,"Heal failed to replace targeted cast");

                // The previous header is now playable. Projection still uses the whole viewport.
                var upper = new Vector2(area.center.x, 40);
                Check(field.IssuePoint(area, upper, "A", false, (p,u)=>ground=p, true, true), "Top ray missed");
                Press(1,upper);
                walk=Next("moveTo");
                Check(Mathf.Abs(walk.x-ground.x)<.002f && Mathf.Abs(walk.z-ground.z)<.002f,
                    "Top of the world used a shortened viewport");
                Call("BattleHotkey","summon",0);
                Press(0,upper);
                var flash=Next("summon");
                Check(Mathf.Abs(flash.x-ground.x)<.002f && Mathf.Abs(flash.z-ground.z)<.002f,
                    "Top confirmed cast did not match movement");

                var dock = new Vector2(area.center.x,area.yMax-40);
                Press(0,dock);
                Press(1,dock);
                Call("BattleHotkey","summon",0);
                Press(0,dock);
                Check(queue.Count==0 && (string)Get("aiming")=="summon","A HUD click cast Flash");
                Call("BattleHotkey","summon",1);
                Check(Next("summon").i==1,"Heal vanished over the battle bar");
                Set("controlScheme","ark");
                Call("BattleHotkey","skill",0);
                Press(0,dock);
                Check((string)Get("aiming")=="skill" && queue.Count==0,"A HUD click confirmed a manual cast");
                Call("PollDesktopButtons",false,true,area,dock,++frame);
                Check(Get("aiming")==null && queue.Count==0,"Right-click cancel failed over the battle bar");

                Set("controlScheme","lol");
                var menuRow = new Vector2(area.center.x,area.yMax-80);
                var trainingRow = new Vector2(area.center.x,area.yMax-115);
                void WalkAt(Vector2 point)
                {
                    Press(1,point);
                    Next("moveTo");
                }
                void BlockAt(Vector2 point)
                {
                    Press(0,point);
                    Press(1,point);
                    Call("BattleHotkey","skill",0);
                    // Even a pending skill must not pass through the modal
                    // settings panel or its dimmed background.
                    Set("dockMenu",true);
                    Press(0,point);
                    Check((string)Get("aiming")=="skill","Panel confirmed aim");
                    Call("DismissDesktopAim",frame);
                    Check(queue.Count==0,"Expanded controls let world commands through at "+point);
                }
                Check(!(bool)Get("dockMenu"),"Battle bar should start collapsed");
                WalkAt(menuRow);
                WalkAt(trainingRow);
                WalkAt(new Vector2(area.xMin+45,dock.y));
                WalkAt(new Vector2(area.xMax-45,dock.y));
                Set("dockMenu",true);
                BlockAt(menuRow);
                BlockAt(trainingRow);
                BlockAt(area.center);
                BlockAt(new Vector2(55,55));
                Call("ReadPanelKeys",true,false,false);
                Check(!(bool)Get("dockMenu"),"Escape did not collapse the battle menu");
                WalkAt(trainingRow);
                Press(1,area.center);
                Check(Next("attack").target==enemy.id,"Collapsed menu blocked the tower at screen center");

                options.training=true;
                WalkAt(menuRow);
                WalkAt(trainingRow);
                Set("dockMenu",true);
                BlockAt(menuRow);
                BlockAt(trainingRow);
                BlockAt(new Vector2(area.xMin+45,trainingRow.y));
                BlockAt(new Vector2(area.xMax-45,trainingRow.y));
                Call("ReadPanelKeys",true,false,false);
                Check(!(bool)Get("dockMenu"),"Escape did not collapse the training controls");
                WalkAt(trainingRow);
                WalkAt(new Vector2(area.xMin+45,trainingRow.y));
                WalkAt(new Vector2(area.xMax-45,trainingRow.y));
                options.training=false;
                foreach (var panel in new[]{"store","tactics","score"})
                {Set(panel,true); Press(1,cursor); Set(panel,false);}
                view.winner="A"; Press(1,cursor);
                Check(queue.Count == 0, "Minimap left, toolbar, modal panel or results sent a move");
                Set("battlefield", null);
                Set("room", null);
            }
        }
        finally
        {
            Set("battlefield",null); Set("room",null);
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }
        Debug.Log("DESKTOP_BATTLE_POINTER_PASS");
    }
}
