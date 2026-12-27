#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public static class BattleAudioSmoke
    {
        public static string Verify()
        {
            var table=JsonUtility.FromJson<BattleAudioTable>(Resources.Load<TextAsset>("BattleAudio").text);
            var paths=new HashSet<string>{table.shieldPulse,table.medicalHeal,table.minionReward,table.monsterReward};
            foreach(var cue in table.mlynar)paths.Add(cue.path);
            Check(table.jian.Length==11 && table.texas2.Length==6,"operator cue counts");
            foreach(var cue in table.jian)paths.Add(cue.path);
            foreach(var cue in table.texas2)paths.Add(cue.path);
            Check(table.duke234?.Length==6,"blood court recording count");
            foreach(var cue in table.duke234)paths.Add(cue.path);
            foreach(var row in table.heroes)
            {
                paths.UnionWith(row.attack);
                paths.UnionWith(row.cast);
                paths.UnionWith(row.hit);
                paths.UnionWith(new[]{row.loop,row.field,row.bomb,row.burst,row.chain,row.pulse});
            }
            paths.Remove(null);
            paths.Remove("");
            foreach(var path in paths)Check(Resources.Load<AudioClip>(path)!=null,"AudioClip "+path);

            var owner=new GameObject("Battle audio verification");
            var media=new BattleMedia(owner);
            try
            {
                var logos=new Unit{id="p1",hero="logos",kind="hero",alive=true};
                var snapshot=new Snapshot{time=4,units=new[]{logos}};
                var native=new CombatEvent{id=1,time=4,type="skill",hero="logos",from="p1",audioSlot=0};
                snapshot.events=new[]{native};
                media.Play(snapshot,"p1");
                Check(media.Played==1,"primary cast");
                var twin=new CombatEvent{id=2,time=4,type="logos195qCast",hero="logos",from="p1"};
                snapshot.events=new[]{native,twin};
                media.Play(snapshot,"p1");
                Check(media.Played==1,"repeat and paired cast across snapshots");

                var attack=new CombatEvent{id=3,time=4,type="attack",hero="mon3tr",from="p2",audioSlot=-1,mon3trMode194="meltdown"};
                snapshot.events=new[]{attack};
                media.Play(snapshot,"p1");
                var mon3tr=Array.Find(table.heroes,p=>p.id=="mon3tr");
                Check(media.Played==2 && media.LastClip==mon3tr.attack[3],"Mon3tr meltdown attack clip");
                var hit=new CombatEvent{id=4,time=4,type="hit",hero="ulpian",from="p3",audioSlot=-1,n=12};
                var repeatedHit=new CombatEvent{id=5,time=4.02f,type="hit",hero="ulpian",from="p3",audioSlot=-1,n=12};
                snapshot.events=new[]{hit,repeatedHit};
                media.Play(snapshot,"p1");
                var ulpian=Array.Find(table.heroes,p=>p.id=="ulpian");
                Check(media.Played==3 && media.LastClip==ulpian.hit[0],"basic hit clip and contact throttle");

                var summon=new CombatEvent{id=6,time=4,type="summon",kind="smite",from="p1"};
                var distant=new CombatEvent{id=7,time=4,type="summon",kind="flash",from="p1",x=51};
                var stale=new CombatEvent{id=8,time=2,type="summon",kind="flash",from="p1"};
                snapshot.events=new[]{summon,distant,stale};
                media.Play(snapshot,"p1");
                Check(media.Played==4,"summon, distance limit and stale event");

                logos.logos195=new Logos{Ractive=true,Rremaining=3};
                media.Prime(snapshot,"p1");
                media.Play(snapshot,"p1");
                Check(media.Played==4 && media.LoopCount==1,"seek primes silently and resumes a single loop");
                var voice=Array.Find(owner.GetComponents<AudioSource>(),s=>s.loop);
                Check(voice!=null && voice.enabled && voice.clip!=null,"loop voice binding");
                snapshot.units=Array.Empty<Unit>();
                media.Play(snapshot,"p1");
                Check(media.LoopCount==0 && !voice.enabled && voice.clip==null,"hidden source releases clip");
                snapshot.units=new[]{logos};
                media.Play(snapshot,"p1");
                Check(media.LoopCount==1 && voice.enabled && voice.clip!=null &&
                    owner.GetComponents<AudioSource>().Length==2,"revealed source reuses one voice");
                media.Reset();
                Check(media.LoopCount==0 && !voice.enabled && voice.clip==null,"exit disables cached voice");
                VerifyOperators(owner,media,table);
                VerifyCourt(media,table);
                return $"{table.heroes.Length} profiles, {paths.Count} resource clips, cast pairing, hit throttle, Mon3tr stance, summon distance, silent seek, loops, Jian and Texas attacks, contacts, cancellations, voice limits and blood court cues passed";
            }
            finally
            {
                media.Reset();
                UnityEngine.Object.DestroyImmediate(owner);
            }
        }

        static void VerifyOperators(GameObject owner,BattleMedia media,BattleAudioTable table)
        {
            var j=new Unit{id="j",hero="jian",kind="hero",team="A",alive=true};
            var t=new Unit{id="t",hero="texas2",kind="hero",team="E",alive=true,x=5};
            var frame=new Snapshot{time=20,units=new[]{j,t}};
            var preload=new HashSet<string>(media.MatchClips(new[]{j}));
            foreach(var cue in table.jian)Check(preload.Contains(cue.path),"Jian preload "+cue.id);
            string Path(string id)=>Array.Find(table.jian,c=>c.id==id)?.path ??
                Array.Find(table.texas2,c=>c.id==id)?.path;
            Check(!preload.Contains(Path("rCast")),"no off-roster Texas clips");
            preload=new HashSet<string>(media.MatchClips(new[]{t}));
            foreach(var cue in table.texas2)Check(preload.Contains(cue.path),"Texas preload "+cue.id);
            bool Playing(string id)
            {
                var clip=Resources.Load<AudioClip>(Path(id));
                return clip!=null && Array.Exists(owner.GetComponents<AudioSource>(),v=>v.enabled && v.clip==clip);
            }
            int serial=0;
            CombatEvent Basic(Unit unit,int attack,string type="hit")=>new CombatEvent{
                type=type,from=unit.id,to=unit==j?"t":"j",audioSlot=-1,n=25,
                attack188Id=attack,attackLaunched188=type=="hit" || type=="attack"};
            CombatEvent Skill(Unit unit,string phase,string cast,int index=0,string target=null)
            {
                var hits=target==null?Array.Empty<string>():new[]{target};
                return new CombatEvent{type=unit==j?"jian193":"texas193",from=unit.id,hero=unit.hero,
                    castId=cast,phase=phase,index=index,targets=hits,hitTargets=hits,
                    slot=phase.StartsWith("e")?1:phase.StartsWith("r")?2:0,
                    fromPoint=new Point{x=unit.x},toPoint=new Point{x=3}};
            }
            void Expect(string test,int count,string last,params CombatEvent[] events)
            {
                foreach(var e in events)
                {
                    if(e.id==0)e.id=++serial;
                    if(e.time==0)e.time=frame.time;
                }
                frame.events=events;
                int before=media.Played;
                media.Play(frame,"j");
                Check(media.Played==before+count && (last==null || media.LastClip==Path(last)),test);
            }

            Expect("no speculative windup",0,null,Basic(j,1,"attackWindup188"));
            Expect("same-frame cancellation",0,null,Basic(j,1,"attack"),Basic(j,1,"attackCancel188"));
            Expect("cancelled contact",0,null,Basic(j,1));
            Expect("even digit swing",1,"normal2",Basic(j,11,"attack"));
            Expect("odd digit swing",1,"normal1",Basic(j,12,"attack"));
            var shield=Basic(j,12);
            shield.n=0;shield.absorbed171=20;
            Expect("shield contact once",1,"normalHit",shield,Basic(j,12));
            Expect("repeated event ID",0,null,shield);
            Expect("Q ready",1,"qReady",Skill(j,"qReady","Q"));
            var sweep=Skill(j,"qSweep","sweep",0,"t");sweep.attack188Id=13;
            Expect("hit before Q sweep",2,"normalHit",Basic(j,13),sweep,Basic(j,13,"attack"));
            Check(Playing("qSwing"),"empowered swing selected");
            Expect("delayed attack packet outside sweep window",0,null,Basic(j,13,"attack"));

            media.Reset();
            Expect("E dash",1,"eSwing",Skill(j,"eDash","E"));
            Expect("E miss and hidden target",0,null,Skill(j,"eSlash","E"),Skill(j,"eSlash","E",1,"fog"));
            Expect("three E packets coalesce",1,"eHit",Skill(j,"eSlash","E",0,"t"),
                Skill(j,"eSlash","E",1,"t"),Skill(j,"eSlash","E",2,"t"));
            Expect("R charge",1,"rCharge",Skill(j,"rBlink","R"));
            frame.time+=.5f;
            Expect("R releases once",1,"rRelease",Skill(j,"rDetonate","R"),Skill(j,"rDetonate","R",1,"t"));
            Check(!Playing("rCharge") && Playing("rRelease"),"R release stops charge");
            Expect("R real final contact",1,"rFinish",Skill(j,"rDetonate","R",2,"t"));
            var recast=JsonUtility.FromJson<CombatEvent>(
                @"{""type"":""jian193"",""from"":""j"",""phase"":""rBlink"",""castId"":""R2"",""recast"":true}");
            Expect("R recast",1,"rRecast",recast);
            Expect("empty R finish",1,"rRelease",Skill(j,"rDetonate","R2"),Skill(j,"rDetonate","R2",2));
            Check(!Playing("rRecast"),"recast stopped");
            j.alive=false;
            Expect("dead actor",0,null,Skill(j,"qReady","dead"));
            Check(media.OperatorVoiceCount==0,"death stops all actor voices");
            j.alive=true;

            var miss=Basic(t,20);miss.n=0;
            var skillDamage=Basic(t,20);skillDamage.audioSlot=0;
            Expect("Texas no swing or false impact",0,null,Basic(t,20,"attack"),miss,skillDamage);
            Expect("Texas committed basic",1,"attackHit",Basic(t,20));
            Expect("Texas Q",1,"qCast",Skill(t,"qStart","TQ"));
            frame.time+=.25f;
            Expect("empty or hidden Q",0,null,Skill(t,"qSlash","TQ"),Skill(t,"qSlash","TQ",0,"fog"));
            Expect("Texas Q contact",1,"attackHit",Skill(t,"qSlash","TQ",0,"j"));
            Expect("Texas E",1,"eCast",Skill(t,"eDash","TE"));
            Expect("Texas E contact",1,"empoweredHit",Skill(t,"eHit","TE",0,"j"));
            frame.time+=.5f;
            Expect("Q and E preserve PCM tails",0,null);
            Check(Playing("qCast") && Playing("eCast"),"animation deadline must not cut native tails");
            Expect("E recast",1,"eCast",Skill(t,"eDash","TE2"));
            Check(!Playing("empoweredHit") && Playing("qCast"),"same slot replacement");
            Expect("cancel only E",0,null,Skill(t,"cancel","TE2"),Skill(t,"eHit","TE2",0,"j"));
            Check(!Playing("eCast") && Playing("qCast"),"adjacent Q survives E cancellation");
            Expect("passive real contact",1,"empoweredHit",Skill(t,"passiveHit","P",0,"j"));
            media.Reset();
            Expect("Texas R cast",1,"rCast",Skill(t,"rDash","TR"));
            Expect("R impact",1,"rainHit",Skill(t,"rImpact","TR",0,"j"));
            for(int i=1;i<=5;i++)
            {
                frame.time+=1;
                Expect("rain contact "+i,1,"rainHit",Skill(t,"rRainTick","TR",i,"j"),Skill(t,"rRainTick","TR",i,"j"));
            }
            Expect("R end and late contact",0,null,Skill(t,"rEnd","TR"),Skill(t,"rRainTick","TR",6,"j"));
            Check(media.OperatorVoiceCount==0,"R end releases bed and contacts");

            var far=Skill(t,"qStart","far");far.fromPoint.x=56;
            var stale=Skill(t,"qStart","old");stale.time=frame.time-1;
            var future=Skill(t,"qStart","future");future.time=frame.time+.2f;
            Expect("range and age limits",0,null,far,stale,future);
            Expect("audible enemy",1,"rCast",Skill(t,"rDash","visible"));
            frame.units=new[]{j};
            Expect("hidden actor",0,null,Skill(t,"qStart","hidden"));
            Check(media.OperatorVoiceCount==0,"hidden voice released");
            frame.units=new[]{j,t};
            for(int i=0;i<5;i++)Expect("simultaneous swings",1,"eSwing",Skill(j,"eDash","E"+i));
            Check(media.OperatorVoiceCount==3,"three instances per clip");
            for(int i=0;i<5;i++)Expect("overlapping casts",1,"qReady",Skill(j,"qReady","Q"+i));
            for(int i=0;i<3;i++)Expect("overlapping charges",1,"rCharge",Skill(j,"rBlink","R"+i));
            Check(media.OperatorVoiceCount==8,"eight voice bound");
            Expect("remote cast cannot steal local voice",0,null,Skill(t,"qStart","busy"));
            int played=media.Played;
            media.Prime(frame,"j");
            media.Play(frame,"j");
            Check(media.OperatorVoiceCount==0 && media.Played==played,"seek clears without replaying old cues");
            Expect("new sound after seek",1,"qCast",Skill(t,"qStart","again"));
            frame.time-=1;
            Expect("backward time seeks silently",0,null,Skill(j,"eDash","rollback"));
            Check(media.OperatorVoiceCount==0,"rewind clears voices");
            Expect("resume after rewind",1,"rCast",Skill(t,"rDash","last"));
            media.Suspend(true,frame,"j");
            Expect("app inactive",0,null,Skill(j,"qReady","background"));
            Check(media.OperatorVoiceCount==0,"suspended media stays silent");
            media.Suspend(false,frame,"j");
            Expect("resume consumes background events",0,null,frame.events);
            Expect("new sound after focus",1,"qReady",Skill(j,"qReady","foreground"));
            frame.winner="E";
            Expect("results screen",0,null,Skill(t,"qStart","finished"));
            Check(media.OperatorVoiceCount==0 && owner.GetComponents<AudioSource>().Length<=10,"cleanup and reuse");
        }

        static void VerifyCourt(BattleMedia media,BattleAudioTable table)
        {
            media.Reset();
            var lord=new Unit{id="lord",hero="duke234",kind="hero",alive=true,x=60};
            var viewer=new Unit{id="observer",hero="ulpian",kind="hero",alive=true};
            var pet=new Unit{id="pet",kind="spawn234",alive=true};
            var frame=new Snapshot{time=12,units=new[]{lord,viewer,pet}};
            var preload=new HashSet<string>(media.MatchClips(new[]{lord}));
            var ordinary=new HashSet<string>(media.MatchClips(new[]{viewer}));
            foreach(var cue in table.duke234)
                Check(preload.Contains(cue.path) && !ordinary.Contains(cue.path),"roster-scoped blood court "+cue.id);
            int id=0;
            CombatEvent Cue(string action,string target=null)=>new CombatEvent{
                id=++id,time=frame.time,from=lord.id,to=target,type="duke234",action=action,x=lord.x,tx=4};
            void Expect(int count,params CombatEvent[] cues)
            {
                int before=media.Played;
                frame.events=cues;
                media.Play(frame,viewer.id);
                Check(media.Played==before+count,"blood court audio "+id);
            }
            var q=Cue("q");
            Expect(2,q);
            Check(media.LastClip==Array.Find(table.duke234,c=>c.id=="fog").path,"fog release");
            Expect(0,q,Cue("q"),Cue("e"));
            frame.units=new[]{viewer};
            Expect(0,Cue("q"));
            Check(media.CourtVoiceCount==0,"hidden caster cancels both scheduled clips");
            frame.units=new[]{viewer,lord,pet};
            frame.time+=1;
            lord.x=2;
            Expect(3,Cue("e"),Cue("spawn",pet.id),Cue("spawn",pet.id));
#if UNITY_STANDALONE_WIN
            // Windows restores the independent R windup. Check attack and
            // amber too so an unrelated duplicate cannot satisfy the count.
            var attack=Cue("attack",viewer.id);
            var amber=Cue("amber",pet.id);
            var cast=Cue("r");
            Expect(1,attack);
            Check(media.LastClip==Array.Find(table.duke234,c=>c.id=="attack").path,"attack impact");
            Expect(1,amber);
            Check(media.LastClip==Array.Find(table.duke234,c=>c.id=="amber").path,"amber formation");
            Expect(1,cast);
            Check(media.LastClip=="Audio/9398e5b5c0c53faf7b654dffbc146ce881fdea471c16e64cf29b7e5094c3cc09","blood column windup");
            Expect(0,attack,amber,cast);
#else
            Expect(2,Cue("attack",viewer.id),Cue("amber",pet.id),Cue("r"));
#endif
            media.Prime(frame,viewer.id);
            Check(media.CourtVoiceCount==0,"seek clears scheduled blood court clips");
            Expect(0,frame.events);
        }

        static void Check(bool condition,string test)
        {
            if(!condition)throw new InvalidOperationException("Battle audio verification failed: "+test);
        }
    }
}
#endif
