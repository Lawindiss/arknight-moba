#if UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Local training only. Set up a lane encounter before issuing real
        // skill orders, then freeze each frame at its simulation timestamp.
        IEnumerator VerifySkillShowcase()
        {
            var call=typeof(EmbeddedMatch).GetMethod("Call",BindingFlags.NonPublic|BindingFlags.Instance);
            bool recordFrames=Array.IndexOf(Environment.GetCommandLineArgs(),"-skillFrames")>=0;
            soakActive=soakDrain=true;
            controlScheme="lol";
            void PinTime(Camera c)
            {
                if(c==arenaCamera && localView!=null)battlefield?.AnimateOperators(localView.time);
            }
            Camera.onPreCull+=PinTime;
            try
            {
                foreach(var hero in new[]{"lee","magallan","talulah","skadi","ray","kaltsit","crownslayer","qiubai",
                    "chongyue","hellagur","duke234","cqbw","swire2","jian","wisdel","ines","viviana",
                    "surtr","mlynar","dionysus","logos","chen"})
                {
                    SelectPracticeMenu();
                    options.map="sanctuary-forest-185";
                    options.hero=hero;
                    options.dukeUnlocked=hero=="duke234";
                    localMatch=new EmbeddedMatch();
                    PrepareLocalField(localMatch.Begin(options));
                    void Issue(BattleOrder order)
                    {
                        bool accepted=localMatch.Order(JsonUtility.ToJson(order));
                        LobbyCheck(accepted,hero+" "+order.type+" "+order.i);
                    }
                    Issue(new BattleOrder{type="training176",action="level",value=18});
                    for(int i=0;i<3;i++)Issue(new BattleOrder{type="learn",i=i});
                    localMatch.Step(1);
                    call.Invoke(localMatch,new object[]{null,@"(()=>{
                        const m=battle,p=m.players.find(v=>v.id==='local');
                        m.ai=()=>{};m.t=60;m.wave=120;
                        const place=(v,x,z,f=1)=>Object.assign(v,{x,z,hp:v.maxHp*f,cd:30,
                            target:null,input:{x:0,z:0},dest:null,path:null,goal:null});
                        place(p,0,0);
                        const x=p.hero==='talulah'||p.hero==='surtr'?7:p.hero==='skadi'?5:p.hero==='lee'?5.9:p.hero==='mlynar'?3:9;
                        if(p.hero==='chen')p.chen152.stacks=15;
                        const foe=m.players.find(v=>v.team==='E'&&v.hero!=='mudrock')||m.players.find(v=>v.team==='E');
                        place(foe,x,p.hero==='lee'?1.31:2,p.hero==='duke234'?.21:.84);
                        place(m.players.find(v=>v.team==='A'&&v!==p),-6,5,.38);
                        const pet=m.units.find(v=>v.role==='kaltsit-mon3tr');
                        if(pet)place(pet,-2,-2);
                        return 'ok'})()"});
                    CommitLocalView(localMatch.Step(1));
                    ConfigureBattleCamera();
                    yield return LobbyWait(()=>battlefield.SmokeReady(hero),hero+" art",35);
                    for(int i=0;i<10;i++)yield return null;
                    Unit Me()=>Array.Find(localView.units,u=>u.id=="local");
                    Unit Friend()=>Array.Find(localView.units,u=>u.kind=="hero" && u.team=="A" && u.id!="local" && u.hp<u.maxHp*.5f);
                    Unit Enemy()=>Array.Find(localView.units,u=>u.kind=="hero" && u.team=="E" && u.x>6 && u.x<12);
                    int frame=0;
                    IEnumerator Advance(int ticks)
                    {
                        if(!recordFrames)
                        {
                            ApplyLiveFrame(localMatch.Step(ticks));
                            ConfigureBattleCamera();
                            yield break;
                        }
                        for(int i=0;i<ticks;i++)
                        {
                            ApplyLiveFrame(localMatch.Step(1));
                            ConfigureBattleCamera();
                            yield return new WaitForEndOfFrame();
                            SaveFrontFrame(lobbyFolder,hero+"-"+(frame++).ToString("D4"));
                        }
                    }
                    void Cast(int i,float x=9,float z=2,Unit target=null,bool hold=false)
                    {
                        var point=new Point{x=target?.x??x,z=target?.z??z,target=target?.id,hold=hold};
                        var order=new BattleOrder{type="skill",i=i,slot=i,p=point,target=target?.id};
                        LobbyCheck(ResolveCommand(Me(),order),hero+" resolve "+i);
                        Issue(order);
                    }
                    IEnumerator Guide(string key,int index,float x=9,float z=2)
                    {
                        LobbyCheck(Aim("skill",index),hero+" preview "+index+" "+cooldownTip);
                        var screen=DesktopBattleArea(out _);
                        smokeSkillPointer=battlefield.GroundScreen(screen,x,z);
                        yield return LobbyShot(key);
                        if(recordFrames)Debug.Log("SKILL_GUIDE "+hero+" "+frame+" "+key);
                        LobbyCheck(!string.IsNullOrEmpty(battlefield.IndicatorHint),hero+" missing indicator");
                        aiming=null;
                        smokeSkillPointer=null;
                    }

                    switch(hero)
                    {
                        case "lee":
                            dockMenu=true;
                            yield return LobbyShot("00-menu");
                            touchLayoutSmoke=true;
                            yield return LobbyShot("00-touch-menu");
                            touchLayoutSmoke=dockMenu=false;
                            yield return Guide("01-talisman-guide",0);
                            Cast(0);
                            yield return Advance(3);
                            LobbyCheck(Me().trio209.shots?.Length==3,"three flying talismans");
                            yield return LobbyShot("02-talisman-flight");
                            yield return Advance(9);
                            LobbyCheck(Me().trio209.shots.Length==0,"expired talismans");
                            yield return LobbyShot("02b-talisman-mark");
                            Cast(2,target:Friend());
                            yield return Advance(14);
                            yield return LobbyShot("03-rescue");
                            break;
                        case "magallan":
                            Cast(0);
                            yield return Advance(1);
                            Cast(1,3,8);
                            yield return Advance(2);
                            LobbyCheck(Me().trio209.mode=="laser" && localView.trioSummons209.Length>0,"laser drone");
                            yield return Guide("04-drone-guide",2);
                            Cast(2);
                            yield return Advance(6);
                            LobbyCheck(localView.events.Count(e=>e.from=="local" && e.action=="magLaser")>=2,"parallel laser");
                            yield return LobbyShot("05-drone-fire");
                            break;
                        case "talulah":
                            Cast(1);
                            yield return Advance(6);
                            yield return LobbyShot("06-counter-ready");
                            Cast(1);
                            yield return Advance(3);
                            yield return LobbyShot("07-counter");
                            battlefield.ReduceFlashes=true;
                            yield return LobbyShot("07b-counter-light");
                            battlefield.ReduceFlashes=false;
                            yield return Advance(13);
                            Cast(2);
                            yield return Advance(47);
                            LobbyCheck(Me().talulah202.channelRemaining>0,"fire warning");
                            yield return LobbyShot("08-forecast");
                            yield return Advance(69);
                            LobbyCheck(Me().talulah202.rain?.active?.Length>0,"fire wave");
                            yield return LobbyShot("09-fire-rain");
                            break;
                        case "skadi":
                            Cast(1);
                            yield return Advance(3);
                            yield return LobbyShot("10-first");
                            yield return Advance(6);
                            touchLayoutSmoke=true;
                            yield return LobbyShot("11-touch-combo");
                            touchLayoutSmoke=false;
                            Cast(1);
                            yield return Advance(3);
                            yield return LobbyShot("12-second");
                            yield return Advance(32);
                            Cast(2,target:Friend());
                            yield return Advance(10);
                            yield return LobbyShot("13-rescue");
                            break;
                        case "ray":
                            Cast(2);
                            yield return Advance(2);
                            LobbyCheck(Me().trio209.rPhase=="select","select mark");
                            yield return Guide("14-ray-choose",2);
                            Cast(2,target:Enemy());
                            yield return Advance(8);
                            yield return LobbyShot("15-ray-lock");
                            yield return Advance(14);
                            yield return LobbyShot("16-ray-fire");
                            break;
                        case "kaltsit":
                            yield return Guide("17-mon3tr-path",1);
                            Cast(1);
                            yield return Advance(2);
                            yield return LobbyShot("18-mon3tr-dash");
                            yield return Advance(23);
                            Cast(2);
                            yield return Advance(6);
                            yield return LobbyShot("19-mon3tr-power");
                            break;
                        case "crownslayer":
                            Cast(2);
                            yield return Advance(16);
                            LobbyCheck(Me().op250.smoke!=null,"smoke");
                            yield return LobbyShot("20-smoke");
                            Cast(2);
                            yield return Advance(4);
                            yield return LobbyShot("21-detonate");
                            break;
                        case "qiubai":
                            Cast(0);
                            yield return Advance(7);
                            yield return LobbyShot("22-sword-line");
                            Cast(1,target:Enemy());
                            yield return Advance(2);
                            yield return LobbyShot("23-sword-trail");
                            if(Me().op250.slashes.Length>0)
                            {
                                yield return Advance(6);
                                Cast(1,target:Enemy());
                                yield return Advance(2);
                            }
                            yield return LobbyShot("23-sheath");
                            break;
                        case "chongyue":
                            yield return Guide("24-fist-path",0);
                            Cast(0);
                            yield return Advance(3);
                            yield return LobbyShot("25-fist");
                            break;
                        case "hellagur":
                            Cast(1);
                            yield return Advance(3);
                            yield return LobbyShot("26-parry");
                            yield return Advance(25);
                            Cast(2);
                            yield return Advance(8);
                            yield return LobbyShot("27-slash");
                            break;
                        case "cqbw":
                            yield return Guide("29-grenade",0);
                            Cast(0);
                            yield return Advance(9);
                            LobbyCheck(Me().cqbw1514.qCharges==1 && CastCooldown(Me(),"skill",0)==0,"second grenade");
                            yield return Guide("30-second-grenade",0);
                            yield return Guide("31-d12",2);
                            Cast(2);
                            yield return Advance(8);
                            LobbyCheck(localView.cqbwObjects1514?.Length>0,"live D12");
                            yield return LobbyShot("32-d12-armed");
                            break;
                        case "swire2":
                            yield return Guide("33-heal",0,-6,5);
                            Cast(0,target:Friend());
                            yield return Advance(6);
                            yield return Guide("34-bottles",1,2,-2);
                            Cast(1,2,-2);
                            yield return Advance(14);
                            LobbyCheck(localView.swireTraps158?.Length>0,"active bottle traps");
                            yield return LobbyShot("35-bottles-armed");
                            break;
                        case "jian":
                            yield return Guide("36-blink",2,13,3);
                            Cast(2,13,3);
                            yield return Advance(5);
                            yield return LobbyShot("37-blink-lock");
                            yield return Advance(6);
                            LobbyCheck(Me().skillStock?.r==3 && CastCooldown(Me(),"skill",2)==0,"Jian recast");
                            yield return LobbyShot("38-blink-burst");
                            for(int i=0;i<3;i++)
                            {
                                Cast(2,i==1?13:0,i==1?3:0);
                                yield return Advance(12);
                            }
                            LobbyCheck(Me().skillStock.r==0 && CastCooldown(Me(),"skill",2)>90,"blink exhausted");
                            yield return LobbyShot("39-blink-end");
                            break;
                        case "wisdel":
                            yield return Guide("40-shadow",0,3,6);
                            Cast(0,3,6);
                            yield return Advance(4);
                            LobbyCheck(Me().skillStock?.q==1,"remaining shadow");
                            Cast(1);
                            yield return Advance(10);
                            LobbyCheck(Me().skillStock.eActive && CastCooldown(Me(),"skill",1)==0,"stance cancel");
                            yield return LobbyShot("41-shadow-stance");
                            Cast(1);
                            yield return Advance(3);
                            LobbyCheck(!Me().skillStock.eActive,"cancel stance");
                            break;
                        case "ines":
                            yield return Guide("42-sentry",0,11,2);
                            Cast(0,11,2);
                            yield return Advance(9);
                            LobbyCheck(Me().skillStock?.returnReady==true,"sentry in range");
                            yield return LobbyShot("43-return-ready");
                            Cast(2);
                            yield return Advance(4);
                            LobbyCheck(Me().skillStock.r==1,"return charge");
                            yield return LobbyShot("44-return");
                            break;
                        case "viviana":
                            yield return Guide("45-charge-lock",2);
                            Cast(2,hold:true);
                            yield return Advance(6);
                            LobbyCheck(Me().viviana196?.rCharge?.hold==true,"charge started");
                            yield return LobbyShot("46-charge");
                            yield return Advance(34);
                            LobbyCheck(Me().viviana196.rCharge?.elapsed>1.9f,"manual charge held");
                            yield return LobbyShot("47-charge-long");
                            Cast(2);
                            yield return Advance(4);
                            LobbyCheck(localView.events.Any(e=>e.type=="viviana196" && e.phase=="rRelease"),"release");
                            yield return LobbyShot("48-charge-release");
                            break;
                        case "surtr":
                            yield return Guide("49-molten",1,7,2);
                            Cast(1,7,2);
                            yield return Advance(3);
                            LobbyCheck(Me().skillStock?.marks?.Length>0 && Me().skillStock.eWindow>2,"first molten hit");
                            yield return LobbyShot("50-molten-first");
                            yield return Advance(8);
                            LobbyCheck(CastCooldown(Me(),"skill",1)==0,"second slash enabled");
                            yield return Guide("51-molten-second",1,7,2);
                            Cast(1,7,2);
                            yield return Advance(4);
                            LobbyCheck(Me().skillStock?.marks?[0].n==2 && Me().skillStock.eWindow==0,"spent second slash");
                            yield return LobbyShot("52-molten-marks");
                            yield return Advance(8);
                            Cast(0,7,2);
                            yield return Advance(4);
                            LobbyCheck(!(Me().skillStock?.marks?.Length>0),"sword consumed marks");
                            yield return LobbyShot("53-molten-sword");
                            break;
                        case "mlynar":
                            yield return Guide("54-crossing",1,8,2);
                            Cast(1,8,2);
                            yield return Advance(4);
                            LobbyCheck(Me().skillStock?.edgeTime>0 && Me().skillStock.eDelay>0,"crossed an enemy");
                            yield return LobbyShot("55-crossing-edge");
                            yield return Advance(10);
                            yield return Guide("56-crossing-second",1,3,6);
                            Cast(1,3,6);
                            yield return Advance(4);
                            LobbyCheck(!(Me().skillStock?.eWindow>0) && Me().skillCd[1]>0,"second dash");
                            yield return LobbyShot("57-crossing-turn");
                            yield return Advance(8);
                            Cast(0,3,1);
                            yield return Advance(3);
                            yield return LobbyShot("58-crossing-strike");
                            break;
                        case "dionysus":
                            yield return Guide("59-waves",0);
                            for(int r=1;r<=3;r++)
                            {
                                Cast(0);
                                yield return Advance(5);
                                if(r<3)LobbyCheck(Me().skillStock?.nextRound==r+1,"echo round "+r);
                                else LobbyCheck(Me().skillCd[0]>0,"echo ended");
                                yield return LobbyShot("60-waves-"+r);
                                yield return Advance(9);
                            }
                            break;
                        case "logos":
                            Cast(0);
                            yield return Advance(7);
                            yield return Guide("61-logos-link",1);
                            Cast(1,target:Enemy());
                            yield return Advance(8);
                            LobbyCheck(Me().logos195?.Eactive==true && CastCooldown(Me(),"skill",1)==0,"channel dismiss");
                            yield return LobbyShot("62-logos-link");
                            yield return Advance(10);
                            Cast(1);
                            yield return Advance(2);
                            LobbyCheck(!Me().logos195.Eactive,"dismiss link");
                            yield return Guide("63-logos-field",2);
                            Cast(2);
                            yield return Advance(11);
                            LobbyCheck(Me().logos195.Ractive,"field opened");
                            yield return LobbyShot("64-logos-field");
                            yield return Advance(9);
                            Cast(2);
                            yield return Advance(2);
                            LobbyCheck(!Me().logos195.Ractive,"dismiss field");
                            break;
                        case "chen":
                            LobbyCheck(Me().chen152?.stacks==15,"full sword meter");
                            yield return Guide("65-chen-blades",2);
                            Cast(2);
                            yield return Advance(8);
                            LobbyCheck(Me().chen152.stacks==0 && Me().chen152.cast!=null,"sword meter spent");
                            yield return LobbyShot("66-chen-first");
                            yield return Advance(13);
                            yield return LobbyShot("67-chen-combo");
                            yield return Advance(10);
                            yield return LobbyShot("68-chen-end");
                            break;
                        case "duke234":
                            Cast(0,7,2);
                            yield return Advance(14);
                            LobbyCheck(Me().duke234?.zones?.Length>0,"blood field");
                            yield return LobbyShot("28-blood");
                            LobbyCheck(Me().duke234.unlocked,"duke target unlocked");
                            yield return Guide("28b-column-guide",2);
                            Cast(2);
                            yield return Advance(4);
                            yield return LobbyShot("28c-column-windup");
                            yield return Advance(5);
                            LobbyCheck(localView.events.Any(e=>e.type=="duke234" && e.action=="rHit"),"blood column impact");
                            yield return LobbyShot("28d-column-hit");
                            break;
                    }
                    if(recordFrames)
                    {
                        int tail=hero=="lee"?61:hero=="skadi" || hero=="talulah"?46:hero=="cqbw"?27:18;
                        yield return Advance(tail);
                    }
                    Debug.Log("SKILL_SHOWCASE "+hero+" "+localView.time);
                    CloseLocal();
                    yield return null;
                }
                Debug.Log("SKILL_SHOWCASE_PASS operators=22");
            }
            finally
            {
                Camera.onPreCull-=PinTime;
                soakActive=soakDrain=touchLayoutSmoke=false;
                smokeSkillPointer=null;
            }
        }
    }
}
#endif
