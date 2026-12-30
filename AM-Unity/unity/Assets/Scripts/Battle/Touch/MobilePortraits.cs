using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        // A portrait is a preference, not a command. Keep it for exactly one
        // uninterrupted sighting, independent of camera, reach and gestures.
        internal sealed class PortraitTargets
        {
            public const int Capacity=5;
            readonly Unit[] slots=new Unit[Capacity];
            public Unit this[int slot]=>slots[slot];
            public string LockedId {get;private set;}
            internal MobileBattleLayout? HudLayout;

            static bool Eligible(Unit u,string team)=>u!=null && u.alive && IsMapHero(u) &&
                !string.IsNullOrEmpty(u.hero) && EnemyTarget(u,team,true);

            internal void Sync(Battlefield field,Snapshot view,string team)
            {
                // Keep surviving IDs in their old slots. Use the team view,
                // never the scoreboard roster or distance from the camera.
                for(int i=0;i<slots.Length;i++)
                {
                    if(slots[i]==null)continue;
                    var visible=field.AttackSource(slots[i].id);
                    if(Eligible(visible,team)){slots[i]=visible;continue;}
                    if(LockedId==slots[i].id)LockedId=null;
                    slots[i]=null;
                }
                if(view==null)return;
                foreach(var u in view.units)
                {
                    if(!Eligible(u,team))continue;
                    int free=-1;
                    for(int i=0;i<slots.Length;i++)
                    {
                        if(slots[i]?.id==u.id){free=-1;break;}
                        if(free<0 && slots[i]==null)free=i;
                    }
                    if(free>=0)slots[free]=u;
                }
            }

            public string Hit(MobileBattleLayout layout,Vector2 point)
            {
                for(int i=0;i<slots.Length;i++)
                    if(slots[i]!=null && MobileBattleLayout.Inside(layout.Portrait(i),point))return slots[i].id;
                return null;
            }

            public void Toggle(string id)=>LockedId=LockedId==id?null:id;
        }

        PortraitTargets portraits;
        internal string PortraitLock=>portraits?.LockedId;
        internal PortraitTargets Portraits
        {
            get
            {
                if(portraits==null)
                {
                    portraits=new PortraitTargets();
                    portraits.Sync(this,current,lastTeam);
                }
                return portraits;
            }
        }
    }

    public sealed partial class LanClient
    {
        // The health plates are laid out before the controls are painted.
        // Use one layout for both so only occupied buttons repel a plate.
        void PrepareTouchPortraits(MobileBattleLayout layout,bool visible)
        {
            battlefield.Portraits.HudLayout=visible && !(mobileTouches.Attacking && mobileTouches.AttackAiming)
                ?layout:(MobileBattleLayout?)null;
        }

        void DrawTouchPortraits(Unit me)
        {
            var targets=battlefield.Portraits;
            if(!(targets.HudLayout is MobileBattleLayout layout))return;
            for(int i=0;i<Battlefield.PortraitTargets.Capacity;i++)
            {
                var unit=targets[i];
                if(unit==null)continue;
                var tile=layout.Portrait(i);
                bool locked=unit.id==targets.LockedId;
                bool ready=battlefield.LockedEnemy(me,unit.id)!=null;
                var edge=locked?BattleGold:ready?BattleRed:DockEdge;
                TouchDisc(tile,edge,locked || mobileTouches.PressedPortrait==unit.id);
                var image=media.VisibleIcon(unit.hero);
                if(image!=null)GUI.DrawTexture(InsetBox(tile,4),image,ScaleMode.ScaleAndCrop,true,0,
                    ready?Color.white:new Color32(147,158,173,235),0,100);
                else BattleLabel(tile,BattleHero(unit.hero)?.name??unit.hero,dockValue,Color.white);

                float s=tile.width/46;
                var hp=new Rect(tile.center.x-16*s,tile.yMax-5*s,32*s,5*s);
                Glass(hp,DockInk,2);
                hp=InsetBox(hp,s);
                hp.width*=Mathf.Clamp01(unit.hp/Mathf.Max(1,unit.maxHp));
                if(hp.width>0)Glass(hp,BattleRed,1);
                if(!locked)continue;
                var badge=tile.center+new Vector2(16,-16)*s;
                Glass(MobileBattleLayout.Centered(badge,18*s),DockInk,100);
                Glass(new Rect(badge.x-3.5f*s,badge.y-6*s,7*s,9*s),BattleGold,4*s,1.8f*s);
                Glass(new Rect(badge.x-5*s,badge.y-s,10*s,7*s),BattleGold,1.5f*s);
                Glass(MobileBattleLayout.Centered(badge+Vector2.up*2*s,2.5f*s),DockInk,2);
            }
        }
    }
}
