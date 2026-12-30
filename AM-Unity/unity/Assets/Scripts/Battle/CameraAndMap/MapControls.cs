using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        bool largeMini;
        Rect BattleMini(Rect area)
        {
            var mini=MiniRect(area);
            if(largeMini)
            {
                var safe=MobileSafe(area);
                float size=Mathf.Min(safe.height*.5f,safe.width*.38f);
                if(TouchInterface)size=Mathf.Min(size,Mathf.Max(mini.width,BattleDock(area).y-safe.y-187));
                mini.size=Vector2.one*Mathf.Max(size,mini.width);
            }
            return mini;
        }

        void TouchMapAction(MobileAction action,MobileBattleLayout layout)
        {
            if(action==MobileAction.Zoom){largeMini=!largeMini;return;}
            if(action==MobileAction.Follow){EndCameraGesture();return;}
            var p=battlefield.MinimapGround(layout.Mini,mobileTouches.Point);
            lookingAtMap=true;
            battlefield.LookAtGround(p.x,p.y);
        }

        bool HandleTouchPing(MobileAction action,Rect area,MobileBattleLayout layout,bool training)
        {
            if(action!=MobileAction.PingWheel && action!=MobileAction.PingRelease)
            {
                // A lost finger, a new skill press or a cancelled gesture must not send.
                battlefield.CancelMapPing();
                if(action!=MobileAction.MapHold)return false;
                ResetTouchAttack(false);
                return true;
            }
            float now=Time.unscaledTime;
            bool held=action==MobileAction.PingWheel;
            if(!layout.Safe.Contains(mobileTouches.Point) || layout.Dock.Contains(mobileTouches.Point) ||
                mobileTouches.FromSignal && layout.Signal.Contains(mobileTouches.Point))
            {
                if(!held)battlefield.CancelMapPing();
                return true;
            }
            if(!battlefield.ChoosingMapPing)
            {
                if(!held || now<nextMapPing)return true;
                if(!battlefield.BeginMapPing(area,layout.Mini,mobileTouches.MapTarget,false,now,layout.Safe))return true;
            }
            UpdatePingSelection(mobileTouches.Point,held,now,training);
            return true;
        }

        void DrawTouchPing(MobileBattleLayout layout)
        {
            PrepareDock();
            var button=layout.Signal;
            bool choosing=battlefield.ChoosingMapPing;
            bool holding=mobileTouches.HoldingMap;
            TouchDisc(button,DockMint,choosing || holding && mobileTouches.FromSignal);
            BattleLabel(button,"信号",dockBadge,Color.white);
            if(!choosing && !holding)return;
            if(holding)
            {
                float progress=mobileTouches.MapProgress(Time.unscaledTime);
                if(progress>0)
                {
                    var at=mobileTouches.MapTarget;
                    Glass(MobileBattleLayout.Centered(at,34),DockInk,20,4);
                    Glass(MobileBattleLayout.Centered(at,34),DockMint,20,1+3*progress);
                    Glass(MobileBattleLayout.Centered(at,5),DockMint,3);
                }
                if(!mobileTouches.FromSignal)return;
            }
            var hint=new Rect(layout.Safe.center.x-115,layout.Safe.y+72,230,25);
            Glass(hint,DockInk,7);
            BattleLabel(hint,choosing?"滑向图标松开发送 · 回到中心取消":"拖到目标处停留 0.3 秒，再滑选信号",dockBadge,DockMint);
        }

        void DrawMapTools(Rect mini)
        {
            if(Event.current.type!=EventType.Repaint || mini.width<=0)return;
            PrepareDock();
            var plus=MobileBattleLayout.ZoomButton(mini);
            Glass(plus,DockInk,8);Glass(plus,DockEdge,8,1);
            var c=plus.center;
            Glass(new Rect(c.x-7,c.y-1,14,2),DockMint,1);
            if(!largeMini)Glass(new Rect(c.x-1,c.y-7,2,14),DockMint,1);
            if(!TouchInterface)return;
            var follow=new Rect(plus.x,plus.yMax+5,33,33);
            Glass(follow,lookingAtMap?DockMint:DockInk,8);
            Glass(follow,DockEdge,8,1);
            BattleLabel(follow,"归位",dockValue,lookingAtMap?DockInk:Color.white);
        }
    }
}
