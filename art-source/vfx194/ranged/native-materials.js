// Derived material factory SHA256 4638e11ec0bb2e271e0d5f0126dea6eaf558f25e6538a77dd9ede67469b52926. Ranged owners are isolated from Mudrock.
// The nine active Obsidian shader families, derived from the retained native
// D3D11 VS/PS programs. No RGB-to-alpha substitution or standard white proxy.
function createRangedMaterials194({db,texture}){
 const owned=new Set(),defaultTextures=new Map(),stats={creates:0,binds:0};
 function originalDefault(m,slot){const source=m.sampledTextureDefaults194?.[slot];if(!source)return null;const name=source.defaultName;if(name!=='white'&&name!=='black')throw Error('Unsupported actual shader default '+name);if(!defaultTextures.has(name)){const value=name==='white'?255:0,t=new THREE.DataTexture(new Uint8Array([value,value,value,255]),1,1,THREE.RGBAFormat);t.name='original-shader-default-'+name;t.needsUpdate=true;defaultTextures.set(name,t);}return defaultTextures.get(name);}
 const fs=`uniform sampler2D mainM194,maskM194,mask2M194,disturbM194,disturb2M194,weightM194;
uniform vec4 mainSTM194,maskSTM194,mask2STM194,disturbSTM194,disturb2STM194,weightSTM194,tintM194,tweenM194,anchorM194,anchor2M194;
uniform float kindM194,amountM194,borderM194,amount2M194,border2M194,clockM194,channelM194,premulM194,disturb2OnM194,dissolveOnM194,weightOnM194,alphaCtrlM194;
varying vec2 uvM194;varying vec4 colorM194;
float roundEvenM194(float x){float f=floor(x),d=x-f;return d<.5?f:d>.5?f+1.:mod(f,2.)<.5?f:f+1.;}
float dissolveM194(float v,float a,float b){return clamp((v-a+b*(1.-roundEvenM194(a+.5)))/max(.00001,b),0.,1.);}
void main(){
 if(kindM194>5.5){vec2 dUV=uvM194*disturbSTM194.xy+disturbSTM194.zw;float d=texture2D(disturbM194,dUV).r;vec2 mUV=(uvM194+d*anchorM194.zw)*mainSTM194.xy+mainSTM194.zw;gl_FragColor=2.*texture2D(mainM194,mUV)*tintM194*colorM194*tintM194.a;return;}
 vec2 uv=uvM194,mainUV=uv*mainSTM194.xy+mainSTM194.zw,maskUV=uv*maskSTM194.xy+maskSTM194.zw;
 if(kindM194>4.5){vec2 w=weightOnM194>.5?texture2D(weightM194,uv*weightSTM194.xy+weightSTM194.zw).rg:vec2(1.);float d=texture2D(disturbM194,uv*disturbSTM194.xy+disturbSTM194.zw+fract(tweenM194.zw*clockM194)).r;uv+=(vec2(d)-anchorM194.xy)*anchorM194.zw*w;if(disturb2OnM194>.5){float d2=texture2D(disturb2M194,uvM194*disturb2STM194.xy+disturb2STM194.zw).r;uv+=(vec2(d2)-anchor2M194.xy)*anchor2M194.zw*w;}mainUV=uv*mainSTM194.xy+mainSTM194.zw+fract(tweenM194.xy*clockM194);maskUV=uv*maskSTM194.xy+maskSTM194.zw;}
 else if(kindM194>2.5&&kindM194<3.5){mainUV=fract(mainUV+tweenM194.xy*clockM194);maskUV=fract(maskUV+tweenM194.zw*clockM194);}
 vec4 t=texture2D(mainM194,mainUV);if(kindM194<.5&&channelM194>.5){float v=channelM194<1.5?t.r:channelM194<2.5?t.g:channelM194<3.5?t.b:t.a;t=vec4(v);}
 vec4 c=2.*t*colorM194*tintM194;
 if(kindM194>1.5&&kindM194<2.5){float alpha=colorM194.a;float d=clamp((texture2D(maskM194,maskUV).r-(1.-alpha)+alpha*borderM194)/max(.00001,borderM194),0.,1.);c.rgb=2.*t.rgb*colorM194.rgb;c.a=d*t.a*tintM194.a;}
 else if(kindM194>.5&&kindM194<4.5){float d=dissolveM194(texture2D(maskM194,maskUV).r,amountM194,borderM194);if(kindM194>3.5)d*=dissolveM194(texture2D(mask2M194,uvM194*mask2STM194.xy+mask2STM194.zw).r,amount2M194,border2M194);c.a*=d;}
 else if(kindM194>4.5){c*=alphaCtrlM194;if(dissolveOnM194>.5)c.a*=dissolveM194(texture2D(maskM194,maskUV).r,amountM194,borderM194);}
 c.a=clamp(c.a,0.,1.);if(premulM194>.5)c.rgb*=c.a*2.;if(c.a<.003)discard;gl_FragColor=c;
}`;
 const v4=a=>new THREE.Vector4(...a),st=(m,k)=>{const s=m.texenv_st[k]||{s:[1,1],o:[0,0]};return[...s.s,...s.o];};
 function kind(m){const s=m.shader;return s==='Torappu/Particles/Disturb/Disturb Origin'?6:s.includes('Disturb Anchor')?5:s.includes('Double')?4:s.includes('UVTween')?3:s.includes('VertexColor Major')?2:s.includes('/Dissolve/')?1:0;}
 function properties(key){const m=db.materials[key],p={...m.mflt};for(const[k,v]of Object.entries(m.mcol))p[k]=v.slice();for(const[k,v]of Object.entries(m.texenv_st))p[k+'_ST']=[...v.s,...v.o];return p;}
 function bind(mat,key,p,age){const m=db.materials[key],u=mat.uniforms,k=kind(m),mask=k===4?'_DissolveTex_01':'_DissolveTex';
  for(const[name,prop]of [['mainSTM194','_MainTex_ST'],['maskSTM194',mask+'_ST'],['mask2STM194','_DissolveTex_02_ST'],['disturbSTM194','_DisturTex_ST'],['disturb2STM194','_DisturTex_02_ST'],['weightSTM194','_WeightTex_ST']])u[name].value.fromArray(p[prop]||st(m,prop.slice(0,-3)));
  u.tintM194.value.fromArray(p[k>=5?'_MainColor':'_TintColor']||p._Color||[1,1,1,1]);u.tweenM194.value.fromArray(p._UVTween||[0,0,0,0]);u.anchorM194.value.set(p._AnchorU??.5,p._AnchorV??.5,p._IntensityU||0,p._IntensityV||0);u.anchor2M194.value.set(p._AnchorU_02??.5,p._AnchorV_02??.5,p._IntensityU_02||0,p._IntensityV_02||0);
  u.amountM194.value=p[k===4?'_Amount_01':'_Amount']??0;u.borderM194.value=p[k===4?'_BorderWidth_01':'_BorderWidth']??.1;u.amount2M194.value=p._Amount_02??0;u.border2M194.value=p._BorderWidth_02??.1;u.clockM194.value=Math.max(0,age);u.channelM194.value=p._MainTexChannel||0;u.premulM194.value=m.shader.endsWith('/AlphaBlend')&&(p._PremultiplyAlpha??5)<1.5?1:0;u.disturb2OnM194.value=p._ToggleUseDisturb2||0;u.dissolveOnM194.value=p._ToggleUseDissolve||0;u.alphaCtrlM194.value=1+(p._MainColorACtrl??1)*((p._MainColor?.[3]??1)-1);mat.uniformsNeedUpdate=true;stats.binds++;
 }
 function make(key,particle=false,tiles=[1,1]){const m=db.materials[key],k=kind(m),main=texture(m.texenv._MainTex),sampler=t=>texture(m.texenv[t])||originalDefault(m,t)||main;
  const vertexShader=(particle?'attribute vec4 tint10;attribute float frame10;uniform vec2 tilesM194;':'')+`attribute vec4 nativeColorM194;varying vec2 uvM194;varying vec4 colorM194;void main(){`+(particle?'vec2 cell=vec2(mod(frame10,tilesM194.x),tilesM194.y-1.-floor(frame10/tilesM194.x));uvM194=(uv+cell)/tilesM194;colorM194=nativeColorM194*tint10;':'uvM194=uv;colorM194=nativeColorM194;')+'gl_Position=projectionMatrix*modelViewMatrix*'+(particle?'instanceMatrix*':'')+'vec4(position,1.);}';
  const mat=new THREE.ShaderMaterial({vertexShader,fragmentShader:fs,transparent:true,depthWrite:false,depthTest:m.shaderState.zTest!==0,side:THREE.DoubleSide,blending:THREE.CustomBlending,blendSrc:THREE.SrcAlphaFactor,blendDst:m.shaderState.dstBlend===1?THREE.OneFactor:THREE.OneMinusSrcAlphaFactor,uniforms:{mainM194:{value:main},maskM194:{value:sampler(k===4?'_DissolveTex_01':'_DissolveTex')},mask2M194:{value:sampler('_DissolveTex_02')},disturbM194:{value:sampler('_DisturTex')},disturb2M194:{value:sampler('_DisturTex_02')},weightM194:{value:sampler('_WeightTex')},mainSTM194:{value:v4(st(m,'_MainTex'))},maskSTM194:{value:v4(st(m,k===4?'_DissolveTex_01':'_DissolveTex'))},mask2STM194:{value:v4(st(m,'_DissolveTex_02'))},disturbSTM194:{value:v4(st(m,'_DisturTex'))},disturb2STM194:{value:v4(st(m,'_DisturTex_02'))},weightSTM194:{value:v4(st(m,'_WeightTex'))},tintM194:{value:v4([1,1,1,1])},tweenM194:{value:v4([0,0,0,0])},anchorM194:{value:v4([.5,.5,0,0])},anchor2M194:{value:v4([.5,.5,0,0])},kindM194:{value:k},amountM194:{value:0},borderM194:{value:.1},amount2M194:{value:0},border2M194:{value:.1},clockM194:{value:0},channelM194:{value:0},premulM194:{value:0},disturb2OnM194:{value:0},dissolveOnM194:{value:0},weightOnM194:{value:m.validKeywords.includes('_WEIGHT_ON')?1:0},alphaCtrlM194:{value:1},tilesM194:{value:new THREE.Vector2(...tiles)}}});
  // Generic simulation still writes this historical clock; authored shader
  // time is rebound from global Unity-style wall time in clockM194.
  const factors={0:THREE.ZeroFactor,1:THREE.OneFactor,2:THREE.DstColorFactor,3:THREE.SrcColorFactor,4:THREE.OneMinusDstColorFactor,5:THREE.SrcAlphaFactor,6:THREE.OneMinusSrcColorFactor,7:THREE.DstAlphaFactor,8:THREE.OneMinusDstAlphaFactor,9:THREE.SrcAlphaSaturateFactor,10:THREE.OneMinusSrcAlphaFactor};
  if(factors[m.shaderState.srcBlend]===undefined||factors[m.shaderState.dstBlend]===undefined)throw Error('Unsupported original ranged blend '+m.shader);
  if(factors[m.shaderState.srcBlendAlpha]===undefined||factors[m.shaderState.dstBlendAlpha]===undefined)throw Error('Original independent alpha blend required '+m.shader);
  mat.blendSrc=factors[m.shaderState.srcBlend];mat.blendDst=factors[m.shaderState.dstBlend];mat.blendSrcAlpha=factors[m.shaderState.srcBlendAlpha];mat.blendDstAlpha=factors[m.shaderState.dstBlendAlpha];
  nativeCanvasAlpha194(mat,m.shaderState);mat.uniforms.clock10={value:0};mat.userData.ranged194Material=key;owned.add(mat);mat.addEventListener('dispose',()=>owned.delete(mat));stats.creates++;bind(mat,key,properties(key),0);return mat;
 }
 function clear(){for(const m of owned)m.dispose();owned.clear();for(const t of defaultTextures.values())t.dispose();defaultTextures.clear();}
 return{make,bind,properties,kind,clear,forget:m=>owned.delete(m),state:()=>({...stats,live:owned.size,defaultTextures:defaultTextures.size}),fragmentShader:fs};
}
