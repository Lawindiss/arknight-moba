#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.Globalization;
using UnityEngine;

namespace AshLan
{
    public partial class Snapshot { public PracticeReport27 practice27; }

    [Serializable] public sealed class PracticeStats27
    {
        public float total,physical,arts,@true,shieldAbsorbed,effectiveSeconds,dps;
        public int hitCount;
    }

    [Serializable] public sealed class PracticeDummy27
    {
        public string id,mode;
        public float hp,maxHp,armor,mr,shield;
        public bool alive;
        public PracticeStats27 stats;
    }

    [Serializable] public sealed class PracticeLimits27 { public int gold,teamCost,dummies; }
    [Serializable] public sealed class PracticeInterval27
    {
        public string hero,name;
        public float configuredBaseSeconds,defaultBaseSeconds,derivedSeconds;
    }
    [Serializable] public sealed class PracticeTiming27
    {
        public string hero,name;
        public int windupMs,protectMs,defaultWindupMs;
    }
    [Serializable] public sealed class PracticeReport27
    {
        public bool enabled,detail;
        public int undo;
        public PracticeStats27 own;
        public PracticeLimits27 limits;
        public PracticeDummy27[] dummies;
        public string[] heroes;
        public PracticeInterval27 interval;
        public PracticeTiming27 timing;

        internal int Find(string id)
        {
            if(!string.IsNullOrEmpty(id) && dummies!=null)
                for(int i=0;i<dummies.Length;i++)if(dummies[i].id==id)return i;
            return -1;
        }
    }

    // Deliberately separate from BattleOrder. No targetId or remote player field.
    // Absent ai/minions/jungle flags must not disable those systems when clearing.
    [Serializable] internal sealed class PracticeCommand27
    {
        public string type="training176",action,op,id,team,hero,mode;
        public int value,windupMs,protectMs,maxHp;
        public float seconds,x,z,armor,mr,shield;
        public bool clearMinions,clearJungle;

        internal static bool Parse(string text,float min,float max,out float number)
        {
            return float.TryParse(text,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out number) &&
                number>=min && number<=max;
        }
        internal static bool Available(MatchOptions o,bool pc,bool embedded,bool network,bool replay,string winner)
            => pc && embedded && !network && !replay && o!=null && o.training &&
                !o.trial && !o.dukeTrial && string.IsNullOrEmpty(winner);

        internal static PracticeCommand27 Amount(string action,string op,string text,string team,int limit)
        {
            if(action=="level")
            {
                if(!int.TryParse(text,NumberStyles.None,CultureInfo.InvariantCulture,out int level))return null;
                return new PracticeCommand27{action=action,value=Math.Max(1,Math.Min(18,level))};
            }
            if((action!="gold" && action!="teamCost") || (team!="A" && team!="E") || limit<=0)return null;
            int amount=0;
            if(op!="zero" && !int.TryParse(text,NumberStyles.None,CultureInfo.InvariantCulture,out amount))return null;
            if(op!="add" && op!="subtract" && op!="set" && op!="zero")return null;
            return new PracticeCommand27{action=action,op=op=="subtract"?"add":op,team=team,
                value=Math.Min(amount,limit)*(op=="subtract"?-1:1)};
        }

        internal static PracticeCommand27 Clear(bool jungle,TrainingControls state)
        {
            // The authority can only remove wild units while spawns are disabled.
            if(state==null || jungle && state.jungle)return null;
            return new PracticeCommand27{action="controls",clearMinions=!jungle,clearJungle=jungle};
        }

        internal static PracticeCommand27 Interval(PracticeReport27 report,string hero,string op,string text)
        {
            if(report?.enabled!=true || string.IsNullOrEmpty(hero) || report.interval?.hero!=hero ||
                op!="set" && op!="reset" && op!="resetAll")return null;
            float seconds=0;
            if(op=="set" && !Parse(text,.1f,5,out seconds))return null;
            return new PracticeCommand27{action="attackInterval176",hero=hero,op=op,seconds=seconds};
        }

        internal static PracticeCommand27 Timing(PracticeReport27 report,string hero,string op,string windup,string protect)
        {
            if(report?.enabled!=true || string.IsNullOrEmpty(hero) || report.timing?.hero!=hero || op!="set" && op!="reset")return null;
            int a=0,b=0;
            if(op=="set" && (!int.TryParse(windup,NumberStyles.None,CultureInfo.InvariantCulture,out a) || a>600 ||
                !int.TryParse(protect,NumberStyles.None,CultureInfo.InvariantCulture,out b) || b>150))return null;
            return new PracticeCommand27{action="attackTiming194",hero=hero,op=op,windupMs=a,protectMs=b};
        }
    }

    internal sealed class PracticeDraft27
    {
        internal string hp="10000",armor="0",mr="0",shield="0";
        internal bool locked=true;
        internal void Read(PracticeDummy27 row)
        {
            if(row==null)return;
            hp=row.maxHp.ToString("0",CultureInfo.InvariantCulture);
            armor=row.armor.ToString("0.###",CultureInfo.InvariantCulture);
            mr=row.mr.ToString("0.###",CultureInfo.InvariantCulture);
            shield=row.shield.ToString("0.###",CultureInfo.InvariantCulture);
            locked=row.mode!="durable";
        }

        internal PracticeCommand27 Dummy(PracticeReport27 report,string action,string id,float x=0,float z=0)
        {
            if(report?.enabled!=true || report.dummies==null)return null;
            if(action=="dummyAdd")
            {
                if(report.dummies.Length>=(report.limits?.dummies>0?report.limits.dummies:12) || !(Math.Abs(x)<=2048 && Math.Abs(z)<=2048))return null;
            }
            else if(report.Find(id)<0)return null;
            else if(action=="dummyRemove")return new PracticeCommand27{action=action,id=id};
            else if(action!="dummyUpdate")return null;
            if(!int.TryParse(hp,NumberStyles.None,CultureInfo.InvariantCulture,out int maxHp) || maxHp<1 || maxHp>10000000 ||
                !PracticeCommand27.Parse(armor,0,1000,out float a) || !PracticeCommand27.Parse(mr,0,1000,out float m) ||
                !PracticeCommand27.Parse(shield,0,10000000,out float s))return null;
            return new PracticeCommand27{action=action,id=id,maxHp=maxHp,armor=a,mr=m,shield=s,mode=locked?"locked":"durable",x=x,z=z};
        }

        internal PracticeCommand27 Ahead(PracticeReport27 report,Unit me,MapData map)
        {
            if(me==null || map==null)return null;
            var goal=me.team=="A"?map.enemyBase:map.allyBase;
            float dx=(goal?.x??0)-me.x,dz=(goal?.z??0)-me.z;
            double distance=Math.Sqrt(dx*dx+dz*dz);
            float k=distance>0?(float)(8/distance):0;
            return Dummy(report,"dummyAdd",null,me.x+dx*k,me.z+dz*k);
        }
    }

    public sealed partial class LanClient
    {
        bool PracticeReady27 => localView?.training176?.controls!=null &&
            PracticeCommand27.Available(options,PcSettingsSupported && !TouchInterface,localMatch!=null,
                room!=null || nativeRoom!=null,playingReplay!=null || rulesTraining!=null,localView.winner);

        bool PracticeSend27(PracticeCommand27 command)
        {
            if(!PracticeReady27 || command==null || command.type!="practiceView27" &&
                (command.type!="training176" || localView.practice27?.enabled!=true))return false;
            string json=JsonUtility.ToJson(command);
            if(scheduledBattle)orderResults.Enqueue((localMatch.ScheduleOrder(json),command.type,0));
            else ShowOrderResult(localMatch.Order(json),command.type,0);
            return true; // Queued. Only the following authoritative frame confirms success.
        }
    }
}
#endif
