using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        internal bool HideAmmo;
        internal Rect AmmoArea;

        internal static Color AmmoTint(AmmoState.Meter m,bool secondary)
        {
            if(m.current==0)return new Color32(255,101,76,255);
            if(m.current*4<=m.max)return new Color32(255,151,64,255);
            return secondary?new Color32(99,236,221,255):new Color32(255,211,89,255);
        }

        // One compartment per shot (not per projectile). A partial charge has a
        // dim fill until the core actually credits the round. Only repaint calls draw.
        internal static void DrawRounds(Rect r,AmmoState.Meter m,bool secondary,float scale)
        {
            if(m.max<=0)return;
            Color saved=GUI.color;
            var tint=AmmoTint(m,secondary);
            float gap=Mathf.Max(1f,scale);
            HudRect(r,new Color32(8,13,19,252));
            float pitch=(r.width-gap)/m.max;
            if (pitch <= gap || m.max > 20)
            {
                // Avoid overlapping cells and an unbounded loop for large training magazines.
                var fill = new Rect(r.x, r.y, r.width * (m.current + m.fraction) / m.max, r.height);
                HudRect(fill, tint);
                GUI.color = saved;
                return;
            }
            var cell=new Rect(r.x+gap,r.y+gap,pitch-gap,r.height-gap*2);
            Color empty=m.current==0?new Color32(113,49,47,255):new Color32(66,72,80,255);
            for(int i=0;i<m.max;i++)
            {
                cell.x=r.x+gap+i*pitch;
                HudRect(cell,i<m.current?tint:empty);
                if(i==m.current && m.fraction>0)
                {
                    var fill=cell;
                    fill.width*=m.fraction;
                    HudRect(fill,new Color32(226,168,78,255));
                }
            }
            GUI.color=saved;
        }
    }

    public sealed partial class LanClient
    {
        MeterCaption ammoCount,secondaryCount;
        bool AmmoHidden=>localView==null || nativeRoom?.Reconnecting==true;
        static Rect AmmoBounds(Rect dock,Unit me)
        {
            if(!AmmoState.Read(me,out var first,out var second))return default;
            return AmmoRect(dock,second.max>0);
        }

        static Rect AmmoRect(Rect dock,bool dual)
        {
            float h=dual?43:23;
            return new Rect(dock.x,dock.y-h,163,h);
        }

        string AmmoLabel(string hero,string label)
        {
            // Protocol slot names are fixed. Follow the player's actual key layout.
            int slot=label=="Q"?0:label=="E"?1:label=="R"?2:-1;
            if(slot<0)return label;
            if(TouchInterface)return slot==0?"一技能":slot==1?"二技能":"三技能";
            char key=OperatorKeys(hero)[slot];
            switch(key)
            {
                case 'Q':return "Q 弹";
                case 'W':return "W 弹";
                case 'E':return "E 弹";
                case 'R':return "R 弹";
                default:return key.ToString();
            }
        }

        void AmmoRow(Rect r,string hero,AmmoState.Meter m,bool secondary,ref MeterCaption counter)
        {
            var color=Battlefield.AmmoTint(m,secondary);
            DeployFill(new Rect(r.x,r.y,2,19),color);
            string label=AmmoLabel(hero,m.label);
            BattleLabel(new Rect(r.x+3,r.y,36,19),label,dockValue,color);
            Battlefield.DrawRounds(new Rect(r.x+39,r.y+4,79,11),m,secondary,1);
            BattleLabel(new Rect(r.x+118,r.y,45,19),counter.Read(m.current,m.max),dockValue,color);
        }

        Rect DrawAmmoReadout(Rect dock,Unit me)
        {
            if(AmmoHidden ||
               !AmmoState.Read(me,out var first,out var second))return default;
            var rect=AmmoRect(dock,second.max>0);
            if(Event.current.type==EventType.Repaint)
            {
                rect.height-=3;
                DeployFill(rect,new Color32(17,22,28,245));
                AmmoRow(rect,me.hero,first,false,ref ammoCount);
                if(second.max>0)
                {
                    var lower=rect;
                    lower.y+=20;
                    AmmoRow(lower,me.hero,second,true,ref secondaryCount);
                }
            }
            return rect;
        }
    }
}
