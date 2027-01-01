using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        enum SettingsTab { Match, Controls, Display, Audio, Identity }
        SettingsTab settingsTab;
        static readonly string[] SettingsNames={"对局设置","操作设置","画面设置","声音设置","本机资料"};
        static readonly Mark[] SettingsSymbols={Mark.Gear,Mark.Help,Mark.Eye,Mark.Sound,Mark.Edit};
        bool soundMuted,hallMotion,saveAudio,fastTouchPan;
        float masterLevel,combatLevel,promptLevel;
        GUIStyle levelThumb;

        static bool PcSettingsSupported =>
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            true;
#else
            false;
#endif

        void LoadHallPreferences()
        {
            LoadIdentity();
            matchLayout=(MatchLayout)Mathf.Clamp(PlayerPrefs.GetInt(HallPref("matchLayout"),1),0,2);
            hallMotion=PlayerPrefs.GetInt(HallPref("motion"),1)!=0;
            soundMuted=PlayerPrefs.GetInt(HallPref("muted"),0)!=0;
            masterLevel=Mathf.Clamp01(PlayerPrefs.GetFloat(HallPref("level"),1));
            combatLevel=Mathf.Clamp01(PlayerPrefs.GetFloat(HallPref("combat"),1));
            promptLevel=Mathf.Clamp01(PlayerPrefs.GetFloat(HallPref("prompt"),1));
            options.record=PlayerPrefs.GetInt(HallPref("record"),0)!=0;
            lessonTouch.FixedStick=mobileTouches.FixedStick=PlayerPrefs.GetInt(HallPref("fixedStick"),0)!=0;
            lessonTouch.CompactAim=mobileTouches.CompactAim=PlayerPrefs.GetInt(HallPref("compactAim"),0)!=0;
            fastTouchPan=PlayerPrefs.GetInt(HallPref("fastPan"),0)!=0;
            ApplyMix();
        }

        void ToggleStick()
        {
            lessonTouch.FixedStick=mobileTouches.FixedStick=!mobileTouches.FixedStick;
            SaveHallFlag("fixedStick",mobileTouches.FixedStick);
        }

        void ToggleAimRadius()
        {
            lessonTouch.CompactAim=mobileTouches.CompactAim=!mobileTouches.CompactAim;
            SaveHallFlag("compactAim",mobileTouches.CompactAim);
        }

        void ToggleTouchPanSpeed()
        {
            fastTouchPan=!fastTouchPan;
            SaveHallFlag("fastPan",fastTouchPan);
        }

        void ApplyMix()
        {
            float main=soundMuted?0:masterLevel;
            media?.SetMix(combatLevel*main,promptLevel*main);
            SyncUiLevel19A();
        }

        void SaveHallFlag(string name,bool enabled)
        {
            PlayerPrefs.SetInt(HallPref(name),enabled?1:0);
            PlayerPrefs.Save();
        }

        void ToggleSound()
        {
            soundMuted=!soundMuted;
            ApplyMix();
            SaveHallFlag("muted",soundMuted);
        }

        void ToggleRecording()
        {
            options.record=!options.record;
            if(ruleSnapshot!=null)ruleRecording=options.record;
            SaveHallFlag("record",options.record);
        }

        void ToggleAutoBuy()
        {
            autoEquipWanted=PlayerPrefs.GetInt(autoEquipPrefsKey,1)==0;
            PlayerPrefs.SetInt(autoEquipPrefsKey,autoEquipWanted?1:0);
            PlayerPrefs.Save();
        }

        static Rect PreferenceTab(Rect area,int i)
        {
            float w=Mathf.Clamp(area.width*.202f,149,205);
            float step=Mathf.Min(68,(area.height-42)/5);
            return new Rect(area.x,area.y+8+i*step,w,step-4);
        }

        void DrawPreferences(Rect area)
        {
            float list=PreferenceTab(area,0).width;
            var rail=new Rect(area.x,area.y,list,area.height);
            var body=new Rect(rail.xMax+8,area.y,area.width-list-8,area.height);
            HallPanel(rail,true);
            for(int i=0;i<SettingsNames.Length;i++)
            {
                var tab=PreferenceTab(area,i);
                if(GUI.Button(tab,GUIContent.none,GUIStyle.none))settingsTab=(SettingsTab)i;
                bool chosen=i==(int)settingsTab;
                if(chosen){DeployFill(tab,CoolSelection);DeployFill(new Rect(tab.x,tab.y,3,tab.height),HallCyan);}
                else if(SkyOver(tab))DeployFill(tab,HeaderBlue);
                var color=chosen?HallCyan:Body;
                DrawUtilityIcon(new Vector2(tab.x+26,tab.center.y),SettingsSymbols[i],color);
                SkyText(new Rect(tab.x+49,tab.y,tab.width-60,tab.height),SettingsNames[i],15,color,LeftText,chosen);
            }
            SkyText(new Rect(rail.x,rail.yMax-36,list,30),"设置自动保存",11,Muted,bold:false);
            HallPanel(body);
            float pad=Mathf.Clamp(body.width*.04f,18,36);
            float x=body.x+pad,w=body.width-2*pad;
            SkyText(new Rect(x,body.y+5,200,45),SettingsNames[(int)settingsTab],18,HallInk,LeftText);
            DeployFill(new Rect(x,body.y+54,w,1),HallLine);
            DeployFill(new Rect(x,body.y+53,36,3),HallBlue);

            float step=Mathf.Clamp((body.height-72)/4,67,98);
            Rect Row(int i)=>new Rect(x,body.y+61+i*step,w,step);
            if(settingsTab==SettingsTab.Display)
            {
                var picker=new Rect(body.xMax-pad-Mathf.Min(w-109,318),body.y+9,Mathf.Min(w-109,318),35);
                if(picker.x-x>=177)SkyText(new Rect(picker.x-93,picker.y,86,picker.height),"对局界面",12,HallGray,RightText);
                LayoutSelector(picker,picker.width>=218);
            }
            switch(settingsTab)
            {
                case SettingsTab.Match:
                    if(SettingToggle(Row(0),"自动出装","在泉水商店按出装方案自动购买",PlayerPrefs.GetInt(autoEquipPrefsKey,1)!=0))ToggleAutoBuy();
                    if(SettingToggle(Row(1),"对局录制","保存本地对局和房主视角，回放可在大厅查看",options.record))ToggleRecording();
                    SettingLabel(Row(2),"退出对局","在退出提示中点一次确认按钮即可退出");
                    SkyText(Row(2),"始终开启",14,HallBlue,RightText);
                    if(SettingButton(Row(3),"备战配置","调整携带技能，查看推荐装备","前往备战"))
                        Navigate(HallPage.Loadout);
                    break;
                case SettingsTab.Controls:
                    if(TouchInterface)
                    {
                        if(SettingChoice(Row(0),"移动摇杆","跟随模式下，拖出摇杆时底座随手指移动",
                            "跟随","固定",mobileTouches.FixedStick))ToggleStick();
                        if(SettingChoice(Row(1),"技能轮盘","紧凑模式下，拖动更短距离就能瞄到最远处",
                            "标准","紧凑",mobileTouches.CompactAim))ToggleAimRadius();
                        if(SettingChoice(Row(2),"镜头滑动速度","滑动空白区域观察，松手回到干员",
                            "标准","快速",fastTouchPan))ToggleTouchPanSpeed();
                    }
                    else
                    {
                        if(SettingChoice(Row(0),"移动方式","切换键位时保留施法偏好",
                            "键盘移动","鼠标移动",MouseScheme))SaveControls(MouseScheme?"ark":"lol");
                        if(SettingChoice(Row(1),"键鼠施法","使用技能键瞄准，按所选方式释放",
                            "点击确认","松键施放",CastOnRelease))ChooseCastMode(!CastOnRelease);
                        if(SettingChoice(Row(2),"镜头模式","对局中按 F2 快速切换",
                            "跟随角色","自由镜头",FreeCamera))SelectCameraMode(!FreeCamera);
                    }
                    if(SettingButton(Row(3),TouchInterface?"操作教学":"完整键位",
                        TouchInterface?"自定义按键位置和大小，练习移动与施法":"技能   "+SkillKeys+"     携带技能   "+SummonKeys,"查看操作"))ShowControls();
                    break;
                case SettingsTab.Display:
                    if(SettingChoice(Row(0),"战斗特效","精简模式保留弹道、范围与锁定提示",
                        "标准","精简",LessFlash))ChooseEffects(!LessFlash);
                    if(SettingToggle(Row(1),"大厅动态效果","开启大厅飘光与对战模式动态预览",hallMotion))
                    {
                        hallMotion=!hallMotion;
                        SaveHallFlag("motion",hallMotion);
                    }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                    if(!TouchInterface && SettingChoice(Row(2),"显示模式","按 F11 切换窗口与全屏","窗口","全屏",Screen.fullScreen))
                        ToggleFullscreen();
#endif
                    if(SettingButton(Row(!TouchInterface && Application.platform==RuntimePlatform.WindowsPlayer?3:2),"大厅欣赏","单独查看出战干员立绘，轻触画面返回","欣赏画面"))
                    {
                        Navigate(HallPage.Home);
                        hallHidden=true;
                    }
                    break;
                case SettingsTab.Audio:
                    if(SettingToggle(Row(0),"游戏声音","关闭时保留各项音量",!soundMuted))ToggleSound();
                    SettingLevel(Row(1),"总音量","level",ref masterLevel);
                    SettingLevel(Row(2),"战斗音效","combat",ref combatLevel);
                    SettingLevel(Row(3),"选人语音","prompt",ref promptLevel);
                    // Save once on release, never block the drag with a disk write.
                    if(saveAudio && Event.current.rawType==EventType.MouseUp)
                    {
                        PlayerPrefs.Save();
                        saveAudio=false;
                    }
                    break;
                case SettingsTab.Identity:
                    if(SettingButton(Row(0),TerminalAlias,localIdCaption,"修改资料"))Navigate(HallPage.Profile);
                    if(SettingToggle(Row(1),"记住代号","再次启动时直接进入大厅",terminalRemember))
                    {
                        terminalRemember=!terminalRemember;
                        PersistAlias();
                    }
                    SettingLabel(Row(2),"本机存档","头像、备战和解锁记录保存在这台设备");
                    if(SettingButton(Row(3),"更换代号","返回标题画面，保留本机存档","返回登录"))ReturnToTerminal();
                    break;
            }
        }

        void SettingLabel(Rect row,string title,string help)
        {
            DeployFill(new Rect(row.x,row.yMax-1,row.width,1),HallLine);
            SkyText(new Rect(row.x,row.center.y-23,row.width-134,24),title,15,HallInk,LeftText);
            SkyText(new Rect(row.x,row.center.y+1,row.width-133,21),help,12,HallGray,LeftText,false);
        }

        static Rect PreferenceControl(Rect row,float w)
            =>new Rect(row.xMax-w,row.center.y-18,w,36);

        bool SettingButton(Rect row,string title,string help,string action)
        {
            SettingLabel(row,title,help);
            return DeployButton(PreferenceControl(row,129),action);
        }

        bool SettingChoice(Rect row,string title,string help,string left,string right,bool second)
        {
            SettingLabel(row,title,help);
            float width=Mathf.Clamp(row.width*.19f,90,125);
            var a=PreferenceControl(row,width);
            a.x-=width+4;
            bool firstClick=DeployButton(a,left,selected:!second);
            bool secondClick=DeployButton(PreferenceControl(row,width),right,selected:second);
            return second?firstClick:secondClick;
        }

        bool SettingToggle(Rect row,string title,string help,bool on)
        {
            bool click=GUI.Button(row,GUIContent.none,GUIStyle.none);
            if(SkyOver(row))Fade(row,Opacity(HallBlue,.09f),false,true);
            SettingLabel(row,title,help);
            DrawSwitch(new Rect(row.xMax-63,row.center.y-13,62,26),on);
            return click;
        }

        void DrawSwitch(Rect track,bool on)
        {
            Glass(track,on?HallBlue:HallInk,13);
            Glass(new Rect(track.x+(on?38:3),track.y+3,20,20),on?Color.white:Muted,10);
            SkyText(new Rect(track.x+(on?2:24),track.y,36,26),on?"开":"关",12,on?Color.white:Body);
        }

        void SettingLevel(Rect row,string title,string name,ref float value)
        {
            levelThumb??=new GUIStyle(GUIStyle.none){fixedWidth=18,fixedHeight=34};
            SkyText(row,title,15,HallInk,LeftText);
            var slider=PreferenceControl(row,row.width*.64f);
            slider.x-=58;
            float level=GUI.HorizontalSlider(slider,value,0,1,GUIStyle.none,levelThumb);
            if(!Mathf.Approximately(level,value))
            {
                value=level;
                PlayerPrefs.SetFloat(HallPref(name),level);
                saveAudio=true;
                ApplyMix();
            }
            float y=row.center.y,start=slider.x+9,w=slider.width-18;
            Glass(new Rect(start,y-2,w,4),Line,2);
            Glass(new Rect(start,y-2,value*w,4),soundMuted?Muted:HallBlue,2);
            var handle=new Vector2(start+w*value,y);
            Glass(SkySquare(handle,16),Ivory,8);
            SkyText(row,Mathf.RoundToInt(100*value)+"%",14,soundMuted?Muted:HallBlue,RightText);
            DeployFill(new Rect(row.x,row.yMax-1,row.width,1),HallLine);
        }
    }
}
