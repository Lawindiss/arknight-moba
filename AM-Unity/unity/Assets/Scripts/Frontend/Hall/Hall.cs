using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        enum HallPage { Home, Terminal, Modes, Rules, Squad, Operators, Pick, Loadout, Practice, Settings, Profile, Equipment }
        readonly Stack<HallPage> hallParents=new Stack<HallPage>();
        HallPage hallPage;
        bool hallHidden;

        // The rule editor borrows the live options for map and lineup validation.
        // Restore only the fields it edits. Network/session state never belongs to this draft.
        sealed class RuleSnapshot
        {
            readonly string map,team,hero;
            readonly string[] spells,lineup;
            readonly bool training,draft,hex;
            public RuleSnapshot(MatchOptions source)
            {
                map=source.map;team=source.team;hero=source.hero;
                spells=(string[])source.summons.Clone();
                lineup=source.scrim;
                training=source.training;draft=source.draft;hex=source.hexMode;
            }
            public void Restore(MatchOptions target)
            {
                target.map=map;target.team=team;target.hero=hero;
                target.summons=spells;target.scrim=lineup;
                target.training=training;target.draft=draft;target.hexMode=hex;
            }
        }
        RuleSnapshot ruleSnapshot,pickSnapshot;
        bool ruleRecording;
        void BeginRules()
        {
            if(ruleSnapshot!=null)return;
            ruleSnapshot=new RuleSnapshot(options);
            ruleRecording=options.record;
        }

        void FinishRules(bool save)
        {
            if(ruleSnapshot==null)return;
            if(!save)ruleSnapshot.Restore(options);
            else if(ruleRecording!=options.record)ToggleRecording();
            ruleSnapshot=null;
        }

        static readonly Color HallPaper=new Color32(246,249,250,251);
        void HallPanel(Rect area,bool dark=false)
        {
            HallShadow(area,.65f);
            DeployFill(area,dark?HallInk:HallPaper);
            DeployFill(new Rect(area.x,area.y,area.width,2),dark?HallBlue:HallInk);
        }

        string HallSection()
        {
            switch(hallPage)
            {
                case HallPage.Modes:return "MODES";
                case HallPage.Rules:return "MATCH RULES";
                case HallPage.Squad:return "MULTIPLAYER";
                case HallPage.Operators:return albumDetails?"DOSSIER":"OPERATORS";
                case HallPage.Loadout:return "LOADOUT";
                case HallPage.Practice:return "TRAINING";
                case HallPage.Settings:return "SETTINGS";
                default:return "PROFILE";
            }
        }

        void ResetHall()
        {
            FinishRules(false);
            pickSnapshot=null;
            hallParents.Clear();
            ReleaseModePreviews();
            CloseHallDialog();
            terminalMode=selectedMode=1;
            previewHero=null;
            hallPage=HallPage.Home;
            hallHidden=trialPrompt=internetSetup=lanSetup=webSetup=false;
            media?.StopSelection();
        }

        void Navigate(HallPage next,bool remember=true)
        {
            if(next==hallPage)return;
            CloseHallDialog();
            if(hallPage==HallPage.Squad && next!=HallPage.Settings)
                internetSetup=lanSetup=webSetup=false;
            if(Event.current!=null)GUI.FocusControl(null);
            notice="";
            media?.StopSelection();
            if(next==HallPage.Home){ResetHall();return;}
            if(hallPage==HallPage.Terminal)ReleaseModePreviews();
            bool entering=remember && !hallParents.Contains(next);
            if(remember)
            {
                // Settings, rules and loadout can be reached from each other.
                // Reuse an existing breadcrumb instead of creating a loop.
                if(!entering)
                {
                    while(hallParents.Pop()!=next) { }
                }
                else hallParents.Push(hallPage);
            }
            hallPage=next;
            if(next==HallPage.Terminal){ReadFavorites();PreviewMode(selectedMode);}
            if(entering && next==HallPage.Equipment)OpenEquipment();
            dragPane=0;
            // Returning from settings must not silently discard a loadout,
            // search or detail view the player was still working on.
            if(next==HallPage.Rules)
            {
                BeginRules();
                if(entering)setupScroll=Vector2.zero;
            }
            if(entering && next==HallPage.Pick && pickSnapshot==null)pickSnapshot=new RuleSnapshot(options);
            if(entering && (next==HallPage.Operators || next==HallPage.Pick))
            {
                ResetRosterBrowser();
                supportSlot=0;
                albumDetails=false;
            }
            if(entering && next==HallPage.Profile)BeginProfile();
            if(entering && next==HallPage.Loadout)PrepareLoadout();
            if(next==HallPage.Squad && !NetworkSetup)SetConnectionTab(0);
            if((next==HallPage.Rules || next==HallPage.Squad) && localMatch==null &&
                System.IO.Directory.Exists(MapFolder))EnsureLocalEngine();
        }

        void PreviousPage()
        {
            if(hallPage==HallPage.Rules)FinishRules(false);
            if(hallPage==HallPage.Pick)
            {
                pickSnapshot?.Restore(options);
                pickSnapshot=null;
            }
            Navigate(hallParents.Count>0?hallParents.Pop():HallPage.Home,false);
        }

        string HallTitle()
        {
            switch(hallPage)
            {
                case HallPage.Modes: return "单人对战";
                case HallPage.Rules: return "地图与规则";
                case HallPage.Squad: return "联机组队";
                case HallPage.Operators: return albumDetails?"干员档案":"干员图鉴";
                case HallPage.Pick: return "选择干员";
                case HallPage.Loadout: return "备战配置";
                case HallPage.Practice: return "训练中心";
                case HallPage.Settings: return "设置";
                case HallPage.Profile: return "个人资料";
                default: return "大厅";
            }
        }

        bool HallHeader(float width)
        {
            float edge=MenuEdge(width);
            var back=new Rect(0,6,edge+90,39);
            if(HallHit(back)){PreviousPage();return true;}
            DeployFill(back,SkyOver(back)?HallBlue:HallInk);
            DrawMark(SkySquare(new Vector2(edge+9,back.center.y),18),Mark.Back,Color.white);
            SkyText(new Rect(edge+27,back.y,57,back.height),"返回",15,Color.white);
            SkyText(new Rect(edge+106,5,155,41),HallTitle(),20,HallInk,LeftText);
            float tag=edge+115+HallTitle().Length*21;
            SkyText(new Rect(tag,10,178,37),HallSection(),11,HallGray,LeftText);
            float right=width-edge;
            DeployFill(new Rect(right-(hallPage==HallPage.Settings || hallPage==HallPage.Profile?44:90),6,
                hallPage==HallPage.Settings || hallPage==HallPage.Profile?44:90,35),HallInk);
            if(hallPage!=HallPage.Settings && hallPage!=HallPage.Profile)
            {
                if(UtilityButton(new Rect(right-44,1,44,42),Mark.Gear))
                {
                    Navigate(HallPage.Settings);
                    return true;
                }
                right-=46;
            }
            if(UtilityButton(new Rect(right-44,1,44,42),Mark.Home)){Navigate(HallPage.Home);return true;}
            if(hallPage==HallPage.Rules)
            {
                var workshop=new Rect(right-172,6,121,35);
                if(HallButton(workshop,"地图工坊",HallPaper,HallInk,14))
                {if(EnsureLocalEngine())OpenWorkshop();return true;}
            }
            else SkyText(new Rect(right-296,0,230,44),TerminalAlias,13,HallInk,RightText);
            return false;
        }

        void DrawMenuPage(float width,float height)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(frontPlan86!=null)
            {
                if(DrawPlanEntry86(width,height,MenuEdge(width)))return;
            }
#endif
            if(hallPage==HallPage.Home || hallPage==HallPage.Terminal || hallPage==HallPage.Equipment)
            {
                DrawHallScreen(width,height);
                return;
            }
            if(MenuEscape() && !busy && !trialPrompt)
            {
                Event.current.Use();
                if(!string.IsNullOrEmpty(GUI.GetNameOfFocusedControl()))GUI.FocusControl(null);
                else if(hallPage==HallPage.Pick && pickDetails)pickDetails=false;
                else PreviousPage();
                return;
            }
            if(hallPage==HallPage.Pick){DrawPickPage(width,height);return;}
            if(HallHeader(width))return;
            float edge=MenuEdge(width),w=width-edge*2;
            var area=new Rect(edge,53,w,height-120);
            var footer=new Rect(edge,height-52,w,39);
            if(hallPage==HallPage.Settings || hallPage==HallPage.Profile)
            {
                area.height=height-68;
                if(hallPage==HallPage.Settings)DrawPreferences(area);
                else DrawProfilePage(area);
                return;
            }
            DeployFill(new Rect(edge,height-61,w,1),Opacity(HallInk,.22f));
            if(hallPage==HallPage.Squad || hallPage==HallPage.Practice)
                DeployFill(new Rect(0,height-58,width,58),HallInk);
            switch(hallPage)
            {
                case HallPage.Modes: DrawModeGallery(area,footer);break;
                case HallPage.Practice: DrawPracticeGallery(area,footer);break;
                case HallPage.Squad: DrawNetworkSetup(area,footer);break;
                case HallPage.Loadout: DrawLoadout(area,footer);break;
                case HallPage.Operators: DrawCollection(area,footer);break;
                case HallPage.Rules: DrawMatchOptions(area); DrawLocalActions(footer);break;
            }
        }

        string GameSummary()
        {
            var map=Array.Find(frontCatalog.maps,m=>m.id==options.map);
            string mode=options.hexMode?"海克斯":FixedLineup?"固定阵容":options.training?"训练":options.draft?"禁选":map?.teamSize==1?"1v1":"5v5";
            return mode+"   ·   "+MapLabel(options.map);
        }
    }
}
