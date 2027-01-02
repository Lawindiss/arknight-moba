using System;
using UnityEngine;

namespace AshLan
{
    [Serializable]
    public sealed class AmiyaState
    {
        public string form;
        public bool unlocked, shifting;
        public float shiftCd, channelRemaining, rRemaining, fatigue, invulnerable;
        public int Index => form == "guard" ? 1 : form == "medic" ? 2 : 0;
    }

    public partial class Unit
    {
        public AmiyaState amiya1512;
        internal static string AmiyaArt(string form) => form=="guard"?"amiyaGuard":form=="medic"?"amiyaMedic":"amiya";
        internal string OperatorArtKey => hero=="amiya"?AmiyaArt(amiya1512?.form):hero;
    }

    public sealed partial class LanClient
    {
        static readonly string[] FormNames = { "术师", "近卫", "医疗" };
        static readonly string[] FormKeys = { "caster", "guard", "medic" };
        MatchOptions beforePractice;

        void RememberPracticeSelection()
        {
            beforePractice=new MatchOptions {
                hero=options.hero,map=options.map,team=options.team,scrim=options.scrim,
                training=options.training,draft=options.draft,summons=(string[])options.summons.Clone()
            };
        }

        // Previewing a form never changes the real spawn form or a lobby seat.
        void TryAmiya()
        {
            if (busy || frontTransition || room != null || nativeRoom != null || deployment != null) return;
            RememberPracticeSelection();
            options.hero = "amiya";
            options.training = true;
            options.scrim = null;
            options.draft = false;
            LaunchDeployment(false);
        }

        void RestorePracticeSelection()
        {
            if (beforePractice == null) return;
            options.hero=beforePractice.hero;
            options.team=beforePractice.team;
            options.map=beforePractice.map;
            options.scrim=beforePractice.scrim;
            options.training=beforePractice.training;
            options.draft=beforePractice.draft;
            options.summons=beforePractice.summons;
            options.trial=options.dukeTrial=false;
            beforePractice = null;
        }

        readonly SkillPreview battleSkills = new SkillPreview();

        ContentEntry ActiveOperator(Unit me)
        {
            var hero = RosterHero(me?.hero ?? options.hero);
            // A guest or replay has no local operator rules. Keep its own catalogue.
            if (hero != null && me != null && localView != null && localMatch != null &&
                playingReplay == null && room == null && nativeRoom == null && !connected)
                hero = battleSkills.Resolve(hero, localMatch, me.AimRevision);
            return hero?.forms == null ? hero : hero.forms[me?.amiya1512?.Index ?? 0];
        }

        void DrawAmiyaControls(Unit me, Rect area)
        {
            var s = me.amiya1512;
            if (s == null) return;
            var rules = SkillGuide(ActiveOperator(me),0)?.Parameters?.Hero;
            float mana = (float?)rules?["mechanics1512"]?["shift"]?["mana"] ?? 30;
            int unlock = (int?)rules?["talents"]?[1]?["unlockLevel"] ?? 6;
            string hint = !s.unlocked ? $"升至 {unlock} 级并学习大招后可切换" :
                s.shifting ? $"切换中  {s.channelRemaining:0.0} 秒" :
                s.rRemaining > 0 ? "大招期间无法切换" :
                s.shiftCd > 0 ? $"冷却  {s.shiftCd:0.0} 秒" :
                s.fatigue > 0 ? "疲劳中" : me.mp < mana ? "法力不足" : null;
            BattleLabel(new Rect(area.x,area.y,area.width,area.height-37),
                FormNames[s.Index]+"    "+(hint??$"切换消耗 {mana:0.##} 法力，三形态共享冷却"),battleSmall,LayoutInk);
            bool enabled=GUI.enabled;
            float step=(area.width+5)/FormKeys.Length;
            for (int i = 0; i < FormKeys.Length; i++)
            {
                GUI.enabled = enabled && me.alive && hint == null && i != s.Index;
                var button=new Rect(area.x+step*i,area.yMax-35,step-5,35);
                if (!BattleButton(button,(i==s.Index?"当前 · ":"")+FormNames[i],i==s.Index)) continue;
                Order(new BattleOrder { type = "amiyaShift1512", form = FormKeys[i] });
                tactics = false;
            }
            GUI.enabled = enabled;
        }
    }
}
