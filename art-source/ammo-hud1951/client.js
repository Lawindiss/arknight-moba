// Bullet magazines belong directly below the overhead mana bar. Do not treat
// every legacy kind:'ammo' row as bullets: shields, chess and stacks use it too.
const AMMO_HUD1951=(()=>{
 const slots={wisdel:['R'],typhon:['R'],exusiai:['Q','R'],schwarz:['R'],ceobe:['E'],bagpipe:['弹药']};
 function isAmmo(key,row){return !!row&&(row.kind==='ammo'&&slots[key]?.includes(row.label)||key==='wisdel'&&row.ew195===true&&row.label==='备弹');}
 function annotate(key,rows){return(rows||[]).map(row=>{
  if(row.ammoHUD1951||!isAmmo(key,row))return row;
  const reserve=key==='wisdel'&&row.label==='备弹',value=reserve?row.value/4:row.value,max=reserve?row.max/4:row.max;
  return{...row,kind:'ammo',value,max,above149y:false,ammoHUD1951:true,ammoText1951:reserve?String(Math.round(value*100)/100)+'/'+max:Math.ceil(value)+'/'+Math.ceil(max)};
 });}
 const originalRows=skillRows10;
 skillRows10=function(unit){const p=unit||(LAN.active?LAN.me:null),key=p?.hero||hero.key;let rows=originalRows.apply(this,arguments);
  // Only use the already visible unit's authoritative public snapshot. EW's
  // compact local-only HUD intentionally omits other players' status resources.
  if(unit&&unit.id!==LAN.id&&unit.hero==='wisdel'&&unit.alive&&unit.ew195&&window.__EW195_UI){
   const ammo=window.__EW195_UI.model.rows(unit).filter(r=>isAmmo('wisdel',r));
   rows=rows.filter(r=>!isAmmo('wisdel',r)).concat(ammo);
  }
  return annotate(key,rows);
 };
 const originalHUD=window.__PLAYERHUD194;
 function overhead(rows){const bullets=[],other=[];for(const row of rows||[])(row.ammoHUD1951?bullets:other).push(row);const fallback=originalHUD.overhead(other);return bullets.concat(fallback||[]);}
 window.__PLAYERHUD194=Object.freeze({...originalHUD,overhead});
 // Bagpipe's legacy above149y flag is removed before BOTH health-bar wrappers
 // see it. This prevents a duplicate magazine above the name/health bar.
 const originalHealth=drawHealthBarBody13;
 drawHealthBarBody13=function(...args){const rows=args[15];if(Array.isArray(rows)&&rows.some(r=>r.ammoHUD1951)){args[15]=rows.filter(r=>r.ammoHUD1951).concat(rows.filter(r=>!r.ammoHUD1951));}return originalHealth.apply(this,args);};
 const originalDraw=drawSkillRows10;
 drawSkillRows10=function(rows,left,y,width,height){
  for(const row of rows||[]){if(!row.ammoHUD1951){y=originalDraw.call(this,[row],left,y,width,height);continue;}
   const h=Math.max(4,height),max=Math.max(1,Number(row.max)||1),value=Math.max(0,Math.min(max,Number(row.value)||0)),count=Math.min(20,Math.ceil(max)),pitch=width/count;
   uctx.save();try{
    uctx.fillStyle='#111816';uctx.fillRect(left-1,y-1,width+2,h+2);
    for(let j=0;j<count;j++){const x=left+j*pitch,w=Math.max(1,pitch-2),fill=Math.max(0,Math.min(1,value/(max/count)-j));uctx.fillStyle='#3b3520';uctx.fillRect(x,y,w,h);if(fill>0){uctx.fillStyle='#f8ce43';uctx.fillRect(x,y,w*fill,h);uctx.fillStyle='#ffe98c';uctx.fillRect(x,y,w*fill,1);}}
    uctx.font='bold 9px Microsoft YaHei';uctx.textAlign='left';uctx.textBaseline='middle';uctx.lineWidth=3;uctx.strokeStyle='#111';const text=row.label+' '+row.ammoText1951;uctx.strokeText(text,left+width+5,y+h/2);uctx.fillStyle='#ffe08a';uctx.fillText(text,left+width+5,y+h/2);
   }finally{uctx.restore();}y+=h+3;
  }return y;
 };
 if(window.__NATIVE10?.bars)window.__NATIVE10.bars={...window.__NATIVE10.bars,local:()=>skillRows10(),remote:skillRows10};
 return Object.freeze({isAmmo,annotate,slots,state:()=>({placement:'overhead-below-mana',rows:skillRows10().filter(r=>r.ammoHUD1951)})});
})();
window.__AMMO_HUD1951=AMMO_HUD1951;
