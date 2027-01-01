using System;
using AshLan;

public static class OperatorMotionSmoke
{
    public static void Verify()
    {
        foreach(string id in new[]{"chongyue","crownslayer"})
        {
            var fourth=new OperatorMotion();
            var caster=new Unit{id="four",hero=id,alive=true,anim="idle"};
            float[] timing={1,1,1,1,1,1,1,1};
            fourth.Sample(caster,null,1,timing,.4f);
            var special=new CombatEvent{id=1,time=1.1f,from="four",type="skill",slot=3};
            Check(fourth.Sample(caster,new[]{special},1.35f,timing,.4f),7,.25f,id+" fourth skill");
        }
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
        VerifySpriteSampling();
    }

    // Verify the visible sprite as well as the logical pose row.
    static void VerifySpriteSampling()
    {
        foreach(var id in new[]{"chen","qiubai","hellagur","crownslayer","chongyue","talulah","kaltsit","lee","ray","magallan","skadi"})
            VerifySpriteSampling(id);
    }

    static void VerifySpriteSampling(string id)
    {
        var rig=UnityEngine.Object.Instantiate(UnityEngine.Resources.Load<OperatorArt>("Operators/"+id));
        try
        {
            var renderer=rig.GetComponent<UnityEngine.SpriteRenderer>();
            var idle=renderer.sprite;
            var move=rig.motions[1];
            move.SampleAnimation(rig.gameObject,move.length*.2f);
            var first=renderer.sprite;
            move.SampleAnimation(rig.gameObject,move.length*.67f);
            if(first==null || first==idle || renderer.sprite==null || renderer.sprite==first)
                throw new InvalidOperationException(id+" movement clip did not advance the operator sprite");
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
