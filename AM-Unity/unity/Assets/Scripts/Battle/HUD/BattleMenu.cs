using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        enum MatchLayout { Classic, Sidebar, Spacious }
        NumberCaption menuWealth;
        MatchLayout matchLayout=MatchLayout.Sidebar;
        static readonly string[] LayoutNames={"经典浮层","深色侧栏","舒展布局"};
        static readonly string[] LayoutLetters={"A","B","C"};
        bool DarkLayout=>matchLayout==MatchLayout.Sidebar;
        bool LargeLayout=>matchLayout==MatchLayout.Spacious;
        static readonly Color PanelNavy=new Color32(15,34,48,255);
        static readonly Color PanelCyan=new Color32(0,196,232,255);
        static readonly Color PanelTeal=new Color32(0,95,121,255);
        static readonly Color PanelOrange=new Color32(234,82,9,255);
        Color LayoutCanvas=>DarkLayout?new Color32(9,22,32,254):LargeLayout?new Color32(229,238,236,255):new Color32(224,233,239,255);
        Color LayoutPaper=>DarkLayout?new Color32(23,44,59,255):Color.white;
        Color LayoutTile=>DarkLayout?new Color32(38,64,81,255):new Color32(231,239,243,255);
        Color LayoutInk=>DarkLayout?Ivory:PanelNavy;
        Color LayoutSub=>DarkLayout?new Color32(179,202,218,255):new Color32(62,84,104,255);
        Color LayoutAccent=>DarkLayout?PanelCyan:PanelTeal;
        Color LayoutLine=>DarkLayout?new Color32(60,89,109,255):new Color32(190,210,220,255);
        Color LayoutDanger=>DarkLayout?new Color32(255,149,124,255):new Color32(178,54,37,255);

        void LayoutSelector(Rect area,bool full)
        {
            float step=(area.width+3)/3;
            for(int i=0;i<3;i++)
            {
                var cell=new Rect(area.x+step*i,area.y,step-3,area.height);
                bool on=(int)matchLayout==i;
                if(GUI.Button(cell,GUIContent.none,GUIStyle.none) && !on)
                {
                    matchLayout=(MatchLayout)i;
                    PlayerPrefs.SetInt(HallPref("matchLayout"),i);
                    PlayerPrefs.Save();
                    UiSound(UiCue.Confirm);
                }
                DeployFill(cell,on?PanelTeal:SkyOver(cell)?new Color32(56,85,104,255):new Color32(34,54,70,255));
                if(on)DeployFill(new Rect(cell.x,cell.yMax-3,cell.width,3),PanelCyan);
                SkyText(cell,full?LayoutNames[i]:LayoutLetters[i],full?12:14,on?Color.white:Body);
            }
        }

        bool LayoutAction(Rect r,string label,bool primary=false,bool danger=false)
        {
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type==EventType.Repaint)
            {
                bool over=GUI.enabled && SkyOver(r);
                var color=primary?(over?new Color32(255,110,26,255):PanelOrange):
                    danger?(over?LayoutDanger:LayoutPaper):over?PanelTeal:LayoutTile;
                SlopedFill(r,primary?9:0,color);
                if((danger || primary) && r.width>130)DrawMark(new Rect(danger?r.x+3:r.xMax-22,r.center.y-8,16,16),
                    danger?Mark.Close:Mark.Chevron,danger&&!over?LayoutDanger:Color.white);
                SkyText(r,label,primary?15:13,over || primary?Color.white:danger?LayoutDanger:LayoutInk);
            }
            return hit;
        }

        readonly struct BattleMenuLayout
        {
            public readonly Rect bounds,leave,resume,close;
            readonly bool sidebar;
            readonly float pitch,rail,top,tools;
            public BattleMenuLayout(Rect safe,bool training,MatchLayout style)
            {
                sidebar=style==MatchLayout.Sidebar;
                bool wide=style==MatchLayout.Spacious;
                float w=Mathf.Min(wide?712:sidebar?682:648,safe.width-24);
                float h=Mathf.Min((wide?364:sidebar?311:342)+(training?48:0),safe.height-14);
                bounds=new Rect(Mathf.Floor(safe.center.x-w/2),Mathf.Floor(safe.center.y-h/2),w,h);
                float y=bounds.yMax-50;
                leave=new Rect(bounds.x+12,y,Mathf.Min(126,w*.23f),40);
                resume=new Rect(bounds.xMax-Mathf.Min(183,w*.275f)-12,y,Mathf.Min(183,w*.275f),40);
                close=new Rect(bounds.xMax-48,bounds.y+10,38,38);
                rail=sidebar?w*.249f:0;
                top=bounds.y+71;
                tools=training?Mathf.Min(49,(h-131)/4):0;
                pitch=(h-131-tools)/(sidebar?3:4);
            }
            public static Rect Choice(Rect r,bool right)
            {
                float w=Mathf.Min(156,r.width*.59f);
                return new Rect(r.xMax-w+(right?w*.5f+1:0),r.y+1,w*.5f-1,r.height-2);
            }

            public Rect Cell(int row,int column,int count)
            {
                float x=bounds.x+13;
                float w=bounds.width-26;
                if(row==0 && sidebar)
                {
                    float stride=pitch*3/count;
                    return new Rect(x,top+stride*column,rail-10,stride-5);
                }
                if(row==3)return new Rect(x+column*(w+5)/4,top+(sidebar?3:4)*pitch,(w-15)/4,tools-5);
                if(row==0)return new Rect(x+column*(w+6)/count,top,(w+6)/count-6,pitch-6);
                float step=(w-rail+12)/2;
                return new Rect(x+rail+(row-1)*step,top+pitch*((sidebar?0:1)+column),step-12,pitch-5);
            }
        }

        BattleMenuLayout MenuGeometry(Rect safe,bool training)=>new BattleMenuLayout(safe,training,matchLayout);
        bool BattleShortcut(Rect r,string caption,string key,Mark symbol)
        {
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type!=EventType.Repaint)return hit;
            bool over=SkyOver(r);
            bool dark=DarkLayout || LargeLayout || over;
            var fg=dark?Color.white:PanelNavy;
            DeployFill(r,over?PanelTeal:LargeLayout?PanelNavy:LayoutTile);
            DrawMark(new Rect(r.x+10,r.center.y-9,18,18),symbol,dark?PanelCyan:PanelTeal);
            bool shortcut=!TouchInterface && key!=null && r.width>120;
            SkyText(new Rect(r.x+35,r.y,r.width-(shortcut?71:38),r.height),caption,LargeLayout?14:13,fg,LeftText);
            if(shortcut)
            {
                var cap=new Rect(r.xMax-36,r.center.y-10,28,20);
                DeployFill(cap,dark?Opacity(Color.white,.12f):Color.white);
                SkyText(cap,key,11,fg);
            }
            return hit;
        }

        bool MenuOption(Rect r,string label,string left,string right,bool second)
        {
            float w=Mathf.Min(156,r.width*.59f);
            SkyText(new Rect(r.x+4,r.y,r.width-w-6,r.height),label,LargeLayout?14:13,LayoutInk,LeftText);
            var a=BattleMenuLayout.Choice(r,false);
            var b=BattleMenuLayout.Choice(r,true);
            bool change=GUI.Button(a,GUIContent.none,GUIStyle.none) && second;
            change|=GUI.Button(b,GUIContent.none,GUIStyle.none) && !second;
            if(Event.current.type==EventType.Repaint)
            {
                for(int i=0;i<2;i++)
                {
                    Rect cell=i==0?a:b;
                    bool on=second==(i==1);
                    DeployFill(cell,on?PanelTeal:SkyOver(cell)?LayoutLine:LayoutTile);
                    var text=cell;
                    if(on)
                    {
                        DeployFill(new Rect(cell.x,cell.yMax-3,cell.width,3),PanelCyan);
                        if(LargeLayout && cell.width>=73)
                        {
                            DrawMark(new Rect(cell.xMax-16,cell.center.y-6,12,12),Mark.Check,Color.white);
                            text.width-=10;
                        }
                    }
                    SkyText(text,i==0?left:right,cell.width<60?11:12,on?Color.white:LayoutInk);
                }
            }
            return change;
        }

        void DrawBattleMenu(Rect screen,Unit me,ContentEntry hero)
        {
            PrepareDock();
            DeploymentStyles();
            if(TouchInterface && buttonDraft!=null)
            {
                DrawButtonEdit(screen,MobileSafe(screen));
                return;
            }
            var layout=MenuGeometry(MobileSafe(screen),options.training);
            var r=layout.bounds;
            var x=r.x+13;
            DeployFill(screen,new Color32(6,14,24,177));
            DeployFill(new Rect(r.x+3,r.y+5,r.width,r.height),Opacity(DeepBlue,.42f));
            DeployFill(r,LayoutPaper);
            DeployFill(new Rect(r.x,r.y,r.width,63),PanelNavy);
            DeployFill(new Rect(r.x,r.y,4,63),PanelCyan);
            SkyText(new Rect(x,r.y+6,109,16),"IN-GAME MENU",10,Frost,LeftText);
            SkyText(new Rect(x,r.y+21,110,34),"对局菜单",21,Ivory,LeftText);
            DrawDockStatus(x+105,r.y+4,me,hero);
            string hint=null;
            if(r.width>=570)DrawDockEquipment(x+277,r.y+7,me,ref hint);
            float start=r.width>=570?x+361:x+271;
            var status=new Rect(start,r.y+7,layout.close.x-start-5,24);
            SkyText(status,LiveNetworkMatch?"联机对局仍在进行":options.training?"训练已暂停":"单人对局已暂停",12,LiveNetworkMatch?Gilt:Ivory);
            status.y+=23;
            SkyText(status,hint??(clockText+"    /    "+menuWealth.Get((int)(me?.gold??0),""," 源石锭")),11,Frost);
            if(UtilityButton(layout.close,Mark.Close) || MenuEscape())
            {
                if(MenuEscape())Event.current.Use();
                SwitchPanel(BattlePanel.None);
                return;
            }
            int count=CanMonitor?4:3;
            if(BattleShortcut(layout.Cell(0,0,count),"查看战绩","Tab",Mark.Squad))SwitchPanel(BattlePanel.Score);
            if(BattleShortcut(layout.Cell(0,1,count),"装备商店",MouseScheme?"P":"B",Mark.Loadout))SwitchPanel(BattlePanel.Store);
            if(BattleShortcut(layout.Cell(0,2,count),localView.cost==null?"战术面板":"战术与兵线",localView.cost==null?null:"L",Mark.Target))
                SwitchPanel(BattlePanel.Tactics);
            if(CanMonitor && BattleShortcut(layout.Cell(0,3,4),"网络状况","F8",Mark.Eye))SwitchPanel(BattlePanel.Network);
            if(MenuOption(layout.Cell(1,0,2),"游戏声音","开启","关闭",soundMuted))ToggleSound();
            if(MenuOption(layout.Cell(1,1,2),"战斗特效","标准","精简",LessFlash))ChooseEffects(!LessFlash);
            if(TouchInterface)
            {
                if(MenuOption(layout.Cell(2,0,3),"移动摇杆","固定","跟随",!mobileTouches.FixedStick))ToggleStick();
                if(MenuOption(layout.Cell(2,1,3),"技能轮盘","标准","紧凑",mobileTouches.CompactAim))ToggleAimRadius();
                if(MenuOption(layout.Cell(2,2,3),"镜头速度","标准","快速",fastTouchPan))ToggleTouchPanSpeed();
                if(LayoutAction(layout.Cell(1,2,3),"自定义按键"))BeginButtonEdit();
            }
            else
            {
                if(MenuOption(layout.Cell(2,0,3),"移动方式","键盘","鼠标",MouseScheme))SaveControls(MouseScheme?"ark":"lol");
                if(MenuOption(layout.Cell(2,1,3),"镜头模式","跟随","自由",FreeCamera))SelectCameraMode(!FreeCamera);
                if(MenuOption(layout.Cell(2,2,3),"施法方式","松键施放","点击确认",!CastOnRelease))ChooseCastMode(!CastOnRelease);
#if UNITY_STANDALONE_WIN && ASH_BALANCE_TRAINING && !UNITY_EDITOR
                if (LayoutAction(layout.Cell(1,2,3),"调参网页 · F9")) OpenTrainingPage(true);
#else
                SkyText(layout.Cell(1,2,3),"Esc   /   返回战场",12,LayoutSub,LeftText,false);
#endif
            }
            if(options.training)
            {
                if(LayoutAction(layout.Cell(3,0,4),"放置假人"))Aim("training176",0);
                if(LayoutAction(layout.Cell(3,1,4),"升至 18 级"))Order(new BattleOrder{type="training176",action="level",value=18});
                if(LayoutAction(layout.Cell(3,2,4),"+3000 源石锭"))Order(new BattleOrder{type="training176",action="gold",op="add",value=3000});
                if(LayoutAction(layout.Cell(3,3,4),"回复状态"))Order(new BattleOrder{type="training176",action="restore"});
            }
            DeployFill(new Rect(x,r.yMax-58,r.width-26,1),LayoutLine);

            if(LayoutAction(layout.leave,options.training?"结束训练":nativeRoom?.Host==true?"解散房间":"离开对局",false,true))
            {
                RequestBattleExit();
                return;
            }
            LayoutSelector(new Rect(layout.leave.xMax+6,layout.resume.y+3,layout.resume.x-layout.leave.xMax-12,layout.resume.height-6),r.width>=560);
            if(LayoutAction(layout.resume,options.training?"继续训练":"继续对局",true))SwitchPanel(BattlePanel.None);
        }
    }
}
