using System;
using System.Collections.Generic;
using System.Reflection;
using AshLan;
using UnityEngine;

public static class BattleCommandSmoke
{
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Check(bool ok,string stage)
    {
        if(!ok)throw new InvalidOperationException("Battle commands: "+stage);
    }

    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Isolated test required");
        var root=new GameObject("Commands");
        root.SetActive(false);
        var camera=new GameObject("Command camera").AddComponent<Camera>();
        camera.aspect=2;
        var client=root.AddComponent<LanClient>();
        var type=typeof(LanClient);
        void Set(string name,object value)=>type.GetField(name,Private).SetValue(client,value);
        object Get(string name)=>type.GetField(name,Private).GetValue(client);
        object Call(string name,params object[] args)=>type.GetMethod(name,Private).Invoke(client,args);
        var area=new Rect(0,100,1000,500);
        var queue=(Queue<string>)Get("pendingOrders");
        BattleOrder Next(string typeName)
        {
            Check(queue.Count==1,"One "+typeName+" command");
            var order=JsonUtility.FromJson<BattleOrder>(queue.Dequeue());
            Check(order.type==typeName,"Expected "+typeName);
            return order;
        }
        using var match=new EmbeddedMatch();
        try
        {
            using var field=new Battlefield(camera,new MapData{half=100},Texture2D.whiteTexture);
            Unit Actor(string id,string team,float x,float z)=>new Unit{
                id=id,team=team,kind="hero",hero="chen",alive=true,x=x,z=z,hp=500,maxHp=500,face=1,
                skillLv=new[]{0,1,1},skillCd=new[]{0f,2f,0f}};
            var player=Actor("local","A",0,0);
            var enemy=Actor("priority","E",8,0);
            var minion=Actor("near","E",2,0);
            minion.kind="minion";minion.role="melee";minion.hero=null;
            var view=new Snapshot{time=1,units=new[]{player,minion,enemy}};
            Set("localMatch",match);Set("localView",view);Set("battlefield",field);
            Set("room",new Room());Set("connected",true);Set("sending",true);Set("id","local");
            // Freeze HTTP delivery and verify only the unsent motion tail
            // changes. A cast must stay between its two intended destinations.
            for(int i=1;i<=60;i++)Call("Order",new BattleOrder{type="moveTo",x=i});
            Call("Order",new BattleOrder{type="skill",i=2});
            for(int i=1;i<=60;i++)Call("Order",new BattleOrder{type="moveTo",x=-i});
            Call("Order",new BattleOrder{type="move",x=1});
            Call("Order",new BattleOrder{type="move"});
            Check(queue.Count==4,"Queued outdated cursor positions");
            Check(JsonUtility.FromJson<BattleOrder>(queue.Dequeue()).x==60,"Motion before cast");
            Check(JsonUtility.FromJson<BattleOrder>(queue.Dequeue()).type=="skill","Lost cast");
            Check(JsonUtility.FromJson<BattleOrder>(queue.Dequeue()).x==-60,"Motion after cast");
            Check(Next("move").x==0,"Lost final stop");

            // A held input can fill all normal requests on a slow connection.
            // A release is still sent with a sequence, even with Q behind it.
            Set("orderedMoves",true);Set("activeMotions",3);
            Call("Order",new BattleOrder{type="move",x=1,z=-.5f});
            Check(!(bool)Call("CanOverlapMotion"),"Movement window exceeded");
            var compact=Newtonsoft.Json.Linq.JObject.Parse(queue.Peek());
            Check(compact.Count==3 && (float)compact["z"]==-.5f,"Directional payload");
            Call("Order",new BattleOrder{type="move"});
            Call("Order",new BattleOrder{type="skill",i=1});
            Check(queue.Count==2 && (bool)Call("CanOverlapMotion"),"Release blocked by a later skill");
            Set("activeMotions",4);
            Check(!(bool)Call("CanOverlapMotion"),"Unbounded stop requests");
            Set("activeMotions",1);Set("orderedMoves",false);
            Check(!(bool)Call("CanOverlapMotion"),"Legacy host must receive FIFO");
            Set("orderedMoves",true);
            Check(JsonUtility.FromJson<BattleOrder>(queue.Dequeue()).type=="move","Lost release");
            Call("Order",new BattleOrder{type="move"});
            Check(!(bool)Call("CanOverlapMotion"),"Release overtook a skill");
            Check(JsonUtility.FromJson<BattleOrder>(queue.Dequeue()).i==1,"Lost queued skill");
            Check((bool)Call("CanOverlapMotion") && Next("move").x==0,"Second release");
            Set("activeMotions",0);Set("orderedMoves",false);

            field.Sync(view,"A","local");
            field.Viewport(new Rect(0,0,1,1));
            Vector2 Screen(Vector3 p)
            {
                var v=camera.WorldToViewportPoint(p);
                return new Vector2(area.x+area.width*v.x,area.y+area.height*(1-v.y));
            }
            var hover=Screen(new Vector3(8,0,0)+camera.transform.up*2.5f);
            Call("AttackAtCursor",area,hover);
            Check(Next("attack").target==enemy.id,"Hover should outrank nearby troop");
            Call("AttackAtCursor",area,new Vector2(16,131));
            Check(queue.Count==1 && Newtonsoft.Json.Linq.JObject.Parse(queue.Peek())["target"]==null,
                "An empty explicit target blocks web auto selection");
            Check(Next("attack").autoAttack199,"Minimap must not select a world target");
            Set("controlScheme","lol");
            player.range=7;
            var mode=typeof(Battlefield).GetProperty("HeroesOnly",Private);
            mode.SetValue(field,true);
            var mobPoint=Screen(new Vector3(2,0,0));
            Call("AttackNearestInRange",area,mobPoint);
            Check(Next("attack").target==enemy.id,"Hero-only A must skip the closer minion");
            player.range=4;
            Call("AttackNearestInRange",area,mobPoint);
            Call("AttackAtCursor",area,new Vector2(16,131));
            Check(queue.Count==0,"Hero-only A or V fell back to a non-hero");
            player.basicAttackCd199=.08f;
            Call("AttackNearestInRange",area,mobPoint);
            mode.SetValue(field,false);
            player.basicAttackCd199=0;
            Check((bool)Call("ReadCursorAttack"),"Missing buffered hero-only A");
            Call("AttackNearestInRange",area,mobPoint);
            Check(queue.Count==0,"Releasing the modifier changed the queued A");
            Call("AttackNearestInRange",area,mobPoint);
            Check(Next("attack").target==minion.id,"Normal A did not return on release");
            player.range=7;
            var emptyGround=hover+Vector2.right*76;
            Call("AttackNearestInRange",area,emptyGround);
            Check(Next("attack").target==enemy.id && (string)Get("selected")==enemy.id,
                "A should select the closest body to the cursor, including the reach boundary");
            Call("BeginMoveDrag",new Point{x=20,z=0});
            player.basicAttackCd199=.05f;
            Call("AttackNearestInRange",area,Screen(new Vector3(2,0,0)));
            Check(queue.Count==0 && Get("pointerDrag").ToString()=="Move" && (string)Get("selected")==enemy.id,
                "A during cooldown must preserve movement and selection");
            Check((bool)Call("ReadCursorAttack"),"Early A was dropped after release");
            Call("AttackNearestInRange",area,hover);
            Check(queue.Count==0 && (bool)Call("ReadCursorAttack"),"Cooldown retry lost or sent the order early");
            player.basicAttackCd199=0;
            player.attack188=new AttackMotion188{phase="windup"};
            Call("AttackNearestInRange",area,hover);
            Check(queue.Count==0 && Get("pointerDrag").ToString()=="Move","A interrupted windup");
            player.attack188=null;
            Check((bool)Call("ReadCursorAttack"),"Windup dropped the buffered A");
            Call("AttackNearestInRange",area,hover);
            Check(Next("attack").target==enemy.id && Get("pointerDrag").ToString()=="None" &&
                !(bool)Call("ReadCursorAttack"),"Ready A must stop dragging and use current cursor exactly once");
            player.basicAttackCd199=.25f;
            Call("AttackNearestInRange",area,hover);
            Call("ApplyBattlePress",1,new Point{x=5,z=0},null);
            Check(Next("moveTo").x==5 && (bool)Call("ReadCursorAttack"),"Steering discarded a buffered A");
            player.basicAttackCd199=.05f;
            Call("AttackNearestInRange",area,hover);
            player.range=.5f;
            player.basicAttackCd199=0;
            Check((bool)Call("ReadCursorAttack"),"Missing buffered press");
            Call("AttackNearestInRange",area,hover);
            Check(queue.Count==0 && Get("pointerDrag").ToString()=="Move" && !(bool)Call("ReadCursorAttack"),
                "Empty range must consume A without stopping or chasing");
            player.range=6.9f;
            Call("AttackNearestInRange",area,hover);
            var cursorOrder=Next("attack");
            Check(cursorOrder.target==minion.id && cursorOrder.action=="cursorAttack","A chased the out-of-range hovered hero");
            minion.team="A";
            Call("AttackNearestInRange",area,hover);
            minion.team="E";minion.alive=false;
            Call("AttackNearestInRange",area,hover);
            minion.alive=true;
            Call("AttackNearestInRange",area,new Vector2(16,131));
            player.alive=false;
            Call("AttackNearestInRange",area,hover);
            player.alive=true;
            Check(queue.Count==0,"A must ignore allies, deaths and minimap without a fallback order");
            // Held repeats must observe a fresh snapshot and never leave a queued tap on release.
            bool Key(bool down,bool held,float now,bool blocked=false) =>
                (bool)Call("PollCursorAttack",down,held,blocked,false,now);
            Check(Key(true,true,1),"A down not handled");
            player.range=8;
            Call("AttackNearestInRange",area,hover);
            Check(Next("attack").target==enemy.id,"First held swing");
            Check(Key(false,true,1.03f),"Missed held input");
            Call("AttackNearestInRange",area,hover);
            Check(queue.Count==0,"Repeated A duplicated an unconfirmed swing");
            player.basicAttackCd199=.5f;
            Check(Key(false,true,1.25f),"Held A lost during cooldown");
            Call("AttackNearestInRange",area,hover);
            Check(queue.Count==0 && !(bool)Get("pendingCursorAttack"),"Repeat leaked into one-shot buffer");
            player.basicAttackCd199=0;
            Check(Key(false,true,1.75f),"Held A did not rearm");
            Call("AttackNearestInRange",area,Screen(new Vector3(2,0,0)));
            Check(Next("attack").target==minion.id,"Held A failed to follow cursor");
            Check(!Key(false,false,1.8f) && !Key(false,false,1.9f),"Release fired a stray swing");
            Check(Key(true,true,2) && !Key(false,true,2.1f,true) && !Key(false,true,2.2f),
                "Held attack resumed after blocked input");
            var self=GameObject.Find("local").transform;
            self.position+=new Vector3(-.34f,0,.15f);
            var tip=Screen(self.position+new Vector3(.3f,0,1.15f));
            Call("SkillKeyDown",0,false);
            Check(queue.Count==0 && (string)Get("aiming")=="skill","Cone fired on key down");
            Call("DispatchBattlePress",0,area,tip,Time.frameCount+4);
            var cone=Next("skill");
            Check(string.IsNullOrEmpty(cone.target) && Mathf.Abs(cone.x-.3f)<.003f &&
                  Mathf.Abs(cone.z-1.15f)<.003f,"Close aim snapped to body or ignored interpolation");
            Set("controlScheme","ark");
            foreach(var scheme in new[]{"lol","ark"})
            {
                Set("controlScheme",scheme);
                Call("SkillKeyDown",1,false);
                Check(Get("aiming")==null && queue.Count==0,"Blocked skill armed during CD");
                player.sumCd=new[]{.03f,3f};
                Call("BattleHotkey","summon",0);
                Call("BattleHotkey","summon",1);
                Check(Get("aiming")==null && queue.Count==0,"Blocked summon armed or fired");
                player.sumCd=null;
            }
            player.skillCd[1]=0;
            Call("BattleHotkey","skill",1);
            player.skillCd[1]=1;
            Call("LocalPoint",new Point{x=4,z=1},null);
            Check(Get("aiming")==null && queue.Count==0,"CD frame during aim fired an order");
            player.skillCd[1]=0;
            Call("BattleHotkey","skill",1);
            Call("DispatchBattlePress",0,area,tip,Time.frameCount+5);
            var line=Next("skill");
            Check(string.IsNullOrEmpty(line.target) && Mathf.Abs(line.x-cone.x)<.002f &&
                  Mathf.Abs(line.z-cone.z)<.002f,"Two schemes disagree on direction");
            player.hero="haruka";
            Call("SkillKeyDown",0,false);
            Check(queue.Count==0,"Targeted skill fired on key down");
            Call("DispatchBattlePress",0,area,hover,Time.frameCount+6);
            Check(Next("skill").target==enemy.id,"Targeted skill lost explicit target ID");
            foreach(var scheme in new[]{"ark","lol"})
            {
                Set("controlScheme",scheme);
                foreach(var entry in match.Catalog.heroes)
                {
                    player.hero=entry.id;
                    if(entry.id=="talulah")
                    {
                        Call("SkillKeyDown",0,false);
                        Check(queue.Count==0 && Get("aiming")==null,scheme+" unlearned Talulah Q");
                        player.skillLv[0]=1;
                    }
                    for(int i=0;i<3;i++)
                    {
                        var shape=entry.aim[i].shape;
                        bool selfCast=(shape=="self" || shape=="selfCircle" || shape=="buff") &&
                            !(entry.id=="exusiai" && i==0);
                        // The first shield press is instant. Its four-second
                        // counter uses the cone defined in the catalog.
                        if(entry.id=="talulah" && i==1)selfCast=true;
                        Call("SkillKeyDown",i,false);
                        string label=scheme+" "+entry.id+"/"+i;
                        if(selfCast)
                        {
                            Check(Get("aiming")==null && Next("skill").i==i,label+" self cast");
                            continue;
                        }
                        Check(queue.Count==0 && (string)Get("aiming")=="skill",label+" fired before click");
                        Call("DispatchBattlePress",0,area,hover,Time.frameCount+7);
                        Check(Next("skill").i==i && Get("aiming")==null,label+" confirmation");
                    }
                    if(entry.id=="talulah")player.skillLv[0]=0;
                }
            }
            player.hero="chen";
            Call("SkillKeyDown",2,true);
            Check(Next("learn").i==2 && Get("aiming")==null,"Ctrl hotkey must only learn");
            Call("BattleHotkey","skill",0);
            Call("ReadPanelKeys",false,true,false);
            Check(Get("aiming")==null,"Panel retained a pending cast");
            Call("ShowOrderResult",false,"skill",0);
            var first=(string)Get("orderReason");
            Call("ShowOrderResult",true,"move",0);
            Check(!string.IsNullOrEmpty((string)Get("notice")) && (string)Get("orderReason")==first,
                "Repeating movement erased failure");
            player.skillCd[1]=2;
            Call("ShowOrderResult",false,"skill",1);
            Check(first!=(string)Get("orderReason"),"Cooldown and unlearned use the same reason");
            Call("ShowOrderResult",true,"skill",2);
            Check(string.IsNullOrEmpty((string)Get("notice")),"Successful action left an error");
            player.hero="texas2";
            player.texas193=new TexasMotion{eRecastAvailable=true,eRecastUntil=view.time+1};
            Call("SkillKeyDown",1,false);
            Check((string)Get("aiming")=="skill","CD blocked Texas second dash");
            view.time+=2;
            Check((bool)Call("DropCoolingAim"),"expired Texas recast retained");
            player.hero="saria";
            player.skillCd[0]=3;
            player.saria1511=new SariaCharges{charges=1};
            Call("SkillKeyDown",0,false);
            Check(Next("skill").i==0,"unused charge blocked");
            player.saria1511.charges=0;
            Call("SkillKeyDown",0,false);
            Check(Get("aiming")==null && queue.Count==0,"empty charges fired");
            Debug.Log("CAST_COOLDOWN_PASS keys, both schemes, confirmation, summoners, recast, charge");
            field.VerifySkillIndicators(match.Catalog);
            Debug.Log("BATTLE_COMMAND_PASS hover, both schemes, instant, confirmed, target, learn, panel, errors");
        }
        finally
        {
            Set("room",null);Set("battlefield",null);Set("localMatch",null);
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }
    }
}
