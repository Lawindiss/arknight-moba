'use strict';
// Offline art source. One premultiplied 4 by 4 sheet for the injector and
// calcite gauntlet. The battle client reuses the existing one-sample pass.
const path=require('node:path'),fs=require('node:fs');
const {PNG}=require('pngjs');
const {chromium}=require(path.resolve(__dirname,'../../../tools/browser-dependencies.cjs'));
async function bake(){
 const pageSize=1024,n=256;
 const canvas=document.createElement('canvas');canvas.width=canvas.height=pageSize;
 const ctx=canvas.getContext('2d');
 let seed=8432;
 function rnd(){seed=(Math.imul(1664525,seed)+1013904223)>>>0;return seed/4294967296;}
 const tau=Math.PI*2;
 function tile(id,fn){
  ctx.save();ctx.translate(id%4*n,Math.floor(id/4)*n);
  ctx.beginPath();ctx.rect(2,2,252,252);ctx.clip();fn();ctx.restore();
 }
 function fill(color,p){ctx.fillStyle=color;ctx.fill(new Path2D(p));}
 function line(color,w,p){ctx.strokeStyle=color;ctx.lineWidth=w;ctx.stroke(new Path2D(p));}
 function glow(x,y,w,h,c){
  ctx.save();ctx.translate(x,y);ctx.scale(w,h);
  const g=ctx.createRadialGradient(0,0,0,0,0,1);
  for(const [t,a] of [[0,'ec'],[.19,'ae'],[.43,'57'],[.77,'0c'],[1,'00']])g.addColorStop(t,c+a);
  ctx.fillStyle=g;ctx.fillRect(-1,-1,2,2);ctx.restore();
 }
 function gradient(x,y,u,v,stops){
  const g=ctx.createLinearGradient(x,y,u,v);
  stops.forEach((s,i)=>g.addColorStop(i/(stops.length-1),s));return g;
 }
 function orbit(x,y,a,fn){ctx.save();ctx.translate(x,y);ctx.rotate(a);fn();ctx.restore();}
 function edge(c,r,w,a,b){
  ctx.beginPath();ctx.arc(128,128,r,a,b);
  ctx.lineWidth=w;ctx.strokeStyle=c;ctx.stroke();
 }
 function plates(c,d){
  for(let k=0;k<6;k++){
   const a=k*tau/6;
   orbit(128,128,a,()=>{
    fill(d,'M53 -24L64 -33 93 -31 105 -18 102 -5 92 -12 76 -10 70 0 58 2Z');
    fill(c,'M53 -24L64 -33 93 -31 102 -20 85 -24 66 -18 58 -9Z');
    fill('#fffbe8','M63 -30L64 -33 91 -31 94 -28 73 -27Z');
    fill(c,'M84 9L105 0 98 26 92 31 73 28Z');
    fill('#513135b0','M84 9L95 8 89 23 73 28Z');
   });
  }
 }
 // Injector. Two tapered wakes and a needle, not a recoloured arrow.
 tile(0,()=>{
  glow(145,129,110,96,'#19efcb');
  fill(gradient(12,0,183,0,['#008ca600','#078e99bf','#b1fff9']),
   'M1 129L103 105 67 94 159 101 165 150 33 169 109 146Z');
  fill('#00dcac','M16 82L127 98 137 114 82 103Z M69 156L120 137 149 158 31 180Z');
  fill('#ecfff9','M9 125L124 115 150 140 64 136 99 131Z M117 164L75 169 118 154Z');
  fill('#123441','M109 69L128 68 135 89 178 89 193 109 211 113 221 128 211 145 192 147 182 164 134 164 129 186 109 186 112 143 92 143 90 111 112 111Z');
  fill('#aafded','M95 120H153V136H95ZM109 73H125V181H109Z');
  fill('#2b6470','M136 94L177 94 184 107 184 147 178 159 136 159Z');
  fill(gradient(0,95,0,158,['#ffffff','#37feca','#008271']),'M137 98H177V156H137Z');
  fill('#f7fff6','M139 100H175V121H139Z M183 105L193 115V139L183 149Z M195 122L250 128 195 134Z');
  fill('#0b6358','M143 134H150V154H143Z M157 141H164V154H157Z M171 134H176V154H171Z');
  glow(207,128,33,41,'#b9ffde');
 });
 tile(1,()=>{
  glow(106,128,104,116,'#26ebbe');
  fill('#049d99','M29 72L101 95 139 40 132 92 243 118 180 132 144 142 132 207 100 157 18 167 60 128Z');
  fill('#a7ffdc','M71 32L125 97 202 73 151 114 242 128 139 139 134 192 100 153 51 171 82 128 38 116 99 106Z');
  fill('#ffffef','M94 87L118 114 161 96 137 124 211 129 126 140 108 181 104 137 56 132 109 125Z');
  fill('#f5fff5','M168 51L190 38 181 69 169 71Z M160 160L204 170 193 192Z M219 143L238 148 212 153Z');
 });
 tile(2,()=>{
  glow(128,124,115,119,'#34e89a');
  fill('#00815d','M104 49H143L154 61V99H193L205 111V148L193 162H155V194L144 207H104L92 194V162H56L44 148V111L56 99H92V61Z');
  fill('#67f5ad','M102 57H140L149 68V106H187L198 115V145L185 155H146V191L136 199H109L101 189V153H60L52 145V116L65 106H101Z');
  fill('#ffffed','M113 72H137V116H181V140H137V184H113V140H68V116H113Z');
  fill('#afffcd','M29 137L47 180 94 203 80 214 47 194Z M159 38L209 56 226 114 212 85 195 68Z');
 });
 tile(3,()=>{
  glow(131,132,122,119,'#fa9919');
  fill('#cb4e26','M47 187L93 126 83 74 123 94 211 33 180 119 248 146 164 156 166 225 116 179 30 206Z');
  fill('#ffc75c','M20 221L99 130 47 112 99 111 98 43 132 104 217 27 158 128 210 203 146 165 94 186Z');
  fill('#fffdeb','M79 179L118 128 96 95 130 119 184 76 145 128 182 162 130 147Z');
  fill('#ffffcf','M63 77L24 47 72 68Z M208 146L245 177 206 163Z M119 190L127 219 136 207Z');
 });
 // Broken mineral bands and an off-centre, swept impact cone.
 tile(4,()=>{
  glow(128,128,126,126,'#dd8533');
  plates('#ffc96a','#975329');
  for(let k=0;k<4;k++)edge('#fff2bc',3+k*6+36,2,.9*k,.9*k+1.4);
 });
 tile(5,()=>{
  glow(144,128,106,116,'#fa9b28');
  fill('#ee6b22ad','M19 23L139 46Q220 71 230 125Q213 196 57 235L149 188 97 191 153 155 201 115 102 71Z');
  fill('#fff09d','M58 21Q204 47 231 113L208 104 209 127 239 121Q219 197 103 220L182 182 157 179Q212 143 191 113L162 77 128 71Z');
  fill('#fffbeb','M77 40Q166 51 207 104L199 117Q169 73 77 40Z M213 137L231 133Q202 188 132 205Z');
  fill('#ffb357','M24 61L96 73 123 85 119 95 78 93Z M6 182L139 152 95 185Z M113 18L165 25 185 49 161 42Z');
  fill('#fff7d2','M93 104L226 120 94 133 138 123Z M121 161L171 148 138 174Z');
 });
 tile(6,()=>{
  fill(gradient(0,0,246,0,['#ae5b2100','#9d4a2777','#f8a641d4','#fff3baba']),
   'M2 120L120 91 5 64 185 75 143 46 221 70 250 116 228 174 78 194 175 160 8 145 98 125Z');
  fill(gradient(14,0,240,0,['#ffb32800','#fdb44f','#fff1b9']),
   'M12 40L165 57 202 93 95 80Z M34 200L224 152 191 186Z M25 120L144 105 240 127 151 135Z');
  fill('#ffffeb','M55 76L181 71 224 97 176 82Z M89 169L209 145 148 162Z M116 198L211 179 178 196Z');
 });
 tile(7,()=>{
  glow(130,128,109,111,'#fcac4c');
  for(let i=0;i<11;i++){
   const t=tau*i/11+rnd()*.45,d=56+rnd()*65;
   orbit(128,128,t,()=>{
    const s='M4 0L29 -9 48 1 '+d+' -14 73 1 46 10 26 0 6 8Z';
    fill('#4e2622da',s);fill('#ffcf6a','M14 0L28 -7 45 4 '+d+' -14 46 8 30 -2Z');
    fill('#fffbea','M23 -4L31 -6 52 5 29 -2Z');
    if(i%3!==0)fill('#6f5432','M65 -2L77 15 92 19 77 20Z');
   });
  }
 });
 tile(8,()=>{
  for(let i=0;i<12;i++){
   const t=i*tau/12;
   edge('#d38434bd',106,10,t,t+.48);
   edge('#ffe8a4',110,3,t,t+.48);
   edge('#ffefc1',95,1.6,t+.08,t+.37);
   orbit(128,128,t,()=>{
    fill('#ffd271','M70 0L96 -5 103 0 96 5Z');
    if(i%3===0)fill('#fffce8','M53 0L91 -10 69 0 91 10Z');
   });
  }
  edge('#ffd891aa',84,2,0,tau);
 });
 tile(9,()=>{
  for(let i=0;i<13;i++)orbit(128,128,tau*i/13+rnd()*.45,()=>{
   const d=78+rnd()*39;
   ctx.translate(d,0);ctx.rotate((rnd()-.5)*1.2);
   const k=.35+rnd()*.78;ctx.scale(k,k);
   fill('#905333','M-20 8L-25 -4 2 -8 9 -2 1 4Z');
   fill('#ffe5a9','M-23 -3L-6 -11 7 -5 -2 -1Z');
   fill('#fffbe3','M-20 8L-1 -2 7 -4 0 4Z');
  });
 });
 tile(10,()=>{
  glow(124,161,99,89,'#f6ad4f');
  fill('#532c2c','M22 197L43 121 91 98 123 26 176 78 193 153 225 183 190 209 96 227Z');
  fill('#e4a04c','M31 194L53 131 106 108 124 37 169 82 182 158 212 183 149 214Z');
  fill('#fff4cb','M53 131L96 112 83 158 31 194Z M122 53L165 82 144 130Z M92 167L140 143 172 167 126 197Z');
  fill('#94532c','M106 108L125 68 145 139 83 158Z M126 197L173 167 212 183 149 214Z');
 });
 tile(11,()=>{
  for(let i=0;i<6;i++){
   const a=tau*i/6;
   edge('#96fcbeaa',103,5,a+.1,a+.84);edge('#d4ffed',110,2,a,a+.57);
   orbit(128,128,a,()=>fill('#ffefab','M64 0L91 -9 104 0 91 9Z'));
  }
 });
 // Inner crystalline shutter. The left and right edges close on the fist
 // at full charge, without filling in the character's silhouette.
 tile(12,()=>{
  for(let i=0;i<5;i++){
   const a=tau*i/5+.18;
   orbit(128,128,a,()=>{
    const p='M25 -6Q44 -50 114 -52L84 -37 103 -36 52 -4 82 -8 43 16 32 45 19 27Z';
    fill(gradient(11,22,112,-50,['#fff3b9','#ffb838e6','#fff4b559','#f0702500']),p);
    fill('#fff2c7','M17 0Q33 -29 73 -43L42 -23 78 -31 46 -13 22 16Z');
    fill('#f7742ce6','M33 -6L71 -23 52 -7 67 -11 33 11Z');
    fill('#fffddd','M17 -2L39 -16 31 2 26 18 16 23Z');
    if(i%2===0)fill('#ffdc82','M95 1L111 4 103 17 88 23Z');
   });
  }
  glow(127,129,76,76,'#ffad39');
  fill('#fff0aa','M65 128L111 111 129 73 143 115 193 125 148 140 120 173 112 139Z');
  fill('#fffff1','M43 139L118 122 136 89 137 122 212 112 143 134 122 165 116 136Z');
 });
 tile(13,()=>{
  glow(133,127,112,85,'#ffbb4b');
  fill('#ffe6698e','M17 127L103 115 87 79 123 99 161 69 150 119 251 130 158 136 179 176 129 147 69 174 115 133Z');
  fill('#ffe290','M3 130L101 121 121 98 128 49 141 113 250 127 137 138 131 208 116 139Z');
  fill('#fffded','M1 127L110 124 127 67 138 123 252 128 140 132 130 161 119 133Z');
  fill('#ffffe9','M60 99L92 109 98 113 91 114Z M163 146L206 159 176 155Z M175 99L208 72 197 94Z');
 });
 tile(14,()=>{
  // Outer teal ampoule breaks on contact leaving a small orange spark.
  glow(128,128,114,98,'#19d7ce');
  for(let i=0;i<8;i++){
   orbit(128,128,tau*i/8-.1,()=>{
    const k=i%3===0?1:.67+rnd()*.29;
    ctx.scale(k,k);
    fill('#087a79db','M33 -9L112 -31 91 1 51 17Z');
    fill('#52f9e5','M36 -9L105 -28 75 4 49 7Z');
    fill('#efffff','M32 -4L90 -23 61 -7 55 4Z M87 13L107 8 98 25Z');
    if(i%2===1)fill('#d4ffdd','M87 -43L98 -59 106 -35Z');
   });
  }
 });
 tile(15,()=>{
  // Contact ridges rise from the ground then split into narrow flakes.
  for(const [x,h,s] of [[56,108,21],[84,61,28],[117,142,23],[147,30,26],[193,89,31]]){
   const foot=202+rnd()*26,drift=(x-126)*.36;
   ctx.save();ctx.translate(x,foot);
   const q=h-foot;
   fill('#452f2ccc','M-'+s+' 0L'+(drift-s*.75)+' '+(q*.76)+' '+drift+' '+q+' '+(drift+s*.75)+' '+(q*.55)+' '+s+' 0Z');
   fill(gradient(0,q,0,4,['#fff6c4','#f3ad55','#cd672500']),
    'M-'+s+' 1L'+(drift-s*.58)+' '+(q*.78)+' '+drift+' '+q+' '+(drift+s*.53)+' '+(q*.51)+' 0 6Z');
   fill('#fffcdb','M'+(drift-s*.58)+' '+(q*.78)+'L'+drift+' '+q+' '+(drift+s*.53)+' '+(q*.51)+'Z');
   fill('#ffe5a3','M'+drift+' '+q+'L4 3 -5 -10Z');
   ctx.restore();
  }
 });
 return canvas.toDataURL('image/png').split(',')[1];
}
(async()=>{
 const browser=await chromium.launch({channel:process.env.ASH_BROWSER||'msedge',headless:true,args:['--disable-background-networking','--mute-audio']});
 try {
  const page=await browser.newPage({serviceWorkers:'block'});
  const data=PNG.sync.read(Buffer.from(await page.evaluate(bake),'base64'));
  for(let i=0;i<data.data.length;i+=4)for(let k=i;k<i+3;k++)data.data[k]=Math.round(data.data[k]*data.data[i+3]/255);
  fs.writeFileSync(path.resolve(__dirname,'../../unity/Assets/Resources/SkillFX/CalciumInk.png'),PNG.sync.write(data));
 } finally {await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
