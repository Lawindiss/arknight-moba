'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs');
const BEGIN='/* BOUNTY1953_UI_BEGIN */',END='/* BOUNTY1953_UI_END */';
const replacements=[
 ['+lanEsc(HEROES[p.hero]?.name||p.hero)+"</small></td><td>"','+lanEsc(HEROES[p.hero]?.name||p.hero)+"</small>"+bountyScore1953(p)+"</td><td>"'],
 ["names=killer+' 击败 '+victim,a={e,ally","names=killer+' 击败 '+victim+bountyKillText1953(e),a={e,ally"],
 ["+lanEsc(victim)+'</span>'+killPortrait163(e.victimHero,'logVictim')","+lanEsc(victim)+'</span>'+bountyKillBadge1953(e)+killPortrait163(e.victimHero,'logVictim')"]
];
function stripRuntime(s){
 if(s.includes(BEGIN)){const a=U.uniqueIndex(s,BEGIN),b=U.uniqueIndex(s,END)+END.length;assert.equal(s[a-1],'\n');assert.equal(s[b],'\n');s=s.slice(0,a-1)+s.slice(b+1);}else assert(!s.includes(END));
 for(const [old,next]of replacements){if(s.includes(next)){U.uniqueIndex(s,next);assert(!s.includes(old));s=s.replace(next,old);}else U.uniqueIndex(s,old);}
 return s;
}
function patchRuntime(s){
 s=stripRuntime(s);for(const [old,next]of replacements){U.uniqueIndex(s,old);s=s.replace(old,next);}
 const at=U.uniqueIndex(s,'\ninitClient23();'),block=BEGIN+'\n'+fs.readFileSync(path.join(__dirname,'client.js'),'utf8')+'\n'+END;
 return U.syntax(s.slice(0,at)+'\n'+block+'\n'+s.slice(at),'bounty1953-client.js');
}
module.exports={BEGIN,END,replacements,stripRuntime,patchRuntime,assets:()=>[]};
