'use strict';
// Preserve shop DOM while passive income changes. Structural changes still use
// the original shop builder and authoritative purchase/sell command pipeline.
const assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs');
const BEGIN='/* SHOP194_REFRESH_BEGIN */',END='/* SHOP194_REFRESH_END */';
// Landscape phones need a bounded header and a single inventory row. Keep the
// actual item/detail scrollers flexible; never let the pinned buy button consume
// their entire height. Portrait and desktop layouts retain their existing rules.
const mobileLayout=`html.prts12 #shop#shop #autoEquipRow171 button{color:#e4efed!important;background:#233c40!important;border-color:#617d80!important}
html.prts12 #shop#shop #itemHud160{color:#dce9e7!important}
@media(orientation:landscape) and (max-height:520px){
html.mobile149o #shop#shop.open{display:grid!important;grid-template-columns:minmax(200px,1fr) minmax(0,1fr)!important;grid-template-rows:22px 19px minmax(0,1fr)!important;column-gap:10px!important;row-gap:0!important}
html.mobile149o #shop#shop>h3{grid-column:1!important;grid-row:1!important;align-self:center!important}
html.mobile149o #shop#shop>#shopGold{grid-column:1!important;grid-row:2!important;line-height:16px!important;margin:0!important;white-space:nowrap!important}
html.mobile149o #shop#shop>#autoEquipRow171{grid-column:2!important;grid-row:1 / 3!important;align-items:center!important;justify-content:flex-end!important;gap:6px!important;padding:0!important;min-width:0!important}
html.mobile149o #shop#shop>#autoEquipRow171 button{flex:none!important;min-height:34px!important;padding:4px 7px!important;font-size:11px!important}
html.mobile149o #shop#shop>#autoEquipRow171 span{font-size:9px!important;line-height:13px!important;min-width:0!important}
html.mobile149o #shop#shop>#shopItems{grid-column:1 / -1!important;grid-row:3!important;padding-top:3px!important}
html.mobile149o #shop#shop .storeTabs{min-height:34px!important;max-height:34px!important;margin-bottom:2px!important}
html.mobile149o #shop#shop .shopToolbar160{flex:none!important;min-height:32px!important;padding:0!important;margin-bottom:3px!important}
html.mobile149o #shop#shop .shopToolbar160 input{box-sizing:border-box!important;min-height:32px!important;height:32px!important;padding:4px 6px!important}
html.mobile149o #shop#shop .storeBody{grid-template-rows:minmax(0,1fr)!important}
html.mobile149o #shop#shop #storeDetail{overflow:hidden!important;display:flex!important;flex-direction:column!important;padding:5px!important}
html.mobile149o #shop#shop .detailScroll160{flex:1 1 0!important;min-height:0!important;overflow-y:auto!important;overscroll-behavior:contain!important;touch-action:pan-y!important}
html.mobile149o #shop#shop #storePurchase{position:static!important;flex:none!important;min-height:36px!important;margin-top:4px!important;padding:5px!important}
html.mobile149o #shop#shop .storeInventory{display:grid!important;grid-template-columns:minmax(88px,1fr) auto minmax(140px,1fr)!important;align-items:center!important;column-gap:6px!important;padding-top:4px!important;margin-top:4px!important;line-height:13px!important}
html.mobile149o #shop#shop .storeInventory>b{display:block!important;line-height:13px!important}
html.mobile149o #shop#shop .storeInventory>b small{display:block!important;margin:2px 0 0!important;line-height:12px!important}
html.mobile149o #shop#shop .storeInventory>div{margin:0!important;gap:3px!important;min-width:0!important;line-height:normal!important}
html.mobile149o #shop#shop .storeInventory>div:not(#itemHud160){align-items:center!important;height:38px!important}
html.mobile149o #shop#shop .storeInventory button,html.mobile149o #shop#shop .emptyGear{box-sizing:border-box!important;width:38px!important;height:38px!important;flex:0 0 38px!important}
html.mobile149o #shop#shop #itemHud160{justify-content:flex-end!important;align-items:center!important;padding:3px!important}
}
@media(orientation:landscape) and (max-height:520px) and (max-width:640px){
html.mobile149o #shop#shop.open{grid-template-columns:minmax(180px,1fr) minmax(0,1fr)!important}
html.mobile149o #shop#shop .shopToolbar160>span{font-size:8px!important}
html.mobile149o #shop#shop .storeInventory{grid-template-columns:88px auto minmax(0,1fr)!important;column-gap:4px!important}
html.mobile149o #shop#shop .storeInventory button,html.mobile149o #shop#shop .emptyGear{width:34px!important;flex-basis:34px!important}
}`;
const edits=[
 ['const stamp=[Math.floor(gold),hero.key,summons.join(","),ownedItems().join(","),inShopRange()].join("|");',
  'const stamp=[hero.key,summons.join(","),ownedItems().join(","),inShopRange(),shopDead149x()].join("|");'],
 ['if(stamp!==SHOP_VIEW.stamp){SHOP_VIEW.stamp=stamp;systemsShopBuild()}}}',
  'if(stamp!==SHOP_VIEW.stamp){SHOP_VIEW.stamp=stamp;systemsShopBuild()}else{shopRefreshGold194()}}}'],
 [",reason=!near?'需要在泉水或阵亡期间':hidden?'自动进阶装备':quest?'需先完成辅助任务':missingSmite?'需要携带惩戒':!trinket&&q.conflict?'同类限定装备不可重复':!trinket&&q.full?'装备栏已满':gold<q.cost?'龙门币不足':null;",
  ",blockReason194=!near?'需要在泉水或阵亡期间':hidden?'自动进阶装备':quest?'需先完成辅助任务':missingSmite?'需要携带惩戒':!trinket&&q.conflict?'同类限定装备不可重复':!trinket&&q.full?'装备栏已满':null,reason=blockReason194||(gold<q.cost?'龙门币不足':null);"],
 ["if(oldCat===SHOP_VIEW.category)shopItemsEl.querySelector('.storeGrid').scrollTop=scroll;shopItemsEl.dataset.category17=SHOP_VIEW.category;",
  "if(oldCat===SHOP_VIEW.category)shopItemsEl.querySelector('.storeGrid').scrollTop=scroll;shopItemsEl.dataset.category17=SHOP_VIEW.category;SHOP_VIEW.quote194={cost:q.cost,reason:blockReason194,label:trinket?'更换饰品':'购买 · '+q.cost+' 龙门币'};shopRefreshGold194();"]
];
const client=`function shopRefreshGold194(){
 const text='龙门币 '+Math.floor(gold)+'　'+(shopDead149x()?'阵亡整备':inShopRange()?'泉水补给':'返回泉水进行交易');
 if(shopGoldEl&&shopGoldEl.textContent!==text)shopGoldEl.textContent=text;
 const quote=SHOP_VIEW.quote194,buy=shopItemsEl?.querySelector('#storePurchase');
 if(!quote||!buy)return;
 const reason=quote.reason||(gold<quote.cost?'龙门币不足':null),disabled=!!reason,label=reason||quote.label;
 if(buy.disabled!==disabled)buy.disabled=disabled;
 if(buy.textContent!==label)buy.textContent=label;
}
function shopInstallLayout194(){
 let style=document.getElementById('shopLayout194');
 if(!style){style=document.createElement('style');style.id='shopLayout194';document.head.appendChild(style);}
 style.textContent=${JSON.stringify(mobileLayout)};
}
shopInstallLayout194();`;
function patchRuntime(source){
 let out=source;
 for(const[old,next]of edits){const b=out.split(next).length-1,a=out.split(next).join('').split(old).length-1;assert(a===1&&b===0||a===0&&b===1,'Unique original/installed shop194 anchor: '+old.slice(0,80));if(a)out=out.replace(old,next);}
 const block=BEGIN+'\n'+client+'\n'+END;
 if(out.includes(BEGIN)){const a=U.uniqueIndex(out,BEGIN),b=U.uniqueIndex(out,END)+END.length;assert(b>a);out=out.slice(0,a)+block+out.slice(b);}
 else{assert(!out.includes(END));const anchor='\ninitClient23();';U.uniqueIndex(out,anchor);out=out.replace(anchor,'\n'+block+'\n'+anchor);}
 return U.syntax(out,'shop194-runtime.js');
}
module.exports={BEGIN,END,edits,client,mobileLayout,patchRuntime,assets:()=>[]};
