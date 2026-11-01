// Display only the authoritative public bounty quote. No client-side economy.
function bountyQuote1953(value){
 const b=value?.bounty1953;if(!b||!Number.isFinite(b.base)||!Number.isFinite(b.bonus)||!Number.isFinite(b.total))return null;
 if(b.base<0||b.bonus<0||b.total<0||b.bonus>700||b.total!==b.base+b.bonus)return null;
 return {base:Math.floor(b.base),bonus:Math.floor(b.bonus),total:Math.floor(b.total),display:Number.isFinite(b.display)?Math.max(0,Math.floor(b.display)):0};
}
function bountyScore1953(player){
 const b=bountyQuote1953(player);if(!b||b.display<150)return '';
 const label='+'+b.display+' 赏金',detail='击败奖励 '+b.total+' 龙门币（基础 '+b.base+' + 赏金 '+b.bonus+'）';
 return '<span class="bountyScore1953" title="'+detail+'" aria-label="'+detail+'">'+label+'</span>';
}
function bountyKillText1953(event){const b=bountyQuote1953(event);return b&&b.bonus>0?' · 赏金 +'+b.bonus:'';}
function bountyKillBadge1953(event){
 const b=bountyQuote1953(event);if(!b||b.bonus<=0)return '';
 return '<em class="bountyKill1953" title="基础 '+b.base+' + 赏金 '+b.bonus+'，共 '+b.total+' 龙门币">+'+b.bonus+'</em>';
}
(function(){
 const style=document.createElement('style');style.id='bountyStyle1953';
 style.textContent='#matchBoard .bountyScore1953{display:inline-flex;vertical-align:middle;align-items:center;margin-left:7px;padding:0 5px;border:1px solid #d7b56b55;border-radius:2px;background:#cba75912;color:#7a5516;font:600 11px/1.45 Microsoft YaHei,sans-serif;letter-spacing:0;white-space:nowrap}.bountyKill1953{flex:0 0 auto;margin-left:2px;color:#e5c789;font:600 11px/1.3 Microsoft YaHei,sans-serif;font-style:normal;white-space:nowrap}html.mobile149o #matchBoard .bountyScore1953{margin-left:4px;padding:0 3px;font-size:10px}html.mobile149o .bountyKill1953{font-size:10px}';
 document.head.appendChild(style);
})();
