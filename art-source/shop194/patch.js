'use strict';
// Preserve shop DOM while passive income changes. Structural changes still use
// the original shop builder and authoritative purchase/sell command pipeline.
const assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs');
const BEGIN='/* SHOP194_REFRESH_BEGIN */',END='/* SHOP194_REFRESH_END */';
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
}`;
function patchRuntime(source){
 let out=source;
 for(const[old,next]of edits){const b=out.split(next).length-1,a=out.split(next).join('').split(old).length-1;assert(a===1&&b===0||a===0&&b===1,'Unique original/installed shop194 anchor: '+old.slice(0,80));if(a)out=out.replace(old,next);}
 const block=BEGIN+'\n'+client+'\n'+END;
 if(out.includes(BEGIN)){const a=U.uniqueIndex(out,BEGIN),b=U.uniqueIndex(out,END)+END.length;assert(b>a);out=out.slice(0,a)+block+out.slice(b);}
 else{assert(!out.includes(END));const anchor='\ninitClient23();';U.uniqueIndex(out,anchor);out=out.replace(anchor,'\n'+block+'\n'+anchor);}
 return U.syntax(out,'shop194-runtime.js');
}
module.exports={BEGIN,END,edits,client,patchRuntime,assets:()=>[]};
