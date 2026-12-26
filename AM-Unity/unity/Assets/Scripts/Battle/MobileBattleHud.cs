using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        NumberCaption blueKills,redKills;
        int panelFinger=-1;
        Rect panelPress;

        // IMGUI only receives the first finger as a mouse. Capture a separate
        // tap so a second thumb can open the score or shop while steering.
        bool TouchPanelTap(MobileBattleLayout layout,BattleTouch[] samples,int count)
        {
            for(int i=0;i<count;i++)
            {
                var t=samples[i];
                if(t.phase==TouchPhase.Began && panelFinger<0)
                {
                    if(layout.Expand.Contains(t.point))panelPress=layout.Expand;
                    else if(layout.Score.Contains(t.point))panelPress=layout.Score;
                    else if(!score && layout.Menu.Contains(t.point))panelPress=layout.Menu;
                    else if(!score && layout.Shop.Contains(t.point))panelPress=layout.Shop;
                    else continue;
                    panelFinger=t.id;
                }
                if(t.id!=panelFinger)continue;
                if(t.phase!=TouchPhase.Ended && t.phase!=TouchPhase.Canceled)return false;
                panelFinger=-1;
                if(t.phase!=TouchPhase.Ended || !panelPress.Contains(t.point))return false;
                if(panelPress==layout.Expand || panelPress==layout.Score)SwitchPanel(BattlePanel.Score);
                else if(!score && panelPress==layout.Shop)SwitchPanel(BattlePanel.Store);
                else if(!score && panelPress==layout.Menu)
                {
                    dockMenu=!dockMenu;
                    aiming=null;
                }
                else return false;
                battlefield?.CancelMapPing();
                mobileTouches.Reset(count>1);
                ResetTouchAttack();
                return true;
            }
            panelFinger=-1;
            return false;
        }


        void DrawTouchSpells(MobileBattleLayout layout,Unit me)
        {
            for(int i=0;i<2;i++)
            {
                var utility=layout.Utility(i);
                bool drone=i==1 && me?.hero=="silence2";
                var image=media.VisibleTexture(i==0?"SkillIcons/recall":drone?"SkillIcons/drone":"SkillIcons/restore");
                TouchDisc(utility,DockEdge);
                TouchIcon(utility,image,i==0?"回城":drone?"探机":"回复");

                if(options.summons==null || i>=options.summons.Length)continue;
                var id=options.summons[i];
                int n=Array.IndexOf(summonerIds,id);
                var icon=n<0?null:supportIcons[n]??(supportIcons[n]=media.VisibleTexture("FrontEnd/"+id));
                var r=layout.Summon(i);
                bool armed=aiming=="summon" && slot==i;
                TouchDisc(r,BattleGold,armed);
                TouchIcon(r,icon,n<0?id:SupportNames[n]);
                float cd=CastCooldown(me,"summon",i);
                if(cd>0)
                {
                    Glass(r,new Color32(0,10,20,184),100);
                    BattleLabel(r,Mathf.CeilToInt(cd).ToString(),dockTime,Color.white);
                }
                else if(armed)DrawAimHandle(r);
            }
        }

        void TouchIcon(Rect r,Texture2D icon,string fallback)
        {
            if(icon!=null)GUI.DrawTexture(MobileBattleLayout.Centered(r.center,r.width-7),icon,
                ScaleMode.ScaleToFit,true,0,Color.white,0,100);
            else BattleLabel(r,fallback,dockValue,Color.white);
        }

        void TouchHeader(MobileBattleLayout layout,Unit me,ContentEntry hero,bool expanded)
        {
            var strip=layout.Score;
            if(Event.current.type==EventType.Repaint)
            {
                UpdateBattleCaptions(me,hero);
                int blue=0,red=0;
                foreach(var u in localView.roster??Array.Empty<Unit>())
                    if(u.team=="A")blue+=u.kills;else if(u.team=="E")red+=u.kills;
                Glass(strip,DockInk,10);
                Glass(strip,DockEdge,10,1);
                Glass(new Rect(strip.x+3,strip.y+3,43,27),new Color32(30,134,161,86),8);
                Glass(new Rect(strip.xMax-46,strip.y+3,43,27),new Color32(196,77,63,90),8);
                BattleLabel(new Rect(strip.x,strip.y,49,33),blueKills.Get(blue),battleCenter,BattleBlue);
                BattleLabel(strip,clockText,dockTime,Color.white);
                BattleLabel(new Rect(strip.xMax-49,strip.y,49,33),redKills.Get(red),battleCenter,BattleRed);
            }
            var toggle=layout.Expand;
            Glass(toggle,expanded?DockMint:DockInk,8);
            Glass(toggle,DockMint,8,1);
            BattleLabel(toggle,expanded?"收起  >":"<  展开",dockBadge,expanded?DockInk:DockMint);
        }

        string networkCaption;
        int networkFrame;
        float networkAt;

        void DrawStreamStats(MobileBattleLayout layout)
        {
            if(nativeRoom?.InternetCode==null || nativeRoom.Host || Event.current.type!=EventType.Repaint)return;
            float now=Time.realtimeSinceStartup;
            if(now-networkAt>=.5f || networkCaption==null)
            {
                int fps=Mathf.RoundToInt((Time.frameCount-networkFrame)/Mathf.Max(.001f,now-networkAt));
                networkFrame=Time.frameCount;
                networkAt=now;
                string ping=nativeRoom.PingMs>0?nativeRoom.PingMs+" ms":"-- ms";
                networkCaption=(nativeRoom.PreferDirect?"UDP ":nativeRoom.RelayName+" ")+ping+"  "+fps+" FPS  距更新 "+nativeRoom.SnapshotAgeMs+" ms";
            }
            var r=new Rect(layout.Score.center.x-145,layout.Score.yMax+3,290,21);
            Glass(r,DockInk,6);
            bool late=nativeRoom.PingMs>200 || nativeRoom.SnapshotAgeMs>200;
            BattleLabel(r,nativeRoom.Reconnecting?"正在重新连接":networkCaption,dockBadge,late?BattleGold:Color.white);
        }

        void DrawTouchHud(Rect area,Unit me,ContentEntry hero)
        {
            PrepareDock();
            var layout=TouchLayout(area);
            TouchHeader(layout,me,hero,false);
            if(!dockMenu)DrawStreamStats(layout);
            var shop=layout.Shop;
            Glass(shop,DockInk,8);
            Glass(shop,BattleGold,8,1);
            BattleLabel(new Rect(shop.x,shop.y+3,shop.width,20),dockGold.Get((int)(me?.gold??0),""," G"),dockBadge,BattleGold);
            BattleLabel(new Rect(shop.x,shop.y+23,shop.width,19),"商店",dockBadge,Color.white);
            Glass(layout.Menu,DockInk,8);
            Glass(layout.Menu,DockEdge,8,1);
            BattleLabel(layout.Menu,dockMenu?"关闭":"菜单",dockBadge,Color.white);
            var safe=layout.Safe;
            if(dockMenu)
            {
                var menu=new Rect(safe.xMax-384,safe.y+48,378,options.training?130:97);
                Glass(menu,DockInk,9);
                Glass(menu,DockEdge,9,1);
                DrawDockMenu(menu);
                if(localView==null)return;
                string hint=null;
                DrawDockEquipment(menu.x+12,menu.yMax-56,me,ref hint);
                DrawDockStatus(menu.x+98,menu.yMax-56,me,hero);
                if(!string.IsNullOrEmpty(hint))BattleLabel(new Rect(menu.x+258,menu.yMax-55,114,54),hint,dockValue,Color.white);
                return;
            }
            if(Event.current.type!=EventType.Repaint)return;
            if(aiming==null)DrawTouchPing(layout);
            var hints=new Rect(safe.center.x-170,safe.yMax-77,340,0);
            var buffs=BuffBounds(new Rect(safe.x+2,safe.yMax-5,0,0),me);
            string status=mobileTouches.Dragging && !mobileTouches.CanCast(layout)?"松开取消":null;
            if(mobileTouches.Attacking && mobileTouches.AttackAiming)
            {
                var target=battlefield.LockedEnemy(me,touchFocus);
                string name=target?.kind=="hero"?BattleHero(target.hero)?.name:target?.kind=="minion"?"小兵":
                    target?.kind=="tower"?"防御塔":target?.kind=="base"?"基地":"野怪";
                status=mobileTouches.AttackCancel?"松开取消锁定":target==null?"拖向射程内的目标":
                    (attackLock==touchFocus?"已锁定    ":"松手锁定    ")+name;
            }
            DrawBattleHints(hints,me,hero,layout.Utility(0),status,buffs);
        }

        // Use public scoreboard rows even for enemies outside team vision.
        void DrawTouchScore(MobileBattleLayout layout,Unit me,ContentEntry hero)
        {
            PrepareDock();
            var safe=layout.Safe;
            var roster=localView.roster??Array.Empty<Unit>();
            Glass(safe,new Color32(2,10,17,110),0);
            float width=Mathf.Min(safe.width-12,596);
            var panel=new Rect(safe.xMax-width-6,safe.y+49,width,safe.height-55);
            Glass(panel,DockInk,10);
            Glass(panel,DockEdge,10,1);
            TouchHeader(layout,me,hero,true);
            if(!score || Event.current.type!=EventType.Repaint)return;
            float row=Mathf.Min(44,(panel.height-12)/(roster.Length+2));
            float y=panel.y+6;
            for(int side=0;side<2;side++)
            {
                string team=side==0?"A":"E";
                Color tint=side==0?BattleBlue:BattleRed;
                float x=panel.x+6;
                float items=panel.xMax-192;
                Glass(new Rect(x,y,width-12,row-2),new Color(tint.r,tint.g,tint.b,.15f),5);
                BattleLabel(new Rect(x+9,y,92,row),side==0?"蓝方":"红方",battleText,tint);
                BattleLabel(new Rect(x+141,y,50,row),"状态",dockBadge,tint);
                BattleLabel(new Rect(x+191,y,120,row),"击杀 / 阵亡 / 助攻",dockBadge,tint);
                BattleLabel(new Rect(x+312,y,69,row),"总经济",dockBadge,tint);
                BattleLabel(new Rect(items,y,180,row),"装备",dockBadge,tint);
                y+=row;
                foreach(var u in roster)
                {
                    if(u.team!=team)continue;
                    bool mine=u.id==LocalId;
                    if(mine)Glass(new Rect(x,y,width-12,row-1),new Color32(244,185,69,38),4);
                    var color=mine?BattleGold:u.alive?Color.white:BattleDim;
                    float size=Mathf.Min(28,row-4);
                    var avatar=media.VisibleIcon(u.hero);
                    if(avatar!=null)GUI.DrawTexture(new Rect(x+4,y+(row-size)/2,size,size),avatar,ScaleMode.ScaleAndCrop);
                    BattleLabel(new Rect(x+36,y,102,row),BattleHero(u.hero)?.name??u.hero,dockName,color);
                    BattleLabel(new Rect(x+140,y,52,row/2+1),"Lv."+u.level,dockValue,color);
                    BattleLabel(new Rect(x+140,y+row/2-1,52,row/2),u.alive?"存活":"阵亡",dockValue,u.alive?DockMint:BattleRed);
                    BattleLabel(new Rect(x+191,y,120,row),$"{u.kills}  /  {u.deaths}  /  {u.assists}",dockBadge,color);
                    BattleLabel(new Rect(x+312,y,69,row),ScoreTotalGold(u).ToString(),dockBadge,BattleGold);
                    for(int i=0;i<6;i++)
                    {
                        var tile=new Rect(items+i*30+(30-size)/2,y+(row-size)/2,size,size);
                        Glass(tile,DockTile,4);
                        Glass(tile,DockLine,4,1);
                        if(u.items==null || i>=u.items.Length || string.IsNullOrEmpty(u.items[i]))continue;
                        var icon=media.VisibleIcon(u.items[i]);
                        if(icon!=null)GUI.DrawTexture(tile,icon,ScaleMode.ScaleToFit);
                        else BattleLabel(tile,"·",dockBadge,BattleGold);
                    }
                    Glass(new Rect(x,y+row-1,width-12,1),DockLine,0);
                    y+=row;
                }
            }
        }
    }
}
