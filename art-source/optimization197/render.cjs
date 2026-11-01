'use strict';
const assert=require('node:assert/strict');
// Keep all scene, particle, shader and camera content. Bound only backing pixels
// and remove depth attachments from passes whose materials never test depth.
function qualityRatio197({mobile,nativeDpr,width,height,quality}){
 const ratio=Number.isFinite(nativeDpr)&&nativeDpr>0?nativeDpr:1;
 const w=Math.max(1,Number(width)||1),h=Math.max(1,Number(height)||1);
 const levels=mobile?{smooth:[1.25,2073600],balanced:[1.6,3686400],high:[2,8294400],native:[3,8294400]}:{smooth:[1,2073600],balanced:[1.5,3686400],high:[2,8294400],native:[ratio,16588800]};
 const limits=levels[quality]||levels[mobile?'smooth':'balanced'];
 return Math.min(ratio,limits[0],Math.sqrt(limits[1]/(w*h)));
}
const originalDpr="function mobileDpr149o(){if(!mobileDevice149o())return window.devicePixelRatio||1;let q='smooth';try{q=localStorage.getItem('ark_mobile_quality153')||q}catch(e){}return Math.min(({smooth:1.25,balanced:1.6,high:2,native:3})[q]||1.25,window.devicePixelRatio||1)}";
const dpr=`${qualityRatio197.toString()}
function mobileDpr149o(){const mobile=mobileDevice149o();let quality=mobile?'smooth':'balanced';try{quality=localStorage.getItem(mobile?'ark_mobile_quality153':'ark_pc_quality197')||quality;}catch{}return qualityRatio197({mobile,nativeDpr:window.devicePixelRatio,width:window.innerWidth,height:window.innerHeight,quality});}`;
const ui=String.raw`
/* RENDER_QUALITY197_BEGIN */
(function(){
 const previous=settingsRenderGeneral21;
 settingsRenderGeneral21=function(){
  const result=previous.apply(this,arguments);document.getElementById('pcQuality197')?.remove();
  if(mobileDevice149o())return result;
  const parent=document.getElementById('mobileSettings149o')?.parentElement;
  if(!parent)return result;
  let quality='balanced';try{quality=localStorage.getItem('ark_pc_quality197')||quality;}catch{}
  const options=[['smooth','流畅'],['balanced','均衡'],['high','高清'],['native','原生']];
  const row=document.createElement('div');row.id='pcQuality197';row.className='st21row';
  row.innerHTML='<span>画面清晰度</span><span class="st21segwrap">'+options.map(([v,label])=>'<button type="button" class="st21seg'+(quality===v?' on':'')+'" data-pc-quality197="'+v+'">'+label+'</button>').join('')+'</span><em>流畅减轻显卡负担；高清与原生保留更多画面细节。</em>';
  row.addEventListener('click',event=>{const value=event.target.closest('[data-pc-quality197]')?.dataset.pcQuality197;if(!options.some(([v])=>v===value))return;try{localStorage.setItem('ark_pc_quality197',value);}catch{}resize();settingsRenderGeneral21();notify21('画面清晰度：'+options.find(([v])=>v===value)[1]);});
  parent.appendChild(row);return result;
 };
 window.__RENDER197={status:()=>({version:197,mobile:mobileDevice149o(),pixelRatio:renderer.getPixelRatio(),width:renderer.domElement.width,height:renderer.domElement.height,depth:[bloomRT,bloomOut,bloomA,bloomB].map(rt=>rt?.depthBuffer),screenPassesNoDepth:true})};
})();
/* RENDER_QUALITY197_END */
`;
const edits=[
 [originalDpr,dpr],
 ['bloomRT.texture.encoding=THREE.LinearEncoding;bloomOut=new THREE.WebGLRenderTarget(w,h,opt);','bloomRT.texture.encoding=THREE.LinearEncoding;const screenOpt={...opt,depthBuffer:false,stencilBuffer:false};bloomOut=new THREE.WebGLRenderTarget(w,h,screenOpt);'],
 ['bloomA=new THREE.WebGLRenderTarget(hw,hh,opt);bloomB=new THREE.WebGLRenderTarget(hw,hh,opt);','bloomA=new THREE.WebGLRenderTarget(hw,hh,screenOpt);bloomB=new THREE.WebGLRenderTarget(hw,hh,screenOpt);'],
 ['bloomQuad=new THREE.Mesh(new THREE.PlaneGeometry(2,2));','bloomQuad=new THREE.Mesh(new THREE.PlaneGeometry(2,2),null);'],
 ['renderer.setSize(cssW,cssH,false);bloomResize();','if(renderer.domElement.width!==Math.floor(cssW*dpr)||renderer.domElement.height!==Math.floor(cssH*dpr))renderer.setSize(cssW,cssH,false);bloomResize();'],
 ['\ninitClient23();',ui+'\ninitClient23();']
];
function once(s,a,b){assert.equal(s.split(a).length,2,'Unique render197 anchor '+a.slice(0,90));return s.replace(a,b);}
function stripRuntime(s){if(!s.includes('/* RENDER_QUALITY197_BEGIN */'))return s;for(const[a,b]of [...edits].reverse())s=once(s,b,a);return s;}
function patchRuntime(s){s=stripRuntime(s);for(const[a,b]of edits)s=once(s,a,b);return s;}
module.exports={patchRuntime,stripRuntime,qualityRatio197,edits};
