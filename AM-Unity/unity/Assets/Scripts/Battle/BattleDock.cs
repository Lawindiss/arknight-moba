using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // World coordinates always use the full camera. Occlusion is a separate hit test.
        const float DockWidth=684,DockHeight=56,DockGap=6;
        bool dockMenu;
        readonly GUIContent dockTip=new GUIContent();
        NumberCaption dockGold;
        struct MeterCaption
        {
            int value,limit;
            string text;
            public string Read(float current,float max)
            {
                int now=Mathf.CeilToInt(current),top=Mathf.CeilToInt(max);
                if(text==null || now!=value || top!=limit)
                {
                    value=now;limit=top;
                    text=top>0?now+" / "+top:"";
                }
                return text;
            }
        }
        MeterCaption dockHealth,dockMana;

        Rect BattleDock(Rect area)
        {
            area=MobileSafe(area);
            if(TouchInterface)return MobileBattleLayout.BattleAnchor(area);
            float height=DockHeight+(dockMenu?(options.training?68:34):0);
            float width=DockWidth;
            return new Rect(Mathf.Floor(area.center.x-width/2),area.yMax-height-DockGap,width,height);
        }

        bool WorldInput(Rect area,Vector2 point)
        {
            var dock=BattleDock(area);
            if(!area.Contains(point)||dock.Contains(point) || MobileBattleLayout.ZoomButton(BattleMini(area)).Contains(point))return false;
            if(point.y<dock.y && point.x>=dock.x && point.x<=dock.xMax && localView?.units!=null)
            {
                string self=LocalId;
                foreach(var unit in localView.units)
                    if(unit.id==self)return !BuffBounds(dock,unit).Contains(point);
            }
            return true;
        }

        static readonly Color DockEdge=new Color32(204,238,249,108);
        static readonly Color DockTint=new Color32(8,24,33,175);
        static readonly Color DockLine=new Color32(210,240,255,54);
        static readonly Color DockInk=new Color32(7,18,26,230);
        static readonly Color DockTile=new Color32(208,239,255,23);
        static readonly Color DockOver=new Color32(182,238,255,65);
        static readonly Color DockMint=new Color32(122,243,216,255);
        GUIStyle dockValue,dockName,dockTime,dockHint,dockBadge;
        string iconOwner;
        readonly string[] dockIcons=new string[3];

        void PrepareDock()
        {
            if(dockName!=null)return;
            dockName=TerminalText(12,Color.white,true);
            dockValue=TerminalText(11,Color.white,true,TextAnchor.MiddleCenter);
            dockBadge=TerminalText(12,Color.white,true,TextAnchor.MiddleCenter);
            dockTime=TerminalText(14,Color.white,true,TextAnchor.MiddleCenter);
            dockHint=TerminalText(11,Color.white,false,TextAnchor.MiddleCenter);
        }

        static void Glass(Rect r,Color color,float radius=4,float border=0)
        {
            if(Event.current.type==EventType.Repaint)
                GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,border,radius);
        }

        Texture2D OperatorSkillIcon(ContentEntry hero,int index)
        {
            if(string.IsNullOrEmpty(hero?.id))return null;
            if(iconOwner!=hero.id)
            {
                iconOwner=hero.id;
                for(int i=0;i<3;i++)dockIcons[i]="SkillIcons/"+iconOwner+"_"+i;
            }
            return media.VisibleTexture(dockIcons[index]);
        }

        void DrawTouchSkill(Rect rect,ContentEntry hero,int i)
        {
            if(Event.current.type!=EventType.Repaint)return;
            TouchDisc(rect,DockMint);
            var icon=OperatorSkillIcon(hero,i);
            if(icon!=null)GUI.DrawTexture(MobileBattleLayout.Centered(rect.center,rect.width-8),icon,
                ScaleMode.ScaleAndCrop,true,0,Color.white,0,100);
            else BattleLabel(rect,SkillKeys[i].ToString(),battleCenter,Color.white);
            float cd=CastCooldown(InputCaster(),"skill",i);
            if(cd>0)
            {
                Glass(rect,new Color32(0,10,20,176),100);
                BattleLabel(rect,Mathf.CeilToInt(cd).ToString(),battleCenter,Color.white);
            }
            if(hero?.id=="ulpian" && ReturnCaster(i)!=null)ReturnLabel(rect);
            if(hero?.id=="texas2" && i==1 && localView?.units!=null)
                foreach(var u in localView.units)
                    if(u?.id==LocalId && TexasRecast(u,localView,options.team)){ReturnLabel(rect,"再施");break;}
        }

        static bool TexasRecast(Unit caster,Snapshot view,string team) =>
            caster?.hero=="texas2" && caster.alive && caster.team==team && view!=null &&
            string.IsNullOrEmpty(view.winner) && caster.texas193?.eRecastAvailable==true &&
            caster.texas193.eRecastUntil>view.time;

        void ReturnLabel(Rect rect,string label="二段")
        {
            var strip=new Rect(rect.center.x-15,rect.center.y-7,30,14);
            Glass(strip,DockInk,3);
            BattleLabel(strip,label,dockBadge,DockMint);
        }

        bool DockAction(Rect r,string label)
        {
            bool pressed=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type!=EventType.Repaint)return pressed;
            bool hover=r.Contains(Event.current.mousePosition);
            Glass(r,hover?DockOver:DockTile);
            if(hover)Glass(r,DockEdge,4,1);
            BattleLabel(r,label,dockBadge,hover?DockMint:Color.white);
            return pressed;
        }

        void DrawDockMeter(Rect bar,float value,float max,Color color,ref MeterCaption text,float shield=0)
        {
            Glass(bar,DockInk,2);
            if(max>0 && value>0)
            {
                Battlefield.HealthSegments(value,max,shield,1.5f/bar.width,out float fraction,out float barrier);
                var fill=new Rect(bar.x,bar.y,bar.width*fraction,bar.height);
                if(barrier>0)Glass(new Rect(fill.xMax,bar.y,bar.width*barrier,bar.height),Color.white,0);
                Glass(fill,color,2);
                Glass(new Rect(fill.x,fill.y,fill.width,1),Color.Lerp(color,Color.white,.26f),1);
            }
            var number=text.Read(value,max);
            var label=new Rect(bar.x,bar.y-2,bar.width,bar.height+4);
            if(shield>0)
            {
                BattleLabel(new Rect(label.x-1,label.y,label.width,label.height),number,dockValue,DockInk);
                BattleLabel(new Rect(label.x+1,label.y,label.width,label.height),number,dockValue,DockInk);
                BattleLabel(new Rect(label.x,label.y-1,label.width,label.height),number,dockValue,DockInk);
            }
            BattleLabel(new Rect(label.x,label.y+1,label.width,label.height),number,dockValue,DockInk);
            BattleLabel(label,number,dockValue,Color.white);
        }

        void DrawDockStatus(float x,float y,Unit me,ContentEntry hero)
        {
            if(Event.current.type!=EventType.Repaint)return;
            UpdateBattleCaptions(me,hero);
            var icon=media.VisibleIcon(hero?.id);
            var frame=new Rect(x+7,y+7,42,42);
            Glass(frame,options.team=="A"?DockMint:BattleRed,4);
            if(icon!=null)GUI.DrawTexture(new Rect(frame.x+1,frame.y+1,40,40),icon,ScaleMode.ScaleAndCrop);
            float tx=x+55;
            BattleLabel(new Rect(tx,y+3,104,17),levelText,headerName?.Length>=6?dockValue:dockName,Color.white);
            if(me==null)return;
            DrawDockMeter(new Rect(tx,y+20,102,me.maxMp>0?15:29),me.hp,me.maxHp,new Color32(32,154,66,255),ref dockHealth,me.TotalShield);
            if(me.maxMp>0)DrawDockMeter(new Rect(tx,y+37,102,13),me.mp,me.maxMp,new Color32(33,113,203,255),ref dockMana);
        }

        string DrawDockSkill(Rect tile,int index,Unit me,ContentEntry hero,bool learn)
        {
            bool support=index>=3;
            int i=support?index-3:index;
            string action=support?"summon":"skill";
            float size=support?33:39;
            var iconRect=new Rect(Mathf.Round(tile.center.x-size/2),Mathf.Round(tile.center.y-size/2),size,size);
            var plus=new Rect(iconRect.xMax-14,iconRect.y-5,19,19);
            if(!support && learn && GUI.Button(plus,GUIContent.none,GUIStyle.none))
                SkillKeyDown(i,true);
            bool upgrade=!support && learn && plus.Contains(Event.current.mousePosition);
            if(GUI.Button(tile,GUIContent.none,GUIStyle.none) && !upgrade &&
                (support || !TryUlpianReturn(i)))
            {
                if(Application.isMobilePlatform && !support)Aim(action,i);
                else BattleHotkey(action,i);
            }
            if(Event.current.type!=EventType.Repaint)return null;
            string name;
            Texture2D icon;
            if(support)
            {
                string id=options.summons[i];
                int n=Array.IndexOf(summonerIds,id);
                name=n<0?id:SupportNames[n];
                icon=n<0?null:supportIcons[n]??(supportIcons[n]=media.VisibleTexture("FrontEnd/"+id));
            }
            else
            {
                name=ProfileSkillName(hero?.skills!=null && i<hero.skills.Length?hero.skills[i]:null,i);
                icon=OperatorSkillIcon(hero,i);
            }
            int rank=me?.skillLv!=null && !support && i<me.skillLv.Length?me.skillLv[i]:0;
            bool active=aiming==action && slot==i,hover=tile.Contains(Event.current.mousePosition);
            bool recast=!support && i==1 && TexasRecast(me,localView,options.team);
            float cd=CastCooldown(me,action,i);
            var description=SkillText(index,support?SummonKeys[i]:SkillKeys[i],name,cd);
            ref var caption=ref skillCaptions[index];
            var border=new Rect(iconRect.x-2,iconRect.y-2,size+4,size+4);
            Glass(border,active?BattleGold:hover?DockMint:DockEdge);
            Glass(iconRect,DockInk,3);
            if(icon!=null)GUI.DrawTexture(iconRect,icon,ScaleMode.ScaleToFit);
            if(cd>0)
            {
                Glass(iconRect,new Color32(0,10,20,170),2);
                BattleLabel(iconRect,caption.countdown,dockTime,Color.white);
            }
            else if(!support && rank==0)Glass(iconRect,new Color32(7,21,32,56),2);
            if(icon==null && cd<=0)BattleLabel(iconRect,caption.shortcut,dockTime,Color.white);
            if(!support && i==2 && UlpianRecast.Ready(me,options.team))ReturnLabel(iconRect);
            if(recast)ReturnLabel(iconRect,"再施");
            var key=new Rect(iconRect.x-4,iconRect.yMax-11,15,15);
            if(!TouchInterface)
            {
                Glass(key,active?BattleGold:DockInk,3);
                BattleLabel(key,caption.shortcut,dockBadge,active?DockInk:Color.white);
            }
            if(!support && learn)
            {
                Glass(plus,upgrade?Color.white:DockMint,4);
                BattleLabel(plus,"+",dockTime,DockInk);
            }
            if(!support && rank>0)
            {
                int bars=Mathf.Min(rank,5);
                for(int p=0;p<bars;p++)
                    DeployFill(new Rect(iconRect.xMax-5-p*6,iconRect.yMax,5,2),DockMint);
            }
            if(hover && support && cd<=0)return SummonKeys[i]+"    "+Battlefield.SummonerHelp(options.summons[i]);
            return hover?description:null;
        }

        bool DockUtility(Rect r,string label,string path,ref string hint)
        {
            bool clicked=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type!=EventType.Repaint)return clicked;
            bool hover=r.Contains(Event.current.mousePosition);
            if(hover)hint=label;
            var icon=media.VisibleTexture(path);
            Glass(r,hover?DockOver:DockTile);
            if(icon!=null)GUI.DrawTexture(new Rect(r.center.x-14,r.center.y-14,28,28),icon,ScaleMode.ScaleToFit);
            else BattleLabel(r,label,dockValue,Color.white);
            return clicked;
        }

        bool DockPair(Rect r,string text,string value,Color accent)
        {
            bool clicked=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type==EventType.Repaint)
            {
                Glass(r,r.Contains(Event.current.mousePosition)?DockOver:DockTile);
                BattleLabel(new Rect(r.x,r.y+3,r.width,18),value,dockBadge,accent);
                BattleLabel(new Rect(r.x,r.y+22,r.width,17),text,dockValue,Color.white);
            }
            return clicked;
        }

        void DrawDockMenu(Rect dock)
        {
            int count=TouchInterface?3:5;
            Rect Tool(int i)
            {
                float w=(dock.width-12)/(i<count?count:4);
                return new Rect(dock.x+6+(i<count?i:i-count)*w,dock.y+(i<count?5:38),w-3,27);
            }
            if(DockAction(Tool(0),TouchInterface?"战绩":"战绩   Tab"))SwitchPanel(BattlePanel.Score);
            if(DockAction(Tool(1),"战术"))SwitchPanel(BattlePanel.Tactics);
            if(!TouchInterface && DockAction(Tool(2),MouseScheme?"切到键盘":"切到鼠标"))
            {
                SaveControls(MouseScheme?"ark":"lol");
                dockMenu=false;
            }
            if(!TouchInterface && DockAction(Tool(3),FreeCamera?"自由镜头  F2":"跟随镜头  F2"))
            {
                SelectCameraMode(!FreeCamera);
                dockMenu=false;
            }
            if(DockAction(Tool(count-1),"退出")){ExitBattle();return;}
            if(!options.training)return;
            if(DockAction(Tool(count),"放置假人"))Aim("training176",0);
            if(DockAction(Tool(count+1),"升至 18 级"))Order(new BattleOrder{type="training176",action="level",value=18});
            if(DockAction(Tool(count+2),"+3000 金币"))Order(new BattleOrder{type="training176",action="gold",op="add",value=3000});
            if(DockAction(Tool(count+3),"回复状态"))Order(new BattleOrder{type="training176",action="restore"});
        }

        // Only called on Repaint under the opaque deployment screen. Prepare
        // the real portrait, captions and plates without dispatching input.
        void PrepareOpeningHud(Rect area)
        {
            if(openingOperator!=null)
            {
                var me=openingOperator;
                openingOperator=null;
                if(TouchInterface)DrawTouchHud(area,me,BattleHero(me.hero));
                else DrawBattleDock(BattleDock(area),me,BattleHero(me.hero));
            }
            else if(openingOverlay && localView!=null && battlefield!=null)
            {
                openingOverlay=false;
                // Repaint cannot generate orders. Warm the actual field pass,
                // including the same viewport, minimap and command overlay.
                DrawLocal(area.width,area.height);
            }
        }

        string RecallNotice(Unit me)
        {
            string bought=PurchaseReceipt(me);
            if(localView?.events==null)return bought;
            for(int i=localView.events.Length-1;i>=0;i--)
            {
                var e=localView.events[i];
                if(e.from!=me.id || localView.time-e.time>2)continue;
                if(e.type=="recallCancel")return "回城    "+(string.IsNullOrEmpty(e.reason)?"已中断":e.reason);
                if(e.type=="recallComplete")return bought==null?"已回到泉水":"已回到泉水    ·    "+bought;
            }
            return bought;
        }

        void DrawDockEquipment(float x,float y,Unit me,ref string hint)
        {
            var held=me?.items;
            if(held?.Length>0)EnsureShopCatalog();
            for(int i=0;i<6;i++)
            {
                var r=new Rect(x+i%3*25,y+i/3*25,23,23);
                var id=i<held?.Length?held[i]:null;
                var item=shopCatalog.Find(id);
                bool active=item!=null && item.use!=ShopCatalog.Use.Passive;
                if(active && GUI.Button(r,GUIContent.none,GUIStyle.none))UseShopItem(item,i,me);
                if(Event.current.type!=EventType.Repaint)continue;
                bool hover=r.Contains(Event.current.mousePosition);
                Glass(r,string.IsNullOrEmpty(id)?DockInk:BattleHover,3);
                Glass(r,hover?DockMint:active?BattleGold:DockLine,3,1);
                if(string.IsNullOrEmpty(id))continue;
                var icon=media.VisibleIcon(id);
                if(icon)GUI.DrawTexture(new Rect(r.x+1,r.y+1,21,21),icon,ScaleMode.ScaleToFit);
                if(hover)hint=(item?.entry.name??id)+(active?"    点击使用":"");
            }
        }

        void DrawBattleDock(Rect dock,Unit me,ContentEntry hero)
        {
            PrepareDock();
            float x=dock.x,y=dock.yMax-DockHeight;
            Glass(new Rect(x,dock.y+2,dock.width,dock.height),new Color32(0,8,14,36),8);
            Glass(dock,DockTint,8);
            Glass(dock,DockEdge,8,1);
            DeployFill(new Rect(x+9,dock.y+1,dock.width-18,1),DockLine);

            // Keep the main controls in the same place when the menu expands.
            if(dockMenu)
            {
                DrawDockMenu(dock);
                if(localView==null)return;
            }
            bool learn=me!=null && me.points>0;
            DrawDockStatus(x,y,me,hero);
            DeployFill(new Rect(x+163,y+9,1,38),DockLine);
            DeployFill(new Rect(x+484,y+9,1,38),DockLine);
            string hint=null;
            for(int i=0;i<5;i++)
            {
                var tile=i<3 ? new Rect(x+168+i*50,y+2,50,52) : new Rect(x+321+(i-3)*43,y+2,43,52);
                var hover=DrawDockSkill(tile,i,me,hero,learn);
                if(hover!=null)hint=hover;
            }
            var recallButton=new Rect(x+410,y+10,33,36);
            if(DockUtility(recallButton,"回城","SkillIcons/recall",ref hint))
                Order(new BattleOrder{type="recall"});
            if(hint=="回城")hint=Application.isMobilePlatform?"回城    引导 5 秒":
                MouseScheme?"回城    B    引导 5 秒":"回城    T / Y    引导 5 秒";
            bool drone=me?.hero=="silence2";
            if(DockUtility(new Rect(x+446,y+10,33,36),drone?"医疗探机":"回复",drone?"SkillIcons/drone":"SkillIcons/restore",ref hint))
                Order(new BattleOrder{type="heal"});

            DrawDockEquipment(x+489,y+3,me,ref hint);
            DeployFill(new Rect(x+566,y+9,1,38),DockLine);
            if(DockPair(new Rect(x+572,y+7,54,42),MouseScheme?"商店 P":"商店 B",
                dockGold.Get((int)(me?.gold??0),""," G"),BattleGold))SwitchPanel(BattlePanel.Store);
            if(DockPair(new Rect(x+630,y+7,47,42),dockMenu?"收起":"菜单",clockText,Color.white))
            {
                dockMenu=!dockMenu;
                if(Application.isMobilePlatform){mobileTouches.Reset(Input.touchCount>0);aiming=null;}
            }

            if(Event.current.type!=EventType.Repaint)return;
            DrawBattleHints(dock,me,hero,recallButton,hint,BuffBounds(dock,me));
        }

        void DrawBattleHints(Rect dock,Unit me,ContentEntry hero,Rect recallButton,string hint,Rect buffs)
        {
            float x=dock.x,y=dock.yMax-DockHeight;
            if(battlefield?.HeroesOnly==true && me?.alive==true)
            {
                var mode=new Rect(dock.xMax-103,dock.y-26,97,22);
                if(mode.Overlaps(buffs))mode.y=buffs.y-25;
                Glass(mode,new Color32(60,14,20,248),4);
                Glass(mode,BattleRed,4,1);
                BattleLabel(mode,"仅敌方英雄",dockBadge,new Color32(255,201,190,255));
            }
            bool buffHovered=DrawBuffStrip(buffs,me,hero,me?.recall?.t>0);
            if(!TouchInterface && new Rect(x,y,161,DockHeight).Contains(Event.current.mousePosition))
                hint=MouseScheme?"右键移动    左键普攻    A 索敌    Q/W/E 瞄准    左键确认    Ctrl + 技能键升级":"WASD 或右键移动    左键普攻    Q/E/R 瞄准    左键确认    Ctrl + 技能键升级";
            if(dockMenu && !TouchInterface && hint==null)
                hint=FreeCamera?"F2 切换镜头    边缘或中键拖动平移    空格跟随    长按中键或 C 标记":
                    "F2 切换镜头    左键拖动小地图查看    长按中键或 C 标记";
            if(hint==null && aiming==null && Time.unscaledTime<cooldownTipUntil)hint=cooldownTip;
            if(hint==null && battlefield?.IndicatorHint!=null && (aiming==null || aiming=="skill" || aiming=="summon"))
                hint=battlefield.IndicatorHint+(aiming==null?"":!TouchInterface?
                    (desktopSuggestion!=null?"    ·    移动鼠标改向    左键施放":"    ·    左键施放    Esc 取消"):
                    mobileTouches.Dragging || SelfSummoner(AimedSummoner)?"    ·    松开施放":
                    mobileTouches.CapturingSkill?"    ·    拖动瞄准":"    ·    点击目标");
            if(aiming!=null && hint==null)
                hint=!TouchInterface?"左键施放    右键取消并移动    Esc 取消":
                    mobileTouches.CapturingSkill?"拖动瞄准":"点击目标";
            if(me?.recall?.t>0 && me.alive && nativeRoom?.Reconnecting!=true)
            {
                Glass(recallButton,DockMint,TouchInterface?100:4,2);
                var bar=new Rect(dock.center.x-112,dock.y-34,224,28);
                if(bar.Overlaps(buffs))bar.y=buffs.y-bar.height-4;
                Glass(bar,DockInk);
                float progress=1-Mathf.Clamp01(me.recall.t/5f);
                var fill=new Rect(bar.x+4,bar.yMax-6,(bar.width-8)*progress,3);
                Glass(fill,DockMint,1);
                Glass(new Rect(fill.xMax-1,fill.y-1,2,5),Color.white,1);
                bar.height-=5;
                string cancel=TouchInterface?"再次点击取消":MouseScheme?"B 取消":"T / Y 取消";
                BattleLabel(bar,$"回城中    {Mathf.Ceil(me.recall.t*10)/10:0.0} 秒    ·    {cancel}",dockBadge,Color.white);
                return;
            }
            if(buffHovered)return;
            if(me?.alive==true && (hint==null || recallButton.Contains(Event.current.mousePosition)))
                hint=RecallNotice(me)??hint;
            if(me!=null && !me.alive)hint=respawnCaption.Get(Mathf.CeilToInt(me.respawn),"等待复活    "," 秒");
            if(nativeRoom?.Reconnecting==true)hint="正在重连房主…";
            if(string.IsNullOrEmpty(hint) || ShowBattleNotice)return;
            dockTip.text=hint;
            float width=Mathf.Min(dock.width,Mathf.Ceil(dockHint.CalcSize(dockTip).x)+25);
            var bubble=new Rect(dock.center.x-width/2,dock.y-29,width,23);
            if(bubble.Overlaps(buffs))bubble.y=buffs.y-bubble.height-4;
            Glass(bubble,DockInk);
            BattleLabel(bubble,hint,dockHint,aiming!=null?BattleGold:Color.white);
        }
    }
}
