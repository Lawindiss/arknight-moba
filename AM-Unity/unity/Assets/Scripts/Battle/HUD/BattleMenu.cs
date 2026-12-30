using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // The menu is a separate input surface. Nothing here overlaps a
        // persistent field control, and only the bottom left opens a prompt.
        readonly struct BattleMenuLayout
        {
            public readonly Rect bounds,leave,resume,close;
            public readonly float step;
            public BattleMenuLayout(Rect safe,bool training)
            {
                float width=Mathf.Min(544,safe.width-28);
                int rows=training?4:3;
                float height=Mathf.Min(195+rows*50,safe.height-16);
                step=(height-195)/rows;
                bounds=new Rect(Mathf.Floor(safe.center.x-width/2),Mathf.Floor(safe.center.y-height/2),width,height);
                leave=new Rect(bounds.x+20,bounds.yMax-60,128,42);
                resume=new Rect(bounds.xMax-192,bounds.yMax-60,172,42);
                close=new Rect(bounds.xMax-47,bounds.y+1,45,43);
            }

            public Rect Cell(int row,int column,int count)
            {
                float w=(bounds.width-32)/count;
                return new Rect(bounds.x+20+w*column,bounds.y+117+step*row,w-8,step-9);
            }
        }

        bool BattleShortcut(Rect area,string caption,string key)
        {
            bool click=GUI.Button(area,GUIContent.none,GUIStyle.none);
            if(Event.current.type!=EventType.Repaint)return click;
            DeployFill(area,SkyOver(area)?Line:Paper);
            var text=new Rect(area.x+11,area.y,area.width-(TouchInterface?34:46),area.height);
            var size=Mathf.Min(13,Mathf.FloorToInt(text.width/caption.Length));
            SkyText(text,caption,size,Ivory,LeftText);
            if(TouchInterface)TerminalArrow(new Vector2(area.xMax-15,area.center.y),Body,4.5f);
            else
            {
                var cap=new Rect(area.xMax-36,area.center.y-10,28,20);
                Glass(cap,Graphite,2);
                SkyText(cap,key,11,Body);
            }
            return click;
        }

        bool BattlePreference(Rect area,string label,string value)
        {
            bool click=GUI.Button(area,GUIContent.none,GUIStyle.none);
            if(Event.current.type!=EventType.Repaint)return click;
            var back=SkyOver(area)?Paper:HeaderBlue;
            DeployFill(area,back);
            var row=new Rect(area.x+11,area.y,area.width-22,area.height);
            SkyText(row,label,12,Body,LeftText,false);
            if(value==null)DrawSwitch(new Rect(row.xMax-62,row.center.y-13,62,26),!soundMuted);
            else SkyText(row,value,12,Gilt,RightText);
            return click;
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
            var layout=new BattleMenuLayout(MobileSafe(screen),options.training);
            var r=layout.bounds;
            var x=r.x+20;
            DeployFill(screen,new Color32(5,8,11,164));
            Glass(new Rect(r.x,r.y+5,r.width,r.height),Opacity(DeepBlue,.5f),3);
            DeployFill(r,BattlePaper);
            SkySurface(r);
            var title=new Rect(r.x+1,r.y+1,r.width-2,43);
            DeployFill(title,HeaderBlue);
            DrawUtilityIcon(new Vector2(x+9,title.center.y),Mark.Gear,Gilt);
            SkyText(new Rect(x+32,r.y,140,44),"局内设置",18,Ivory,LeftText);
            SkyText(new Rect(r.xMax-285,r.y,223,44),LiveNetworkMatch?"联机对局仍在进行":"单人对局已暂停",
                13,LiveNetworkMatch?Gilt:Frost,RightText,shadow:true);
            if(UtilityButton(layout.close,Mark.Close) || MenuEscape())
            {
                if(MenuEscape())Event.current.Use();
                SwitchPanel(BattlePanel.None);
                return;
            }
            DeployFill(new Rect(x,r.y+44,r.width-40,1),Bevel);
            DrawDockStatus(x-6,r.y+48,me,hero);
            string hint=null;
            DrawDockEquipment(x+179,r.y+51,me,ref hint);
            var info=new Rect(x+264,r.y+48,r.width-304,56);
            if(string.IsNullOrEmpty(hint))
            {
                SkyText(new Rect(info.x,info.y,info.width*.48f,56),clockText,15,Body);
                SkyText(new Rect(info.x+info.width*.48f,info.y,info.width*.52f,56),
                    dockGold.Get((int)(me?.gold??0),""," G"),15,Gilt,RightText);
            }
            else SkyText(info,hint,12,Gilt,RightText);
            DeployFill(new Rect(x,r.y+106,r.width-40,1),DockLine);
            int count=CanMonitor?4:3;
            if(BattleShortcut(layout.Cell(0,0,count),"查看战绩","Tab"))SwitchPanel(BattlePanel.Score);
            if(BattleShortcut(layout.Cell(0,1,count),"装备商店",MouseScheme?"P":"B"))SwitchPanel(BattlePanel.Store);
            if(BattleShortcut(layout.Cell(0,2,count),localView.cost==null?"战术面板":"战术与兵线","L"))
                SwitchPanel(BattlePanel.Tactics);
            if(CanMonitor && BattleShortcut(layout.Cell(0,3,4),"网络状况","F8"))SwitchPanel(BattlePanel.Network);
            if(BattlePreference(layout.Cell(1,0,2),"游戏声音",null))ToggleSound();
            if(BattlePreference(layout.Cell(1,1,2),"战斗特效",LessFlash?"精简":"标准"))ChooseEffects(!LessFlash);
            if(TouchInterface)
            {
                if(BattlePreference(layout.Cell(2,0,3),"移动摇杆",mobileTouches.FixedStick?"固定":"跟随"))ToggleStick();
                if(BattlePreference(layout.Cell(2,1,3),"技能轮盘",mobileTouches.CompactAim?"紧凑":"标准"))ToggleAimRadius();
                if(BattlePreference(layout.Cell(2,2,3),"镜头速度",fastTouchPan?"快速":"标准"))ToggleTouchPanSpeed();
            }
            else
            {
                if(BattlePreference(layout.Cell(2,0,3),"移动方式",MouseScheme?"鼠标":"键盘"))SaveControls(MouseScheme?"ark":"lol");
                if(BattlePreference(layout.Cell(2,1,3),"镜头    F2",FreeCamera?"自由":"跟随"))SelectCameraMode(!FreeCamera);
                if(BattlePreference(layout.Cell(2,2,3),"施法方式",CastOnRelease?"松键施放":"点击确认"))ChooseCastMode(!CastOnRelease);
            }
            if(options.training)
            {
                const int row=3;
                if(DeployButton(layout.Cell(row,0,4),"放置假人"))Aim("training176",0);
                if(DeployButton(layout.Cell(row,1,4),"升至 18 级"))Order(new BattleOrder{type="training176",action="level",value=18});
                if(DeployButton(layout.Cell(row,2,4),"+3000 源石锭"))Order(new BattleOrder{type="training176",action="gold",op="add",value=3000});
                if(DeployButton(layout.Cell(row,3,4),"回复状态"))Order(new BattleOrder{type="training176",action="restore"});
            }
            SkyRule(new Rect(x,r.yMax-77,r.width-40,7),DockLine);
            if(LeaveButton(layout.leave,options.training?"结束训练":nativeRoom?.Host==true?"解散房间":"离开对局"))
            {
                RequestBattleExit();
                return;
            }
            if(TouchInterface && DeployButton(new Rect(layout.leave.xMax+10,layout.leave.y,
                layout.resume.x-layout.leave.xMax-20,layout.leave.height),"自定义按键"))
                BeginButtonEdit();
            if(SkyCommand(layout.resume,options.training?"继续训练":"继续对局"))SwitchPanel(BattlePanel.None);
        }
    }
}
