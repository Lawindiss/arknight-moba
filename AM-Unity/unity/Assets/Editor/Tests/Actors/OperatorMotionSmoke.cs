using System;
using AshLan;

public static class OperatorMotionSmoke
{
    public static void Verify()
    {
        var motion=new OperatorMotion();
        var actor=new Unit {id="actor",hero="chen",alive=true,anim="attack"};
        var clips=new[]{1f,1f,1.8f,1f,1f,1f,.8f,1f};
        var attack=new AttackMotion188 {id=7,phase="windup",startedAt=5,launchAt=5.3f,endAt=6.2f};
        actor.attack188=attack;
        Check(motion.Sample(actor,null,5.15f,clips,.42f),2,.21f,"late windup");
        attack.phase="recovery";
        var launch=new CombatEvent {id=3,type="attack",from=actor.id,time=5.3f,attack188Id=7};
        Check(motion.Sample(actor,new[]{launch},5.3f,clips,.42f),2,.42f,"launch marker");
        Check(motion.Sample(actor,new[]{launch},5.75f,clips,.42f),2,.71f,"duplicate launch");
        actor.anim="move";
        Check(motion.Sample(actor,null,5.8f,clips,.42f),1,0,"movement cancellation");
        actor.anim="idle";
        Check(motion.Sample(actor,null,5.81f,clips,.42f),0,0,"recovery stays cancelled");
        attack.phase="cancelled";
        actor.stun=1;
        Check(motion.Sample(actor,null,5.85f,clips,.42f),0,0,"stun");
        actor.stun=0;
        actor.anim="skill";
        var cast=new CombatEvent {id=6,type="skill",from=actor.id,slot=1,time=6};
        Check(motion.Sample(actor,new[]{cast},6.25f,clips,.42f),4,.25f,"late skill");
        Check(motion.Sample(actor,new[]{cast},6.25f,clips,.42f),4,.25f,"paused skill");
        actor.chen152=new SkillMotionState {cast=new SkillMotionCast {slot=2,duration=2,remaining=.5f}};
        motion.Reset();
        Check(motion.Sample(actor,null,13,clips,.42f),5,.75f,"seek into Chen cast");
        actor.kind="hero";actor.stun=1;
        Check(motion.Sample(actor,null,13.1f,clips,.42f),0,0,"stun takes priority over cast");
        actor.stun=2;
        Check(motion.Sample(actor,null,13.6f,clips,.42f),0,.24f,"extend without restarting");
        Check(motion.Sample(actor,null,13.6f,clips,.42f),0,.24f,"pause during stun");
        actor.equipment160=new ShieldEquipment{stasis=1};
        Check(motion.Sample(actor,null,13.7f,clips,.42f,false,true),5,.75f,"no stun during stasis");
        actor.equipment160=null;actor.stun=0;
        actor.chen152=null;
        actor.hero="texas2";
        actor.texas193=new TexasMotion {animation=new TexasPose {slot=0,startedAt=14,until=16}};
        Check(motion.Sample(actor,null,15,clips,.42f),3,.5f,"seek into Texas cast");
        actor.alive=false;
        var kill=new CombatEvent {id=9,type="heroKill36",to=actor.id,time=16};
        Check(motion.Sample(actor,new[]{kill},16.2f,clips,.42f),6,.25f,"late death");
        Check(motion.Sample(actor,new[]{kill},20,clips,.42f),6,1,"defeat last frame");
        actor.alive=true;
        actor.anim="idle";
        Check(motion.Sample(actor,new[]{kill},21,clips,.42f),0,0,"revive");
        Check(motion.Sample(actor,new[]{cast},6.4f,clips,.42f),4,.4f,"backward seek");

        var motion2=new OperatorMotion();
        var target=new Unit {id="target",hero="texas2",alive=true,anim="idle"};
        var hit=new CombatEvent {id=10,type="hit",to="target",n=42,time=1};
        var struck=motion2.Sample(target,new[]{hit},1.04f,clips,.42f,true);
        Check(struck,7,.25f,"authored hurt pose");
        Close(struck.At(.04f),.5f,"interpolated hurt pose");
        Close(motion2.HitIntensity(1.04f),.75f,"hit colour");
        Check(motion2.Sample(target,new[]{hit},1.2f,clips,.42f,true),0,0,"repeated hit does not restart");
        Close(motion2.HitIntensity(1.2f),0,"hit clears");
        target.attack188=new AttackMotion188 {id=31,phase="windup",startedAt=2,launchAt=2.3f,endAt=3.2f};
        var winding=motion2.Sample(target,null,2.28f,clips,.42f);
        Close(winding.At(.12f),.42f,"display holds at launch marker before confirmation");
        target.attack188=null;
        var start=new CombatEvent {id=11,type="attackWindup188",from=target.id,time=3.3f};
        Check(motion2.Sample(target,new[]{start},3.3f,clips,.42f),2,0,"event-only windup");
        var finish=new CombatEvent {id=12,type="attack",from=target.id,time=3.6f};
        Check(motion2.Sample(target,new[]{finish},3.6f,clips,.42f),2,.42f,"event-only launch");
        var newer=new CombatEvent {id=13,type="attackWindup188",from=target.id,time=5.1f};
        var stop=new CombatEvent {id=14,type="attackCancel188",from=target.id,time=5.12f};
        Check(motion2.Sample(target,new[]{newer,stop},5.15f,clips,.42f),0,0,"event-only attack cancelled");
        target.stun=.7f;
        Check(motion2.Sample(target,null,6,clips,.42f,false,true),7,0,"authored stun begins");
        Check(motion2.Sample(target,null,6.35f,clips,.42f,false,true),7,.35f,"stun advances while controlled");
        target.stun=1.1f;
        Check(motion2.Sample(target,null,6.45f,clips,.42f,false,true),7,.45f,"refresh holds authored timeline");
        target.stun=0;
        Check(motion2.Sample(target,null,6.7f,clips,.42f,false,true),0,0,"control ends");
        target.anim="die";target.stun=4;
        Check(motion2.Sample(target,null,7,clips,.42f,false,true),0,.3f,"revival timer is not a stun");
        VerifyAttackRelease(clips);
        VerifyRifleRecoil(clips);
        VerifyMovingAttacks(clips);
        VerifyHealingAttack(clips);
        VerifySpriteSampling();
    }

    static void VerifyAttackRelease(float[] clips)
    {
        var motion=new OperatorMotion();
        var swing=new AttackMotion188{id=8,phase="windup",startedAt=1,launchAt=1.2f,endAt=2.4f};
        var me=new Unit{id="me",hero="chen",alive=true,anim="attack",attack188=swing,attackDuration153=1};
        Check(motion.Sample(me,null,1.24f,clips,.4f),2,.4f,"late windup awaits release");
        swing.phase="recovery";swing.launchAt=1.25f;
        var hit=new CombatEvent{id=1,type="hit",time=1.25f,from=me.id,to="foe",n=20,
            attackLaunched188=true,attack188Id=swing.id};
        var contact=motion.Sample(me,new[]{hit},1.25f,clips,.4f);
        Close(contact.At(.025f),.4f,"brief confirmed contact");
        var next=motion.Sample(me,null,1.35f,clips,.4f);
        Close(next.normalized,contact.At(.1f),"follow-through across snapshots");
        if(next.normalized<=.5f)throw new InvalidOperationException("Follow-through stalled");
        Check(motion.Sample(me,null,1.85f,clips,.4f),0,0,"long cooldown did not pin the attack sprite");
        motion.Reset();
        var release=motion.Sample(me,null,1.25f,clips,.4f);
        if(release.At(.025f)<=.4f)throw new InvalidOperationException("A launch without contact paused");
        me.anim="move";
        Check(motion.Sample(me,null,1.275f,clips,.4f),1,0,"long custom windup keeps immediate walk");
    }

    static void VerifyMovingAttacks(float[] clips)
    {
        foreach(var hero in new[]{"typhon","schwarz"})
        {
            var motion=new OperatorMotion();
            var swing=new AttackMotion188{id=1,phase="windup",startedAt=1,launchAt=1.1f,endAt=2};
            var me=new Unit{id="me",kind="hero",hero=hero,alive=true,anim="attack",attack188=swing,attackDuration153=.81f};
            var draw=motion.Sample(me,null,1,clips,.02f);
            if(draw.row!=2 || draw.normalized<.5f || draw.At(.05f)<=draw.normalized)
                throw new InvalidOperationException(hero+" skipped the draw");
            Close(draw.At(.15f),1,hero+" holds the last key before release");
            swing.phase="recovery";me.anim="move";
            var shot=motion.Sample(me,null,1.1f,clips,.02f);
            Check(shot,2,.02f,hero+" wraps to release key");
            if(shot.At(.02f)<.10f)throw new InvalidOperationException(hero+" missed the release before the first step");
            Check(motion.Sample(me,null,1.125f,clips,.02f),1,0,hero+" first moving step");
            var hit=new CombatEvent{id=5,type="hit",attackLaunched188=true,attack188Id=1,time=1.175f,from=me.id,n=9};
            Check(motion.Sample(me,new[]{hit},1.175f,clips,.02f),1,.05f,hero+" delayed hit cannot interrupt stride");
            me.anim="idle";
            Check(motion.Sample(me,null,1.25f,clips,.02f),0,0,hero+" stop does not replay shot");
        }

        var slash=new OperatorMotion();
        var chen=new Unit{id="c",kind="hero",hero="chen",alive=true,anim="move",attackDuration153=.8f,
            attack188=new AttackMotion188{id=2,phase="recovery",startedAt=2,launchAt=2.1f,endAt=3}};
        var contact=new CombatEvent{id=7,type="hit",from=chen.id,n=10,time=2.1f,attackLaunched188=true,attack188Id=2};
        var cut=slash.Sample(chen,new[]{contact},2.1f,clips,.29f);
        Close(cut.At(.008f),.29f,"melee contact still holds");
        if(cut.At(.045f)<.36f)throw new InvalidOperationException("Blade did not advance before the first step");
        Check(slash.Sample(chen,null,2.15f,clips,.29f),1,0,"walk interrupts cut");
        chen.anim="idle";
        Check(slash.Sample(chen,null,2.155f,clips,.29f),0,0,"cut stays interrupted on stop");
        slash.Reset();
        slash.Sample(chen,new[]{contact},2.1f,clips,.29f);
        chen.chen152=new SkillMotionState{cast=new SkillMotionCast{slot=1,duration=.5f,remaining=.25f}};
        Check(slash.Sample(chen,null,2.16f,clips,.29f),4,.5f,"cast interrupts cut");
        chen.chen152=null;
        Check(slash.Sample(chen,null,2.18f,clips,.29f),0,0,"cut stays interrupted");
        chen.anim="move";chen.kind="summon";
        // On the first observation (or after a seek), stride phase follows match time.
        Check(new OperatorMotion().Sample(chen,null,2.15f,clips,.29f),1,.15f,"summon keeps its own stride");

        // Reach the follow-through before switching to the first walking key.
        var heavy=new OperatorMotion();
        var theresis=new Unit{id="t",kind="hero",hero="theresis",alive=true,anim="attack",attackDuration153=.94f,
            attack188=new AttackMotion188{id=3,phase="recovery",startedAt=3,launchAt=3.15f,endAt=4}};
        var hitSword=new CombatEvent{id=8,type="hit",from=theresis.id,n=10,time=3.15f,attackLaunched188=true,attack188Id=3};
        var impact=heavy.Sample(theresis,new[]{hitSword},3.15f,clips,.588f);
        if(impact.row!=2 || (int)(impact.At(.033f)*24)<=(int)(impact.normalized*24))
            throw new InvalidOperationException("Theresis lost the slash before moving");
        Check(heavy.Sample(theresis,null,3.175f,clips,.588f),2,impact.At(.025f),"stationary follow-through");
        Check(heavy.Sample(theresis,null,3.2f,clips,.588f,travelling:true),1,0,"chase with stale attack flag");
    }

    static void VerifyHealingAttack(float[] clips)
    {
        var motion=new OperatorMotion();
        var unit=new Unit{id="doctor",hero="kaltsit",kind="hero",alive=true,anim="attack"};
        var begin=new CombatEvent{id=1,type="kaltsit201",action="healStart",time=1,from=unit.id,windup=.24f};
        var heal=new CombatEvent{id=2,type="kaltsit201",action="healHit",time=1.25f,from=unit.id,n=9};
        var aim=motion.Sample(unit,new[]{begin},1.12f,clips,.44f);
        Check(aim,2,.22f,"healing gesture");
        Close(aim.At(.15f),.44f,"heal awaits confirmation");
        var release=motion.Sample(unit,new[]{heal},1.25f,clips,.44f);
        Check(release,2,.44f,"heal marker");
        unit.anim="move";
        Check(motion.Sample(unit,new[]{heal},1.3f,clips,.44f),1,0,"step after heal");
        Check(motion.Sample(unit,null,1.35f,clips,.44f),1,.05f,"keep stride after heal");
        Check(motion.Sample(unit,new[]{begin},1.1f,clips,.44f),1,.1f,"moving before heal cancels gesture");
    }

    static void VerifyRifleRecoil(float[] clips)
    {
        // A base-speed rifle should reach the first recoil keys in order,
        // with time left for the barrel to settle before a buffered walk.
        var rifle=new OperatorMotion();
        var fire=new AttackMotion188{id=1,phase="recovery",startedAt=1,launchAt=1.1f,endAt=2.16f};
        var shooter=new Unit{id="e",hero="exusiai",alive=true,anim="attack",attack188=fire,attackDuration153=.85f};
        var recoil=rifle.Sample(shooter,null,1.1f,clips,.2f);
        float previous=.2f;
        for(int i=1;i<=8;i++)
        {
            float phase=recoil.At(i/60f);
            if(phase<=previous || phase-previous>2.01f/24)
                throw new InvalidOperationException("Rifle skipped recoil frames at "+i);
            previous=phase;
        }
        Check(rifle.Sample(shooter,null,1.2f,clips,.2f),2,recoil.At(.1f),"continuous recoil between ticks");
        shooter.anim="move";
        Check(rifle.Sample(shooter,null,1.25f,clips,.2f,travelling:true),1,0,"first free rifle step");

        var motion=new OperatorMotion();
        var swing=new AttackMotion188{id=9,phase="windup",startedAt=2,launchAt=2.05f,endAt=3};
        var me=new Unit{id="me",hero="exusiai",alive=true,anim="attack",attack188=swing,attackDuration153=.85f};
        Check(motion.Sample(me,null,2.025f,clips,.2f),2,.1f,"rifle windup");
        swing.phase="recovery";me.anim="move";
        var shot=motion.Sample(me,null,2.05f,clips,.2f);
        Check(shot,2,.2f,"rifle launch during retreat");
        Close(shot.At(.004f),.2f,"visible rifle firing key");
        if(shot.At(1f/60)<=.2f || shot.At(1f/60)>=.27f || shot.At(.045f)<.30f)
            throw new InvalidOperationException("Rifle skipped or lost the first recoil keys");
        Check(motion.Sample(me,null,2.1f,clips,.2f),1,0,"rifle first moving step");
        me.anim="idle";
        var impact=new CombatEvent{id=10,type="hit",from=me.id,n=10,time=2.15f,
            attack188Id=swing.id,attackLaunched188=true};
        Check(motion.Sample(me,new[]{impact},2.15f,clips,.2f,travelling:true),
            1,.05f,"delayed hit does not replace walk");
        Check(motion.Sample(me,null,2.2f,clips,.2f,travelling:true),1,.1f,"continue stride");
        Check(motion.Sample(me,null,2.25f,clips,.2f),0,0,"stopping does not restart recoil");

        // Seek into a shot, then interrupt it before the barrel settles.
        Check(motion.Sample(me,null,2.1f,clips,.2f),2,shot.At(.05f),"seek into stationary shot");
        var skill=new CombatEvent{id=11,type="skill",from=me.id,slot=0,time=2.12f};
        Check(motion.Sample(me,new[]{skill},2.12f,clips,.2f),3,0,"skill replaces recoil");
        swing.id++;swing.startedAt=2.13f;swing.launchAt=2.18f;swing.phase="windup";
        var next=new CombatEvent{id=12,type="attackWindup188",from=me.id,time=2.13f,attack188Id=swing.id};
        Check(motion.Sample(me,new[]{next},2.13f,clips,.2f),2,0,"new shot takes priority");
        swing.phase="cancelled";
        Check(motion.Sample(me,null,2.14f,clips,.2f),0,0,"cancelled rifle windup");
        swing.id++;swing.phase="recovery";swing.startedAt=2.15f;swing.launchAt=2.2f;swing.endAt=2.32f;
        me.attackDuration153=.12f;me.anim="idle";
        if(motion.Sample(me,null,2.3f,clips,.2f).row!=2)
            throw new InvalidOperationException("Fast rifle shot lost its recoil");
        swing.id++;swing.startedAt=2.32f;swing.launchAt=2.37f;swing.endAt=2.5f;swing.phase="windup";
        Check(motion.Sample(me,null,2.32f,clips,.2f),2,0,"next windup replaces recoil");
        swing.phase="recovery";me.stun=.02f;me.anim="idle";
        Check(motion.Sample(me,null,2.38f,clips,.2f,false,true),7,0,"stun interrupts rifle");
        me.stun=0;
        Check(motion.Sample(me,null,2.4f,clips,.2f),0,0,"stun does not replay rifle");
    }

    // Verify the visible sprite as well as the logical pose row.
    static void VerifySpriteSampling()
    {
        var rig=UnityEngine.Object.Instantiate(UnityEngine.Resources.Load<OperatorArt>("Operators/chen"));
        try
        {
            var renderer=rig.GetComponent<UnityEngine.SpriteRenderer>();
            var idle=renderer.sprite;
            var move=rig.motions[1];
            move.SampleAnimation(rig.gameObject,move.length*.2f);
            var first=renderer.sprite;
            move.SampleAnimation(rig.gameObject,move.length*.67f);
            if(first==null || first==idle || renderer.sprite==null || renderer.sprite==first)
                throw new InvalidOperationException("Movement clip did not advance the operator sprite");
        }
        finally{UnityEngine.Object.DestroyImmediate(rig.gameObject);}
    }

    static void Close(float actual,float expected,string label)
    {
        if(Math.Abs(actual-expected)>.001f)throw new InvalidOperationException($"{label}: {actual} vs {expected}");
    }

    static void Check(OperatorMotion.Pose pose,int row,float phase,string label)
    {
        if(pose.row!=row || Math.Abs(pose.normalized-phase)>.001f)
            throw new InvalidOperationException($"{label}: got row {pose.row} at {pose.normalized}, expected {row} at {phase}");
    }
}
