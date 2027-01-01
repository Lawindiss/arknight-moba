using System;
using AshRules;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        bool duelHasLanes;

        void DrawDuelMode(float left, float y, float width)
        {
            float half = (width - 8) / 2;
            if (BattleButton(new Rect(left, y, half, 27), "无兵线 · 干员对练", !duelHasLanes))
            { duelHasLanes = false; notice = ""; }
            if (LayoutAction(new Rect(left + half + 8, y, half, 27), "兵线推塔 · 击破核心", duelHasLanes))
            { duelHasLanes = true; notice = ""; }
        }

        // A click selects exactly the visible unit under the cursor. A generic
        // attack takes the nearest visible enemy, skipping protected structures.
        bool AttackVisibleTarget(string requested)
        {
            var me = rulesDuel.Self;
            if (!me.Alive || rulesDuel.State.Ended) return false;
            string target = null;
            double distance = double.PositiveInfinity;
            void Consider(string id, double x, double z)
            {
                if (requested != null && requested != id) return;
                double d = (me.X - x) * (me.X - x) + (me.Z - z) * (me.Z - z);
                if (d >= distance) return;
                target = id;
                distance = d;
            }
            var opponent = rulesDuel.Enemy;
            if (opponent?.Alive == true) Consider(opponent.Id, opponent.X, opponent.Z);
            foreach (var star in rulesDuel.State.Companions ?? Array.Empty<DuelCompanion>())
                if (star.Team != me.Team) Consider(star.Id, star.X, star.Z);
            foreach (var u in rulesDuel.State.Lane?.Units ?? Array.Empty<DuelLaneUnit>())
            {
                if (!u.Alive || u.Team == me.Team) continue;
                if (u.Protected)
                {
                    if (u.Id == requested) { notice = "先摧毁敌方防御塔，再攻击核心"; return false; }
                    continue;
                }
                Consider(u.Id, u.X, u.Z);
            }
            if (target == null) { notice = "目标已离开视野或阵亡"; return false; }
            return DuelOrder(new BattleOrder { type = "attack", target = target });
        }

        string LaneStatus(DuelUnit me, string life, string hint)
        {
            var state = rulesDuel.State;
            var tower = Array.Find(state.Lane.Units, u => u.Team != me.Team && u.Kind == "tower");
            var core = Array.Find(state.Lane.Units, u => u.Team != me.Team && u.Kind == "base");
            string objective = tower.Alive ? $"敌塔 {tower.Hp:0}" : $"敌方核心 {core.Hp:0}";
            if (tower.TargetingMe || core.TargetingMe) objective += " · 锁定你";
            return $"{life}    Lv.{me.Level}   补刀 {me.Cs}    {objective}    下波 {state.Lane.NextWave:0.0}s    {hint}";
        }

        void DrawLaneResult(float width, float height)
        {
            var state = rulesDuel.State;
            var me = rulesDuel.Self;
            bool blue = state.Lane.Winner == "A";
            var accent = blue ? BattleBlue : BattleRed;
            var field = new Rect(0, 62, width, Mathf.Max(1, height - 62));
            battlefield.Overlay(field, me.Team, me.Id, null, false, DuelPoint, null,
                groundOnly: true, blocked: field, minimap: DuelMini(field));
            DeployFill(new Rect(0, 0, width, 62), PanelNavy);
            BattleLabel(new Rect(12, 10, width - 24, 38), "机关直道    /    C# 兵线推塔    /    对局结束", battleText, BattleWhite);
            float w = Mathf.Min(420, width - 24), left = (width - w) / 2;
            float y = Mathf.Max(66, (height - 170) / 2);
            DeployFill(new Rect(left, y, w, 168), LayoutPaper);
            DeployFill(new Rect(left, y, 5, 168), accent);
            BattleLabel(new Rect(left + 12, y + 15, w - 24, 32), blue ? "蓝方胜利    /    红方核心已摧毁" :
                "红方胜利    /    蓝方核心已摧毁", battleCenter, blue?LayoutAccent:LayoutDanger);
            int seconds = (int)state.TimeSeconds;
            BattleLabel(new Rect(left + 12, y + 54, w - 24, 30),
                $"{seconds / 60:00}:{seconds % 60:00}    击杀 {me.Kills}    阵亡 {me.Deaths}    补刀 {me.Cs}", battleCenter, LayoutInk);
            float button = (w - 44) / 2;
            if (LayoutAction(new Rect(left + 18, y + 109, button, 38), "返回训练房", true))
            { OpenDuelSetup(); return; }
            if (LayoutAction(new Rect(left + 26 + button, y + 109, button, 38), "返回大厅")) CloseLocal();
        }
    }
}
