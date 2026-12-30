'use strict';
// Rebuild the transparent badge sheet from the reviewed post-match vector paths.
// The example matches, identities and scores are never copied to the player.
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm');
const root=path.resolve(__dirname,'..');
const js=fs.readFileSync(path.join(root,'reviews/postmatch/screen.js'),'utf8');
const part=js.slice(js.indexOf('function crest(p)'),js.indexOf('function radar(p)'));
const crest=vm.runInNewContext('('+part.trim()+')',{rgrade:()=>'',crestTitle:()=>''});
const frames=js.match(/<svg class="wings"[\s\S]+?<\/svg>/)[0];
const list=['—','D','C','C+','B−','B','B+','A−','A','A+','S−','S','S+'];
const vectors=[];
for(const award of ['','MVP','SVP']) {
 for(let i=0;i<13;i++){
  if((award && (i===0 || i>=10)))continue;
  const card=crest({why:i===0?'short':'',score10:[0,30,40,50,55,60,65,70,75,80,85,90,95][i],award,grade:list[i]});
  vectors.push(card.match(/<svg[\s\S]+?<\/svg>/)[0]);
 }
}
async function build(app){
 const page=await app.newPage();
 try {
 const bytes=await page.evaluate(async({v,frames})=>{
  const canvas=document.createElement('canvas');canvas.width=8*440;canvas.height=4*290+192;
  const q=canvas.getContext('2d');
  async function draw(s,x,y,w,h){
   const img=new Image();
   img.src='data:image/svg+xml;charset=utf-8,'+encodeURIComponent(s.replace('<svg ','<svg xmlns="http://www.w3.org/2000/svg" width="'+w+'" height="'+h+'" '));
   await img.decode();q.drawImage(img,x,y,w,h);
   const data=q.getImageData(x,y,w,h).data;let n=0;
   for(let i=3;i<data.length;i+=4)if(data[i]>30)n++;
   if(n<w*h*.014)throw Error('empty symbol '+x+' '+y);
  }
  for(let i=0;i<v.length;i++)await draw(v[i],440*(i%8),290*Math.floor(i/8),440,290);
  for(const [i,color]of ['#eac078','#ef8d78'].entries())await draw(frames.replaceAll('currentColor',color),i*800,1160,800,192);
  return canvas.toDataURL('image/png').split(',')[1];
 },{v:vectors,frames});
 const png=Buffer.from(bytes,'base64');
 console.log('Crests:',vectors.length,'header frames:',2,'dimensions',png.readUInt32BE(16),png.readUInt32BE(20));
 fs.writeFileSync(path.join(root,'unity/Assets/StreamingAssets/MatchCrests259.png'),png);
 }finally{await page.close();}
}
module.exports=build;
if(require.main===module) (async()=>{
 const app=await require('playwright').chromium.launch({headless:true});
 try{await build(app);}finally{await app.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
