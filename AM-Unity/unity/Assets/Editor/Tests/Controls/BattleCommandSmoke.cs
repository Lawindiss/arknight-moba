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
            player.basicAttackCd199=.1f;
            Call("AttackNearestInRange",area,hover);
            Call("ApplyBattlePress",1,new Point{x=8,z=0},null);
            Next("moveTo");
            Call("CancelPointerDrag");
            Check((bool)Call("ReadCursorAttack"),"Missing buffered A after right click");
            Call("AttackNearestInRange",area,hover);
            player.basicAttackCd199=0;
            Check((bool)Call("ReadCursorAttack"),"Missing buffered A after cooldown");
            Call("AttackNearestInRange",area,hover);
            Check(Next("attack").resumeMove,"Delayed A discarded the newer ground click");
            Call("AttackNearestInRange",area,hover);
            Check(!Next("attack").resumeMove,"Buffered movement leaked into a later attack");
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
            // A retreating cursor should not switch to a minion behind us,
            // but aiming directly at its body is an intentional switch.
            view.time=3;
            Check(Key(true,true,3),"New A press");
            Call("AttackNearestInRange",area,hover);
            Check(Next("attack").target==enemy.id,"First kiting target");
            Call("ApplyBattlePress",1,new Point{x=-6,z=0},null);
            Next("moveTo");
            view.time=4;
            Check(Key(false,true,4),"Held A during retreat");
            Call("AttackNearestInRange",area,area.center+Vector2.left*125);
            Check(Next("attack").target==enemy.id,"Steering at empty ground lost the last target");
            view.time=5;
            Check(Key(false,true,5),"A after turn");
            Call("AttackNearestInRange",area,mobPoint);
            Check(Next("attack").target==minion.id,"Explicit hover failed to change the steering target");
            Check(!Key(false,false,5.1f),"Release while steering fired an extra attack");
            player.basicAttackCd199=.18f;
            Check(Key(true,true,6),"Begin buffered tap");
            Call("AttackNearestInRange",area,hover);
            Check(Key(false,false,6.14f),"Short press dropped before first attack");
            Set("cursorBufferExpires",-1f);
            player.basicAttackCd199=0;
            Call("AttackNearestInRange",area,hover);
            Check(queue.Count==0 && !(bool)Get("pendingCursorAttack"),"Stale tap fired after a stalled snapshot");
            Call("ResetCursorAttack");
            // Independent training and duel scenes own a Battlefield without
            // a local VM snapshot. Use its clock for the same one-shot buffer.
            Set("localView",null);
            player.basicAttackCd199=.14f;
            Call("CursorTarget",area,hover,player.id);
            Check((bool)Get("pendingCursorAttack"),"Independent duel did not queue A");
            Call("SteerCursorAttack");
            view.time+=.15f;
            player.basicAttackCd199=0;
            Check((Unit)Call("CursorTarget",area,mobPoint,player.id)==enemy && (bool)Get("resumeBufferedMove"),
                "Independent duel lost A during steering");
            Call("ResetCursorAttack");
            Set("localView",view);
            var self=GameObject.Find("local").transform;
            self.position+=new Vector3(-.34f,0,.15f);
            var tip=Screen(self.position+new Vector3(.3f,0,1.15f));
            Call("SkillKeyDown",0,false);
            Check(Get("aiming")==null && queue.Count==0 && ((string)Get("cooldownTip")).Contains("尚未学习"),
                "Unlearned skill must not start targeting");
            player.skillLv[0]=1;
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
            // The support selector uses the same visible actors as the overlay.
            // A new snapshot row alone is not yet a rendered ally.
            var ally=Actor("ally","A",enemy.x,enemy.z);
            ally.hp=ally.maxHp*.5f;
            view.units=new[]{player,minion,enemy,ally};
            field.Sync(view,"A","local");
            foreach(var scheme in new[]{"ark","lol"})
            {
                Set("controlScheme",scheme);
                foreach(var entry in match.Catalog.heroes)
                {
                    player.hero=entry.id;
                    for(int i=0;i<3;i++)
                    {
                        var shape=entry.aim[i].shape;
                        bool selfCast=(shape=="self" || shape=="selfCircle" || shape=="buff") &&
                            !(entry.id=="exusiai" && i==0);
                        // Initial actions change with stance or recast phase.
                        if(entry.id=="talulah" && i==1 || (entry.id=="ray" || entry.id=="magallan") && i==2 ||
                           entry.id=="crownslayer" && i==0) selfCast=true;
                        string label=scheme+" "+entry.id+"/"+i;
                        if(entry.id=="nearl2" && i==2)
                        {
                            view.roster=new[]{player,ally,enemy};
                            Call("SkillKeyDown",i,false);
                            Check(queue.Count==0 && (bool)Get("score") && (bool)Get("choosingNearlTarget"),
                                label+" should select a hero on the scoreboard");
                            Set("choosingNearlTarget",false);Set("score",false);view.roster=null;
                            continue;
                        }
                        Call("SkillKeyDown",i,false);
                        // With the pet following, a desktop tap casts at the owner.
                        if(entry.id=="kaltsit" && i<2)
                        {
                            var tap=Next("skill");
                            Check(Get("aiming")==null && tap.i==i && tap.p?.kaltsitMode=="tap" &&
                                !tap.p.kaltsitAim201,label+" pet tap");
                            // A confirmed point is always a deployment, even close to the doctor.
                            Check((bool)Call("Aim","skill",i),label+" pet aim");
                            Call("LocalPoint",new Point{x=player.x+.3f,z=player.z+.4f},null);
                            var deploy=Next("skill");
                            Check(deploy.i==i && deploy.p?.kaltsitMode=="deploy" && deploy.p.kaltsitAim201,
                                label+" directional deployment");
                            player.kaltsit201=new KaltsitState{petMode="deployed"};
                            Call("SkillKeyDown",i,false);
                            Check(queue.Count==0 && (int)Get("pendingPetSkill")==i,label+" first press");
                            Call("UpdatePetTap",true);
                            Check(queue.Count==0 && (int)Get("pendingPetSkill")==-1,label+" cancel tap");
                            Call("SkillKeyDown",i,false);
                            Call("SkillKeyDown",i,false);
                            var recall=Next("skill");
                            Check(recall.i==i && recall.p?.kaltsitMode=="recall" && !recall.p.kaltsitAim201 &&
                                (int)Get("pendingPetSkill")==-1,label+" double tap");
                            player.kaltsit201=null;
                            continue;
                        }
                        if(entry.id=="saria" && i==2)
                        {
                            Check(Next("skill").action=="punchDown" && (string)Get("aiming")=="skill",label+" charging");
                            Call("EndFist",true,new Point{x=player.x,z=player.z+10});
                            var strike=Next("skill");
                            Check(strike.action=="punchRelease" && strike.p.z>player.z && Get("aiming")==null,
                                label+" one release order in the chosen direction");
                            continue;
                        }
                        if(selfCast)
                        {
                            Check(Get("aiming")==null && Next("skill").i==i,label+" self cast");
                            continue;
                        }
                        Check(queue.Count==0 && (string)Get("aiming")=="skill",label+" fired before click");
                        Call("DispatchBattlePress",0,area,hover,Time.frameCount+7);
                        Check(queue.Count==1,label+" expected one confirmed order "+Get("cooldownTip"));
                        var castOrder=Next("skill");
                        Check(castOrder.i==i && Get("aiming")==null,label+" confirmation");
                        if((entry.id=="lee" || entry.id=="skadi") && i==2 || entry.id=="swire2" && i==0)
                            Check(castOrder.target==ally.id,label+" must choose an injured ally");
                    }
                }
            }
            view.units=new[]{player,minion,enemy};
            player.hero="chen";
            field.Sync(view,"A","local");
            Call("SkillKeyDown",2,true);
            Check(Next("learn").i==2 && Get("aiming")==null,"Ctrl hotkey must only learn");
            Call("BattleHotkey","skill",0);
            Call("ReadPanelKeys",false,true,false);
            Check(Get("aiming")==null && (bool)Get("score"),"Panel retained a pending cast");
            Call("ReadPanelKeys",false,true,false);
            Check(!(bool)Get("score"),"Scoreboard did not close before testing world input");
            player.skillLv[0]=0;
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
            player.skillLv[0]=1;
            player.skillCd[0]=3;
            player.saria1511=new SariaCharges{charges=1};
            Call("SkillKeyDown",0,false);
            Check((string)Get("aiming")=="skill","injector should aim first");
            Call("LocalPoint",new Point{x=player.x+4,z=player.z+1},null);
            Check(Next("skill").i==0,"unused charge blocked");
            player.saria1511.charges=0;
            Call("SkillKeyDown",0,false);
            Check(Get("aiming")==null && queue.Count==0,"empty charges fired");
            player.skillCd[2]=0;player.mp=400;
            foreach(var button in new[]{KeyCode.R,KeyCode.E})
            {
                Call("PressCastKey",button,2,false,false);
                Check(Next("skill").action=="punchDown","R1 begins on button down in both schemes");
                player.saria1511.fist=new CalciumState{phase="brace",reach=12,remaining=.75f,dx=1};
                player.skillCd[2]=40;player.mp=0;
                Check(!(bool)Call("DropCoolingAim"),"spent mana or active cooldown cancelled R1");
                Call("EndFist",true,new Point{x=player.x-4,z=player.z});
                Check(Next("skill").action=="punchRelease" && queue.Count==0,"only release R1 once");
                player.saria1511.fist=new CalciumState{phase="ready",remaining=4};
                Call("PressCastKey",button,2,false,false);
                Check(Next("skill").action=="calcium" && queue.Count==0,"free R2 after landing");
                player.skillCd[2]=0;player.mp=400;player.saria1511.fist=null;
            }
            Debug.Log("CALCIUM_INPUT_PASS R1 commit, free R2, both layouts");
            Debug.Log("CAST_COOLDOWN_PASS keys, both schemes, confirmation, summoners, recast, charge");
            player.hero="chen";player.skillCd[0]=0;player.skillCd[1]=0;
            Set("releasePreference",1);
            Call("PressCastKey",KeyCode.Q,0,false,false);
            Check(Get("desktopSuggestion")==null && (KeyCode)Get("releaseKey")==KeyCode.Q &&
                queue.Count==0,"release waits with manual aim");
            Call("ReleaseAtCursor",area,tip);
            Check(Next("skill").i==0 && Get("aiming")==null,"one order on release");
            Call("ReleaseAtCursor",area,tip);
            Check(queue.Count==0,"release repeated");
            Call("PressCastKey",KeyCode.Q,0,false,false);
            Call("DismissDesktopAim",Time.frameCount);
            Call("ReleaseAtCursor",area,tip);
            Check(queue.Count==0,"cancelled release fired");
            Call("PressCastKey",KeyCode.Q,0,false,false);
            Call("ReadPanelKeys",false,true,false);
            Call("ReleaseAtCursor",area,tip);
            Check(queue.Count==0 && Get("aiming")==null,"release fired through panel");
            Call("ReadPanelKeys",false,true,false);
            Call("PressCastKey",KeyCode.Q,0,false,false);
            Call("ReleaseAtCursor",area,new Vector2(7,109));
            Check(queue.Count==0 && Get("aiming")==null,"release on minimap must cancel");
            Call("PressCastKey",KeyCode.Q,0,true,false);
            Check(Next("learn").i==0 && (KeyCode)Get("releaseKey")==KeyCode.None,"skill upgrade armed cast");
            player.hero="talulah";player.talulah202=new TalulahState{wRemaining=.5f};
            player.maxMp=100;player.mp=0;
            Call("PressCastKey",KeyCode.Space,1,false,false);
            Check((string)Get("aiming")=="skill","free recast blocked by mana");
            player.talulah202.wRemaining=0;
            Call("ReleaseAtCursor",area,tip);
            Check(queue.Count==0 && Get("aiming")==null,"expired counter reactivated");
            Call("PressCastKey",KeyCode.Space,1,false,false);
            Check(queue.Count==0 && ((string)Get("cooldownTip")).Contains("法力不足    0 / 60"),"mana reason");
            player.mp=100;
            Call("PressCastKey",KeyCode.Space,1,false,false);
            Check(Next("skill").i==1 && (KeyCode)Get("releaseKey")==KeyCode.None,"instant self cast armed");
            player.hero="magallan";
            player.trio209=new CompanionState{charges=2,mode="frost"};
            Check((bool)Call("Aim","skill",1),"drone aim");
            Call("LocalPoint",new Point{x=48,z=0},null);
            var clamped=Next("skill");
            Check(clamped.x<=12 && clamped.x>11.995f && clamped.p.x==clamped.x,"command did not match clamped preview");
            Check((bool)Call("Aim","skill",1),"arm second drone");
            player.trio209.mode="laser";
            Check((bool)Call("DropCoolingAim"),"held placement survived mode switch");
            player.hero="duke234";
            player.duke234=new DukeState{hpCosts=new[]{500,0,0},unlocked=true};
            Check(!(bool)Call("Aim","skill",0) && ((string)Get("cooldownTip")).Contains("剩余生命"),"lethal blood shortage");
            player.duke234.hpCosts[0]=499;
            Check((bool)Call("Aim","skill",0),"nonlethal blood shortage");
            player.duke234.controlled=true;
            Check((bool)Call("DropCoolingAim"),"field turned into self cleanse");
            player.duke234.controlled=false;
            Check((bool)Call("Aim","skill",2),"blood column");
            player.duke234.unlocked=false;
            Check((bool)Call("DropCoolingAim") && ((string)Get("cooldownTip")).Contains("血线"),"prey left while aiming");
            player.duke234=null;
            player.hero="cqbw";player.skillCd[0]=13;
            player.cqbw1514=new GrenadeState{qCharges=1,qReadyGap=.25f};
            Check(!(bool)Call("Aim","skill",0),"ignored firing gap");
            player.cqbw1514.qReadyGap=0;
            Check((bool)Call("Aim","skill",0),"recharge blocked remaining grenade");
            player.cqbw1514.qCharges=0;
            Check((bool)Call("DropCoolingAim"),"empty grenade still armed");
            void Early(int index)
            {
                Check((bool)Call("Aim","skill",index),"early aim "+player.hero);
                Call("LocalPoint",new Point{x=player.x+4,z=player.z+2},null);
                Check(queue.Count==0 && Get("waitingCast")!=null && Get("aiming")==null,"early wait "+player.hero);
            }
            var grenade=player.cqbw1514;
            grenade.qCharges=1;grenade.qReadyGap=.12f;
            Early(0);
            Call("SendReadyFollowUp");
            Check(queue.Count==0,"sent before ready");
            grenade.qReadyGap=0;view.time+=.15f;
            Call("SendReadyFollowUp");Call("SendReadyFollowUp");
            Check(Next("skill").i==0,"grenade release");
            grenade.qReadyGap=.05f;
            Early(0);
            Call("ReadPanelKeys",true,false,false);
            grenade.qReadyGap=0;view.time+=.05f;
            Call("SendReadyFollowUp");
            Check(queue.Count==0 && Get("waitingCast")==null,"cancelled grenade");
            player.hero="skadi";player.skillCd[0]=0;
            var wave=player.skadi210=new SkadiState{eStage=1,eWindowRemaining=1,eNextIn=.15f};
            Early(1);
            var queued=(BattleOrder)Get("waitingCast");
            float originX=queued.x;
            player.x+=1;wave.eNextIn=0;view.time+=.15f;
            Call("SendReadyFollowUp");
            var follow=Next("skill");
            Check(follow.i==1 && Mathf.Abs(follow.p.x-originX-1)<.001f,"lost slash direction while moving");
            player.x-=1;wave.eNextIn=.05f;
            Early(1);
            wave.eNextIn=0;wave.eStage=2;view.time+=.05f;
            Call("SendReadyFollowUp");
            Check(queue.Count==0 && Get("waitingCast")==null,"changed combo stage");
            wave.eNextIn=.1f;
            Early(1);
            wave.eNextIn=0;view.time+=.35f;
            Call("SendReadyFollowUp");
            Check(queue.Count==0 && Get("waitingCast")==null,"stale network frame");
            wave.eNextIn=.1f;
            Early(1);
            player.alive=false;wave.eNextIn=0;view.time+=.1f;
            Call("SendReadyFollowUp");
            Check(queue.Count==0 && Get("waitingCast")==null,"cast after death");
            player.alive=true;player.skadi210=null;player.hero="chen";player.skillCd[0]=0;
            Debug.Log("FOLLOW_UP_PASS grenade, cancel, direction, stage, stalled feed and death");
            foreach(string heroId in new[]{"surtr","mlynar"})
            {
                player.hero=heroId;
                player.skillCd[1]=heroId=="surtr"?17:0;
                player.mp=0;
                var s=player.skillStock=new SkillStock{eWindow=2.9f,eDelay=.2f};
                Check(!(bool)Call("Aim","skill",1),heroId+" ignored recovery");
                s.eDelay=.1f;
                Early(1);
                // LocalPoint has already compensated for the rendered caster
                // position. Preserve that accepted aim as the caster moves.
                var aimed=(BattleOrder)Get("waitingCast");
                float aimX=aimed.x,aimZ=aimed.z;
                player.z+=1;s.eDelay=0;view.time+=.1f;
                Call("SendReadyFollowUp");
                var repeat=Next("skill");
                Check(repeat.i==1 && Mathf.Abs(repeat.z-aimZ-1)<.001f && Mathf.Abs(repeat.x-aimX)<.001f &&
                    repeat.x==repeat.p.x && repeat.z==repeat.p.z,heroId+" buffered direction");
                player.z-=1;
                Check((bool)Call("Aim","skill",1),heroId+" blocked free recast");
                s.eWindow=0;
                Check((bool)Call("DropCoolingAim"),heroId+" stale follow-up");
                s.eWindow=2;s.eDelay=.1f;
                Early(1);
                s.eWindow=0;view.time+=.1f;
                Call("SendReadyFollowUp");
                Check(queue.Count==0 && Get("waitingCast")==null,heroId+" sent expired follow-up");
            }
            player.skillCd[1]=0;
            player.hero="dionysus";
            player.skillStock=new SkillStock{nextRound=2};
            player.mp=44;
            Check(!(bool)Call("Aim","skill",0) && ((string)Get("cooldownTip")).Contains("44 / 45"),"Dionysus charged round");
            player.mp=45;
            Check((bool)Call("Aim","skill",0),"Dionysus threshold");
            player.skillStock.nextRound=3;
            Check((bool)Call("DropCoolingAim"),"Dionysus stage changed");
            player.hero="qiubai";player.skillStock=null;
            player.mp=44;
            Check(!(bool)Call("Aim","skill",0),"Qiu Bai hit refund used before casting");
            player.mp=45;
            Check((bool)Call("Aim","skill",0),"Qiu Bai exact cost");
            player.statusBuffs=new[]{new StatusBuff{key="item_actualize",t=3}};
            Check((bool)Call("DropCoolingAim") && ((string)Get("cooldownTip")).Contains("45 / 90"),"Actualize changed while aiming");
            player.statusBuffs=null;
            player.hero="crownslayer";player.op250=new OperatorState250{extraLv=1};
            player.mp=19;
            Check(!(bool)Call("Aim","skill",3),"Crownslayer extra rank one price");
            player.mp=20;
            Check((bool)Call("Aim","skill",3),"Crownslayer first rank");
            player.op250.extraLv=5;
            Check((bool)Call("DropCoolingAim") && ((string)Get("cooldownTip")).Contains("20 / 40"),"Crownslayer final rank");
            player.op250=null;
            player.hero="chen";player.mp=100;
            player.chen152=new SkillMotionState{stacks=14,max=15};
            Check(!(bool)Call("Aim","skill",2) && ((string)Get("cooldownTip")).Contains("14 / 15"),"Chen missing stack");
            player.chen152.stacks=15;
            Check((bool)Call("Aim","skill",2),"Chen full stacks");
            Set("aiming",null);player.chen152=null;
            player.hero="logos";player.skillCd[1]=12;player.mp=0;
            player.logos195=new Logos{Eactive=true,Eremaining=4};
            Check(!(bool)Call("Aim","skill",2) && ((string)Get("cooldownTip")).Contains("提喻"),"Logos mutually exclusive");
            Call("BattleHotkey","skill",1);
            Check(Next("skill").i==1 && Get("aiming")==null,"Logos E cancellation");
            player.logos195=null;player.skillCd[1]=0;
            Debug.Log("SKILL_RESOURCE_PASS exact costs, ranked price, late actions, buffs, stacks and toggle");
            player.hero="jian";player.mp=0;player.skillCd[2]=139;
            player.skillStock=new SkillStock{r=3,rEnd=view.time+6,lockEnd=view.time+.5f};
            Check(!(bool)Call("Aim","skill",2),"Jian blink ignored recovery");
            view.time+=.5f;
            Check((bool)Call("Aim","skill",2),"Jian extra blink blocked by regular cooldown or mana");
            player.skillStock.r=0;
            Check((bool)Call("DropCoolingAim"),"expired Jian blink");
            player.skillCd[2]=0;player.hero="wisdel";player.mp=100;player.range=15.5f;
            player.skillStock=new SkillStock{q=1,qMax=2,eActive=true};
            Check(!(bool)Call("Aim","skill",2) && ((string)Get("cooldownTip")).Contains("弹药"),"missing reserves");
            Check((bool)Call("Aim","skill",0),"shadow deployment");
            Call("LocalPoint",new Point{x=50,z=0},null);
            var shadow=Next("skill");
            Check(shadow.p.x<=15.5f && shadow.p.x>15.49f,"shadow range");
            player.mp=0;player.skillCd[1]=19;
            Call("BattleHotkey","skill",1);
            Check(Next("skill").i==1,"cancel stance while cooling");
            player.hero="viviana";player.skillCd[1]=0;player.skillStock=null;
            player.viviana196=new Viviana{rCharge=new Charge{serial=5,elapsed=1.3f,min=1,max=3,hold=true}};
            Call("BattleHotkey","skill",2);
            Check(Next("skill").p.release,"charge confirmation missing");
            player.viviana196=null;player.hero="chen";player.mp=100;
            Debug.Log("SKILL_STOCK_PASS recast, delay, ammo, range, cancel, release");
            Set("releasePreference",0);
            Debug.Log("RELEASE_CAST_PASS hold, cursor, once, Esc, map, rank, mana, recast expiry and placement");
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
