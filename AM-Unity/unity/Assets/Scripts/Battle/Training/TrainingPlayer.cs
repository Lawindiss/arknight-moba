#if UNITY_STANDALONE_WIN && ASH_BALANCE_TRAINING && !UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        string trainingMessage;
        float trainingMessageUntil;

        void DrawTrainingSelection(float width, float height)
        {
            terminalEntered = true;
            if (string.IsNullOrEmpty(terminalAlias)) terminalAlias = "博士";
            if (ControlsOpen) { DrawControlSetup(width, height); return; }
            if (NeedsControlSetup) SaveControls("ark");
            if (initialSelection || hallPage != HallPage.Pick || !options.training)
            {
                // Only play definitions in the embedded roster, never unreleased
                // preview cards. Do not grant campaign unlocks in PlayerPrefs.
                foreach (var hero in frontCatalog.heroes)
                    if (hero.id == "theresis" || hero.id == "duke234") hero.unavailable = false;
                if (initialSelection)
                {
                    initialSelection = false;
                    options.map = "prts-duel149h";
                    LoadSelection();
                    ReadFavorites();
                }
                string message = notice;
                SelectMode(2);
                options.seats = null;
                options.record = options.trial = options.dukeTrial = false;
                options.unlocked = options.dukeUnlocked = true;
                Navigate(HallPage.Pick, false);
                notice = message;
            }
            DrawMenu(width, height, false);
        }

        void DrawTrainingActions(Rect row)
        {
            bool duel = options.map == "prts-duel149h";
            if (DeckTab(new Rect(row.x,row.y,102,row.height),"单挑训练",duel)) options.map = "prts-duel149h";
            if (DeckTab(new Rect(row.x+108,row.y,102,row.height),"团队训练",!duel)) options.map = "sanctuary-forest-185";
            DrawTeamSwitch(new Rect(row.x+225,row.y,166,row.height));
            SkyText(new Rect(row.x+400,row.y,row.width-570,row.height),"进入后按 F9 调参",13,Ivory);
            var hero = RosterHero(ProfileId);
            var start = new Rect(row.xMax-164,row.y,164,row.height);
            string label = hero?.id == "amiya" ? "试用阿米娅" : "开始训练";
            if (!HallButton(start,label + "   ›",HallOrange,Color.white,16)) return;
            if (hero?.id == "amiya") { TryAmiya(); return; }
            if (hero == null || hero.unavailable) { notice = "请选择可参战的干员"; return; }
            options.hero = hero.id;
            SaveSelection();
            LaunchDeployment(false);
        }

        void TrainingNotice(string message)
        {
            trainingMessage = message;
            trainingMessageUntil = Time.realtimeSinceStartup + 5;
        }

        void DrawTrainingNotice(float width)
        {
            if (string.IsNullOrEmpty(trainingMessage) || Time.realtimeSinceStartup > trainingMessageUntil) return;
            var box = new Rect((width-460)/2, 68, 460, 36);
            DeployFill(box, BattlePaper);
            SkyText(box, trainingMessage, 14, BattleGold);
        }

        void OpenTrainingPage(bool open)
        {
            if (localMatch == null || !options.training || localView == null || connected ||
                room != null || nativeRoom != null || playingReplay != null || rulesTraining != null ||
                !string.IsNullOrEmpty(localView.winner)) return;
            if (trainingBalance == null)
            {
                TrainingBalance.Retry();
                TrainingNotice("正在恢复联调，稍后按 F9 打开网页。");
                return;
            }
            try
            {
                GUIUtility.systemCopyBuffer = TrainingBalance.Folder;
                if (!open) { TrainingNotice("已复制连接目录，在网页的文件夹窗口粘贴。"); return; }
                string file = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Balance",
                    "Ash-Balance-V2-Training.html"));
                if (!File.Exists(file)) { TrainingNotice("未找到调参网页，请检查同包 Balance 目录。"); return; }
                Application.OpenURL(new Uri(file).AbsoluteUri);
                TrainingNotice("已复制连接目录，请在网页点击连接并粘贴路径。");
            }
            catch (Exception error)
            {
                Debug.LogWarning("Ash Balance " + error.Message);
                TrainingNotice("无法打开调参网页，请手动打开 Balance 中的 HTML。");
            }
        }
    }
}
#endif
