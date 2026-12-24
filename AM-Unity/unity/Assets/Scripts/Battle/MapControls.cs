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
