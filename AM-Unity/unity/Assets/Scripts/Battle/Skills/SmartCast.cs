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
            if(me.hero=="swire2" && spec.pick==SkillLock.Shield)
                return CoinHeal(me,spec.reach,onlyId:onlyId,parameters:spec.parameters);
            if(spec.pick==SkillLock.Nearest || spec.pick==SkillLock.Heal)
            {
                var selected=SkillTarget(me,spec,SkillPosition(me));
                return onlyId==null || selected?.id==onlyId ? selected : null;
            }
            if(spell!=null && spec.area!=SkillArea.Lock || spec.reach<=0 ||
                spec.area==SkillArea.Aura || spec.area==SkillArea.Empower || spec.area==SkillArea.Self ||
                spec.pick==SkillLock.Shield)return null;
            if(spell==null && me.hero=="saria" && slot==0)
            {
                var patient=RescueTarget(me,spec.reach,onlyId,true);
                if(patient!=null)return patient;
            }
            if(spec.pick==SkillLock.Operator && me.hero=="lee")
                return RescueTarget(me,spec.reach,onlyId,parameters:spec.parameters);
            bool smite=spell=="smite";
            bool charge=spell==null && slot==2 && SunCharge.Ready(me);
            bool heroOnly=HeroesOnly || spec.heroesOnly || charge || spec.pick==SkillLock.Decay || spec.pick==SkillLock.Link;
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
                float d=(SkillPosition(u)-origin).sqrMagnitude;
                if(d>reach*reach && !(me.hero=="ray" && spec.pick==SkillLock.Operator &&
                    OperatorTargeting.Spotted(current,me,u,spec.parameters)))continue;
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

        // Prefer the ally with the lowest remaining health fraction. Keep
        // the same target through confirmation, even if another ally gets hit.
        Unit RescueTarget(Unit me,float reach,string onlyId,bool injuredOnly=false,SkillParameters parameters=null)
        {
            Unit best=null;
            float lowest=float.PositiveInfinity,nearest=float.PositiveInfinity;
            foreach(var actor in actors.Values)
            {
                var ally=actor.unit;
                if(onlyId!=null && ally.id!=onlyId || !SkillVisible(actor) ||
                    !OperatorTargeting.Rescue(me,ally,parameters) || ally.maxHp<=0)continue;
                if(injuredOnly && (ally.id==me.id || ally.hp>=ally.maxHp))continue;
                float distance=(SkillPosition(ally)-SkillPosition(me)).sqrMagnitude;
                if(distance>reach*reach+.0001f)continue;
                float fraction=ally.hp/ally.maxHp;
                if(fraction>lowest || fraction==lowest && (distance>nearest ||
                    distance==nearest && string.CompareOrdinal(ally.id,best.id)>=0))continue;
                lowest=fraction;
                nearest=distance;
                best=ally;
            }
            return best;
        }
    }

    public sealed partial class LanClient
    {
        // GUI units scale with the HUD. Measure displacement from key-down,
        // so small back-and-forth movements never accumulate into manual aim.
        const float ManualAimRadius=14f;
        Vector2 smartMouseOrigin;
        Unit desktopSuggestion,touchSuggestion;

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

        Unit PreviewSuggestion(out bool lost)
        {
            lost=false;
            if(Event.current.type!=EventType.Repaint || aiming!="skill" && aiming!="summon")return null;
            bool touch=TouchInterface;
            if(touch?(!mobileTouches.QuickAim || returnArmedAtPress || touchSuggestion==null):
                !FollowSuggestion(Event.current.mousePosition))return null;
            var current=SuggestedTarget(touch?touchSuggestion.id:desktopSuggestion.id);
            lost=current==null;
            if(!lost)
            {
                if(touch)touchSuggestion=current;
                else desktopSuggestion=current;
            }
            return current;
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
            ConfirmShown(shown);
            return true;
        }

        void ConfirmShown(Unit shown)
        {
            var current=SuggestedTarget(shown.id);
            if(current==null)
            {
                aiming=null;
                cooldownTip="目标已离开施法范围或失效";
                cooldownTipUntil=Time.unscaledTime+.9f;
            }
            else CastSuggestion(GroundOnly(aiming,slot)?shown:current);
        }
    }
}
