'use strict';
// Deterministic full-clock match, no accelerated game clock or row mutations.
// The process runs uncapped; this measures VM work, not displayed frame time.
const fs=require('node:fs'),vm=require('node:vm'),crypto=require('node:crypto'),assert=require('node:assert/strict'),path=require('node:path');
const dir=path.resolve(__dirname,'../../unity/Assets/Resources'),digest={},game=vm.createContext({module:{exports:{}}});
function read(id){const b=fs.readFileSync(path.join(dir,id));digest[id]=crypto.createHash('sha256').update(b).digest('hex');return b.toString();}
for(const file of ['Match/Core.bytes','Match/Draft.bytes','Match/Studio.bytes','LocalMatch.js.txt'])
    vm.runInContext(read(file),game,{filename:file});
game.ashCatalog(JSON.parse(read('Match/Config.bytes')));
vm.runInContext('Math.random=(()=>{let seed=42205;return ()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);})();',game);
const heroes=['chen','gladiia','eyja','exusiai','saria','ulpian','texas2','logos','schwarz','haruka'];
const seats=heroes.map((hero,i)=>({hero,team:i<5?'A':'E',id:i?'guest'+i:'local',summons:['flash','heal']}));
const opts={map:'sanctuary-forest-185',team:'A',hero:'chen',hexMode:true,grandSanctuary:true,seats,scrim:heroes};
game.ashBegin(opts);
const match=vm.runInContext('battle',game);
const s=seats[0];
const samples=[],choices=[],ms=[];let sends=0,packed=0,privateChecks=0;
const now=performance.now();
function checkViews(){
    let frameA,frameE;
    for(const {team,id:player} of seats){
        const full=game.ashUnitySeatView({team,player});
        const reply=game.ashUnityDelivery({team,player});
        let text=reply;
        if(reply==='public'){
            if(team==='A')text=frameA??=game.ashUnityPublic('A');
            else text=frameE??=game.ashUnityPublic('E');
        }
        assert.equal(text,full);
        const rows=JSON.parse(text).units;
        for(const row of rows)if(row.hex254?.token || row.hex254?.cards){
            assert.equal(row.id,player);assert.notEqual(reply,'public');privateChecks++;
        }
        if(player!=='local'){sends++;if(reply!=='public')packed++;}
    }
    if(frameA)packed++;
    if(frameE)packed++;
}
checkViews();
for (const seat of seats.slice(1))game.ashDisconnect(seat.id);
const limit=+process.argv[3]||60;
for(let tick=0;tick<limit*20 && !match.result;tick++) {
    if(tick%20===0){
        const unit=JSON.parse(game.ashUnitySeatView({team:'A',player:'local'})).units.find(u=>u.id==='local');
        const h=unit?.hex254;
        if(h?.token){
            // The local seat is human-controlled only during a choice. Combat
            // between offers uses the real disconnect bot, including movement.
            if(tick>0)game.ashReconnect(s.id);
            checkViews();const order={type:'hexSelect206',round:h.round,token:h.token,cardId:h.cards[0]};
            assert.equal(game.ashOrder(order),'ok');assert.equal(game.ashOrder(order),'rejected');
            choices.push({time:match.t,card:order.cardId,round:h.round});
            if(tick>0)game.ashDisconnect(s.id);
        }
        checkViews();
        if(tick%600===0){
            const sample={t:match.t,unitCount:match.units.length,rounds:match.players.map(p=>p.hex206?.round),elapsed:(performance.now()-now)/1000};
            samples.push(sample);console.log('HEX_CLOCK',JSON.stringify(sample));
        }
    }
    if(tick===400)game.ashDisconnect(s.id);
    let start=performance.now();game.ashDeltaStep(1);ms.push(performance.now()-start);
}
checkViews();
const last=JSON.parse(game.ashStep(0));
assert(last.hexMode && last.roster.length===10);
assert(last.winner || last.time>=limit-.05);
assert(choices.every((choice,i)=>choice.round===i && Math.abs(choice.time-i*180)<.01));
if(last.time>=900.05)assert.equal(choices.length,6);
if(last.winner)assert.equal(JSON.parse(game.ashStep(1)).time,last.time);
ms.sort((a,b)=>a-b);
const row={digest,scope:'VM with ten seats, disconnected AI, 50ms ticks. No rendering or WAN.',samples,choices,final: {time:last.time,winner:last.winner||null,rounds:match.players.map(p=>p.hex206?.round)},sends,packed,privateChecks,ticks:ms.length,p95Tick:ms[Math.floor(.95*ms.length)]};
if(process.argv[2])fs.writeFileSync(process.argv[2],JSON.stringify(row,null,2)+'\n',{flag:'wx'});
console.log('HEX_LONG_PASS',JSON.stringify(row.final),ms.length);
