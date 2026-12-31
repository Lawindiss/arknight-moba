#if UNITY_STANDALONE_WIN
namespace AshLan
{
    // Match the approved effect quality on PC. No preview process or extra settings UI.
    internal static class FxQuality257D
    {
        static int cached=-1;
        internal static int Level
        {
            get
            {
                if(cached>=0)return cached;
                int value=UnityEngine.PlayerPrefs.GetInt("ash.pc.fxQuality.v1",2);
                cached=(uint)value<=3?value:2;
                return cached;
            }
        }
    }
    [System.Serializable] public sealed class Coin4 { public float x,z,dx,dz,speed,remaining; public string id,owner,team; public bool armed; }
    public partial class Snapshot { public Coin4[] coins4,gifts4; }
    public partial class Unit { public float pulse4,power4; public bool nearlLight258; }
#if !UNITY_EDITOR
    internal static class FormationVisual257E
    {
        // Only decorate existing filtered display snapshots. Never change the match or catalog.
        internal const string Source=@";(function visualProjection257E(){
 const local=ashLocalUnit;
 ashLocalUnit=function(u,units,side,now){
   const row=local(u,units,side,now);
   if(row && units && u?.kind==='hero' && u.visible!==false && battle?.[ashContact87]){
      if(u.alive)switch(u.hero){
       // Only expose the permanent bit for an already visible operator, never her charge or target.
       case 'nearl2':if(u.nearl167?.unlocked===true && !u.hexMirror206)row.nearlLight258=true;break;
       case 'ascln':row.power4=u.buffs?.ascln2?.t||0;row.pulse4=u.buffs?.ascln1?.t||0;break;
       case 'mudrock':if(u.mudrock1512){
         const v=u.mudrock1512;
         row.mudrock1512={shields:v.shields,maxShields:v.maxShields,qRemaining:v.qRemaining,channelRemaining:v.channelRemaining,rRemaining:v.rRemaining};
       }break;
       case 'gdglow':row.pulse4=u.gdglow1516?.eRemaining||0;row.power4=u.gdglow1516?.rRemaining||0;break;
       case 'dusk':row.power4=u.dusk1517?.rRemaining||0;break;
       case 'ceobe':row.power4=u.ceobe149w?.active?1:0;break;
       case 'schwarz':row.power4=u.schwarz149m?.aiming?1:0;break;
      }
   }
   return row;
 };
 const view4=ashLocalView;
 ashLocalView=function(view,side){
    const row=view4(view,side);
    if(!row.winner && battle?.[ashContact87]){
       // Already fog-filtered team snapshot. Never enumerate private match arrays.
       if(view.swireShots158?.length)row.coins4=view.swireShots158;
       if(view.swireTraps158?.length)row.gifts4=view.swireTraps158;
    }
    return row;
 };
})();
";
    }
#endif
}
#endif
