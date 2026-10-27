// Use the existing authoritative item160 command and inventory slot hotkeys.
// This compact PC dock shows active equipment only; the shop keeps its own UI.
const activeEquipment194=(()=>{
 let root=null,buttons=null,caption=null,signature='',pending=null;
 const aimed=new Set(['ward','controlWard','supportWard','farWard','redemption','vow','gunblade','rocket','mikael']);
 function cancel(){pending=null;document.documentElement.classList.remove('equipmentAim194');if(root){root.classList.remove('aiming194');root.removeAttribute('title');}if(caption)caption.textContent='主动装备';}
 function clear(){cancel();signature='';if(root)root.hidden=true;}
 function ensure(){
  const skills=document.querySelector('#combatDock .dockSkills');if(!skills)return false;
  if(root?.isConnected)return true;
  root=document.createElement('div');root.id='dockActiveEquipment194';root.hidden=true;root.setAttribute('aria-label','主动装备技能');
  caption=document.createElement('span');caption.className='activeEquipmentCaption194';caption.textContent='主动装备';
  buttons=document.createElement('div');buttons.className='activeEquipmentButtons194';root.append(buttons,caption);skills.append(root);signature='';return true;
 }
 function rows(p){return(p?.items||[]).slice(0,6).map((id,slot)=>{const item=SHOP_ITEMS.find(i=>i.id===id);if(!item?.effects160?.active)return null;const kind=item.effects160.active,cd=Math.max(0,Math.ceil(p.equipment160?.cooldowns?.[id]||0));return{item,slot,kind,cd,disabled:cd>0||!p.alive&&kind!=='redemption'};}).filter(Boolean);}
 function update(){
  if(!ensure())return;
  const p=LAN.active?LAN.me:null,select=document.getElementById('select'),list=rows(p);
  root.hidden=!!MOBILE149O.enabled||!p||!list.length||select&&select.style.display!=='none'||shopEl?.classList.contains('open');
  if(root.hidden){cancel();return;}
  if(pending&&(pending.owner!==p.id||!list.some(r=>r.slot===pending.slot&&r.item.id===pending.id&&!r.disabled)))cancel();
  const sig=p.id+':'+hero.key+':'+list.map(r=>[r.slot,r.item.id,r.cd,r.disabled].join('/')).join('|');if(signature===sig)return;signature=sig;
  buttons.replaceChildren();buttons.style.setProperty('--active-equipment-columns194',list.length>3?'2':'1');
  for(const row of list){
   const button=document.createElement('button'),img=document.createElement('img'),key=document.createElement('kbd'),cooldown=document.createElement('output');
   button.type='button';button.dataset.slot=String(row.slot);button.dataset.item=row.item.id;button.disabled=row.disabled;
   button.title=row.item.name+' · 快捷键 '+(row.slot+1)+(aimed.has(row.kind)?' · 点击后选择目标':'');button.setAttribute('aria-label',button.title+(row.cd?' · 冷却 '+row.cd+' 秒':''));button.setAttribute('aria-keyshortcuts',String(row.slot+1));
   img.src=row.item.icon;img.alt=row.item.name;key.textContent=String(row.slot+1);cooldown.textContent=String(row.cd);cooldown.hidden=!row.cd;
   button.append(img,key,cooldown);button.addEventListener('pointerdown',e=>{e.preventDefault();e.stopPropagation();if(button.disabled)return;ensureAudio();cancel();if(aimed.has(row.kind)){pending={owner:p.id,id:row.item.id,slot:row.slot};root.classList.add('aiming194');document.documentElement.classList.add('equipmentAim194');caption.textContent='选择目标';root.title='左键选择施放位置；右键或 Esc 取消';}else useItem160(row.slot);button.blur();update();});buttons.append(button);
  }
 }
 // Keep number hotkeys and the shop's original use path intact; they also
 // cancel an older pointer target so the next world click cannot cast twice.
 const useBase=useItem160;useItem160=function(){cancel();return useBase.apply(this,arguments);};
 window.addEventListener('pointerdown',e=>{
  if(!pending||e.target.closest?.('#dockActiveEquipment194'))return;
  if(e.button===2){e.preventDefault();e.stopImmediatePropagation();cancel();return;}
  if(e.button!==0)return;
  if(e.target.closest?.('button,input,textarea,select,summary,#shop,#combatDock')){cancel();return;}
  const command=pending,p=LAN.me;if(!LAN.active||p?.id!==command.owner){cancel();return;}
  e.preventDefault();e.stopImmediatePropagation();updateMouseWorld();cancel();lanCmd({type:'item160',slot:command.slot,p:{x:mouseWorld.x,z:mouseWorld.z}});update();
 },true);
 window.addEventListener('keydown',e=>{if(e.key==='Escape')cancel();},true);
 const tickBase=tacticalHudUpdate;tacticalHudUpdate=function(){const out=tickBase.apply(this,arguments);update();return out;};
 const clearBase=combatClear;combatClear=function(){try{return clearBase.apply(this,arguments);}finally{clear();}};
 return{update,clear,state:()=>({visible:!!root&&!root.hidden,slots:rows(LAN.active?LAN.me:null).map(r=>({slot:r.slot,id:r.item.id,kind:r.kind,cooldown:r.cd,disabled:r.disabled})),pending:pending?{...pending}:null})};
})();
window.__ACTIVE_EQUIPMENT194=Object.freeze(activeEquipment194);
