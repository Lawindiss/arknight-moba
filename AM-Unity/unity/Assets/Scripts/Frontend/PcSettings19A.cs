using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static bool PcSettingsSupported => Application.platform==RuntimePlatform.WindowsPlayer ||
            Application.platform==RuntimePlatform.WindowsEditor;
        const string FeedbackLevelKey="ash.prts.uiVolume", CombatLevelKey="ash.prts.battleVolume",
            FeedbackMuteKey="ash.prts.uiMuted", CombatMuteKey="ash.prts.battleMuted",
            BossModeKey="ash.prts.bossDev";
        bool settingsPage19A, feedbackMute, combatMute, soundPrefsDirty;
        int feedbackVolume=55, combatVolume=100;
        bool changedUi64,changedBattle64,changedUiMute64,changedBattleMute64;
        float UiLevel19A => !PcSettingsSupported || feedbackMute ? 0 : feedbackVolume*.01f;
        static bool BossMode19A => PcSettingsSupported && PlayerPrefs.GetInt(BossModeKey)==1;
#if UNITY_STANDALONE_WIN
        static bool CanPickTheresis => TrialProgress29.Available(BossMode19A,PlayerPrefs.GetInt(TrialProgress29.Regent));
        static bool CanPickDuke => TrialProgress29.Available(BossMode19A,PlayerPrefs.GetInt(TrialProgress29.Duke));
#else
        static bool CanPickTheresis => BossMode19A || PlayerPrefs.GetInt("theresisTrial")==1;
        static bool CanPickDuke => BossMode19A || PlayerPrefs.GetInt("dukeTrial234")==1;
#endif

        void ReadSoundSettings()
        {
            if(!PcSettingsSupported)return;
            feedbackVolume=Mathf.Clamp(PcPreferences64.GetInt(FeedbackLevelKey,55),0,100);
            combatVolume=Mathf.Clamp(PcPreferences64.GetInt(CombatLevelKey,100),0,100);
            feedbackMute=PcPreferences64.GetInt(FeedbackMuteKey)==1;
            combatMute=PcPreferences64.GetInt(CombatMuteKey)==1;
            ApplySoundLevels();
        }
        void ApplySoundLevels()
        {
            SyncUiLevel19A();
            media?.SetBattleLevel(combatMute?0:combatVolume*.01f);
        }
        void SaveSoundSettings()
        {
            if(!soundPrefsDirty)return;
            if(changedUi64)PcPreferences64.SetInt(FeedbackLevelKey,feedbackVolume);
            if(changedBattle64)PcPreferences64.SetInt(CombatLevelKey,combatVolume);
            if(changedUiMute64)PcPreferences64.SetInt(FeedbackMuteKey,feedbackMute?1:0);
            if(changedBattleMute64)PcPreferences64.SetInt(CombatMuteKey,combatMute?1:0);
            PcPreferences64.Save();
            soundPrefsDirty=changedUi64=changedBattle64=changedUiMute64=changedBattleMute64=false;
        }
        void ChangeSound(bool ui,int value,bool muted,bool reset=false)
        {
            value=Mathf.Clamp(value,0,100);
            if(ui)
            {
                changedUi64|=reset || feedbackVolume!=value;
                changedUiMute64|=reset || feedbackMute!=muted;
                feedbackVolume=value;feedbackMute=muted;
            }
            else
            {
                changedBattle64|=reset || combatVolume!=value;
                changedBattleMute64|=reset || combatMute!=muted;
                combatVolume=value;combatMute=muted;
            }
            soundPrefsDirty=true;
            ApplySoundLevels();
        }

        // Saved progress and the opt-in local override have different lifetimes.
        bool CanSwitchBossMode => PcSettingsSupported && frontReady && !busy && !frontTransition &&
            deployment==null && battlefield==null && localView==null && nativeRoom==null && room==null &&
            !connected && string.IsNullOrEmpty(token) && draftView==null && rulesTraining==null &&
            playingReplay==null && !library && rawMap==null;
        bool SetBossMode19A(bool open)
        {
            if(!CanSwitchBossMode)return false;
            if(open)PlayerPrefs.SetInt(BossModeKey,1);
            else PlayerPrefs.DeleteKey(BossModeKey);
            PlayerPrefs.Save();
            RefreshBossAvailability();
            if((options.hero=="theresis" && !options.unlocked) ||
               (options.hero=="duke234" && !options.dukeTrialUnlocked))
            {
                options.hero="ulpian";
                dossierScroll=Vector2.zero;
            }
            notice="";
            return BossMode19A==open;
        }
        void RefreshBossAvailability()
        {
            options.unlocked=CanPickTheresis;
            options.dukeTrialUnlocked=CanPickDuke;
            if(frontCatalog?.heroes!=null)
                foreach(var entry in frontCatalog.heroes)
                {
                    if(entry.id=="theresis")entry.unavailable=!options.unlocked;
                    if(entry.id=="duke234")entry.unavailable=!options.dukeTrialUnlocked;
                }
            rosterSource=null;
            if(localMatch?.Catalog==null)return;
            SyncBoss("theresis",options.unlocked);
            SyncBoss("duke234",options.dukeTrialUnlocked);
            void SyncBoss(string hero,bool unlocked)
            {
                var ids=localMatch.Catalog.heroes;
                int index=Array.FindIndex(ids,h=>h.id==hero);
                if(!unlocked)
                {
                    if(index>=0)localMatch.Catalog.heroes=Array.FindAll(ids,h=>h.id!=hero);
                    return;
                }
                if(index>=0)return;
                var row=localMatch.UnlockedHero(hero);
                if(row?.id!=hero)return;
                Array.Resize(ref ids,ids.Length+1);
                ids[ids.Length-1]=row;
                localMatch.Catalog.heroes=ids;
            }
        }
        void OpenPcSettings()
        {
            ShowControls();
            settingsPage19A=PcSettingsSupported && !TouchInterface;
        }
        static readonly string[] SoundSamples={"点击","切换","选择","确认","返回","移除","战斗"};
        GUIStyle prefsHeading,prefsText,prefsSmall,prefsCenter,prefsValue,prefsWhite,prefsBold;
        void PrepareSettingsStyles()
        {
            if(prefsHeading!=null)return;
            prefsHeading=TerminalText(24,Color.white,true);
            prefsText=TerminalText(16,PrtsBlack,true);
            prefsSmall=TerminalText(12,new Color32(79,92,102,255));
            prefsCenter=TerminalText(13,PrtsBlack,true,TextAnchor.MiddleCenter);
            prefsValue=TerminalText(16,PrtsBlack,true,TextAnchor.MiddleRight);
            prefsWhite=TerminalText(13,Color.white,true,TextAnchor.MiddleCenter);
            prefsBold=TerminalText(11,PrtsCyan,true);
        }
        bool SettingsButton(Rect r,string text,bool dark=false,bool accent=false)
        {
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type!=EventType.Repaint)return hit;
            bool hover=GUI.enabled && r.Contains(Event.current.mousePosition);
            DeployFill(r,hover?PrtsCyan:accent?Signal:dark?PrtsGrey:ControlPaper);
            GUI.Label(r,text,dark && !hover && !accent?prefsWhite:prefsCenter);
            return hit;
        }
        int draggingLevel19A;
        void LevelRow(float y,bool ui)
        {
            int amount=ui?feedbackVolume:combatVolume;
            bool muted=ui?feedbackMute:combatMute;
            GUI.Label(new Rect(32,y,138,23),ui?"按钮音效":"战斗音效",prefsText);
            GUI.Label(new Rect(32,y+24,210,20),ui?"界面操作与战斗按键":"技能、命中与击杀提示",prefsSmall);
            var e=Event.current;
            var slider=new Rect(249,y+4,279,34);
            int id=GUIUtility.GetControlID(FocusType.Passive,slider);
            var type=e.GetTypeForControl(id);
            if(type==EventType.MouseDown && e.button==0 && slider.Contains(e.mousePosition))
            {
                GUIUtility.hotControl=id;
                draggingLevel19A=id;
            }
            if(GUIUtility.hotControl==id && (type==EventType.MouseDown || type==EventType.MouseDrag || type==EventType.MouseUp))
            {
                amount=Mathf.RoundToInt(100*Mathf.InverseLerp(slider.x,slider.xMax,e.mousePosition.x));
                muted=false;
                ChangeSound(ui,amount,false);
                if(type==EventType.MouseUp)
                {
                    GUIUtility.hotControl=draggingLevel19A=0;
                    SaveSoundSettings();
                    if(ui)UiSound(UiCue.Select);
                }
                e.Use();
            }
            if(Event.current.type==EventType.Repaint)
            {
                float bar=slider.center.y-3;
                DeployFill(new Rect(slider.x,bar,slider.width,6),PrtsPale);
                float fill=slider.width*amount*.01f;
                DeployFill(new Rect(slider.x,bar,fill,6),muted?PrtsPale:PrtsCyan);
                DeployFill(new Rect(slider.x+fill-4,bar-6,8,18),muted?PrtsPale:PrtsBlack);
                GUI.Label(new Rect(536,y+3,66,36),amount+"%",prefsValue);
            }
            bool off=muted || amount==0;
            var toggle=new Rect(616,y+4,100,34);
            bool clicked=GUI.Button(toggle,GUIContent.none,GUIStyle.none);
            if(e.type==EventType.Repaint)
            {
                DeployFill(toggle,off?ControlPaper:PrtsGrey);
                DeployFill(new Rect(toggle.x+10,toggle.y+11,25,12),off?PrtsPale:PrtsCyan);
                DeployFill(new Rect(toggle.x+(off?12:25),toggle.y+13,8,8),off?PrtsGrey:PrtsBlack);
                GUI.Label(new Rect(toggle.x+37,toggle.y,59,toggle.height),off?"已静音":"已开启",off?prefsCenter:prefsWhite);
                if(toggle.Contains(e.mousePosition))PrtsFrame(toggle,PrtsCyan,1.5f);
            }
            if(clicked)
            {
                ChangeSound(ui,amount==0?(ui?55:100):amount,!off);
                SaveSoundSettings();
                UiSound(UiCue.Toggle);
            }
        }

        void DrawPcSettings(float width,float height)
        {
            PrepareSettingsStyles();
            DeployFill(new Rect(0,0,width,height),PrtsBlack);
            if(deploymentCity!=null)GUI.DrawTexture(new Rect(0,0,width,height),deploymentCity,ScaleMode.ScaleAndCrop);
            DeployFill(new Rect(0,0,width,height),new Color32(9,14,18,181));
            var prior=GUI.matrix;
            float fit=Mathf.Min(Mathf.Min((width-32)/748,(height-36)/450),1.25f);
            if(fit<=0)return;
            GUI.matrix=prior*Matrix4x4.TRS(new Vector3(Mathf.Round((width-748*fit)*.5f),Mathf.Round((height-450*fit)*.5f),0),
                Quaternion.identity,new Vector3(fit,fit,1));
            var e=Event.current;
            bool back=e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape;
            if(back)e.Use();
            DeployFill(new Rect(0,0,748,450),ControlPaper);
            DeployFill(new Rect(0,0,748,72),PrtsBlack);
            DeployFill(new Rect(0,70,748,2),PrtsCyan);
            GUI.Label(new Rect(24,8,365,18),"PRTS   /   SYSTEM SETTINGS",prefsBold);
            GUI.Label(new Rect(22,25,314,34),"终端设置",prefsHeading);
            for(int i=0;i<12;i++)TerminalLine(new Vector2(366+i*6,69),new Vector2(400+i*6,1),2,new Color(1,1,1,.08f));
            bool controls=SettingsButton(new Rect(472,18,126,36),"键鼠与镜头",true);
            back |= SettingsButton(new Rect(610,18,114,36),"Esc   返回",true);

            DeployFill(new Rect(14,86,720,207),Color.white);
            DeployFill(new Rect(14,86,4,207),PrtsCyan);
            LevelRow(100,true);
            DeployFill(new Rect(32,153,684,1),ControlPaper);
            LevelRow(162,false);
            GUI.Label(new Rect(32,228,130,34),"试听按钮音",prefsSmall);
            for(int i=0;i<SoundSamples.Length;i++)
                if(SettingsButton(new Rect(156+i*81,228,75,34),SoundSamples[i]))UiSound((UiCue)i);

            DeployFill(new Rect(14,305,720,80),Color.white);
            bool open=BossMode19A;
            DeployFill(new Rect(14,305,4,80),open?Signal:PrtsGrey);
            GUI.Label(new Rect(32,319,230,24),"开发模式",prefsText);
            GUI.Label(new Rect(32,346,482,23),!CanSwitchBossMode?"返回编成后可切换":
                open?"两位 BOSS 已开放，联机同步本人资格。关闭后按试炼进度恢复。":"联机时会同步本人的选人资格，不改变试炼进度。",prefsSmall);
            bool enabled=GUI.enabled;
            GUI.enabled=enabled && CanSwitchBossMode;
            if(SettingsButton(new Rect(529,326,187,38),open?"关闭开发模式":"一键解锁所有 BOSS",true,open) &&
                SetBossMode19A(!open))UiSound(open?UiCue.Back:UiCue.Confirm);
            GUI.enabled=enabled;
#if UNITY_STANDALONE_WIN
            GUI.Label(new Rect(25,394,125,22),"1V1 地图",prefsText);
            GUI.Label(new Rect(25,416,156,19),"下局生效 · 自动保存",prefsSmall);
            string active=DuelArt220.Choice;
            for(int i=0;i<DuelArt220.Choices.Length;i++)
            {
                string choice=DuelArt220.Choices[i];
                var r=new Rect(168+122*i,398,114,36);
                bool chosen=active==choice;
                if(SettingsButton(r,DuelArt220.Title(choice),chosen) && !chosen)
                {
                    DuelArt220.Select(choice);
                    UiSound(UiCue.Select);
                }
                if(chosen)DeployFill(new Rect(r.x,r.yMax-3,r.width,3),PrtsCyan);
            }
#else
            GUI.Label(new Rect(25,401,440,32),"设置自动保存在本机",prefsSmall);
#endif
            if(SettingsButton(new Rect(562,398,161,36),"恢复默认音量",true))
            {
                ChangeSound(true,55,false,true);
                ChangeSound(false,100,false,true);
                SaveSoundSettings();
                UiSound(UiCue.Danger);
            }
            GUI.matrix=prior;
            if(back || controls)
            {
                if(draggingLevel19A!=0 && GUIUtility.hotControl==draggingLevel19A)GUIUtility.hotControl=0;
                draggingLevel19A=0;
                SaveSoundSettings();
                settingsPage19A=false;
                changingControls=!back;
                UiSound(back?UiCue.Back:UiCue.Toggle);
            }
        }
    }
}
