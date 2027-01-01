#if UNITY_STANDALONE_WIN || UNITY_ANDROID
namespace AshLan
{
    // The mobile renderer uses the same quality tiers with a smaller resident texture cache.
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
 // Only project live team ammunition. Keep target IDs, hidden rows and roster data out.
 const armed=new Set(['ray','bagpipe','wisdel','typhon','schwarz','ceobe','exusiai']);
 function mag(row,u,key){
    const b=u.buffs?.[key];
    if(b?.t>0 && b.charges>0 && b.maxCharges>0)
       row.buffs[key]={t:b.t,charges:b.charges,maxCharges:b.maxCharges};
 }
 ashLocalUnit=function(u,units,side,now){
   const row=local(u,units,side,now);
   if(row && units && u?.hero==='ines' && u.alive && u.visible!==false && u.buffs?.ines1?.t>0)
      row.buffs.ines1={t:u.buffs.ines1.t};
   if(row && units && side && side===u?.team && u.kind==='hero' && u.alive && u.visible!==false && armed.has(u.hero)){
      row.connected=u.connected;row.bot=u.bot;
      switch(u.hero){
       case 'ray':break; // The filtered trio209 already carries ammo, aiming, selection clocks and shots.
       case 'wisdel':if(u.ew195){
         const {reserveQuarters,reserveMaxQuarters,Ractive,Rammo}=u.ew195;
         if(Number.isInteger(reserveQuarters))row.ew195={reserveQuarters,reserveMaxQuarters,Ractive,Rammo};
       }break;
       case 'bagpipe':break; // duo149y is already present in the original row.
       case 'typhon':mag(row,u,'typhon1');mag(row,u,'typhon2');break;
       case 'schwarz':mag(row,u,'schwarz2');break;
       case 'ceobe':mag(row,u,'ceobe1');break;
       case 'exusiai':mag(row,u,'exusiai0');mag(row,u,'exusiai2');break;
      }
   }
   if(row && units && u?.kind==='hero' && u.visible!==false){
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
    if(!row.winner && side){
       // Already fog-filtered team snapshot. Never enumerate private match arrays.
       const coin=({id,team,x,z,dx,dz,speed,remaining,armed,owner})=>({
           id,team,x,z,dx,dz,speed,remaining,armed,
           owner:view.units?.some(u=>u?.id===owner && u.visible!==false)?owner:undefined
       });
       if(view.swireShots158?.length)row.coins4=view.swireShots158.map(coin);
       if(view.swireTraps158?.length)row.gifts4=view.swireTraps158.map(coin);
    }
    return row;
 };
})();
";
    }
#endif
}
#endif
