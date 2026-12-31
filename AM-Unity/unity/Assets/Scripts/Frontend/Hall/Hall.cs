using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        enum HallPage { Home, Terminal, Modes, Rules, Squad, Operators, Pick, Loadout, Practice, Settings, Profile }
        readonly Stack<HallPage> hallParents=new Stack<HallPage>();
        HallPage hallPage;
        bool hallHidden;

        void ResetHall()
        {
            hallParents.Clear();
            ReleaseModePreviews();
            CloseHallDialog();
            terminalMode=1;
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
            dragPane=0;
            // Returning from settings must not silently discard a loadout,
            // search or detail view the player was still working on.
            if(entering && next==HallPage.Rules)setupScroll=Vector2.zero;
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
            Navigate(hallParents.Count>0?hallParents.Pop():HallPage.Home,false);
        }

        string HallTitle()
        {
            switch(hallPage)
            {
                case HallPage.Modes: return "单人对战";
                case HallPage.Rules: return "对战规则";
                case HallPage.Squad: return "联机组队";
                case HallPage.Operators: return "干员档案";
                case HallPage.Pick: return "选择干员";
                case HallPage.Loadout: return "备战配置";
                case HallPage.Practice: return "训练营";
                case HallPage.Settings: return "设置";
                case HallPage.Profile: return "个人资料";
                default: return "大厅";
            }
        }

        bool HallHeader(float width)
        {
            float edge=MenuEdge(width);
            DeployFill(new Rect(0,0,width,45),Graphite);
            DeployFill(new Rect(edge,44,48,2),Gilt);
            if(UtilityButton(new Rect(edge-6,1,50,42),Mark.Back)){PreviousPage();return true;}
            DeployFill(new Rect(edge+46,12,1,20),Bevel);
            SkyText(new Rect(edge+61,0,180,43),HallTitle(),20,Ivory,LeftText,shadow:true);
            float right=width-edge;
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
            DeployFill(new Rect(right-50,12,1,20),Bevel);
            SkyText(new Rect(right-296,0,230,44),TerminalAlias,13,Body,RightText);
            return false;
        }

        void DrawMenuPage(float width,float height)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(frontPlan86!=null)
            {
                if(MenuEscape()){frontPlan86=null;GUI.FocusControl(null);Event.current.Use();return;}
                if(DrawPlanEntry86(width,height,MenuEdge(width)))return;
            }
#endif
            if(hallPage==HallPage.Home || hallPage==HallPage.Terminal)
            {
                DrawHallScreen(width,height);
                return;
            }
            if(MenuEscape() && !busy && !trialPrompt)
            {
                Event.current.Use();
                if(!string.IsNullOrEmpty(GUI.GetNameOfFocusedControl()))GUI.FocusControl(null);
                else PreviousPage();
                return;
            }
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
            DeployFill(new Rect(0,height-59,width,59),Opacity(Ink,.92f));
            DeployFill(new Rect(0,height-59,width,1),Bevel);
            switch(hallPage)
            {
                case HallPage.Modes: DrawModeGallery(area,footer);break;
                case HallPage.Practice: DrawPracticeGallery(area,footer);break;
                case HallPage.Squad: DrawNetworkSetup(area,footer);break;
                case HallPage.Loadout: DrawLoadout(area,footer);break;
                case HallPage.Operators: DrawCollection(area,footer);break;
                case HallPage.Rules: DrawMatchOptions(area); DrawLocalActions(footer);break;
                default:
                    var body=area;
                    body.height-=51;
                    DrawOperatorPicker(body);
                    DrawDeploySupport(new Rect(edge,body.yMax+8,w,43),options.summons);
                    DrawLocalActions(footer);
                    break;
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
