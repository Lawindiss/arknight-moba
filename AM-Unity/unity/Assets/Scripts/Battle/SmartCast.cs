using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        const float LowMinionHealth=.30f;

        // Search confirmed positions only. A confirmation may validate the
        // last highlighted unit, but must never silently switch to another.
        internal Unit SmartTarget(Unit me,int slot,AimShape guide,string spell,string onlyId=null)
        {
            if(me==null || !me.alive || spell==null && guide==null)return null;
            var spec=spell==null?SkillFootprint.For(me,slot,guide):SummonerArea(spell);
            if(spell!=null && spec.area!=SkillArea.Lock || spec.reach<=0 ||
                spec.area==SkillArea.Aura || spec.area==SkillArea.Empower || spec.area==SkillArea.Self ||
                spec.pick==SkillLock.Shield || spec.pick==SkillLock.Heal)return null;
            bool smite=spell=="smite";
            bool charge=spell==null && slot==2 && SunCharge2513.Ready(me);
            bool heroOnly=HeroesOnly || charge || spec.pick==SkillLock.Decay || spec.pick==SkillLock.Link;
            float reach=spec.reach+spec.Padding+(smite ? .001f : 0);
            var origin=SkillPosition(me);
            Unit best=null;
            int tier=4;
            float distance=float.PositiveInfinity;
            foreach(var actor in actors.Values)
            {
                var u=actor.unit;
                if(onlyId!=null && u.id!=onlyId || !SkillVisible(actor) || !EnemyTarget(u,me.team,heroOnly))continue;
                if(charge && (u.kind!="hero" || u.hexMirror206))continue;
                if(spell=="ignite" && !IgniteTarget(u))continue;
                if(spec.pick==SkillLock.Fourth && !FourthSkill.CanTarget(me,u))continue;
                float d=(SkillPosition(u)-origin).sqrMagnitude;
                if(d>reach*reach)continue;
                int rank;
                if(u.team=="N" && NeutralMotion.IsNeutral(u))rank=1;
                else if(smite)continue;
                else if(u.kind=="hero")rank=0;
                else if(u.kind=="minion")rank=u.maxHp>0 && u.hp<=u.maxHp*LowMinionHealth?2:3;
                else continue;
                if(rank>tier || rank==tier && (d>distance || d==distance && string.CompareOrdinal(u.id,best.id)>=0))continue;
                if(spec.pick==SkillLock.Trap && !SkillClear(SkillPosition(u)))continue;
                best=u;tier=rank;distance=d;
            }
            // Link has a forced ally preference in the match rules.
            if(best!=null && spec.pick==SkillLock.Link && SkillTarget(me,spec,SkillPosition(best))!=best)return null;
            return best;
        }
    }

    public sealed partial class LanClient
    {
        // GUI units scale with the HUD. Measure displacement from key-down,
        // so small back-and-forth movements never accumulate into manual aim.
        const float ManualAimRadius=14f;
        Vector2 smartMouseOrigin;
        Unit desktopSuggestion;

        Unit SuggestedTarget(string onlyId=null)
        {
            if(aiming!="skill" && aiming!="summon")return null;
            return battlefield?.SmartTarget(InputCaster(),slot,aiming=="skill"?CurrentAim(slot):null,AimedSummoner,onlyId);
        }

        void BeginDesktopSuggestion(Vector2 cursor)
        {
            smartMouseOrigin=cursor;
            desktopSuggestion=SuggestedTarget();
        }

        bool FollowSuggestion(Vector2 cursor)
        {
            if((cursor-smartMouseOrigin).sqrMagnitude>ManualAimRadius*ManualAimRadius ||
                aiming!="skill" && aiming!="summon")
                desktopSuggestion=null;
            return desktopSuggestion!=null;
        }

        Unit PreviewSuggestion()
        {
            if(Event.current.type!=EventType.Repaint)return null;
            if(TouchInterface)
                return mobileTouches.QuickAim && !returnArmedAtPress?SuggestedTarget():null;
            if(!FollowSuggestion(Event.current.mousePosition))return null;
            return desktopSuggestion=SuggestedTarget();
        }

        void CastSuggestion(Unit target)
        {
            LocalPoint(new Point{x=target.x,z=target.z},target);
        }

        bool ConfirmSuggestion(Vector2 cursor)
        {
            if(!FollowSuggestion(cursor))return false;
            var shown=desktopSuggestion;
            desktopSuggestion=null;
            var current=SuggestedTarget(shown.id);
            if(current==null)
            {
                aiming=null;
                cooldownTip="目标已离开施法范围或失效";
                cooldownTipUntil=Time.unscaledTime+.9f;
            }
            else CastSuggestion(GroundOnly(aiming,slot)?shown:current);
            return true;
        }
    }
}
