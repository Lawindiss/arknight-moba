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
                    else if(!score && layout.Attributes.Contains(t.point))panelPress=layout.Attributes;
                    else if(!score && layout.Reinforce.Contains(t.point))panelPress=layout.Reinforce;
                    else continue;
                    panelFinger=t.id;
                }
                if(t.id!=panelFinger)continue;
                if(t.phase!=TouchPhase.Ended && t.phase!=TouchPhase.Canceled)return false;
                panelFinger=-1;
                if(t.phase!=TouchPhase.Ended || !panelPress.Contains(t.point))return false;
                if(panelPress==layout.Expand || panelPress==layout.Score)SwitchPanel(BattlePanel.Score);
                else if(!score && panelPress==layout.Shop)SwitchPanel(BattlePanel.Store);
                else if(!score && panelPress==layout.Attributes)SwitchPanel(BattlePanel.Attributes);
                else if(!score && panelPress==layout.Reinforce)SwitchPanel(BattlePanel.Tactics);
                else if(!score && panelPress==layout.Menu)
                {
                    SwitchPanel(BattlePanel.Menu);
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
            DrawScoreStrip(layout.Score,me,hero);
            var toggle=layout.Expand;
            Glass(toggle,expanded?DockMint:DockInk,8);
            Glass(toggle,DockMint,8,1);
            BattleLabel(new Rect(toggle.x+13,toggle.y,toggle.width-14,toggle.height),expanded?"收起":"战绩",dockBadge,expanded?DockInk:DockMint);
            for(int i=0;i<3;i++)
            {
                float h=i==0?7:i==1?14:10;
                DeployFill(new Rect(toggle.x+10+4*i,toggle.center.y+7-h,2.5f,h),expanded?DockInk:DockMint);
            }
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
            DrawStreamStats(layout);
            var shop=layout.Shop;
            Glass(shop,DockInk,8);
            Glass(shop,BattleGold,8,1);
            BattleLabel(new Rect(shop.x,shop.y+3,shop.width,20),dockGold.Get((int)(me?.gold??0),""," G"),dockBadge,BattleGold);
            BattleLabel(new Rect(shop.x,shop.y+23,shop.width,19),"商店",dockBadge,Color.white);
            DrawAttributesShortcut(layout.Attributes);
            DrawReinforcementButton(layout.Reinforce);
            var gear=layout.Menu;
            Glass(gear,DockInk,6);
            Glass(gear,Bevel,6,1);
            DrawUtilityIcon(new Vector2(gear.x+14,gear.center.y),Mark.Gear,Ivory);
            SkyText(new Rect(gear.x+24,gear.y,gear.width-25,gear.height),"设置",11,Ivory);
            // The first deployment repaint only has an operator. Signals,
            // menus and world hints need the committed field and snapshot.
            if(localView==null || battlefield==null)return;
            var safe=layout.Safe;
            if(Event.current.type!=EventType.Repaint)return;
            if(aiming==null)DrawTouchPing(layout);
            var hints=new Rect(safe.center.x-170,safe.yMax-77,340,0);
            var touchDock=new Rect(safe.x+2,safe.yMax-5,0,0);
            var buffs=BuffBounds(touchDock,me,AmmoHidden);
            DrawAmmoReadout(touchDock,me);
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
            if(mobileTouches.ShowingDescription && !dockMenu && !store && !score && !tactics && !MonitorOpen)
            {
                int index=mobileTouches.Slot;
                if(!mobileTouches.Summoning || index<(options.summons?.Length??0))
                    DrawSkillDescription(hero,index,mobileTouches.Summoning?options.summons[index]:null,safe,safe.center.y+32);
            }
        }

        // Use public scoreboard rows even for enemies outside team vision.
        void DrawTouchScore(MobileBattleLayout layout,Unit me,ContentEntry hero)
        {
            PrepareDock();
            var safe=layout.Safe;
            DeployFill(safe,PrtsBlack);
            TouchHeader(layout,me,hero,true);
            if(!score)return;
            safe.yMin=layout.Expand.yMax+4;
            DrawLiveScore(safe,true);
        }
    }
}
