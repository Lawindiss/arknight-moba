using System;
using UnityEngine;

namespace AshLan
{
    // Sample the neutral's source poses on the server clock, including replay seeks.
    sealed class NeutralMotion
    {
        public static bool IsNeutral(Unit u) => u.kind=="camp" || u.kind=="crab";
        // Regular camp snapshots carry the camp key only. Use the original
        // CAMP_DEF labels, including the red/blue overrides from BUFF_NATIVE150.
        public static string DisplayName(Unit u)
        {
            if(!string.IsNullOrEmpty(u.name))return u.name;
            switch(u.camp)
            {
                case "red": return "高普尼克";
                case "blue": return "流泪小子";
                case "wolf": return "猎犬哨站";
                case "golem": return "重装守卫";
                case "raptor": return "源石虫群哨";
                case "gromp": return "变异源石虫";
                default: return u.kind=="crab"?"鸭爵":"中立首领";
            }
        }

        public static bool IsEpic(Unit u) => u.epic163=="dragon" || u.epic163=="baron" ||
            (u.role!=null && (u.role.StartsWith("dragon",StringComparison.Ordinal) || u.role.StartsWith("boss",StringComparison.Ordinal))) ||
            (u.id!=null && (u.id.StartsWith("dragon-",StringComparison.Ordinal) || u.id.StartsWith("baron-",StringComparison.Ordinal)));

        public static string Key(Unit u)
        {
            switch(u.role)
            {
                case "wolf":case "raptor":case "golem":case "gromp":case "red":case "blue":case "duck163":
                case "dragonelectric":case "dragonfire":case "dragonwater":case "dragonice":case "dragonearth":
                case "bossIshar":case "bossSui":case "bossSami": return u.role;
            }
            if(u.epic163=="dragon" || u.id?.StartsWith("dragon-",StringComparison.Ordinal)==true)
            {
                switch(u.element163)
                {
                    case "fire":case "water":case "ice":case "earth":return "dragon"+u.element163;
                    default:return "dragonelectric";
                }
            }
            if(u.epic163=="baron" || u.id?.StartsWith("baron-",StringComparison.Ordinal)==true)
                return u.baron163=="bossSami" || u.baron163=="bossSui"?u.baron163:"bossIshar";
            if(u.kind=="crab")return "duck163";
            switch(u.camp)
            {
                case "wolf":case "raptor":case "golem":case "gromp":case "red":case "blue":return u.camp;
                default:return null;
            }
        }

        int lastEvent,action=-1,previousRow=-1;
        float start,duration,rowStart,deathAt,hitAt,ignoreThrough;
        bool observed,alive;

        public NeutralMotion(){Reset();}
        public void Reset(float ignoreEventsThrough=float.NegativeInfinity)
        {
            observed=alive=false;lastEvent=0;action=previousRow=-1;
            hitAt=deathAt=float.NegativeInfinity;ignoreThrough=ignoreEventsThrough;
        }

        public float Hit(float now) => alive?Mathf.Clamp01(1-(now-hitAt)/.18f):0;
        public bool Visible(float now,float deathDuration) => alive || now-deathAt<deathDuration;

        static OperatorMotion.Pose Once(int row,float age,float length)
        {
            float speed=1/Mathf.Max(.01f,length);
            return new OperatorMotion.Pose(row,Mathf.Clamp01(age*speed),speed);
        }

        static int CastRow(string action,string clip,string[] names,int slot=0)
        {
            if(action!="skill")return 2;
            if(!string.IsNullOrEmpty(clip))
                for(int i=3;i<=5;i++)if(names[i]==clip)return i;
            return 3+Mathf.Clamp(slot,0,2);
        }

        public OperatorMotion.Pose Sample(Unit u,CombatEvent[] events,float now,float[] lengths,string[] names,bool hasHit)
        {
            if(observed && alive && !u.alive)deathAt=now;
            if(observed && !alive && u.alive)Reset(ignoreEventsThrough:now-.0001f);
            alive=u.alive;
            foreach(var e in events??Array.Empty<CombatEvent>())
            {
                if(e.id<=lastEvent || e.time>now)continue;
                lastEvent=e.id;
                if(e.time<=ignoreThrough)continue;
                if(e.type=="combatReward1517" && !alive && e.killedId==u.id)deathAt=e.time;
                if(!alive)continue;
                if(e.type=="hit" && e.to==u.id && e.n>0)hitAt=e.time;
                if(e.from!=u.id || (e.type!="neutralCast163" && e.type!="attack" && e.type!="skill"))continue;
                if(e.type=="neutralCast163" && !string.IsNullOrEmpty(e.role) && !string.IsNullOrEmpty(u.role) && e.role!=u.role)continue;
                action=CastRow(e.type=="neutralCast163"?e.action:e.type,e.animation,names,e.slot);
                start=e.time;
                duration=e.duration>0?e.duration:e.attackDuration153>0?e.attackDuration153:lengths[action];
            }
            bool first=!observed;
            observed=true;
            if(!alive)return Once(6,now-deathAt,lengths[6]);

            var cast=u.nativeCast170;
            if(u.leash170?.returning==true || (u.anim=="move" && cast==null && u.leash170?.engaged==true))
                action=-1;
            if(cast!=null && now>=cast.started && now<cast.end)
            {
                previousRow=-1;
                return Once(CastRow(cast.action,cast.animation,names),now-cast.started,cast.end-cast.started);
            }
            if(action>=0 && now<start+duration)
            {
                previousRow=-1;return Once(action,now-start,duration);
            }
            bool runningDuck=u.kind=="crab" && (u.anim=="run" || u.anim=="move" && u.speed>9);
            int row=runningDuck?2:u.anim=="move"?1:u.anim=="attack"?2:u.anim=="skill"?3:0;
            // Do not restart a finished action just because the last snapshot still names it.
            if(action==row && now>=start+duration)row=0;
            else if(row<2)action=-1;
            if(row==0 && hasHit && now-hitAt<.18f)return Once(7,now-hitAt,.18f);
            if(row!=previousRow){rowStart=first && row<2?0:now;previousRow=row;}
            if(row>=2 && !runningDuck)return Once(row,now-rowStart,lengths[row]);
            float speed=1/lengths[row];
            return new OperatorMotion.Pose(row,Mathf.Repeat((now-rowStart)*speed,1),speed,1,true);
        }
    }
}
