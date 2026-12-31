using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        enum HallPage { Home, Modes, Rules, Squad, Operators, Pick, Loadout, Practice, Settings, Profile }
        readonly Stack<HallPage> hallParents=new Stack<HallPage>();
        HallPage hallPage;
        bool hallHidden;
        readonly string[] hallLinks={"干员","备战","试炼","训练营","回放","地图工坊"};
        int clockMinute=-1;
        string hallClock;
        string lastAlias,hallAlias;

        void ResetHall()
        {
            hallParents.Clear();
            hallPage=HallPage.Home;
            hallHidden=trialPrompt=internetSetup=lanSetup=webSetup=false;
            media?.StopSelection();
        }

        void Navigate(HallPage next,bool remember=true)
        {
            if(next==hallPage)return;
            if(Event.current!=null)GUI.FocusControl(null);
            notice="";
            media?.StopSelection();
            if(next==HallPage.Home){ResetHall();return;}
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
            if(MenuEscape() && !busy && !trialPrompt)
            {
                Event.current.Use();
                if(!string.IsNullOrEmpty(GUI.GetNameOfFocusedControl()))GUI.FocusControl(null);
                else if(hallHidden)hallHidden=false;
                else if(hallPage!=HallPage.Home)PreviousPage();
                return;
            }
            if(hallPage==HallPage.Home){DrawHall(width,height);return;}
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

        void OpenHallLink(int id)
        {
            switch(id)
            {
                case 0: Navigate(HallPage.Operators);break;
                case 1: Navigate(HallPage.Loadout);break;
                case 2: trialPrompt=true;break;
                case 3: Navigate(HallPage.Practice);break;
                case 4: if(EnsureLocalEngine())OpenLibrary();break;
                case 5: if(EnsureLocalEngine())OpenWorkshop();break;
            }
        }

        readonly struct HallLayout
        {
            public const float Cut=.465f, Slant=.17f;
            public readonly Rect profile,tools,nav,solo,squad,quick,rules,operatorLink;
            public readonly float incline;
            public HallLayout(float width,float height)
            {
                float margin=Mathf.Clamp(width*.041f,25,65);
                profile=new Rect(margin,13,204,48);
                float right=Mathf.Min(width-margin,width*.55f+463);
                tools=new Rect(right-185,10,188,48);
                float navWidth=Mathf.Min(width-margin,height*1.92f);
                nav=new Rect((width-navWidth)*.5f,height-59,navWidth,59);
                float available=nav.y-68;
                float row=Mathf.Clamp(available*.218f,70,98);
                float start=Mathf.Clamp(available*.192f,62,86);
                float y=68+(available-(2*row+70+start))*.5f;

                // All three leading edges follow the actual poster angle even
                // on a tablet, wide phone or asymmetric safe area.
                float tilt=width*Slant/height;
                incline=tilt;
                float gutter=Mathf.Clamp(width*.03f,21,43);
                Rect Row(float top,float span)
                {
                    float x=width*Cut+gutter+(height-top-span)*tilt;
                    return new Rect(x,top,right-x,span);
                }
                solo=Row(y,row);
                squad=Row(solo.yMax+9,row);
                quick=Row(squad.yMax+61,start);
                rules=Row(quick.y-48,42);
                operatorLink=new Rect(margin,nav.y-112,width*.37f,98);
            }
            public Rect Utility(int id)=>new Rect(tools.x+id*47,tools.y,46,tools.height);
            public Rect Link(int id)=>new Rect(nav.x+nav.width*id/6,nav.y,nav.width/6,nav.height);
        }

        void DrawHall(float width,float height)
        {
            var ui=new HallLayout(width,height);
            if(hallHidden)
            {
                if(GUI.Button(new Rect(0,0,width,height),GUIContent.none,GUIStyle.none))hallHidden=false;
                return;
            }
            if(GUI.Button(ui.profile,GUIContent.none,GUIStyle.none)){Navigate(HallPage.Profile);return;}
            DrawIdentity(ui.profile);
            var now=DateTime.Now;
            if(now.Hour*60+now.Minute!=clockMinute)
            {
                clockMinute=now.Hour*60+now.Minute;
                hallClock=now.ToString("HH:mm");
            }
            SkyText(new Rect(ui.tools.x-72,ui.tools.y,56,ui.tools.height),hallClock,14,Graphite,RightText);
            DeployFill(new Rect(ui.tools.x-6,ui.tools.y+13,1,22),Opacity(Graphite,.25f));
            if(UtilityButton(ui.Utility(0),Mark.Eye,"欣赏",true))hallHidden=true;
            if(UtilityButton(ui.Utility(1),soundMuted?Mark.Mute:Mark.Sound,soundMuted?"已静音":"声音",true))ToggleSound();
            if(UtilityButton(ui.Utility(2),Mark.Help,"操作",true)){ShowControls();return;}
            if(UtilityButton(ui.Utility(3),Mark.Gear,"设置",true)){Navigate(HallPage.Settings);return;}

            if(GUI.Button(ui.operatorLink,GUIContent.none,GUIStyle.none)){Navigate(HallPage.Operators);return;}
            DrawCurrentOperator(ui.operatorLink);
            if(HallAction(ui.solo,false,ui.incline)){Navigate(HallPage.Modes);return;}
            if(HallAction(ui.squad,true,ui.incline)){Navigate(HallPage.Squad);return;}
            if(GUI.Button(ui.rules,GUIContent.none,GUIStyle.none)){Navigate(HallPage.Rules);return;}
            var rules=ui.rules;
            var color=SkyOver(rules)?Ink:Paper;
            float teamX=rules.x+ui.incline*rules.height+3;
            var team=new Rect(teamX,rules.center.y-10,38,20);
            DeployFill(team,TeamColor(options.team));
            SkyText(team,TeamName(options.team),11,Ivory);
            var summary=new Rect(team.xMax+9,rules.y,rules.xMax-team.xMax-78,rules.height);
            SkyText(summary,GameSummary(),13,color,LeftText);
            SkyText(new Rect(rules.xMax-72,rules.y,46,rules.height),"规则",12,color,RightText,false);
            DrawMark(SkySquare(new Vector2(rules.xMax-11,rules.center.y),17),Mark.Adjust,color);
            if(SkyOver(rules))DeployFill(new Rect(rules.xMax-56,rules.yMax-3,56,1),Graphite);
            if(QuickBattle(ui.quick,ui.incline)){LaunchDeployment(false);return;}

            DeployFill(new Rect(0,ui.nav.y,width,ui.nav.height),Graphite);
            for(int i=0;i<hallLinks.Length;i++)
            {
                var link=ui.Link(i);
                if(GUI.Button(link,GUIContent.none,GUIStyle.none)){OpenHallLink(i);return;}
                bool over=SkyOver(link);
                if(over)
                {
                    DeployFill(link,Paper);
                    DeployFill(new Rect(link.x,link.y,link.width,3),Gilt);
                }
                if(i>0)DeployFill(new Rect(link.x,link.center.y-8,1,16),DockLine);
                float iconX=link.center.x-(hallLinks[i].Length*14+1)*.5f;
                DrawMark(SkySquare(new Vector2(iconX,link.center.y),20),(Mark)i,over?Gilt:Ivory);
                SkyText(new Rect(iconX+18,link.y,link.xMax-iconX-18,link.height),hallLinks[i],14,over?Gilt:Ivory,LeftText);
            }
        }

        string GameSummary()
        {
            var map=Array.Find(frontCatalog.maps,m=>m.id==options.map);
            string mode=options.hexMode?"海克斯":FixedLineup?"固定阵容":options.training?"训练":options.draft?"禁选":map?.teamSize==1?"1v1":"5v5";
            return mode+"   ·   "+MapLabel(options.map);
        }

        void DrawIdentity(Rect r)
        {
            var icon=media?.Icon(AvatarId);
            var rim=new Rect(r.x,r.y,46,46);
            DeployFill(rim,SkyOver(r)?Gilt:Ivory);
            if(icon!=null)GUI.DrawTexture(InsetBox(rim,1.5f),icon,ScaleMode.ScaleAndCrop);
            float x=r.x+56;
            if(lastAlias!=TerminalAlias)
            {
                lastAlias=hallAlias=TerminalAlias;
                var style=TerminalText(16,Color.white,true);
                var label=new GUIContent(hallAlias);
                int end=hallAlias.Length;
                while(end>0 && style.CalcSize(label).x>r.width-58)
                {
                    if(char.IsLowSurrogate(lastAlias[--end]) && end>0)end--;
                    label.text=hallAlias=lastAlias.Substring(0,end)+"…";
                }
            }
            SkyText(new Rect(x,r.y,r.width-58,25),hallAlias,16,SkyOver(r)?Gilt:Ivory,LeftText,shadow:true);
            SkyText(new Rect(x,r.y+24,r.width-58,20),localIdCaption,11,Ivory,LeftText,false,true);
        }
    }
}
