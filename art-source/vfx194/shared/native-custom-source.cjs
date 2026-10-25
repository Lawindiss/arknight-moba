'use strict';
// Pure compiler helper. Input is the original serialized Unity component, not
// a legacy compact row. Runtime consumers never infer missing custom streams.
const assert=require('node:assert/strict');
function curve(v){
 if(!v)return{state:0,min:0,max:0};
 const out={state:v.minMaxState??0,min:v.minScalar??0,max:v.scalar??0};
 for(const[from,to]of[['maxCurve','curve'],['minCurve','minCurve']]){
  const keys=v[from]?.m_Curve||[];if(keys.length)out[to]={t:keys.map(k=>k.time),v:keys.map(k=>k.value),in:keys.map(k=>k.inSlope??0),out:keys.map(k=>k.outSlope??0)};
 }
 return out;
}
function gradient(v){
 const rgba=v=>['r','g','b','a'].map(k=>v?.[k]??1),out={state:v?.minMaxState??0,minColor:rgba(v?.minColor),maxColor:rgba(v?.maxColor)};
 for(const[from,to]of[['maxGradient','grad'],['minGradient','minGrad']]){
  const g=v?.[from]||{};out[to]={mode:g.m_Mode??0,c:Array.from({length:g.m_NumColorKeys||0},(_,i)=>[(g['ctime'+i]||0)/65535,...rgba(g['key'+i]).slice(0,3)]),a:Array.from({length:g.m_NumAlphaKeys||0},(_,i)=>[(g['atime'+i]||0)/65535,rgba(g['key'+i])[3]])};
 }
 return out;
}
function normalizeCustomData194(raw,renderer){
 assert(raw&&typeof raw==='object','Original CustomDataModule is required');
 const vertexStreams=Array.isArray(renderer)?renderer:renderer?.m_VertexStreams||[],useCustomVertexStreams=Array.isArray(renderer)?true:renderer?.m_UseCustomVertexStreams===true;
 return{enabled:raw.enabled===true,streams:[0,1].map(i=>({mode:raw['mode'+i]??0,components:raw['vectorComponentCount'+i]??0,vector:[0,1,2,3].map(j=>curve(raw['vector'+i+'_'+j])),color:gradient(raw['color'+i])})),rendererStreams:vertexStreams.slice(),useCustomVertexStreams,raw};
}
module.exports={normalizeCustomData194,curve,gradient};
