// The original beacon style widens the desktop dock for Exusiai only. Its
// !important rules also overrode the existing mobile151 layout. Keep actual
// phone controls and state, and restore that layout for the beacon owner.
(function rangedExuMobile194(){
 const id='rangedExuMobile194';if(document.getElementById(id))return;
 const style=document.createElement('style');style.id=id;style.textContent=`
html.mobile149o.mobile151 #combatDock.hasBeacon1512{width:174px!important;max-width:174px!important;min-width:0!important;grid-template-columns:minmax(0,1fr)!important}
html.mobile149o.mobile151 #combatDock.hasBeacon1512>section{min-width:0!important;max-width:100%!important;box-sizing:border-box}
html.mobile149o.mobile151 #combatDock.hasBeacon1512 .dockIdentity{min-width:0!important;max-width:100%!important;box-sizing:border-box}
html.mobile149o.mobile151 #combatDock.hasBeacon1512 .dockAux{display:none!important}
@media(max-width:720px){html.mobile149o.mobile151 #combatDock.hasBeacon1512{width:160px!important;max-width:160px!important}}
`;document.head.append(style);
 window.__RANGED_EXU_UI194=Object.freeze({state(){const box=e=>{if(!e)return null;const r=e.getBoundingClientRect(),s=getComputedStyle(e);return{x:r.x,y:r.y,w:r.width,h:r.height,display:s.display,visible:s.display!=='none'&&s.visibility!=='hidden'&&r.width>0&&r.height>0};},dock=document.getElementById('combatDock');return{scope:'existing mobile151 beacon-owner layout',applies:document.documentElement.classList.contains('mobile149o')&&document.documentElement.classList.contains('mobile151')&&!!dock?.classList.contains('hasBeacon1512'),dock:box(dock),hp:box(document.getElementById('dockHpFill')?.parentElement),mana:box(document.getElementById('dockMpFill')?.parentElement),desktopAuxiliaryCopy:box(dock?.querySelector('.dockAux')),phoneButtons:Object.fromEntries(['mobileBeacon1512','mobileSummon0','mobileSummon1','mobileSummon2','mobileRecall149o','mobileSkill0','mobileSkill1','mobileSkill2','mobileAttack149o'].map(id=>[id,box(document.getElementById(id))]))};}});
})();
