#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.Globalization;
using UnityEngine;

namespace AshLan
{
    // PC offline training. All values are held in this match's UI state.
    public sealed partial class LanClient
    {
        const int PracticeHeight27=282;
        static readonly string[] PracticeTabs27={"资源与战场","训练假人","普攻节奏","伤害统计"};
        sealed class PracticePanel27
        {
            internal readonly PracticeDraft27 draft=new PracticeDraft27();
            internal string hero,requested,mode,selected,team,level,gold="1000",cost="100";
            internal int tab,seenLevel,count;
            internal string interval="",windup="",protect="",note="";
            internal float seenInterval=-1;
            internal int seenWindup=-1,seenProtect=-1;
            internal bool mini=true,editing,selectNext,advanced;
            internal int focus;
            internal double nextUpdate;
            internal string title,body,types;

            internal void Select(PracticeDummy27 row)
            {
                selected=row?.id;
                draft.Read(row);
            }

            internal void Sync(PracticeReport27 p,Unit me)
            {
                if(p?.enabled!=true || p.dummies==null)return;
                if(p.dummies.Length>count && selectNext)
                {
                    Select(p.dummies[p.dummies.Length-1]);
                    selectNext=false;
                }
                else if(selected!=null && p.Find(selected)<0)
                    Select(p.dummies.Length==0?null:p.dummies[0]);
                count=p.dummies.Length;
                if(!p.detail || me==null)return;
                if(seenLevel!=me.level){seenLevel=me.level;level=me.level.ToString();}
                if(p.heroes?.Length>0 && Array.IndexOf(p.heroes,hero)<0)hero=p.heroes[0];
                if(p.interval?.hero==hero && seenInterval!=p.interval.configuredBaseSeconds)
                {
                    seenInterval=p.interval.configuredBaseSeconds;
                    interval=seenInterval.ToString("0.######",CultureInfo.InvariantCulture);
                }
                if(p.timing?.hero==hero && (seenWindup!=p.timing.windupMs || seenProtect!=p.timing.protectMs))
                {
                    seenWindup=p.timing.windupMs;seenProtect=p.timing.protectMs;
                    windup=seenWindup.ToString();protect=seenProtect.ToString();
                }
            }
        }
        PracticePanel27 practiceUi27;
        bool PracticePanelVisible27 => practiceUi27!=null && PracticeReady27;

        void PracticeSync27(Unit me)
        {
            if(Event.current.type!=EventType.Repaint || !PracticeReady27)return;
            var ui=practiceUi27??(practiceUi27=new PracticePanel27{hero=me?.hero??options.hero,team=options.team});
            ui.Sync(localView.practice27,me);
            string mode=ui.mode==null?"open":tactics?"detail":"compact";
            if(ui.mode==mode && (mode!="detail" || ui.requested==ui.hero))return;
            if(!PracticeSend27(new PracticeCommand27{type="practiceView27",op=mode,hero=ui.hero}))return;
            ui.requested=ui.hero;ui.mode=mode;
        }

        bool PracticeSubmit27(PracticeCommand27 c,string invalid="请检查数值范围或目标")
        {
            var ui=practiceUi27;
            if(ui==null)return false;
            bool sent=PracticeSend27(c);
            ui.note=sent?"指令已提交，请以本局状态为准":invalid;
            if(sent && c.action=="dummyAdd")ui.selectNext=true;
            if(tactics)releasePanelFocus=true;
            ui.editing=false;
            return sent;
        }

        void PracticePlace27(Point point)
        {
            var ui=practiceUi27;
            if(!PracticeSubmit27(ui.draft.Dummy(localView.practice27,"dummyAdd",null,point.x,point.z)))
            {
                cooldownTip=ui.note;cooldownTipUntil=Time.unscaledTime+1.4f;
            }
        }

        void PracticeField27(Rect r,string label,ref string value,int length=9)
        {
            var ui=practiceUi27;
            var box=new Rect(r.x+52,r.y,r.width-52,r.height);
            BattleLabel(new Rect(r.x,r.y,52,r.height),label,tacticLabel,PrtsPale);
            string id="practice27."+ui.tab+"."+ui.focus++;
            bool focused=GUI.GetNameOfFocusedControl()==id;
            DeployFill(box,PrtsBlack);
            DeployFill(new Rect(box.x,box.yMax-2,box.width,2),focused?PrtsCyan:BattleDim);
            GUI.SetNextControlName(id);
            value=GUI.TextField(box,value??"",length,tacticLabel);
        }

        static Rect PracticeCell27(float width,float top,int row,int col,int span=1)
        {
            float step=(width-14)/6;
            return new Rect(10+step*col,top+43+row*36,span*step-6,30);
        }

        static readonly string[] LabKeys109={"01","02","03","04"};
        static readonly string[] LabEn109={"FIELD SETUP","TARGETS","ATTACK TIMING","DAMAGE REPORT"};
        static readonly string[] LabNotes109={"设置仅在本局生效","调整耐久与防御属性","按干员单独设置","按有效战斗时间统计"};
        GUIStyle tacticText,tacticLabel;
        GUIStyle labTitle109,labValue109,labQuiet109;
        void DrawConsole109(float width,float height,Unit me)
        {
            InitPrts();
            var ui=practiceUi27;
            if(labTitle109==null){
                tacticText=TerminalText(12,Color.white,true);
                tacticLabel=TerminalText(11,Color.white,true,TextAnchor.MiddleCenter);
                labTitle109=TerminalText(16,Color.white,true);
                labValue109=TerminalText(17,Color.white,true);
                labQuiet109=TerminalText(10,PrtsPale,false,TextAnchor.MiddleRight);
            }
            float w=Mathf.Min(width-36,798),x=Mathf.Round((width-w)*.5f);
            float h=PracticeHeight27-4;
            float y=Mathf.Max(39,Mathf.Floor((height-h-58)*.5f)-5);
            DeployFill(new Rect(0,34,width,height-34),PrtsBlack);
            PrtsShade(new Rect(0,34,width,height-34),new Color32(50,59,64,150));
            GUI.Label(new Rect(x,y,54,39),"PRTS",prLogo);
            DeployFill(new Rect(x,y+31,43,2),PrtsCyan);
            GUI.Label(new Rect(x+54,y+1,150,21),"训练面板",labTitle109);
            GUI.Label(new Rect(x+54,y+21,154,15),"COMBAT  /  TRAINING",prSub);
            if(BattleButton(new Rect(x+w-248,y+3,94,32),"战术指令"))
            {
                ui.advanced=false;ui.editing=false;GUI.FocusControl(null);
            }
            DeployFill(new Rect(x+w-143,y+10,32,19),PrtsPale);
            GUI.Label(new Rect(x+w-143,y+10,32,19),"Esc",prLight);
            if(BattleButton(new Rect(x+w-104,y+3,104,32),"返回战场",true))
                SwitchPanel(BattlePanel.None);
            y+=47;
            const int nav=142;
            var rail=new Rect(x,y,nav,h);
            DeployFill(rail,new Color32(25,29,33,249));
            PrtsShade(new Rect(x,y,nav,58),new Color32(29,156,200,80),true);
            if(Event.current.type==EventType.Repaint)
            {
                var tex=media.VisibleIcon(me.hero);
                if(tex!=null)GUI.DrawTexture(new Rect(x+5,y+4,50,50),tex,ScaleMode.ScaleAndCrop);
            }
            GUI.Label(new Rect(x+61,y+6,nav-62,23),BattleHero(me.hero)?.name??me.hero,tacticText);
            BattleLabel(new Rect(x+61,y+27,nav-62,21),"Lv. "+me.level,prName,PrtsCyan);
            for(int i=0;i<4;i++)
            {
                var slot=new Rect(x,y+66+41*i,nav,38);
                if(GUI.Button(slot,GUIContent.none,GUIStyle.none))
                {
                    ui.tab=i;ui.note="";ui.editing=false;GUI.FocusControl(null);
                }
                bool active=ui.tab==i;
                var ink=active?Ink:Color.white;
                DeployFill(slot,active?PrtsPale:slot.Contains(Event.current.mousePosition)?BattleHover:PrtsGrey);
                if(active)DeployFill(new Rect(slot.x,slot.y,4,38),PrtsCyan);
                BattleLabel(new Rect(x+8,slot.y,26,38),LabKeys109[i],tacticLabel,active?Ink:PrtsCyan);
                BattleLabel(new Rect(x+41,slot.y,91,38),PracticeTabs27[i],tacticText,ink);
            }
            DeployFill(new Rect(x+12,y+h-24,5,5),PrtsCyan);
            BattleLabel(new Rect(x+24,y+h-34,nav-30,24),"单机训练  /  本局",prName,PrtsPale);
            float content=w-nav-9;
            GUI.BeginGroup(new Rect(x+nav+9,y,content,h));
            DrawPractice27(content,-2,me);
            GUI.EndGroup();
        }

        void DrawPractice27(float width,float y,Unit me)
        {
            var ui=practiceUi27;
            var p=localView.practice27;
            DeployFill(new Rect(0,y+2,width,PracticeHeight27-4),new Color32(33,38,43,255));
            DeployFill(new Rect(0,0,width,35),new Color32(47,54,61,255));
            DeployFill(new Rect(0,0,3,35),PrtsCyan);
            BattleLabel(new Rect(12,y+2,105,35),PracticeTabs27[ui.tab],labTitle109,Color.white);
            BattleLabel(new Rect(110,y+3,161,35),LabEn109[ui.tab],prSub,PrtsCyan);
            BattleLabel(new Rect(width-225,y+2,213,35),LabNotes109[ui.tab],labQuiet109,PrtsPale);
            if(p?.enabled!=true || !p.detail || p.limits==null || p.dummies==null)
            {
                BattleLabel(new Rect(12,y+52,width-24,28),"正在读取离线训练设置",tacticText,PrtsPale);
                return;
            }
            ui.focus=0;
            Rect Cell(int row,int col=0,int span=1)=>PracticeCell27(width,y,row,col,span);
            void Label(int row,int col,int span,string text)=>BattleLabel(Cell(row,col,span),text,row==5?prName:tacticText,row==5?new Color32(189,200,210,255):PrtsPale);
            int at=p.Find(ui.selected);
            var target=at<0?null:p.dummies[at];
            if(ui.tab==0)
            {
                var cost=localView.cost;
                float funds=ui.team=="A"?cost?.A??0:cost?.E??0;
                Label(0,0,6,$"本人  Lv.{me.level}      源石锭  {me.gold:0}      {(ui.team=="A"?"蓝方":"红方")}费用  {funds:0} / {p.limits.teamCost}      可撤销  {p.undo}");
                PracticeField27(Cell(1,0,2),"等级",ref ui.level,2);
                void Level(string value)=>PracticeSubmit27(PracticeCommand27.Amount("level",null,value,null,18));
                if(BattleButton(Cell(1,2),"−1"))Level((me.level-1).ToString());
                if(BattleButton(Cell(1,3),"设置",true))Level(ui.level);
                if(BattleButton(Cell(1,4),"+1"))Level((me.level+1).ToString());
                if(BattleButton(Cell(1,5),"18 级"))Level("18");
                void Wallet(int row,string action,ref string text,string team,int limit)
                {
                    PracticeField27(Cell(row,0,2),action=="gold"?"源石锭":"费用",ref text,7);
                    string op=null;
                    if(BattleButton(Cell(row,2),"增加"))op="add";
                    if(BattleButton(Cell(row,3),"扣除"))op="subtract";
                    if(BattleButton(Cell(row,4),"设置",true))op="set";
                    if(BattleButton(Cell(row,5),"归零"))op="zero";
                    if(op!=null)PracticeSubmit27(PracticeCommand27.Amount(action,op,text,team,limit));
                }
                Wallet(2,"gold",ref ui.gold,me.team,p.limits.gold);
                Wallet(3,"teamCost",ref ui.cost,ui.team,p.limits.teamCost);
                if(BattleButton(Cell(4,0,2),"费用阵营  ·  "+(ui.team=="A"?"蓝方":"红方")))ui.team=ui.team=="A"?"E":"A";
                if(BattleButton(Cell(4,2,2),"清场小兵"))PracticeSubmit27(PracticeCommand27.Clear(false,localView.training176.controls));
                if(BattleButton(Cell(4,4,2),"清场野怪"))PracticeSubmit27(PracticeCommand27.Clear(true,localView.training176.controls),"请先在战术指令中关闭野区");
                Label(5,0,6,me.autoEquip171
                    ? "自动购买已开启，到账后可能立即买装备。可在商店关闭。清空野怪前请先关闭野区。"
                    : "在战术指令中关闭野区后，可清空现有野怪。重新开启可刷新野区。");
            }
            else if(ui.tab==1)
            {
                Label(0,0,2,$"已放置  {p.dummies.Length} / {p.limits.dummies}");
                if(BattleButton(Cell(0,2),"< 上个"))SelectDummy(-1);
                if(BattleButton(Cell(0,3),"下个 >"))SelectDummy(1);
                if(BattleButton(Cell(0,4,2),"载入当前属性") && target!=null)ui.Select(target);
                var draft=ui.draft;
                PracticeField27(Cell(1,0,3),"生命",ref draft.hp,8);
                PracticeField27(Cell(1,3,3),"护盾",ref draft.shield,12);
                PracticeField27(Cell(2,0,3),"物防",ref draft.armor);
                PracticeField27(Cell(2,3,3),"技抗",ref draft.mr);
                if(BattleButton(Cell(3,0,2),draft.locked?"锁血靶  ·  命中回填":"耐久靶  ·  可击倒"))draft.locked=!draft.locked;
                if(BattleButton(Cell(3,2,2),"在身前添加",true))PracticeSubmit27(draft.Ahead(p,me,activeMap),"检查假人数与属性范围");
                if(BattleButton(Cell(3,4,2),"修改所选假人"))PracticeSubmit27(draft.Dummy(p,"dummyUpdate",ui.selected));
                Label(4,0,4,target==null?"选择上个或下个以载入假人":$"假人 {at+1}   {target.hp:0}/{target.maxHp:0}    护盾 {target.shield:0.#}    {(target.alive?"在场":"已击倒")}");
                if(BattleButton(Cell(4,4,2),"移除所选假人"))PracticeSubmit27(draft.Dummy(p,"dummyRemove",ui.selected),"请先选择假人");
                Label(5,0,6,"生命 1–1000 万，护盾 0–1000 万，双抗 0–1000。菜单点地放置沿用这里的数值。");
            }
            else if(ui.tab==2)
            {
                var a=p.interval;var t=p.timing;
                if(BattleButton(Cell(0,0),"< 上位"))SelectHero(-1);
                if(BattleButton(Cell(0,1),"下位 >"))SelectHero(1);
                if(BattleButton(Cell(0,2),"当前干员"))PickHero(me.hero);
                Label(0,3,3,ui.hero==a?.hero?a.name:ui.hero==t?.hero?t.name:"正在读取干员数据");
                if(ui.hero==a?.hero)
                {
                    PracticeField27(Cell(1,0,2),"秒/次",ref ui.interval,8);
                    if(BattleButton(Cell(1,2),"应用",true))PracticeSubmit27(PracticeCommand27.Interval(p,ui.hero,"set",ui.interval),"基础间隔应为 0.1–5 秒");
                    if(BattleButton(Cell(1,3),"还原本位"))PracticeSubmit27(PracticeCommand27.Interval(p,ui.hero,"reset",null));
                    if(BattleButton(Cell(1,4,2),"还原全部间隔"))PracticeSubmit27(PracticeCommand27.Interval(p,ui.hero,"resetAll",null));
                    string effective=a.derivedSeconds>0?a.derivedSeconds.ToString("0.###")+" 秒":"未在场";
                    Label(2,0,6,$"默认 {a.defaultBaseSeconds:0.###} 秒     基础 {a.configuredBaseSeconds:0.###} 秒     实际 {effective}     支持 0.1–5 秒");
                }
                if(ui.hero==t?.hero)
                {
                    PracticeField27(Cell(3,0,2),"前摇",ref ui.windup,3);
                    PracticeField27(Cell(3,2,2),"保护",ref ui.protect,3);
                    if(BattleButton(Cell(3,4),"应用",true))PracticeSubmit27(PracticeCommand27.Timing(p,ui.hero,"set",ui.windup,ui.protect),"前摇 0–600 毫秒，末段保护 0–150 毫秒");
                    if(BattleButton(Cell(3,5),"还原"))PracticeSubmit27(PracticeCommand27.Timing(p,ui.hero,"reset",null,null));
                    Label(4,0,6,$"前摇 0–600 毫秒，填 0 沿用默认 {t.defaultWindupMs} 毫秒。末段保护 0–150 毫秒。");
                    Label(5,0,6,"本局按干员种类生效，训练伙伴使用同一干员时也会受到影响。");
                }
            }
            else
            {
                if(BattleButton(Cell(0,0),"本人累计",at<0))ui.selected=null;
                if(BattleButton(Cell(0,1),"< 上个"))SelectDummy(-1);
                if(BattleButton(Cell(0,2),"下个 >"))SelectDummy(1);
                if(TacticalToggle(Cell(0,3,3),"战场 DPS 小窗",ui.mini))ui.mini=!ui.mini;
                var row=at<0?p.own:target.stats;
                void Data109(int rowIndex,int col,string title,float amount,Color ink)
                {
                    Rect r=Cell(rowIndex,col,2);r.height=65;
                    DeployFill(r,new Color32(25,30,34,255));
                    DeployFill(new Rect(r.x,r.y,2,18),ink);
                    BattleLabel(new Rect(r.x+9,r.y+3,r.width-18,23),title,prName,PrtsPale);
                    BattleLabel(new Rect(r.x+9,r.y+24,r.width-18,34),amount.ToString("0.#"),labValue109,ink);
                }
                Data109(1,0,(at<0?"本人":"假人 "+(at+1))+"  /  有效伤害",row?.total??0,Color.white);
                Data109(1,2,"每秒伤害  /  DPS",row?.dps??0,PrtsCyan);
                Data109(1,4,$"命中 {row?.hitCount??0} 次  /  耗时 (秒)",row?.effectiveSeconds??0,Color.white);
                Data109(3,0,"物理伤害",row?.physical??0,BattleGold);
                Data109(3,2,"源石技艺伤害",row?.arts??0,new Color32(148,189,254,255));
                Data109(3,4,$"真实伤害   ·   护盾吸收 {row?.shieldAbsorbed??0:0.#}",row?.@true??0,Color.white);
                Label(5,0,6,"停手 2 秒后暂停计时。护盾吸收独立统计，锁血靶按实际扣血计入有效伤害。");
            }
            ui.editing=GUI.GetNameOfFocusedControl()?.StartsWith("practice27.",StringComparison.Ordinal)==true;
            BattleLabel(new Rect(10,y+258,width-20,20),ui.note,tacticLabel,BattleGold);

            void SelectDummy(int step)
            {
                int n=p.dummies.Length;
                if(n!=0)ui.Select(p.dummies[at<0?(step>0?0:n-1):(at+step+n)%n]);
            }
            void PickHero(string hero)
            {
                ui.hero=hero;ui.seenInterval=-1;ui.seenWindup=ui.seenProtect=-1;
            }
            void SelectHero(int step)
            {
                if(p.heroes==null || p.heroes.Length==0)return;
                int index=Math.Max(0,Array.IndexOf(p.heroes,ui.hero));
                PickHero(p.heroes[(index+step+p.heroes.Length)%p.heroes.Length]);
            }
        }

        Rect PracticeBounds27(Rect mini,Rect dock)
        {
            if(practiceUi27?.mini!=true || localView.practice27?.enabled!=true || !PracticeReady27 || dockMenu || largeMini)return default;
            var frame=battlefield.FrameReadout;
            float y=Mathf.Max(Mathf.Max(mini.yMax+22,frame.yMax+4),DesktopReinforcements(mini).yMax+4);
            var panel=new Rect(mini.x,y,192,63);
            return panel.yMax+8<=dock.y?panel:default;
        }

        void PracticeMini27(Rect bounds)
        {
            if(bounds.width<=0 || Event.current.type!=EventType.Repaint)return;
            InitPrts();
            var ui=practiceUi27;
            if(Time.unscaledTimeAsDouble>=ui.nextUpdate)
            {
                ui.nextUpdate=Time.unscaledTimeAsDouble+.12;
                var p=localView.practice27;
                int i=p.Find(ui.selected);
                var stats=i<0?p.own:p.dummies[i].stats;
                ui.title=$"训练    /    {(i<0?"本人累计":"假人 "+(i+1))}     DPS  {stats?.dps??0:0.#}";
                ui.body=$"有效  {stats?.total??0:0.#}      耗时  {stats?.effectiveSeconds??0:0.#} 秒";
                ui.types=$"物 {stats?.physical??0:0}   技 {stats?.arts??0:0}   真 {stats?.@true??0:0}";
            }
            DeployFill(bounds,DockTint);
            DeployFill(new Rect(bounds.x,bounds.y,2,bounds.height),PrtsCyan);
            BattleLabel(new Rect(bounds.x+8,bounds.y+2,180,19),ui.title,prName,BattleGold);
            BattleLabel(new Rect(bounds.x+8,bounds.y+22,180,18),ui.body,prName,Color.white);
            BattleLabel(new Rect(bounds.x+8,bounds.y+40,180,18),ui.types,prName,PrtsPale);
        }
    }
}
#endif
