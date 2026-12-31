using System;
using UnityEngine;

namespace AshLan
{
    // These are additional snapshot fields, independent of the normal three spendable ranks.
    [Serializable] public sealed class Extra202 { public int extraRank; public float extraCooldown,wRemaining; }
    [Serializable] public sealed class Extra250
    {
        public int extraLv;
        public float extraCd,activeE;
#if UNITY_STANDALONE_WIN
        public int count;
        public float activeQ,activeR;
        public bool empower;
        public FourMark254[] marks;
        public FourSlash254[] slashes;
        public FourMist254 smoke;
#endif
    }
    public partial class Unit
    {
        public Extra202 talulah202;
        public Extra250 op250;
    }

    internal static class FourthSkill
    {
        internal const int Slot=3;
        internal const char Shortcut='C';
        // Combat slots, ranks, cooldowns and icon files remain in 2.5.4 wire order.
        // 2.5.4 resolve251 shares the fourth-skill permutation across all three PC kits.
        internal static bool SpecialLayout(string hero)
        {
#if UNITY_STANDALONE_WIN
            return Has(hero);
#else
            return hero=="talulah";
#endif
        }
        internal static int DisplaySlot(string hero,int slot) =>
            SpecialLayout(hero) && (slot==2 || slot==Slot) ? 5-slot : slot;

        internal static KeyCode Binding(string hero,bool mouse,int slot)
        {
            if(slot==0)return KeyCode.Q;
            if(SpecialLayout(hero))
            {
                if(slot==1)return mouse?KeyCode.W:KeyCode.Space;
                if(slot==2)return KeyCode.R;
                if(slot==Slot)return KeyCode.E;
                return KeyCode.None;
            }
            if(slot==1)return mouse?KeyCode.W:KeyCode.E;
            if(slot==2)return mouse?KeyCode.E:KeyCode.R;
            return slot==Slot && Has(hero)?KeyCode.C:KeyCode.None;
        }
        internal static KeyCode FollowKey(string hero,bool mouse)=>
            SpecialLayout(hero) && !mouse?KeyCode.F1:KeyCode.Space;
        internal static char KeyChar(string hero,bool mouse,int slot)
        {
            var code=Binding(hero,mouse,slot);
            return code==KeyCode.Space?' ':(char)('A'+(int)code-(int)KeyCode.A);
        }
        static readonly string[] LetterNames=BuildLetterNames();
        static string[] BuildLetterNames()
        {
            var letters=new string[26];
            for(int i=0;i<letters.Length;i++)letters[i]=((char)('A'+i)).ToString();
            return letters;
        }
        internal static string FormatKey(char key)=>key==' '?"空格":
            key>='A' && key<='Z'?LetterNames[key-'A']:key.ToString();
        internal static string TalulahName(int slot)=>slot==0?"强化双斩":slot==1?"蓄焰护盾":slot==2?"火雨":"守护指令";
        internal static bool ShieldSlash(Unit me)=>me?.hero=="talulah" && me.talulah202?.wRemaining>0;

        static readonly AimShape Target=new AimShape {shape="target",range=12};
        static readonly AimShape Fists=new AimShape {shape="cone",range=8,angle=90};

        internal static string Name(string id) => id=="talulah"?TalulahName(Slot):
            id=="crownslayer"?"吞咽苦厄":id=="chongyue"?"我无":null;
        internal static bool Has(string id)=>Name(id)!=null;
        internal static int Count(string id)=>Has(id)?4:3;
        internal static AimShape Guide(string id)=>id=="chongyue"?Fists:Has(id)?Target:null;
        internal static int Rank(Unit me)=>me?.hero=="talulah"?me.talulah202?.extraRank??0:me?.op250?.extraLv??0;
        internal static bool Recast(Unit me)=>me?.hero=="chongyue" && me.op250?.activeE>0;
        internal static float Cooldown(Unit me)=>me?.hero=="talulah"?me.talulah202?.extraCooldown??0:
            Recast(me)?0:me?.op250?.extraCd??0;

        internal static bool CanTarget(Unit me,Unit other)
        {
            if(me==null || other==null || !other.alive || other.id==me.id || other.chess23)return false;
            float dx=other.x-me.x,dz=other.z-me.z;
            if(dx*dx+dz*dz>Target.range*Target.range+.0001f)return false;
            bool building=other.kind=="tower" || other.kind=="base" || other.kind=="building";
            if(me.hero=="talulah")
                return other.team==me.team?other.kind=="hero":!building && other.kind!="construct";
            // Structures never allow the stealth dash. Other units' sight is checked by the server.
            return me.hero=="crownslayer" && other.team!=me.team && other.kind!="trioMimic" &&
                other.kind!="sentry" && (!building || dx*dx+dz*dz<=me.range*me.range+.0001f);
        }

        internal static BattleOrder Order(Unit me,Point p,Unit target)
        {
            if(me==null || !me.alive || !Has(me.hero) || p==null)return null;
            if(me.hero=="chongyue")
                return new BattleOrder {type="skill",i=Slot,slot=Slot,p=p,x=p.x,z=p.z};
            if(!CanTarget(me,target))return null;
            return new BattleOrder {type=me.hero=="talulah"?"talulahExtra":"skill",i=Slot,slot=Slot,
                target=target.id,x=target.x,z=target.z,p=new Point{x=target.x,z=target.z,target=target.id}};
        }
    }

    public sealed partial class LanClient
    {
        string DisplaySkillName(ContentEntry hero,int index)
        {
            if(hero?.id=="patriot")return NorthLabel(index,InputCaster());
            if(hero?.id=="talulah")return FourthSkill.TalulahName(index);
            return index==FourthSkill.Slot?FourthSkill.Name(hero?.id):PrtsSkillName(hero,index);
        }
    }

    public sealed partial class Battlefield
    {
        // The same confirmed actor list and cursor radius serve the indicator and the actual cast.
        internal Unit FourthTarget(Unit me,Point p)
        {
            if(me==null || p==null || me.hero=="chongyue")return null;
            return SkillTarget(me,SkillFootprint.For(me,FourthSkill.Slot,FourthSkill.Guide(me.hero)),new Vector2(p.x,p.z));
        }
    }
}
