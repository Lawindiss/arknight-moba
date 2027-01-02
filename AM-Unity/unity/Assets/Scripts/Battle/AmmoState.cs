namespace AshLan
{
#if UNITY_STANDALONE_WIN
    // Use the same wire names for full LAN snapshots and the Windows display projection.
    // Value types keep absent magazines empty without allocating one object per skill.
    [System.Serializable] public struct AmmoBuff
    {
        public float t;
        public int charges,maxCharges;
    }
    public partial class AudioBuffs
    {
        public AmmoBuff typhon1,typhon2,schwarz2,ceobe1,exusiai0,exusiai2;
    }
    [System.Serializable] public struct WisdelAmmo
    {
        public int reserveQuarters,reserveMaxQuarters,Rammo;
        public bool Ractive;
    }
    public partial class Unit
    {
        public WisdelAmmo ew195;
        public bool connected,bot;
    }
    public partial class SkillMotionState
    {
        public int ammo,maxAmmo;
        public float ammoProgress,ammoInterval;
    }
    public sealed partial class MagallanState209
    {
        public int ammo,ammoCap;
        public string qPhase;
    }
#endif

    // No predictions from skill level, cooldown, animation, or previous snapshots.
    internal static class AmmoState
    {
        internal struct Meter
        {
            public int current,max;
            public float fraction;
            public string label;
        }

#if UNITY_STANDALONE_WIN
        static Meter Stock(string label,int current,int max,float fraction=0)
        {
            if(max<=0 || current<0 || current>max)return default;
            return new Meter {label=label,current=current,max=max,
                fraction=current<max && fraction>0 && fraction<1 ? fraction : 0};
        }
        static Meter Active(string label,AmmoBuff buff)
        {
            return buff.t>0 && buff.charges>0 ? Stock(label,buff.charges,buff.maxCharges) : default;
        }
#endif

        internal static bool Read(Unit u,out Meter first,out Meter second)
        {
            first=second=default;
#if UNITY_STANDALONE_WIN
            if(u==null || !u.alive || u.kind!="hero" || (!u.connected && !u.bot))return false;
            switch(u.hero)
            {
                case "bagpipe":
                    var b=u.duo149y;
                    if(b!=null && b.maxAmmo>0 && b.ammoInterval>0)
                        first=Stock("弹药",b.ammo,b.maxAmmo,b.ammoProgress/b.ammoInterval);
                    break;
                case "ray":
                    // Only archived snapshots omit the magazine capacity.
                    var r=u.trio209;
                    if(r!=null && !string.IsNullOrEmpty(r.qPhase))first=Stock("弹药",r.ammo,r.ammoCap>0?r.ammoCap:10);
                    break;
                case "wisdel":
                    var w=u.ew195;
                    if(w.reserveMaxQuarters<=0 || w.reserveMaxQuarters%4!=0 ||
                       (uint)w.reserveQuarters>(uint)w.reserveMaxQuarters)return false;
                    // R spends the whole rounds of the same reserve. Keep its partial round.
                    if(w.Ractive && w.Rammo!=w.reserveQuarters/4)return false;
                    first=Stock(w.Ractive?"R":"备弹",w.reserveQuarters/4,w.reserveMaxQuarters/4,w.reserveQuarters%4*.25f);
                    break;
                case "typhon":
                    if(u.buffs!=null)first=u.typhonShotsP0>0?Active("R",u.buffs.typhon2):Active("E",u.buffs.typhon1);
                    break;
                case "schwarz": if(u.buffs!=null)first=Active("R",u.buffs.schwarz2);break;
                case "ceobe":   if(u.buffs!=null)first=Active("E",u.buffs.ceobe1);break;
                case "exusiai":
                    if(u.buffs==null)return false;
                    // R takes priority when cast during Q. A salvo spends one round.
                    first=Active("R",u.buffs.exusiai2);
                    var q=Active("Q",u.buffs.exusiai0);
                    if(first.max==0)first=q;
                    else second=q;
                    break;
            }
            return first.max>0;
#else
            return false;
#endif
        }
    }
}
