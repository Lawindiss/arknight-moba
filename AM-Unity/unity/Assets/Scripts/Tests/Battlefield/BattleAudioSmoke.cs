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
            Check(table.amiya.Length==29 && table.theresis.Length==7 && table.viviana.Length==11,"form and trial cue counts");
            foreach(var bank in new[]{table.amiya,table.theresis,table.viviana})
                foreach(var cue in bank)paths.Add(cue.path);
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
                VerifySkillSounds(media,table);
                OperatorPlaybackSmoke.Verify(media,table);
#if UNITY_STANDALONE_WIN
                VerifyWardSight(owner,media);
#endif
                return $"{table.heroes.Length} profiles, {paths.Count} resource clips, cast pairing, hit throttle, Mon3tr stance, summon distance, silent seek, loops, Jian and Texas attacks, contacts, cancellations and voice limits passed";
            }
            finally
            {
                media.Reset();
                UnityEngine.Object.DestroyImmediate(owner);
            }
        }

#if UNITY_STANDALONE_WIN
        static void VerifyWardSight(GameObject owner,BattleMedia media)
        {
            media.Reset();
            var local=new Unit{id="local",hero="chen",kind="hero",team="A",alive=true};
            var eye=new WorldEffect{kind="hero",r=26};
            var ward=new CombatEvent{id=1,type="equipment160",kind="supportWard",equip212=true,from="local",x=12,time=1};
            var view=new Snapshot{time=1,units=new[]{local},events=new[]{ward},vision=new[]{eye}};
            bool consulted=false,visible=false;
            bool Sight(float x,float z,WorldEffect[] eyes)
            {
                consulted=x==ward.x && z==ward.z && eyes==view.vision;
                return visible;
            }
            int channels=owner.GetComponents<AudioSource>().Length;
            media.Play(view,"local",true,Sight);
            Check(consulted && owner.GetComponents<AudioSource>().Length==channels,"ward behind cover");
            ward.id++;
            ward.x=27;
            visible=true;
            media.Play(view,"local",true,Sight);
            var voices=owner.GetComponents<AudioSource>();
            Check(voices.Length==channels+1 && voices[channels].clip!=null,"ward along a clear lane");
            visible=false;
            media.Play(view,"local",true,Sight);
            Check(voices[channels].clip==null,"ward sound stopped on lost sight");
        }
#endif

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

        static void VerifySkillSounds(BattleMedia media,BattleAudioTable table)
        {
            media.Reset();
            var a=new Unit{id="a",hero="amiya",kind="hero",team="A",alive=true};
            var t=new Unit{id="t",hero="theresis",kind="hero",team="E",alive=true};
            var v=new Unit{id="v",hero="viviana",kind="hero",team="E",alive=true};
            var frame=new Snapshot{time=10,units=new[]{a,t,v}};
            int next=0;
            void Play(CombatEvent e,int count,NamedClip[] bank=null,string cue=null)
            {
                e.id=++next;e.time=frame.time;
                int played=media.Played;
                frame.events=new[]{e};
                media.Play(frame,"a");
                media.Play(frame,"a");
                Check(media.Played==played+count,"skill sound count "+cue);
                if(cue!=null)Check(media.LastClip==Array.Find(bank,p=>p.id==cue).path,"clip "+cue);
            }
            Play(new CombatEvent{from="a",type="skill",audioSlot=1},0);
            foreach(string form in new[]{"caster","guard","medic"})
                Play(new CombatEvent{from="a",type="amiya1512",form=form,action="cast",audioSlot=1},1,table.amiya,form+"_e");
            Play(new CombatEvent{from="a",type="amiya1512",form="guard",action="shiftBegin"},1,table.amiya,"guard_shift");
            var shade=new CombatEvent{from="t",type="theresisQ",phase="hit",owner="t",castId="q1",clone=true};
            Play(shade,1,table.theresis,"shadeHit");
            Play(shade,0);
            shade.clone=false;
            Play(shade,1,table.theresis,"qHit");
            Play(new CombatEvent{from="t",type="theresisE",phase="orbEnd",reason="range",orbId="orb1"},1,table.theresis,"orbReach");
            var twin=new CombatEvent{from="v",type="viviana196",phase="eAttack",castId="e1",hitTargets=new[]{"hidden"}};
            Play(twin,1,table.viviana,"p_atk_dblswrd_h");
            twin.hitTargets=new[]{"a"};
            Play(twin,1,table.viviana,"p_imp_dblswrd_h");
            Play(twin,0);
            frame.units=new[]{a};
            Play(new CombatEvent{from="v",hero="viviana",type="viviana196",phase="qCast"},0);
            Debug.Log("SKILL_SOUND_PASS 47 phase cues, form variants, paired strikes, hidden actor and repeated snapshots");
        }

        static void Check(bool condition,string test)
        {
            if(!condition)throw new InvalidOperationException("Battle audio verification failed: "+test);
        }
    }
}
#endif
