using System;
using System.Reflection;
using AshLan;
using UnityEngine;

public static class MotionCadenceSmoke
{
    const float Frame=1f/60;
    const float Tick=.05f;

    // The Editor assembly exercises the actual runtime sampler without exposing a game API.
    sealed class Track
    {
        static readonly Type Type=typeof(Battlefield).Assembly.GetType("AshLan.ConfirmedMotion",true);
        static readonly MethodInfo Begin=Type.GetMethod("Begin"),Sample=Type.GetMethod("Sample");
        readonly object track=Activator.CreateInstance(Type);
        public Vector3 displayed;
        public void Accept(Vector3 target,bool player=true) => Begin.Invoke(track,new object[]{displayed,target,Tick,Frame,player});
        public void Advance(float time) => displayed=(Vector3)Sample.Invoke(track,new object[]{time});
    }

    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}

    public static void VerifyCadence()
    {
        var sampler=typeof(Battlefield).Assembly.GetType("AshLan.ConfirmedMotion",true);
        var canBlend=(Func<float,float,bool>)Delegate.CreateDelegate(typeof(Func<float,float,bool>),sampler.GetMethod("HasIntermediateFrame"));
        Check(!canBlend(.055f,.05f) && !canBlend(.105f,.1f) && !canBlend(.16f,.15f),"Low frame rate delayed the latest authority");
        Check(canBlend(Frame,.05f) && canBlend(.05f,.1f),"A usable intermediate frame was skipped");
        var track=new Track();
        int next=1,received=0;
        float endpoint=0,last=0;
        for(int frame=0;frame<=93;frame++)
        {
            // Occasionally deliver a rule result one render late, then restore cadence.
            if(frame==next*3+(next%7==0?1:0))
            {
                received=frame;endpoint=next++*.5f;
                track.Accept(Vector3.right*endpoint);
            }
            if(next==1)continue;
            track.Advance((frame-received+1)*Frame);
            float x=track.displayed.x;
            Check(x<=endpoint+.00001f && x>=last-.00001f,"Passed the last confirmed position or moved backwards");
            if(frame==3)Check(Mathf.Abs(x-10*Frame)<.0001f,"First movement was delayed");
            if(frame>=18)Check(Mathf.Abs(x-last-10*Frame)<.0001f,"Uneven steady movement at frame "+frame);
            last=x;
        }
        track.Accept(new Vector3(endpoint,0,.5f));
        track.Advance(Frame);
        Check(Mathf.Abs(track.displayed.x-endpoint)<.0001f && track.displayed.z>0,"Turn cut across its corner");
        track.Advance(1);
        Check(Mathf.Abs(track.displayed.z-.5f)<.0001f,"Stale feed exceeded its last waypoint");
        foreach(var player in new[]{true,false})
        {
            var reversal=new Track();
            reversal.Accept(Vector3.right*.5f,player);
            reversal.Advance(.03f);
            float pivot=reversal.displayed.x;
            reversal.Accept(Vector3.zero,player);
            reversal.Advance(1f/120);
            Check(player ? reversal.displayed.x<pivot : reversal.displayed.x>pivot,
                "The player must reverse immediately without altering other actors");
            if(player)
            {
                for(int frame=2;frame<=6;frame++)
                {
                    float before=reversal.displayed.x;
                    reversal.Advance(frame/120f);
                    Check(reversal.displayed.x<before,"Reversal paused before the next tick at frame "+frame);
                }
            }
            reversal.Advance(.05f);
            Check(reversal.displayed==Vector3.zero,"Reversal missed the confirmed endpoint");
        }
        var corner=new Track();
        corner.Accept(Vector3.right*.5f);
        corner.Advance(.03f);
        corner.Accept(new Vector3(.2f,0,.4f));
        corner.Advance(.01f);
        Check(Mathf.Abs(corner.displayed.x-.44f)<.0001f && Mathf.Abs(corner.displayed.z-.08f)<.0001f,
            "A diagonal turn skipped the confirmed corner");
        var shorter=new Track();
        shorter.Accept(Vector3.right*.5f);
        shorter.Advance(.03f);
        shorter.Accept(Vector3.right*.4f);
        shorter.Advance(.01f);
        Check(Mathf.Abs(shorter.displayed.x-.4f)<.0001f,"Short return replayed a completed segment");
    }

    static void VerifyStride(Battlefield field)
    {
        const string id="stride-hero";
        float t=60;
        string art="chen";
        SpriteRenderer Step(float x,float z,string anim="move",float face=1,AttackMotion188 attack=null,
            float stun=0,CombatEvent[] events=null)
        {
            t+=Tick;
            var unit=new Unit{id=id,kind="hero",hero=art,team="A",alive=true,speed=12,hp=100,maxHp=100,
                anim=anim,face=face,x=x,z=z,attack188=attack,stun=stun};
            field.Sync(new Snapshot{time=t,units=new[]{unit},events=events},"A",id);
            field.AnimateOperators(t+.1f);
            return GameObject.Find(id).GetComponent<SpriteRenderer>();
        }

        Step(0,0,"idle");
        var renderer=Step(-.5f,0);
        Check(renderer.flipX,"Horizontal move followed the old Z facing");
        var first=renderer.sprite;
        Check(first.name.StartsWith("Move"),"Missing walk sprite");
        field.AnimateOperators(t+.14f);
        Check(renderer.sprite==first,"Feet stepped with no visible displacement");
        var second=Step(-1,0).sprite;
        Check(second!=first,"Walk did not advance with distance");
        Step(-1,.5f);
        Check(renderer.flipX,"Vertical move reversed the previous heading");
        Step(-1,.5f,"idle");
        Check(renderer.flipX && renderer.sprite.name.StartsWith("Idle"),"Stop lost heading or kept walking");
        Step(-.6f,.1f,"move",-1);
        Check(!renderer.flipX,"Down-right movement faced left");
        Step(-1,.5f,"move",1);
        Check(renderer.flipX,"Up-left movement faced right");

        // The attack order may chase during the previous recovery with anim=idle.
        var recovery=new AttackMotion188{id=11,phase="recovery",startedAt=t-.5f,launchAt=t-.2f,endAt=t+1};
        Step(-.5f,.5f,"idle",-1,recovery);
        Check(!renderer.flipX && renderer.sprite.name.StartsWith("Move"),"Chase slid in recovery");
        Step(0,.5f,"idle",-1,recovery);
        Check(renderer.sprite.name.StartsWith("Move"),"Chase lost the walk cycle");
        var next=new AttackMotion188{id=12,phase="windup",startedAt=t,launchAt=t+.25f,endAt=t+1};
        Step(.5f,.5f,"idle",1,next,events:new[]{new CombatEvent{id=1,time=t,from=id,to="enemy",
            type="attackWindup188",attack188Id=12,x=-3}});
        Check(renderer.flipX && renderer.sprite.name.StartsWith("Attack"),"New attack overridden by pursuit");
        Step(1,.5f,"idle",1,next,.3f);
        Check(!renderer.sprite.name.StartsWith("Move"),"Control displacement became a chase");
        Step(20,0,"idle");
        Check(!renderer.flipX && renderer.sprite.name.StartsWith("Idle"),"Teleport became a stride");

        field.ResetPresentation();
        Step(0,0,"idle");
        for(int i=1;i<=4;i++)Step(.25f*i,0);
        Check(renderer.sprite==second,"Equal distances at different speeds produced different steps");
        field.ResetPresentation();
        Step(0,0,"idle");
        Step(-.005f,0,"idle");
        Check(!renderer.flipX && renderer.sprite.name.StartsWith("Idle"),"Small correction caused false pursuit");
        Step(-.5f,0,"idle",events:new[]{new CombatEvent{id=2,time=t,from=id,type="skill",slot=0}});
        Check(renderer.sprite.name.StartsWith("Q"),"Inferred movement replaced a skill");

        // The long source loops are sampled into two cycles per 24-frame row.
        // A one-unit move should reach the third frame on each of these rigs.
        foreach(var key in new[]{"dusk","wisdel","haruka"})
        {
            art=key;
            field.ResetPresentation();
            Step(0,0,"idle");
            Step(.5f,0);
            Check(Step(1,0).sprite.name=="Move_2","Unexpected gait phase for "+key);
        }
    }

    public static void Run()
    {
        VerifyCadence();
        var camera=new GameObject("Motion test camera").AddComponent<Camera>();
        try
        {
            using var field=new Battlefield(camera,new MapData{half=60},Texture2D.whiteTexture){SmoothMovement=true};
            Snapshot SnapshotAt(float time,float x,bool alive=true)=>new Snapshot {time=time,units=new[]{
                new Unit{id="cadence-hero",team="A",kind="hero",hero="chen",hp=100,maxHp=100,speed=10,
                    x=x,alive=alive,anim="move"},new Unit{id="cadence-minion",team="A",kind="minion",role="melee",
                    hp=100,maxHp=100,speed=10,x=x,z=3,alive=true,anim="move"}}};
            void Accept(float t,float x,bool alive=true)=>field.Sync(SnapshotAt(t,x,alive),"A","cadence-hero");
            Accept(1,0);
            var hero=GameObject.Find("cadence-hero").transform;
            var minion=GameObject.Find("cadence-minion").transform;
            float cameraOrigin=camera.transform.position.x;
            Accept(1.05f,.5f);
            field.AnimateOperators(1.05f+Frame);
            if(Time.unscaledDeltaTime<.04f)
                Check(hero.position.x>0 && hero.position.x<.5f,"Missing live intermediate frame");
            else Check(hero.position.x>0 && hero.position.x<=.5f,"Slow render did not advance");
            Check(Mathf.Abs(hero.position.x-minion.position.x)<.0001f,"Minion and hero cadence differ");
            Check(Mathf.Abs(camera.transform.position.x-cameraOrigin-hero.position.x)<.001f,"Camera separated from hero");
            Accept(1.10f,.5f);
            field.AnimateOperators(1.14f);
            Check(hero.position.x==.5f && minion.position.x==.5f,"Drift after authoritative stop");
            Accept(1.15f,24);
            Check(hero.position.x==24 && minion.position.x==24,"Teleport blended");
            Accept(1.2f,24,false);Accept(1.25f,18);
            Check(hero.position.x==18,"Respawn blended");
            field.ResetPresentation();Accept(.5f,17);
            Check(hero.position.x==17 && minion.position.x==17,"Seek reused a path");
            field.Sync(new Snapshot{time=.55f,units=Array.Empty<Unit>()},"A","cadence-hero");
            Check(GameObject.Find("cadence-minion")==null,"Disappeared unit retained a visible path");
            Accept(.6f,16);Check(GameObject.Find("cadence-minion").transform.position.x==16,"Reveal blended");
            if(Time.unscaledDeltaTime<.04f)
            {
                var active=GameObject.Find("cadence-hero").transform;
                Accept(.65f,16.5f);field.AnimateOperators(.68f);
                float before=active.position.x,camX=camera.transform.position.x;
                Accept(.70f,16);field.AnimateOperators(.70f+1f/120);
                Check(active.position.x<before && camera.transform.position.x<camX,
                    "Player or camera continued forward on a reversal");
            }
            VerifyStride(field);
        }
        finally{UnityEngine.Object.DestroyImmediate(camera.gameObject);}
        Debug.Log("MOTION_CADENCE_PASS straight late stop turn snap camera reveal rewind stride pursuit facing");
    }
}
