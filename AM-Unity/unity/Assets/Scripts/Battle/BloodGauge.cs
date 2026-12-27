using UnityEngine;

namespace AshLan
{
    [System.Serializable]
    public sealed class BloodReserve
    {
        public float blood,maxBlood,nextIn,guardCd,guardRemaining,remaining;
        public int charges;
        public bool unlocked;
        public string possessed,bodyId;
    }

    public partial class Unit
    {
        public BloodReserve duke234;

        // A projection without the private fields still gets the correct public meter.
        public bool UsesBlood => hero=="duke234";
        public bool HasBloodInfo => UsesBlood && duke234!=null && duke234.maxBlood>0;
        public float ResourceValue => HasBloodInfo?duke234.blood:mp;
        public float ResourceLimit => HasBloodInfo?duke234.maxBlood:maxMp;
        public Color ResourceTint(Color standard) => UsesBlood?new Color32(214,32,68,255):standard;
    }

    public sealed partial class LanClient
    {
        void DrawBloodBadge(Rect rect, Unit me, int index, int rank, float cd)
        {
            if(rank<1 || me==null || !me.HasBloodInfo || cd>0 || (index!=1 && index!=2))return;
            bool locked=index==2 && !me.duke234.unlocked;
            if(index==2 && !locked)return;
            string text=locked?"锁":me.duke234.charges>1?"2":me.duke234.charges==1?"1":"0";
            var badge=new Rect(rect.xMax-15,rect.y,15,15);
            Glass(badge,locked?DockInk:new Color32(157,14,41,240),3);
            BattleLabel(badge,text,dockBadge,locked?BattleGold:Color.white);
        }
    }
}
