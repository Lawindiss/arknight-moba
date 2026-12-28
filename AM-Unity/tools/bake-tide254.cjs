'use strict';
// Windows focus pass. Recompose at the destination grid: original authored
// illumination and coverage + an analytic lip, foam, spray and edge light.
// node tools/bake-tide254.cjs <empty staging directory>
const fs=require('fs'),path=require('path'),crypto=require('crypto'),assert=require('assert/strict');
let png;try{png=require('pngjs')}catch{png=require(path.join(require('os').homedir(),'.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/pngjs'))}
const {PNG}=png,sha=x=>crypto.createHash('sha256').update(x).digest('hex');
const out=process.argv[2],report={};
fs.mkdirSync(out,{recursive:true});assert.equal(fs.readdirSync(out).length,0);
const sat=x=>Math.max(0,Math.min(1,x));
const smooth=t=>{t=sat(t);return t*t*(3-2*t)};
function resample(data,ix,iy,ox,oy) {
  // Read the legacy colour + coverage halves, never other cells.
  const X=Math.floor(ix),Y=Math.floor(iy),v=[0,0,0,0];
  function h(x){x=Math.abs(x);return x<1?(1.5*x-2.5)*x*x+1:x<2?((-.5*x+2.5)*x-4)*x+2:0}
  for(let j=Y-1;j<=Y+2;j++){
    const sy=(oy+Math.max(0,Math.min(127,j)))*1024;
    for(let i=X-1;i<=X+2;i++){
      const k=h(ix-i)*h(iy-j),n=(sy+ox+Math.max(0,Math.min(127,i)))*4;
      for(let c=0;c<3;c++)v[c]+=k*data[n+c];
      v[3]+=k*data[n+2048];
    }
  }
  return v;
}
for(const key of ['ulpian_0_cast','ulpian_0_hit','ulpian_2_cast','ulpian_2_hit']){
 const original=fs.readFileSync(path.join(__dirname,'../unity/Assets/Resources/SkillFX',key+'.png'));
 const src=PNG.sync.read(original);assert.equal(src.width,1024);assert.equal(src.height,512);
 const hook=key.startsWith('ulpian_0'),impact=key.endsWith('hit'),w=impact?320:256;
 const dst=new PNG({width:w*4,height:w*4});
 for(let cell=0;cell<16;cell++){
   const cx=cell%4,cy=cell>>2,t=cell/16;
   const spray=[];
   if(impact&&cell<9)for(let n=0;n<19;n++){
     const a=n*2.39996+.6,age=(cell+1)/10,dist=.126+(.11+.27*(.5+.5*Math.sin(n*77)))*(1-Math.pow(1-age,3));
     spray.push({dx:Math.cos(a),dy:Math.sin(a),dist,len:.011+.065*(.5+.5*Math.sin(n*5+.72))*(1-age),h:.002+.004*(.5+.5*Math.cos(n*9.68)),x:Math.cos(a)*dist,y:Math.sin(a)*dist+.075*age*age});
   }
   for(let y=0;y<w;y++)for(let x=0;x<w;x++){
     const px=(x+.5)/w,py=(y+.5)/w,u=px-.5,v=py-(hook?.414:.39);
     const b=resample(src.data,px*128-.5,py*128-.5,cx*128,cy*128);
     let gain=1,edge=0,ink=0;
     if(impact){
       const radius=Math.sqrt(u*u+v*v),a=Math.atan2(v,u);
       // The original compact white flash remains underneath the new fluid
       // edge. Cut back the saturated sphere while keeping the splash beyond.
       const R=hook?.115+.152*(1-Math.exp(-cell*.36)):.11+.082*(1-Math.exp(-cell*.58));
       const fade=Math.max(0,1-cell/9),ripples=Math.sin(a*5+t*12)+.4*Math.cos(a*14-t*25)+.2*Math.sin(a*27+t*14);
       const dist=radius-R-ripples*.006;
       const flare=smooth(.5+.6*Math.cos(3*a+t*8)+.24*Math.sin(a*9-t*10));
       gain=.78-.29*(1-smooth((radius-.06)/.17));
       const rim=(1-smooth((Math.abs(dist)-.0015)/.005))*flare;
       const second=(1-smooth(Math.abs(dist+.015+.013*Math.cos(2*a+t*4))/.004))*(1-flare);
       edge=fade*(1.25*rim+.72*second);
       ink=fade*(1-smooth(Math.abs(dist+.005)/.013))*(.24+.58*flare);
       for(const s of spray){
         const X=u-s.x,Y=v-s.y;
         if(Math.abs(X)+Math.abs(Y)>.12)continue;
         const across=(X*s.dy-Y*s.dx)/s.h,along=(X*s.dx+Y*s.dy)/s.len;
         edge+=1.44*fade*(1-smooth((Math.abs(across)+Math.abs(along)-.65)*1.8));
       }
     }else{
       // Keep the timing of the cast and narrow its luminous crescent.
       const strength=sat(b[2]/255);
       gain=.84+.2*strength;
       edge=.32*smooth((strength-.45)/.5);
     }
     const j=((cy*w+y)*dst.width+cx*w+x)*4;
     const feather=smooth(Math.min(px,py,1-px,1-py)/.052);
     for(let c=0;c<4;c++){
       const z=b[c]*gain*(1-ink*.86)+[4,43,78,166][c]*ink+[119,225,255,186][c]*edge;
       dst.data[j+c]=Math.round(255*sat(feather*z/255));
     }
   }
 }
 const bytes=PNG.sync.write(dst,{deflateLevel:6});
 fs.writeFileSync(path.join(out,key+'.png'),bytes);
 report[key]={sourceSHA256:sha(original),sha256:sha(bytes),w,h:w,count:16};
}
fs.writeFileSync(path.join(out,'frames.json'),JSON.stringify(report,null,2)+'\n');
console.log(Object.keys(report));