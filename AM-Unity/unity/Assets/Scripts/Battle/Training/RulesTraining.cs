using System;
using AshRules;
using Newtonsoft.Json;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        const string PreviewMap = "prts-duel149h";
        const string PreviewSeat = "local";
        TrainingMatch rulesTraining;
        FixedStepClock rulesClock;
        long previousClockTime, lastRulesEvent;
        TrainingSnapshot trainingState;
        float trainingBaseRange;
        string lastHit;
        enum PreviewAim { None, Skill, Dummy }
        PreviewAim previewMode;
        bool previewAim => previewMode != PreviewAim.None;

        void OpenRulesTraining()
        {
            try
            {
                var catalog = frontRules ?? RuleCatalog.Parse(Resources.Load<TextAsset>("Match/Config").text);
                var map = JsonUtility.FromJson<MapData>(catalog.GetMap(PreviewMap)["map"].ToString(Formatting.None));
                rulesTraining = new TrainingMatch(catalog, PreviewMap, PreviewSeat, 123);
                trainingBaseRange = (float)catalog.GetHero("chen")["range"];
                arena.Configure(map);
                battlefield = new Battlefield(arenaCamera, map, arena.Texture) { SmoothMovement = true, ReduceFlashes = LessFlash, MinimapMedia = media };
                rulesClock = new FixedStepClock();
                previousClockTime = ClockTime();
                trainingState = null;
                movement = default;
                if (TouchInterface) mobileTouches.Reset(Input.touchCount > 0);
                previewMode = PreviewAim.None;
                lastRulesEvent = 0;
                lastHit = notice = "";
                SyncRulesTraining();
                ConfigureBattleCamera();
            }
            catch (Exception e)
            {
                CloseLocal();
                notice = e.Message;
                Debug.LogException(e);
            }
        }

        static long ClockTime() =>
            (long)(Time.unscaledTimeAsDouble * TimeSpan.TicksPerSecond);

#if UNITY_EDITOR || UNITY_STANDALONE_WIN
        void VerifyRulesTraining()
        {
            for (int run = 0; run < 2; run++)
            {
                OpenRulesTraining();
                if (rulesTraining == null || localMatch != null)
                    throw new InvalidOperationException("C# training startup failed: " + notice);
                PreviewOrder("learnQ");
                PreviewOrder("dummyAdd");
                PreviewOrder("attack");
                for (int i = 0; i < 12; i++) rulesTraining.Step();
                SyncRulesTraining();
                PreviewOrder("skillQ");
                for (int i = 0; i < 3; i++) rulesTraining.Step();
                SyncRulesTraining();
                if (trainingState.Tick != 15 || trainingState.DamageDealt != 235)
                    throw new InvalidOperationException($"tick {trainingState.Tick}, damage {trainingState.DamageDealt}");
                Debug.Log($"C# training run {run + 1}: tick {trainingState.Tick}, damage {trainingState.DamageDealt}, {lastHit}");
                CloseLocal();
            }
        }
#endif

        static Rect TrainingPointerArea(out Vector2 cursor)
        {
            var screen = DesktopBattleArea(out cursor);
            cursor -= new Vector2(14, 12);
            return new Rect(0, 62, screen.width - 28, screen.height - 86);
        }

        void UpdateRulesTraining()
        {
            if (duelSetup || rulesDuel != null) { UpdateRulesDuel(); return; }
            if (BlockBattleInput) return;
            ReadBattleCamera(cancelMovement || Input.GetKeyDown(KeyCode.Escape),true);
            if (pointerDrag != PointerDrag.None)
            {
                if (cancelMovement || !Application.isFocused || Input.GetKeyDown(KeyCode.Escape)) CancelPointerDrag();
                else
                {
                    var field = TrainingPointerArea(out var cursor);
                    ContinuePointerDrag(field,cursor,Input.GetMouseButton(0),Input.GetMouseButton(1),Time.unscaledTime,true);
                }
            }
            if (TouchInterface) ReadTrainingTouches(false);
            ReadTrainingMotion(KeyboardDirection());
            long now = ClockTime();
            int steps = rulesClock.Advance(TimeSpan.FromTicks(Math.Max(0L, now - previousClockTime)), 24);
            previousClockTime = now;
            for (int i = 0; i < steps; i++)
            {
                rulesTraining.Step();
                if (movement.AfterTick()) rulesTraining.Move(PreviewSeat, 0, 0);
            }
            if (steps > 0) SyncRulesTraining();
            if(battlefield.ChoosingMapPing || pingInputFrame==Time.frameCount)return;
            if (Input.GetKeyDown(KeyCode.Escape)) previewMode = PreviewAim.None;
            if (Input.GetKeyDown(KeyCode.V)) PreviewOrder("attack");
            else if (ReadCursorAttack() && !previewAim && !Input.GetKeyDown(KeyCode.Q))
            {
                var area = TrainingPointerArea(out var cursor);
                if (!DuelMini(area).Contains(cursor) && CursorTarget(area, cursor, PreviewSeat) != null) PreviewOrder("cursorAttack");
            }
            if (Input.GetKeyDown(KeyCode.Q)) ArmTrainingSkill();
        }

        void ReadTrainingMotion(Vector2 direction)
        {
            direction = cancelMovement ? Vector2.zero : Vector2.ClampMagnitude(direction, 1);
            if (TouchInterface && mobileTouches.Move != Vector2.zero) direction = mobileTouches.Move;
            if (movement.Read(direction, Time.unscaledTime, true, cancelMovement))
                rulesTraining.Move(PreviewSeat, direction.x, direction.y);
            cancelMovement = false;
        }

        void ArmTrainingSkill()
        {
            if(trainingState.QCooldown>0){notice="技能冷却中";return;}
            CancelPointerDrag();
            ResetCursorAttack();
            previewMode = PreviewAim.Skill;
        }

        void PreviewClick(Point point, Unit enemy)
        {
            CancelPointerDrag();
            if (!TouchInterface && Event.current.button == 1 && (previewAim || enemy == null))
            {
                previewMode = PreviewAim.None;
                if (rulesTraining.MoveTo(PreviewSeat, point.x, point.z))
                {
                    SteerCursorAttack();
                    BeginMoveDrag(point);
                }
                return;
            }
            if (previewMode == PreviewAim.Dummy)
            {
                bool ok = trainingState.DummyId == null
                    ? rulesTraining.PlaceDummy(PreviewSeat, point.x, point.z)
                    : rulesTraining.MoveDummy(PreviewSeat, trainingState.DummyId, point.x, point.z);
                notice = ok ? "" : "无法放置假人";
                previewMode = PreviewAim.None;
                SyncRulesTraining();
                return;
            }
            if (enemy == null) return;
            PreviewOrder(previewMode == PreviewAim.Skill ? "skillQ" : "attack");
        }

        void PreviewOrder(string type)
        {
            pendingCursorAttack = false;
            queuedTouchTarget = null;
            bool drag = type == "cursorAttack" && pointerDrag == PointerDrag.Move && Input.GetMouseButton(1);
            if (!drag) CancelPointerDrag();
            previewMode = PreviewAim.None;
            var stick = mobileTouches.Move;
            bool steering = TouchInterface && (type == "attack" || type == "cursorAttack") && stick != Vector2.zero;
            bool accepted = rulesTraining.Submit(PreviewSeat, steering ? "cursorAttack" : type, trainingState.DummyId,
                hardLock: type == "attack", resumeMove: steering || drag || SustainCursorAttack ||
                    type == "cursorAttack" && resumeBufferedMove);
            resumeBufferedMove = false;
            if (accepted && steering)
            {
                RecordAttackStick(stick, true);
                rulesTraining.Move(PreviewSeat, stick.x, stick.y);
            }
            notice = accepted ? "" : "当前无法执行该指令";
            SyncRulesTraining();
        }

        void SyncRulesTraining()
        {
            var previous = trainingState;
            trainingState = rulesTraining.Snapshot();
            var s = trainingState;
            var hero = new Unit { id = PreviewSeat, team = "A", kind = "hero", hero = "chen",
                alive = true, face = 1, range = trainingBaseRange,
                basicAttackCd199 = (float)s.AttackCooldown, hp = (float)s.HeroHp, maxHp = (float)s.HeroHp,
                attackDuration153 = (float)((s.AttackEnd - s.AttackStart) * .81),
                attack188 = s.AttackPhase == "idle" ? null : new AttackMotion188 {
                    id = s.AttackId, phase = s.AttackPhase, target = s.AttackTarget,
                    startedAt = (float)s.AttackStart, launchAt = (float)s.AttackLaunch, endAt = (float)s.AttackEnd
                },
                x = (float)s.HeroX, z = (float)s.HeroZ };
            if (s.AttackPhase != "windup" && previous != null && (previous.HeroX != s.HeroX || previous.HeroZ != s.HeroZ))
            {
                hero.anim = "move";
                hero.face = s.HeroX < previous.HeroX ? -1 : 1;
            }
            var units = new[] { hero };
            if (s.DummyId != null)
            {
                units = new[] { hero, new Unit { id = s.DummyId, team = "E", kind = "hero",
                    hero = "trainingDummy176", alive = s.DummyHp > 0, hp = (float)s.DummyHp,
                    maxHp = (float)s.DummyMaxHp, x = (float)s.DummyX, z = (float)s.DummyZ } };
            }
            var events = rulesTraining.EventsAfter(lastRulesEvent);
            var visible = new CombatEvent[events.Length];
            for (int i = 0; i < events.Length; i++)
            {
                var e = events[i];
                lastRulesEvent = e.Id;
                visible[i] = new CombatEvent { id = (int)e.Id, type = e.Type, action = e.Action, from = e.From,
                    hero = "chen", attack188Id = e.AttackId, audioSlot = e.AttackId > 0 ? -1 : 0,
                    attackLaunched188 = e.AttackId > 0 && (e.Type == "attack" || e.Type == "hit"),
                    x = e.To == null ? hero.x : (float)s.DummyX, z = e.To == null ? hero.z : (float)s.DummyZ,
                    to = e.To, n = (float)e.Amount, time = e.Tick * FixedStepClock.TickMilliseconds / 1000f };
                if (e.Type == "hit") lastHit = $"第 {e.Tick} tick 命中　伤害 {e.Amount:0.##}";
            }
            battlefield.Sync(new Snapshot { time = (float)s.TimeSeconds, units = units, events = visible }, "A", PreviewSeat);
        }

        void DrawRulesTraining(float width, float height)
        {
            if (duelSetup || rulesDuel != null) { DrawRulesDuel(width, height); return; }
            PrepareBattleStyles();
            var s=trainingState;
            bool hasDummy=s.DummyId!=null;
            DeployFill(new Rect(0,0,width,62),BattlePaper);
            float step=(width-16)/6;
            Rect Item(int i)=>new Rect(4+i*step+(i==5?8:0),3,step-4,33);
            if(BattleButton(Item(0),"双人训练",true)){OpenDuelSetup();return;}
            string skill=!s.QLearned?"学习 Q":s.QCooldown>0?$"Q  {s.QCooldown:0.0}s":"施放 Q";
            if(BattleButton(Item(1),skill,previewMode==PreviewAim.Skill))
            {
                if(!s.QLearned)PreviewOrder("learnQ");
                else if(!hasDummy)notice="先放置一个假人";
                else if(TouchInterface)PreviewOrder("skillQ");
                else ArmTrainingSkill();
            }
            if(BattleButton(Item(2),!hasDummy?"近身假人":TouchInterface?"普攻":"普攻   V"))
                PreviewOrder(hasDummy?"attack":"dummyAdd");
            if(BattleButton(Item(3),hasDummy?"移动假人":"点地放假人",previewMode==PreviewAim.Dummy))
            {
                CancelPointerDrag();
                previewMode=previewMode==PreviewAim.Dummy?PreviewAim.None:PreviewAim.Dummy;
                notice="";
            }
            GUI.enabled=hasDummy;
            if(BattleButton(Item(4),"移除假人"))PreviewOrder("dummyRemove");
            GUI.enabled=true;
            if(LeaveButton(Item(5),"结束训练")){RequestBattleExit();return;}
            string hint=previewMode==PreviewAim.Dummy?
                TouchInterface?"点地放置假人，点取消中止":"左键点地放置假人，右键或 Esc 取消":
                previewMode==PreviewAim.Skill?"左键点假人施放 Q，右键或 Esc 取消":
                !string.IsNullOrEmpty(notice)?notice:
                hasDummy?$"假人生命 {s.DummyHp:0.##}    累计伤害 {s.DamageDealt:0.##}    {lastHit}":
                TouchInterface?"拖动摇杆移动，点「近身假人」开始练习。":
                MouseScheme?"右键移动，左右键点敌普攻。按 Q 后左键确认。":"WASD 或右键移动，左右键点敌普攻。按 Q 后左键确认。";
            BattleLabel(new Rect(8,36,118,25),"陈  /  假人训练",battleKey,BattleGold);
            BattleLabel(new Rect(128,36,width-136,25),hint,battleSmall,BattleWhite);
            var area=new Rect(0,62,width,Mathf.Max(1,height-62));
            TrainingViewport(area);
            if(TouchInterface){DrawTouchDummyTraining(area);return;}
            var mini = DuelMini(area);
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button <= 1 && mini.Contains(e.mousePosition))
            {
                var point = battlefield.MinimapPoint(mini, e.mousePosition);
                if (e.button == 0 && !previewAim)
                {
                    if (!Input.GetKey(KeyCode.Space)) LookAtMinimap(point);
                }
                else PreviewClick(point, null);
                e.Use();
            }
            battlefield.Overlay(area, "A", PreviewSeat, trainingState.DummyId, false,
                PreviewClick,groundOnly:e.button==1 ? previewAim : previewMode == PreviewAim.Dummy,minimap:mini);
        }
    }
}
