#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        bool PageArtReady()
        {
            int first = duelPage * DuelPageSize;
            for (int i=first; i<Math.Min(duelGoods.Length,first+DuelPageSize); i++)
                if (media.VisibleIcon(duelGoods[i]) == null) return false;
            return true;
        }

        void CheckPracticeAttacks()
        {
            touchLayoutSmoke = true;
            try
            {
                cancelMovement = false;
                mobileTouches.Reset();
                var panel = TrainingPanel;
                var area = new Rect(0,62,panel.width,panel.height-62);
                var layout = TrainingLayout(area,false);
                void Frame(params BattleTouch[] samples)
                {
                    ApplyTrainingTouches(area,false,samples,samples.Length);
                    ReadTrainingMotion(Vector2.zero);
                }
                void Step()
                {
                    rulesTraining.Step();
                    if (movement.AfterTick()) rulesTraining.Move(PreviewSeat,0,0);
                    SyncRulesTraining();
                }
                var tap = new BattleTouch(7,TouchPhase.Began,layout.Attack.center);
                var hold = new BattleTouch(7,TouchPhase.Stationary,tap.point);
                var lift = new BattleTouch(7,TouchPhase.Ended,tap.point);
                Frame(tap); Frame(lift);
                RequireDuel(trainingState.AttackPhase=="windup","practice tap");
                int first = trainingState.AttackId;
                PreviewOrder("dummyRemove");
                for(int i=0;i<8;i++) Step();
                RequireDuel(trainingState.AttackCooldown==0 && trainingState.DamageDealt==0,"practice lost target");
                PreviewOrder("dummyAdd");
                var right = new BattleTouch(3,TouchPhase.Began,layout.Pad.center+Vector2.right*34);
                var left = new BattleTouch(3,TouchPhase.Moved,layout.Pad.center-Vector2.right*34);
                Frame(right,tap);
                attackReadyAt=0;
                Frame(new BattleTouch(3,TouchPhase.Stationary,right.point),hold);
                var source=battlefield.AttackSource(PreviewSeat);
                RequireDuel(source.attack188?.id==first+1 && source.attack188.phase=="windup" &&
                    source.attack188.launchAt>source.attack188.startedAt,"practice projected windup");
                Frame(hold,left);
                double at = trainingState.HeroX;
                Step();
                RequireDuel(trainingState.AttackPhase=="windup" && trainingState.DamageDealt==0 &&
                    trainingState.HeroX==at,"practice early release");
                Step();
                RequireDuel(trainingState.AttackPhase=="recovery" && trainingState.DamageDealt>0 &&
                    trainingState.HeroX==at,"practice protected hit");
                Step(); Step();
                RequireDuel(trainingState.HeroX==at,"practice feet slipped during follow-through");
                Step();
                RequireDuel(trainingState.HeroX<at,"practice first step");
                Frame(new BattleTouch(3,TouchPhase.Ended,left.point),hold);
                for(int i=0;i<40 && trainingState.AttackId==first+1;i++){Step(); Frame(hold);}
                RequireDuel(trainingState.AttackId==first+2,"practice hold failed");
                Frame(lift);
                for(int i=0;i<40;i++){Step(); Frame();}
                RequireDuel(trainingState.AttackId==first+2 && trainingState.AttackPhase=="idle","practice release repeated");
                Debug.Log("PRACTICE_ATTACK_PASS tap, lost target, windup, reverse, hold and release");
            }
            finally { ResetTouchAttack(); mobileTouches.Reset(); touchLayoutSmoke = false; }
        }

        IEnumerable CheckTouchDuel()
        {
            touchLayoutSmoke = true;
            try
            {
                cancelMovement = false;
                StartRulesDuel(DuelRole.Local);
                RequireDuel(rulesDuel?.Ready == true, "mobile startup");
                var panel = TrainingPanel;
                var area = new Rect(0,62,panel.width,panel.height-62);
                var layout = TrainingLayout(area,true);
                RequireDuel(!layout.Pad.Overlaps(layout.Mini) && !layout.Pad.Overlaps(layout.Dock) &&
                    !layout.Skill(2).Overlaps(layout.Attack), "mobile overlapping controls");
                void Touch(params BattleTouch[] fingers) => ApplyTrainingTouches(area,true,fingers,fingers.Length);
                var stick = layout.Pad.center + new Vector2(29,-29);
                var q = layout.Skill(0).center;
                var end = q + new Vector2(53,-47);
                Touch(new BattleTouch(9, TouchPhase.Began, layout.Dock.center));
                RequireDuel(!DuelAiming && mobileTouches.Move == Vector2.zero, "shop tap leaked");
                ToggleDuelStore();
                RequireDuel(duelGoods.Length == 47 && DuelPageCount == 3, "item pages");
                for (int page=0; page<DuelPageCount; page++)
                {
                    SelectDuelPage(page);
                    float until = Time.realtimeSinceStartup + 8;
                    while (!PageArtReady() && Time.realtimeSinceStartup < until) yield return null;
                    RequireDuel(PageArtReady(), "missing item icon on page " + page);
                    if (page==DuelPageCount-1)
                        foreach (var frame in CaptureDuel("18-shop-last")) yield return frame;
                }
                void Select(string id)
                {
                    int index = Array.IndexOf(duelGoods,id);
                    RequireDuel(index>=0, "missing item " + id);
                    SelectDuelPage(index/DuelPageSize);
                    duelItem = id;
                }
                Select("arena_1004");
                RequireDuel(DuelTrade() && rulesDuel.Loadout.Gold == 450, "component");
                Select("arena_3114");
                var quote = DuelQuote(duelItem);
                RequireDuel(quote.Cost == 400 && quote.Used.Count == 1 && quote.Used[0]=="arena_1004", "recipe discount");
                foreach (var frame in CaptureDuel("19-shop-upgrade")) yield return frame;
                RequireDuel(DuelTrade() && rulesDuel.Loadout.Gold == 50 && rulesDuel.Loadout.Items.Length == 1 &&
                    rulesDuel.Loadout.Items[0]=="arena_3114" && DuelQuote(duelItem).Cost==600 && !DuelTrade(), "upgrade");
                sellDuelItem = true;
                RequireDuel(DuelTrade() && rulesDuel.Loadout.Gold == 470 && rulesDuel.Loadout.Items.Length==0, "sell");
                ToggleDuelStore();
                SyncRulesDuel();
                yield return null;
                Touch(new BattleTouch(0,TouchPhase.Began,q));
                Touch(new BattleTouch(0,TouchPhase.Ended,q));
                RequireDuel(!DuelAiming && DuelSkills.Ranks[0]==1 && DuelSkills.CanCast[0], "touch learn");
                Touch(new BattleTouch(1,TouchPhase.Began,q),new BattleTouch(3,TouchPhase.Began,stick));
                ReadDuelMotion(Vector2.zero);
                double start = rulesDuel.Self.X;
                rulesDuel.Advance(4);
                SyncRulesDuel();
                Touch(new BattleTouch(3,TouchPhase.Stationary,stick),new BattleTouch(1,TouchPhase.Moved,end));
                RequireDuel(rulesDuel.Self.X > start && DuelAiming && DuelTouchPointer(area,out _), "two-finger aim");
                foreach (var frame in CaptureDuel("20-touch-aim")) yield return frame;
                Touch(new BattleTouch(1,TouchPhase.Ended,layout.Cancel.center),new BattleTouch(3,TouchPhase.Stationary,stick));
                RequireDuel(!DuelAiming && DuelSkills.Cooldowns[0]==0, "touch cancel");
                MobileActivation(true,true);
                MobileActivation(false,true);
                MobileActivation(true,false);
                RequireDuel(mobileGate.Blocked && mobileTouches.Move==Vector2.zero, "pause before focus");
                MobileActivation(false,false);
                ReadDuelMotion(Vector2.zero);
                start = rulesDuel.Self.X;
                rulesDuel.Advance(4);
                SyncRulesDuel();
                Touch(new BattleTouch(3,TouchPhase.Stationary,stick));
                RequireDuel(rulesDuel.Self.X == start && mobileTouches.Move==Vector2.zero, "continued moving on resume");
                Touch();
                Touch(new BattleTouch(4,TouchPhase.Began,q));
                Touch(new BattleTouch(4,TouchPhase.Moved,end));
                double mana = rulesDuel.Self.Mp;
                Touch(new BattleTouch(4,TouchPhase.Ended,end));
                RequireDuel(!DuelAiming && DuelSkills.Cooldowns[0]>0 && rulesDuel.Self.Mp<mana, "touch release");
                DuelSwitch();
                RequireDuel(!DuelAiming && !mobileTouches.CapturingSkill && mobileTouches.Move==Vector2.zero,
                    "touch crossed seats");
                DuelSummon(0);
                Touch(new BattleTouch(5,TouchPhase.Began,layout.Cancel.center));
                RequireDuel(!DuelAiming && rulesDuel.Loadout.SummonCooldowns[0]==0, "cancel flash");
                DuelMeet();
                rulesDuel.Advance(245);
                SyncRulesDuel();
                Touch(new BattleTouch(6,TouchPhase.Began,layout.Attack.center));
                Touch(new BattleTouch(6,TouchPhase.Ended,layout.Attack.center));
                RequireDuel(rulesDuel.Self.AttackPhase=="windup" && rulesDuel.Self.ChaseTarget==null, "touch duel A");
                rulesDuel.Advance(1);
                SyncRulesDuel();
                Touch(new BattleTouch(8,TouchPhase.Began,layout.Attack.center));
                DuelSwitch();
                RequireDuel(!mobileTouches.Attacking && attackLock==null && queuedTouchTarget==null &&
                    float.IsNegativeInfinity(lastTouchShot), "attack crossed seats");
                OpenDuelSetup();
                Debug.Log("CSHARP_TOUCH_PASS items=47 pages=3 icons=47 component=200 upgrade=400 refund=420 move, aim, cancel, background, cast, switch");
            }
            finally { touchLayoutSmoke = false; }
        }
    }
}
#endif
