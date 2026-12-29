using System;
using UnityEngine;

namespace AshLan
{
    [Serializable] public sealed class CompanionState26
    {
        public string petId,petMode;
        public bool qCanCast,eCanCast;
    }

    public partial class Unit { public CompanionState26 kaltsit201; }

    // All distances below are targeting hints. Collision, ownership and cooldown
    // checks are still made by the existing authoritative match.
    internal struct CompanionInput26
    {
        internal const float Reach=10.5f;
        internal const double Hold=.38,DoubleTap=.28;
        internal const string Command="kaltsitCommand201";
        internal bool pressing,dragged,pending,selfTap;
        internal int slot,pendingSlot,frame;
        internal double start,due,selfAt;
        internal Vector2 down,selfPosition;
        internal string ally,enemy;
        internal bool active=>pressing || pending || selfTap || ally!=null || enemy!=null;

        internal static bool ValidOrder(BattleOrder order) => order.type==Command &&
            (order.action=="recall" || order.action=="deploy" && order.p!=null &&
                Math.Abs(order.p.x)<=2048 && Math.Abs(order.p.z)<=2048);

        internal static bool Within(Unit me,Unit u)
        {
            float x=u.x-me.x,z=u.z-me.z;
            return x*x+z*z<=(Reach+.01f)*(Reach+.01f);
        }

        internal static bool Ally(Unit me,Unit u) => u!=null && u.alive && u.team==me.team &&
            (u.kind=="hero" || u.id!=null && u.id==me.kaltsit201?.petId) && Within(me,u);

        internal static Unit HealTarget(Unit me,Unit[] visible,string locked)
        {
            Unit pet=null,other=null,self=null;
            foreach(var u in visible)
            {
                if(!Ally(me,u) || !(u.hp<u.maxHp))continue;
                if(locked!=null && u.id==locked)return u;
                if(u.id!=null && u.id==me.kaltsit201?.petId)pet=u;
                else if(u.id==me.id)self=u;
                else if(other==null || u.hp*other.maxHp<other.hp*u.maxHp)other=u;
            }
            return pet??other??self;
        }

        internal bool DoubleSelf(Vector2 v,double now)
        {
            bool recall=selfTap && now-selfAt<=DoubleTap && (v-selfPosition).sqrMagnitude<18*18;
            selfTap=!recall;selfPosition=v;selfAt=now;
            return recall;
        }

        internal string Tap(int index,bool deployed,double now)
        {
            bool recall=deployed && pending && pendingSlot==index && now<=due;
            pending=deployed && !recall;
            pendingSlot=index;due=now+DoubleTap;
            return pending?null:recall?"recall":"tap";
        }

        internal void Begin(int index,Vector2 v,double now,int currentFrame)
        {
            pressing=true;slot=index;down=v;start=now;frame=currentFrame;dragged=false;
        }

        internal bool Deploy(double now)=>slot>=0?dragged:now-start>=Hold;
    }

    public sealed partial class Battlefield
    {
        internal Unit CompanionTarget26(Rect area,Vector2 cursor,Unit me)
        {
            var plate=PointedPlate(cursor);
            float distance=22;
            Unit best=null;
            foreach(var actor in actors.Values)
            {
                var u=actor.unit;
                if(!u.alive || !seen.Contains(u.id) || !actor.root.activeSelf)continue;
                if(u.team==me.team ? !CompanionInput26.Ally(me,u) : !BasicEnemy123(u,me.team,HeroesOnly,true))continue;
                if(actor==plate)return u;
                var top=ActorPoint(area,actor,1);
                if(top.y>=area.yMax || top.y<area.yMin && ActorPoint(area,actor,0).y<area.yMin)continue;
                float d=TargetDistance(area,cursor,actor,top);
                if(d<distance){distance=d;best=u;}
            }
            return best;
        }

        internal void CompanionGuide26(Rect area,Unit me,Vector3 dest)
        {
            var at=new Vector2(me.x,me.z);
            float range=CompanionInput26.Reach;
            var end=new Vector2(dest.x,dest.z);
            Color tint=(at-end).sqrMagnitude<=range*range && SkillClear(end)?AimMint:AimRed;
            var cursor=GroundScreen(area,end.x,end.y);
            var last=GroundScreen(area,at.x+range,at.y);
            BeginIndicator();
            try
            {
                for(int i=1;i<=72;i++)
                {
                    float t=i*Mathf.PI/36f;
                    var next=GroundScreen(area,at.x+range*Mathf.Cos(t),at.y+range*Mathf.Sin(t));
                    Edge(last,next,tint,1.6f);last=next;
                }
                var start=GroundScreen(area,at.x,at.y);
                Edge(start,cursor,tint,1.3f);
                var a=Vector2.up*9;var b=Vector2.right*9;
                Edge(cursor-a,cursor+b,tint,2);Edge(cursor+b,cursor+a,tint,2);
                Edge(cursor+a,cursor-b,tint,2);Edge(cursor-b,cursor-a,tint,2);
            }
            finally {GL.End();GL.PopMatrix();}
        }
    }

    public sealed partial class LanClient
    {
        CompanionInput26 companion26;

        bool CompanionReady26(out Unit me)
        {
            me=null;
            if(!PcSettingsSupported || TouchInterface || pcBlurred || !Application.isFocused ||
                !BattlePointerReady || BlocksHotkeys22 || aiming!=null)return false;
            me=InputCaster();
            return me?.hero=="kaltsit" && me.alive && me.kaltsit201!=null;
        }

        void CompanionHint26(string message)
        {
            cooldownTip=message;cooldownTipUntil=Time.unscaledTime+1;
        }

        void CompanionAttack26(Unit me,Unit target)
        {
            // Preserve the last explicit order while the actor remains visible.
            // Heal selection uses only this team's filtered unit rows, never roster.
            if(target==null && companion26.enemy!=null)
                foreach(var u in localView.units)
                    if(u.id==companion26.enemy && u.alive && u.team!=me.team){target=u;break;}
            if(target==null || target.team==me.team)
            {
                companion26.enemy=null;
                target=CompanionInput26.HealTarget(me,localView.units,target?.id??companion26.ally);
                if(target==null){companion26.ally=null;CompanionHint26("范围内没有需要治疗的友方单位");return;}
            }
            if(!CompanionInput26.Within(me,target)){CompanionHint26("目标超出指挥范围");return;}
            bool heal=target.team==me.team;
            companion26.ally=heal?target.id:null;
            companion26.enemy=heal?null:target.id;
            selected=null;
            Order(new BattleOrder{type="move"});
            // Core resolves target199 ?? target. Use the existing target member so
            // an empty target199 string never overrides another hero's target.
            Order(new BattleOrder{type="attack",target=target.id,kaltsitHeal201=heal,
                kaltsitPetOrder201=!heal,p=new Point{x=target.x,z=target.z}});
        }

        bool CompanionAttackKey26(Rect area,Vector2 cursor)
        {
            if(!CompanionReady26(out var me))return false;
            if(!companion26.pressing && !cursorRepeat && WorldInput(area,cursor) && !BattleMini(area).Contains(cursor))
                CompanionAttack26(me,battlefield.CompanionTarget26(area,cursor,me));
            return true;
        }

        bool CompanionReadySkill26(Unit me,int index)
        {
            if(me.skillLv==null || index>=me.skillLv.Length || me.skillLv[index]<=0)
                CompanionHint26("技能尚未学习");
            else if(CastCooldown(me,"skill",index)>0)CompanionHint26("技能冷却中");
            else if(me.kaltsit201!=null && !(index==0?me.kaltsit201.qCanCast:me.kaltsit201.eCanCast))
                CompanionHint26("当前无法使用该技能");
            else return true;
            return false;
        }

        void CompanionCast26(Unit me,int index,string mode,Vector3 dest=default)
        {
            companion26.pending=false;
            if(!CompanionReadySkill26(me,index))return;
            if(mode=="recall")dest=new Vector3(me.x,0,me.z);
            var p=new Point{x=dest.x,z=dest.z,kaltsitMode=mode};
            UiSound(UiCue.Battle);
            battlefield.ShowSkillPulse(index,CurrentAim(index));
            Order(new BattleOrder{type="skill",i=index,slot=index,p=p});
        }

        void CompanionTap26(Unit me,int index)
        {
            if(!CompanionReadySkill26(me,index))return;
            // A second tap of the same slot can recall. A different ready
            // slot commits the first tap instead of overwriting its pending action.
            double now=Time.unscaledTimeAsDouble;
            if(companion26.pending && (companion26.pendingSlot!=index || now>companion26.due))
                CompanionCast26(me,companion26.pendingSlot,"tap");
            string mode=companion26.Tap(index,me.kaltsit201?.petMode=="deployed",now);
            if(mode!=null)CompanionCast26(me,index,mode);
        }

        bool CompanionSkillKey26(int index)
        {
            // Older projections omit companion state. Keep their normal aim and confirm path.
            var caster=InputCaster();
            if(!PcSettingsSupported || TouchInterface || caster?.hero!="kaltsit" || caster.kaltsit201==null)return false;
            aiming=null;companion26.pressing=false;
            if(!CompanionReady26(out var me))return true;
            suppressLeftFrame=Time.frameCount;
            if(Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))return true;
            if(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            {
                var area=DesktopBattleArea(out var cursor);
                if(WorldInput(area,cursor) && !BattleMini(area).Contains(cursor) &&
                    battlefield.TryGroundPoint(area,cursor,out var dest))
                    CompanionCast26(me,index,"deploy",dest);
            }
            else CompanionTap26(me,index);
            return true;
        }

        void CompanionTile26(Rect tile,int index)
        {
            var e=Event.current;
            if(e.type!=EventType.MouseDown || e.button!=0 || !tile.Contains(e.mousePosition) ||
                !CompanionReady26(out var me))return;
            if(CompanionReadySkill26(me,index))
                companion26.Begin(index,e.mousePosition,Time.unscaledTimeAsDouble,Time.frameCount);
            e.Use();
        }

        bool CompanionPress26(int button,Rect area,Vector2 cursor)
        {
            if(!CompanionReady26(out var me) || !WorldInput(area,cursor) || BattleMini(area).Contains(cursor))return false;
            if(button==0)
            {
                companion26.Begin(-1,cursor,Time.unscaledTimeAsDouble,Time.frameCount);
                return true;
            }
            companion26.pressing=false;
            var target=battlefield.CompanionTarget26(area,cursor,me);
            if(target==null)return false;
            if(target.id==me.id)
            {
                string keys=LayoutKeys(me.hero,MouseScheme);
                for(int i=0;i<2;i++)
                    if(!Input.GetKey(KeyCode.LeftControl) && !Input.GetKey(KeyCode.RightControl) && Input.GetKey(PcCode(keys[i])))
                    {
                        CompanionCast26(me,i,"recall");return true;
                    }
                if(companion26.DoubleSelf(cursor*InterfaceScale,Time.unscaledTimeAsDouble))
                {
                    companion26.pending=false;companion26.enemy=null;
                    Order(new BattleOrder{type=CompanionInput26.Command,action="recall"});
                    return true;
                }
            }
            CompanionAttack26(me,target);
            return true;
        }

        void UpdateCompanionInput26()
        {
            if(!CompanionReady26(out var me)){companion26=default;return;}
            double now=Time.unscaledTimeAsDouble;
            if(companion26.ally!=null || companion26.enemy!=null)
            {
                // A lock cannot survive death or a trip through fog. Compare IDs on
                // the latest filtered snapshot instead of keeping a Unit reference.
                bool visible=false;
                foreach(var u in localView.units)
                    if(u.alive && (u.id==companion26.ally && CompanionInput26.Ally(me,u) ||
                        u.id==companion26.enemy && u.team!=me.team)){visible=true;break;}
                if(!visible)companion26.ally=companion26.enemy=null;
            }
            if(companion26.selfTap && now-companion26.selfAt>CompanionInput26.DoubleTap)companion26.selfTap=false;
            if(companion26.pending && now>companion26.due)
                CompanionCast26(me,companion26.pendingSlot,"tap");
            if(!companion26.pressing)return;
            var area=DesktopBattleArea(out var cursor);
            if((cursor-companion26.down).sqrMagnitude*InterfaceScale*InterfaceScale>81)companion26.dragged=true;
            if(Input.GetMouseButtonDown(1)){companion26.pressing=false;return;}
            if(Input.GetMouseButton(0) || companion26.frame==Time.frameCount)return;
            companion26.pressing=false;
            bool tile=companion26.slot>=0;
            if(tile && !companion26.dragged){CompanionTap26(me,companion26.slot);return;}
            if(!WorldInput(area,cursor) || BattleMini(area).Contains(cursor))return;
            if(companion26.Deploy(now))
            {
                if(!battlefield.TryGroundPoint(area,cursor,out var dest))return;
                if(tile)CompanionCast26(me,companion26.slot,"deploy",dest);
                else
                {
                    companion26.enemy=null;
                    Order(new BattleOrder{type=CompanionInput26.Command,action="deploy",p=new Point{x=dest.x,z=dest.z}});
                }
            }
            else if(!companion26.dragged)
                CompanionAttack26(me,battlefield.CompanionTarget26(area,cursor,me));
        }

        void DrawCompanionAim26(Rect area,Unit me)
        {
            if(Event.current.type!=EventType.Repaint || !companion26.Deploy(Time.unscaledTimeAsDouble) ||
                me?.hero!="kaltsit" || !me.alive || aiming!=null)return;
            var cursor=Event.current.mousePosition;
            if(WorldInput(area,cursor) && !BattleMini(area).Contains(cursor) &&
                battlefield.TryGroundPoint(area,cursor,out var dest))battlefield.CompanionGuide26(area,me,dest);
        }
    }
}
