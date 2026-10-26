'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),U=require('../../../tools/jian186-patch-utils.cjs'),BEGIN='/* MELEE_NATIVE_VFX194_BEGIN */',END='/* MELEE_NATIVE_VFX194_END */';
function once(s,old,next,label){if(s.includes(next)){assert.equal(s.split(next).length,2,'One installed '+label);return s;}assert.equal(s.split(old).length,2,'Known '+label);return s.replace(old,next);}
function patchRuntime(source){assert(source.includes('/* NATIVE_PARTICLE_BEHAVIOR194_BEGIN */'),'Shared explicit-adoption module is required first');let s=source;
 const a=U.uniqueIndex(s,'const JIAN193=(()=>{'),b=U.uniqueIndex(s,'window.__JIAN193=Object.freeze');let jian=s.slice(a,b);
 jian=once(jian,"function span(rows){return Math.max(.1,...rows.map(r=>(r.delay||0)+Math.max(.06,r.life?.max||0)+(r.rate>0?r.len||0:Math.max(0,...(r.bursts||[]).map(b=>b.t)))));}","function span(rows){return Math.max(.1,...rows.map(r=>meleeLayerSpan194(r,'jian')));}",'private Jian source span');
 jian=once(jian,'Math.ceil((r.rate||0)*Math.max(.1,r.life?.max||1))+(r.bursts||[]).reduce((n,b)=>n+b.n,0)||2));}',"Math.ceil(meleeRatePeak194(r,'jian')*Math.max(.1,r.life?.max||1))+(r.bursts||[]).reduce((n,b)=>n+b.n,0)||2));}",'private Jian source rate budget');
 jian=once(jian,'instancePosition.copy(p.p);','window.__NATIVE_PARTICLE194.position(sys,p,instancePosition);','private Jian instance noise position');s=s.slice(0,a)+jian+s.slice(b);
 const x=U.uniqueIndex(s,'function update32(s){'),y=U.uniqueIndex(s,'const playPrevious32=nPlay10;');let m=s.slice(x,y);
 m=once(m,'m32tmp.position.copy(p.p);','window.__NATIVE_PARTICLE194.position(s,p,m32tmp.position);','native32 mesh noise position');
 m=once(m,'const pos=p.p.clone().applyMatrix4(s.transform);','const pos=window.__NATIVE_PARTICLE194.position(s,p,new THREE.Vector3()).applyMatrix4(s.transform);','native32 billboard noise position');s=s.slice(0,x)+m+s.slice(y);
 // Original Animator curves are independent of ParticleSystem.simulationSpeed.
 for(const[name,end]of [['gladiiaSkinCurve171','const gladiiaSkinTickBase171='],['surtrSkinCurveFrame171','/* SURTR_SKIN171_CLIENT_END */']]){const a=U.uniqueIndex(s,'function '+name+'(s,dt){'),b=U.uniqueIndex(s,end);assert(b>a);let clip=s.slice(a,b);clip=once(clip,'a.loop?(s.t+dt)%a.duration:Math.min(a.duration,s.t+dt)',"a.loop?window.__NATIVE_PARTICLE194.wallAge(s,dt)%a.duration:Math.min(a.duration,window.__NATIVE_PARTICLE194.wallAge(s,dt))",name+' wall clock');s=s.slice(0,a)+clip+s.slice(b);}
 // These helpers live inside the real 190 IIFE. A same-name assignment in
 // the outer scope would only create an unrelated global in this runtime.
 const ca=U.uniqueIndex(s,'/* CHEN_VFX190_BEGIN */'),cb=U.uniqueIndex(s,'/* CHEN_VFX190_END */');let chen=s.slice(ca,cb);
 chen=once(chen,"function chenCap190(r) {\n  return Math.max(1, Math.min(12, r.maxP || 36,\n    Math.ceil(Math.max(0,r.rate || 0) * Math.max(.1,r.life?.max || 1)) +\n    (r.bursts || []).reduce((n,b)=>n + Math.max(0,b.n || 0),0) || 2));\n}","function chenCap190(r) { return meleeChenCap194(r); }",'private Chen actual source budget');
 chen=once(chen,"function chenSpan190(rows) {\n  return Math.max(0,...rows.map(r=>(r.delay || 0) + Math.max(.06,r.life?.max || 0) +\n    (r.rate > 0 ? r.len : Math.max(0,...(r.bursts || []).map(b=>b.t)))));\n}","function chenSpan190(rows) { return meleeChenSpan194(rows); }",'private Chen actual source span');s=s.slice(0,ca)+chen+s.slice(cb);
 const client=fs.readFileSync(path.join(__dirname,'client.js'),'utf8'),data=fs.readFileSync(path.join(__dirname,'runtime-data.json'),'utf8').trim(),block=BEGIN+'\nconst MELEE_SOURCE194='+data+';\n'+client+'\n'+END;
 if(s.includes(BEGIN)){const a=U.uniqueIndex(s,BEGIN),b=U.uniqueIndex(s,END)+END.length;s=s.slice(0,a)+block+s.slice(b);}else{const i=U.uniqueIndex(s,'\ninitClient23();');s=s.slice(0,i)+'\n'+block+'\n'+s.slice(i);}return require('./ordinary/patch.js').patchRuntime(U.syntax(s,'melee-native-vfx194.js'));}
module.exports={BEGIN,END,patchRuntime,assets:()=>[...JSON.parse(fs.readFileSync(path.join(__dirname,'extra-native-assets.json'),'utf8')).map(a=>{const source=path.resolve(__dirname,a.source);return{file:path.basename(a.url),source,sha256:a.sha256,bytes:fs.statSync(source).size,mime:'image/png'};}),...require('./ordinary/patch.js').assets()]};

