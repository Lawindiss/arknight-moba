using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static readonly Color LobbyRed=new Color32(175,58,74,255);
        static readonly Color ReadyGreen=new Color32(112,223,186,255);
        static readonly Color HeaderBlue=new Color32(47,54,61,255);
        bool NetworkSetup => internetSetup || webSetup || lanSetup;
        bool FixedLineup => options.scrim?.Length==10;
        string shownNotice;
        bool trialPrompt;
        float noticeUntil;
        GUIStyle lobbyErrorText,teamRedText,readyText,sideLabel,sideName;
        static string TeamName(string team)=>team=="A"?"蓝方":"红方";
        static Color TeamColor(string team)=>team=="A"?Cobalt:LobbyRed;
        static float MenuEdge(float width)=>Mathf.Clamp(width*.018f,12,36);
        static bool MenuEscape() => Event.current.type==EventType.KeyDown && Event.current.keyCode==KeyCode.Escape;

        // Use safe-area coordinates for every shared pre-match view. Scale the
        // entire page on small windows so actions stay inside the short edge.
        void DrawDeployment(float width,float height)=>DrawMenu(width,height,false);
        void DrawRoomScreen(float width,float height)=>DrawMenu(width,height,true);
        void DrawMenu(float width,float height,bool inRoom)
        {
            DeploymentStyles();
            lobbyErrorText??=DeployStyle(12,BattleRed,true);
            teamRedText??=TerminalText(12,BattleRed,true,TextAnchor.MiddleCenter);
            readyText??=TerminalText(12,ReadyGreen,true,TextAnchor.MiddleCenter);
            sideLabel??=TerminalText(11,Color.white,true,TextAnchor.MiddleCenter);
            sideName??=TerminalText(12,Color.white,true);
            var screen=new Rect(0,0,width,height);
            var safe=MobileSafe(screen);
            if(inRoom && draftView!=null || !inRoom && PickOpen)DeployFill(screen,PickBase);
            else HallBackdrop(screen);
            var original=GUI.matrix;
            bool enabled=GUI.enabled;
            float fit=Mathf.Min(1,safe.width/774,safe.height/457);
            if(fit<=0)return;
            GUI.matrix=original*Matrix4x4.TRS(new Vector3(safe.x,safe.y,0),Quaternion.identity,new Vector3(fit,fit,1));
            width=safe.width/fit;
            height=safe.height/fit;
#if UNITY_STANDALONE_WIN
            PumpLobbySmokeInput();
#endif
            if(GUI.GetNameOfFocusedControl()==RosterSearch && MenuEscape())
            {
                GUI.FocusControl(null);
                rosterQuery="";
                Event.current.Use();
            }
            if(inRoom)
            {
                // A disabled scroll view can still consume pointer events.
                // While a dialog is open only repaint the content beneath it.
                if(!leavePrompt || Event.current.type==EventType.Repaint)
                {
                    if(draftView!=null)DrawDraft(width,height);
                    else if(editingSeat)DrawSeatEditor(width,height);
                    else DrawLobby(width,height);
                }
                GUI.enabled=true;
                if(leavePrompt)DrawLeavePrompt(width,height);
            }
            else if(editingSeat)DrawSeatEditor(width,height);
            else
            {
                GUI.enabled=!busy;
                if(!trialPrompt || Event.current.type==EventType.Repaint)DrawMenuPage(width,height);
                GUI.enabled=true;
                if(trialPrompt)DrawTrialPrompt(width,height);
            }
            if(!leavePrompt && !trialPrompt)DrawMenuNotice(width,height);
            GUI.enabled=enabled;
            GUI.matrix=original;
        }

        void DrawMenuNotice(float width,float height)
        {
            if(string.IsNullOrWhiteSpace(notice)){shownNotice=null;return;}
            if(shownNotice!=notice)
            {
                shownNotice=notice;
                noticeUntil=Time.realtimeSinceStartup+5;
            }
            if(Time.realtimeSinceStartup>=noticeUntil){notice="";shownNotice=null;return;}
            string text=notice.Split('\n')[0].Trim();
            float w=Mathf.Clamp(lobbyErrorText.CalcSize(new GUIContent(text)).x+34,200,width-60);
            var r=new Rect((width-w)*.5f,height-93,w,32);
            DeployFill(r,new Color32(57,36,38,255));
            DeployFill(new Rect(r.x,r.y,3,r.height),Signal);
            GUI.Label(new Rect(r.x+11,r.y,r.width-22,r.height),text,lobbyErrorText);
        }

        void DrawOperatorPicker(Rect area)
        {
            float profile=Mathf.Clamp(area.width*.337f,247,448);
            DrawRosterBrowser(new Rect(area.x,area.y,area.width-profile-10,area.height),frontCatalog);
            DrawDeployProfile(new Rect(area.xMax-profile,area.y,profile,area.height),RosterHero(ProfileId));
        }

        string MapLabel(string key)
        {
            if(key=="sanctuary-forest-185")return "圣堂遗迹";
            if(key=="prts-duel149h")return "机关直道";
            return Array.Find(frontCatalog.maps,m=>m.id==key)?.name??"自定义地图";
        }

        void SelectMode(int mode)
        {
            options.hexMode=mode==3 && DesktopHexMap;
            options.training=mode==2;
            options.draft=mode==1;
            if(mode!=0)options.scrim=null;
            notice="";
        }

        void DrawModes(Rect area,bool dark)
        {
            bool Mode(int i,string title,bool on)
            {
                float step=area.width/(DesktopHexMap && !dark?4:3);
                var r=new Rect(area.x+step*i,area.y,step-3,area.height);
                return dark?DeckTab(r,title,on):DeployButton(r,title,selected:on);
            }
            if(Mode(0,"自由选人",!options.draft && !options.training && !options.hexMode))SelectMode(0);
            if(Mode(1,"禁选 BP",options.draft))SelectMode(1);
            if(Mode(2,"训练",options.training))SelectMode(2);
            if(!dark && DesktopHexMap && Mode(3,"海克斯",options.hexMode))SelectMode(3);
        }

        void DrawTeamSwitch(Rect area,bool editSeat=false)
        {
            float step=(area.width+5)*.5f;
            for(int i=0;i<2;i++)
            {
                string team=i==0?"A":"E";
                var r=new Rect(area.x+step*i,area.y,step-5,area.height);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))
                {
                    if(editSeat)EditSide(team);
                    else options.team=team;
                }
                bool selected=(editSeat?editTeam:options.team)==team;
                DeployFill(r,selected?TeamColor(team):SkyOver(r)?Line:Paper);
                if(selected)
                {
                    DrawMark(SkySquare(new Vector2(r.center.x-24,r.center.y),13),Mark.Check,Ivory);
                    DeployFill(new Rect(r.x,r.yMax-2,r.width,2),i==0?Frost:BattleRed);
                }
                GUI.Label(r,TeamName(team),selected?depAction:i==0?depActive:teamRedText);
            }
        }

        void SwitchLineup()
        {
            options.hexMode=false;
            if(FixedLineup)options.scrim=null;
            else Scrim.Pick(options,Math.Max(0,Array.IndexOf(Scrim.Heroes,options.hero)));
            inspectedHero=null;
            notice="";
        }

        void DrawMatchOptions(Rect area)
        {
            float w=(area.width-12)*.5f,h=area.height;
            GUI.BeginGroup(new Rect(area.x,area.y,w,h));
            DeployFill(new Rect(0,0,w,h),FixedLineup?HallInk:HallPaper);
            OptionHeading(new Rect(0,0,w,34),FixedLineup?"固定阵容  ·  AI 补位":"阵营与规则","");
            if(DeckTab(new Rect(w-127,2,125,30),FixedLineup?"退出固定阵容":"5v5 固定阵容",FixedLineup))SwitchLineup();
            if(FixedLineup)DrawScrimSeats(w,h);
            else
            {
                SkyText(new Rect(13,41,w-26,22),"出战阵营",13,HallInk,LeftText);
                DrawTeamSwitch(new Rect(13,65,w-26,33));
                SkyText(new Rect(13,107,w-26,22),"作战模式",13,HallInk,LeftText);
                DrawModes(new Rect(13,131,w-23,33),false);
                string help=options.hexMode?"5v5 单机演习，开局和每三分钟选择一次强化。":options.draft?"双方轮流禁用与选取干员，最后确认携带技能。":
                    options.training?"在战术面板调整等级、源石锭和冷却，练习技能与连招。":"手动选择出战干员，其余席位由 AI 补齐。";
                var helpRect=new Rect(14,169,w-28,h-291);
                SkyText(helpRect,help,Mathf.Clamp((int)(helpRect.width/Mathf.Max(1,help.Length)),10,14),HallGray,LeftText,false);
                var picked=new Rect(13,h-119,w-26,65);
                OperatorBanner(picked,RosterHero(options.hero),"当前出战");
                var record=new Rect(12,h-49,w-24,40);
                if(HallHit(record))ruleRecording=!ruleRecording;
                SkyText(record,"录制本地对局与房主视角",13,HallInk,LeftText);
                DrawSwitch(new Rect(record.xMax-64,record.y+7,62,26),ruleRecording);
            }
            GUI.EndGroup();
            var catalog=frontCatalog;
            float right=area.xMax-w;
            HallPanel(new Rect(right,area.y,w,h),true);
            OptionHeading(new Rect(right,area.y,w,34),"作战区域","");
#if UNITY_STANDALONE_WIN
            if(DeckTab(new Rect(right+w-180,area.y+2,176,30),"单挑外观  ·  "+DuelArt220.Title(DuelArt220.Choice)+"  ›"))
            {
                var styles=DuelArt220.Choices;
                DuelArt220.Select(styles[(Array.IndexOf(styles,DuelArt220.Choice)+1)%styles.Length]);
            }
#endif
            var list=new Rect(right+9,area.y+43,w-15,h-51);
            float step=Mathf.Clamp(list.height/Mathf.Max(1,catalog.maps.Length),51,112);
            float total=step*catalog.maps.Length;
            var view=DeckScrollTrack(list,total,ref setupScroll,3);
            setupScroll=GUI.BeginScrollView(view,setupScroll,new Rect(0,0,view.width,total),false,false,GUIStyle.none,GUIStyle.none);
            for(int i=0;i<catalog.maps.Length;i++)
            {
                var map=catalog.maps[i];
                var r=new Rect(0,i*step,view.width,step-4);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))
                {
                    options.map=map.id;
                    if(map.teamSize!=5)options.scrim=null;
                    if(!DesktopHexMap)options.hexMode=false;
                    notice="";
                }
                if(Event.current.type!=EventType.Repaint || !DeploymentRowVisible(r,setupScroll.y,view.height))continue;
                DrawMapChoice(r,map.id,map.teamSize);
            }
            GUI.EndScrollView();

        }

        void SelectTrial(bool duke)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            OpenContracts35(duke);
#else
            LaunchDeployment(true,duke:duke);
#endif
        }

        void DrawTrialPrompt(float width,float height)
        {
            DeployFill(new Rect(0,0,width,height),new Color(0,0,0,.58f));
            var box=new Rect(width*.5f-301,height*.5f-157,602,314);
            DeployFill(box,HallInk);
            OptionHeading(new Rect(box.x,box.y,box.width,41),"干员试炼","机关直道    /    1 v 1");
            var back=new Rect(box.xMax-120,box.yMax-48,105,35);
            if(DeployButton(back,"返回") || MenuEscape())
            {
                if(MenuEscape())Event.current.Use();
                trialPrompt=false;
                return;
            }
            GUI.Label(new Rect(box.x+16,box.y+44,box.width-32,32),"用当前出战干员摧毁敌方基地，即可永久解锁对应干员。",depHeading);
            GUI.Label(new Rect(box.x+16,back.y,450,back.height),"当前出战    "+RosterHero(options.hero)?.name+"     /     "+SpellLabel(options.summons[0])+"  +  "+SpellLabel(options.summons[1]),depHeading);
            for(int i=0;i<2;i++)
            {
                var hero=RosterHero(i==0?"theresis":"duke234");
                if(hero==null)continue;
                var panel=new Rect(box.x+15+i*292,box.y+82,280,125);
                bool excluded=hero.id=="theresis" && options.hero==hero.id;
                OperatorBanner(panel,hero,hero.unavailable?"待解锁":"已解锁");
                var action=new Rect(panel.x,panel.yMax+5,panel.width,42);
                bool enabled=GUI.enabled;
                GUI.enabled=enabled && !excluded;
                if(HallButton(action,excluded?"请先更换出战干员":"挑战"+hero.name,hero.unavailable?HallOrange:HallBlue,Color.white,16))
                {
                    trialPrompt=false;
                    inspectedHero=null;
                    SelectTrial(i==1);
                }
                GUI.enabled=enabled;
            }
        }

        void DrawLocalActions(Rect r)
        {
            bool rules=hallPage==HallPage.Rules;
            bool collection=hallPage==HallPage.Operators;
            float action=Mathf.Clamp(r.width*.225f,178,265);
            var primary=new Rect(r.xMax-action,r.y,action,r.height);
            float alt=Mathf.Clamp(r.width*.15f,114,168);
            var secondary=new Rect(primary.x-alt-6,r.y,alt,r.height);
            var left=new Rect(r.x,r.y,secondary.x-r.x-10,r.height);
            if(collection || rules)
            {
                string summary=collection?"当前出战   "+RosterHero(options.hero)?.name:GameSummary();
                SkyText(new Rect(left.x+5,left.y,left.width*.53f,left.height),summary,14,HallInk,LeftText);
                var swap=new Rect(left.xMax-left.width*.45f,r.y,left.width*.45f,r.height);
                if(HallButton(swap,collection?(albumDetails?"查看立绘":"查看详情"):"更换玩法",HallLine,HallInk,14))
                {
                    if(collection)albumDetails=!albumDetails;
                    else if(hallParents.Count!=0 && hallParents.Peek()==HallPage.Modes)PreviousPage();
                    else Navigate(HallPage.Modes);
                    return;
                }
            }
            else
            {
                var map=new Rect(left.x,r.y,left.width*.55f-5,r.height);
                if(DeployButton(map,GameSummary()+"   ›")){Navigate(HallPage.Rules);return;}
                var side=new Rect(map.xMax+6,r.y,left.xMax-map.xMax-6,r.height);
                if(FixedLineup)
                {
                    if(DeckTab(side,"调整固定阵容"))Navigate(HallPage.Rules);
                }
                else DrawTeamSwitch(side);
            }
            var profile=rules?null:RosterHero(ProfileId);
            if(profile?.unavailable==true)
            {
                bool trial=profile.id=="theresis" || profile.id=="duke234";
                bool canPlay=profile.id=="amiya" || trial;
                bool back=canPlay?DeployButton(secondary,"返回出战干员"):SkyCommand(primary,"返回出战干员");
                if(back)
                {
                    inspectedHero=null;
                    pickDetails=false;
                    profileForm=profileSkill=profileSection=0;
                    dossierScroll=Vector2.zero;
                    return;
                }
                if(profile.id=="amiya")
                {
                    if(SkyCommand(primary,"试用阿米娅"))TryAmiya();
                }
                else if(trial)
                {
                    if(SkyCommand(primary,"挑战"+profile.name))
                    {
                        inspectedHero=null;
                        SelectTrial(profile.id=="duke234");
                    }
                }
                return;
            }
            if(rules && HallButton(secondary,"保存规则",HallInk,Color.white,14))
            {
                FinishRules(true);
                PreviousPage();
                return;
            }
            if(!rules && DeployButton(secondary,"干员试炼"))
            {
                GUI.FocusControl(null);
                media?.StopSelection();
                trialPrompt=true;
                return;
            }
            string text=collection?"确认出战":options.draft?"开始禁选":FixedLineup?"开始演习":
                rules?"选择干员":options.hexMode?"开始海克斯":options.training?"开始训练":"开始对战";
            if(!HallButton(primary,text+"   ›",HallOrange,Color.white,16))return;
            if(rules)FinishRules(true);
            if(collection)
            {
                if(profile==null || profile.unavailable)return;
                if(options.hero!=profile.id)options.scrim=null;
                options.hero=profile.id;
                previewHero=null;
                SaveSelection();
                PreviousPage();
            }
            else if(rules && !options.draft && !FixedLineup)
            {
                if(hallParents.Count!=0 && hallParents.Peek()==HallPage.Pick)PreviousPage();
                else Navigate(HallPage.Pick);
            }
            else if(options.hexMode)LaunchHex254();
            else LaunchDeployment(false);
        }
    }
}
