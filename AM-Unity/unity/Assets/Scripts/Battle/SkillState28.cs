#if UNITY_STANDALONE_WIN
using System;

namespace AshLan
{
    // Optional local projection. Older hosts continue to use their original cooldowns.
    [Serializable] public sealed class SkillState28
    {
        public int[] cost, charges;
        public int recast, force;
        public int learn123, passive123;
        public float[] delay;

        public bool Again(int slot) => (uint)slot<4 && (recast & (1<<slot))!=0;
        public bool TryDelay(int slot,out float seconds)
        {
            seconds=delay!=null && (uint)slot<delay.Length?delay[slot]:-1;
            return seconds>=0 && !float.IsInfinity(seconds);
        }
    }
    // Native mixed rooms and the web service carry the original team snapshot.
    // Read only its timer; compressed frames already use skill28.delay[2].
    [Serializable] public struct NearlCast52 { public float rWait; }
    public partial class Unit
    {
        public SkillState28 skill28;
        public NearlCast52 nearl167;
        internal float NearlWait52
        {
            get
            {
                if(hero!="nearl2")return 0;
                if(nearl167.rWait>0 && !float.IsInfinity(nearl167.rWait))return nearl167.rWait;
                return skill28!=null && skill28.TryDelay(2,out float delay)?delay:0;
            }
        }
    }

    public sealed partial class LanClient
    {
        // Keep one formatting cache per skill, including the current cost and charges.
        internal struct SkillDetail28
        {
            string original,detail;
            int level,amount,stock,extra;
            bool blood;
            internal string Describe(string title,SkillState28 info,int i,int rank,bool usesBlood,bool free)
            {
                if(info==null || info.cost==null || (uint)i>=info.cost.Length || rank<=0)return title;
                int cost=free?0:info.cost[i];
                int charges=info.charges!=null && i<info.charges.Length ? info.charges[i] : -1;
                int force=usesBlood && i==1 ? info.force : 0;
                if(detail!=null && original==title && level==rank && amount==cost &&
                    stock==charges && blood==usesBlood && extra==force)return detail;
                original=title;level=rank;amount=cost;stock=charges;blood=usesBlood;extra=force;
                detail=title+"    等级 "+rank+"/"+(i==2?3:5);
                if(cost>0)detail+=(usesBlood?"    基础血液 ":"    基础法力 ")+cost;
                if(force>0)detail+="（无血珀 +"+force+"）";
                if(charges>=0)detail+="    剩余 "+charges+" 次";
                if(i==FourthSkill.Slot)detail+="    自动成长";
                return detail;
            }
        }
        readonly SkillDetail28[] skillDetails28=new SkillDetail28[4];
    }
}
#endif
