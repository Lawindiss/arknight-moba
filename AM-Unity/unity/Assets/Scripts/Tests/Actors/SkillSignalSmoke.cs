#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshLan
{
    // Exercise stateful rendering without an operator prefab or a live server.
    // Also run on graphics-enabled workers to validate actual shader pixels.
    public static class SkillSignalSmoke
    {
        static void Check(bool valid,string why)
        {
            if(!valid)throw new InvalidOperationException("Skill signal "+why);
        }

        public static void Run()
        {
            var shader=Resources.Load<Shader>("SkillFX/OperatorTrace");
            Check(shader && shader.isSupported && !UnityEditor.ShaderUtil.ShaderHasError(shader),"shader import");
            var root=new GameObject("Skill signal test");
            var camera=root.AddComponent<Camera>();
            camera.enabled=false;
            camera.orthographic=true;
            camera.aspect=1;
            camera.orthographicSize=32;
            camera.transform.SetPositionAndRotation(new Vector3(0,60,0),Quaternion.Euler(90,0,0));
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=Color.black;
            var parent=new GameObject("Signal targets").transform;
            var block=new MaterialPropertyBlock();
            int[] bins=new int[15];
            int count=0,lit=0;
            try
            {
                using var fx=new SkillPresentation(parent,camera,(x,z)=>0);
                MeshRenderer[] Read(int only=-1)
                {
                    count=0;
                    Array.Clear(bins,0,bins.Length);
                    return Array.FindAll(parent.GetComponentsInChildren<MeshRenderer>(),r=>{
                        if(!r.enabled || r.name!="Operator trace")return false;
                        Check(r.sharedMaterial.shader==shader,"shared shader");
                        r.GetPropertyBlock(block);
                        int kind=(int)block.GetVector("_Shape").x;
                        bins[kind]++;count++;
                        return only<0 || kind==only;
                    });
                }
                fx.PrepareRenderer(Vector3.zero);
                Read();
                Check(count==0,"prewarm");
                Unit Hero(string id,string name,string team="A",float x=0,float z=0)=>
                    new Unit{id=id,hero=name,kind="hero",alive=true,team=team,x=x,z=z};
                void Sync(float time,Unit[] units,CombatEvent[] events=null,Unit[] pets=null)=>
                    fx.Sync(new Snapshot{time=time,units=units,events=events,trioSummons209=pets},"A","me");
                var fire=new FireFront{origin=new Point{x=-16},dir=new Point{x=1},start=0,end=5,
                    width=44,length=48,columns=7,columnSlots=13,impactRadius=2.05f,speed=38};
                var hero=Hero("me","talulah");
                var units=new[]{hero};
                var state=hero.talulah202=new TalulahState{channel=fire,channelRemaining=1};
                Sync(4,units);Read();
                Check(count==2 && bins[0]==1 && bins[1]==1,"channel");
                state.channelRemaining=0;state.channel=null;
                Sync(4.2f,units);Read();
                Check(count==0,"interrupt");
                state.rain=fire;state.rainActive=true;
                fire.active=new[]{new FireWave{born=5,distance=19}};
                Sync(5.5f,units);
                fx.ReduceFlashes=true;
                fx.Animate(0);
                Check(Read(2).Length==7,"reduced FX preserves wavefront");
                fx.ReduceFlashes=false;
                fx.Animate(0);
                var heads=Read(2);
                Check(heads.Length==7 && count==7,"wave count");
                for(int i=0;i<heads.Length;i++)
                {
                    var pos=heads[i].transform.position;
                    Check(Mathf.Abs(pos.x-(3-i*2%3*.35f))<.001f &&
                        Mathf.Abs(pos.z-(i-3)*88f/13)<.001f,"column "+i);
                }
                if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
                {
                    var previous=RenderTexture.active;
                    var target=RenderTexture.GetTemporary(256,256,16,RenderTextureFormat.ARGB32);
                    var pixels=new Texture2D(256,256,TextureFormat.RGB24,false);
                    try
                    {
                        camera.targetTexture=target;
                        camera.Render();RenderTexture.active=target;
                        pixels.ReadPixels(new Rect(0,0,256,256),0,0);pixels.Apply();
                        foreach(var c in pixels.GetPixels32())
                            if(c.r>100 && c.r>c.b+30)lit++;
                        Check(lit>100 && lit<9000,"wave pixels "+lit);
                    }
                    finally
                    {
                        camera.targetTexture=null;RenderTexture.active=previous;
                        RenderTexture.ReleaseTemporary(target);
                        UnityEngine.Object.DestroyImmediate(pixels);
                    }
                }
                fx.Animate(.025f);
                Check(Mathf.Abs(Read(2)[0].transform.position.x-3.95f)<.001f,"wave time");
                Sync(6.42f,units);Read();
                Check(count==0,"expired wave");
                Sync(5.5f,units);Read();
                Check(count==7,"rewind");
                hero.alive=false;
                Sync(5.55f,units);Read();Check(count==0,"dead caster");

                var drone=new Unit{id="d",kind="drone",mode="laser",team="A",owner="me",x=3,z=4};
                hero=Hero("me","magallan");
                hero.trio209=new CompanionState{mode="laser"};
                units=new[]{hero};
                var laser=new[]{new CombatEvent{id=10,time=7,from="me",type="trio209",hero="magallan",
                    action="magLaser",actor="d",x=3,z=4,tx=19,tz=4}};
                Sync(7,units,laser,new[]{drone});
                Sync(7,units,laser,new[]{drone});
                var beams=Read(3);
                Check(beams.Length==1 && Mathf.Abs(beams[0].transform.position.x-11)<.01f,"drone origin/dedup");
                Sync(7.1f,units,laser);Read();
                Check(count==0,"drone hidden");
                Sync(7.2f,units,laser,new[]{drone});Read();
                Check(bins[3]==0,"drone duplicate on reveal");

                hero=Hero("me","ray");
                var foe=Hero("foe","chen","E",7,4);
                var ray=hero.trio209=new CompanionState{aiming=true,aimRemaining=.8f,targetId=foe.id};
                Sync(8,new[]{hero,foe});Read();
                Check(bins[6]==1 && bins[3]==1,"visible reticle");
                Sync(8.1f,new[]{hero});Read();
                Check(count==0,"reticle in fog");
                var giant=Hero("me","surtr");
                var molten=giant.skillStock=new SkillStock{eWindow=2,
                    marks=new[]{new TargetMark{id="foe",n=2,remaining=29}}};
                Sync(8.3f,new[]{giant,foe});Read();
                Check(bins[11]==1,"two molten stacks");
                Sync(8.4f,new[]{giant});Read();Check(bins[11]==0,"molten marks in fog");
                molten.marks=null;
                Sync(8.5f,new[]{giant,foe});Read();Check(bins[11]==0,"consumed mark returned");
                var echo=Hero("me","dionysus","A",2);
                CombatEvent Pulse(int n)=>new CombatEvent{type="v23wave",id=10+n,hero="dionysus",slot=0,
                    from="me",time=8.5f+n*.2f,pulse1511=n,x=14};
                var pair=new[]{Pulse(1),Pulse(2)};
                Sync(8.72f,new[]{echo},pair);beams=Read(3);
                Check(beams.Length==1 && Mathf.Abs(beams[0].transform.position.x-7)<.01f,"first wave origin");
                echo.x=5;
                Sync(8.92f,new[]{echo},pair);beams=Read(3);
                Check(beams.Length==2 && Mathf.Abs(beams[1].transform.position.x-7)<.01f,"paired wave origin");
                Sync(8.95f,Array.Empty<Unit>());Read();Check(count==0,"hidden waves");
                var sword=Hero("me","chen");
                sword.chen152=new SkillMotionState{max=15,stacks=15};
                Sync(8.96f,new[]{sword});Read();Check(bins[0]==1,"sword ready");
                sword.chen152.stacks=0;
                Sync(8.97f,new[]{sword});Read();Check(bins[0]==0,"sword spent");
                hero.hero="lee";ray.aiming=false;
                ray.marks=new[]{new TargetMark{id="foe",n=3,remaining=.9f}};
                ray.shots=new[]{new SkillShot{dx=1,x=2},new SkillShot{dz=1,z=2},new SkillShot{dz=-1,z=-2}};
                Sync(9,new[]{hero,foe});Read();
                Check(bins[9]==3 && bins[10]==3 && bins[11]==1,"cards");
                ray.shots=Array.Empty<SkillShot>();
                Sync(9.1f,new[]{hero});Read();
                Check(count==0,"collided cards and hidden marks");

                var witness=Hero("me","chen");
                witness.smokeAreas250=new[]{new WorldEffect{x=6,z=-1,r=12}};
                Sync(10,new[]{witness});Read();
                Check(count==1 && bins[4]==1,"anonymous smoke");
                witness.smokeAreas250=null;
                Sync(10.1f,new[]{witness});Read();
                Check(count==0,"lost area vision");

                var doctor=Hero("me","kaltsit");
                doctor.kaltsit201=new KaltsitState{petId="pet"};
                var pet=new Unit{id="pet",role="kaltsit-mon3tr",kind="summon",owner="me",team="A",alive=true,x=3};
                var sweep=new[]{new CombatEvent{id=15,time=11,type="kaltsit201",action="eCast",hero="kaltsit",
                    from="pet",owner="me",mode="tap",x=3,dirX=1}};
                Sync(11,new[]{doctor,pet},sweep);
                Sync(11.1f,new[]{doctor,pet},sweep);Read();
                Check(bins[5]==1,"pet strike across frames");
                Sync(11.15f,new[]{doctor},sweep);Read();Check(count==0,"pet missing");
                var qiubai=Hero("me","qiubai");
                var close=new[]{new CombatEvent{id=18,time=12,type="op250",hero="qiubai",action="sheath",
                    from="me",slashes=new[]{new BladeTrace{ex=8},new BladeTrace{x=10,z=2,ex=8,ez=8}}}};
                Sync(12,new[]{qiubai},close);Read();
                Check(bins[3]==4,"sheath closing edges");
                var duke=Hero("me","duke234");
                duke.duke234=new DukeState();
                var blood=new[]{new CombatEvent{id=20,time=12.1f,from="me",action="r",type="duke234",tx=32,radius=1.2f}};
                Sync(12.2f,new[]{duke,foe},blood);Read();
                Check(bins[3]==1 && bins[0]==1 && bins[7]==0,"column telegraph");
                duke.hero="chen";
                Sync(12.5f,new[]{duke,foe},new[]{
                    new CombatEvent{id=21,time=12.45f,from="me",to="foe",type="duke234",action="rHit",tx=7,tz=4,radius=1.2f},
                    new CombatEvent{id=22,time=12.45f,from="me",to="foe",type="duke234",action="take",tx=7,tz=4}});
                beams=Read(3);
                Check(beams.Length==1 && Mathf.Abs(beams[0].transform.position.x-3.5f)<.01f && bins[7]==1 && bins[8]==1,
                    "confirmed column stops at target and survives possession");
                Sync(12.6f,new[]{duke});Read();Check(count==0,"column target hidden");
                Sync(12.7f,new[]{Hero("me","chen"),foe},new[]{new CombatEvent{type="hit",from="me",
                    hero="chen",to="foe",id=25,slot=0,audioSlot=0,n=123,time=12.7f}});
                Read();Check(bins[7]==1,"local contact spark");
                fx.ReduceFlashes=true;
                fx.Animate(0);Read();
                Check(bins[7]==0,"reduced FX filters sparks");
                fx.ReduceFlashes=false;
                var blade=Hero("me","jian");
                var blink=new CombatEvent{id=27,time=12.75f,type="jian193",hero="jian",from="me",phase="rBlink",
                    detonateAt=13.25f,fromPoint=new Point(),toPoint=new Point{x=9}};
                Sync(12.9f,new[]{blade},new[]{blink});Read();
                Check(bins[3]==1 && bins[0]==1,"blink warning");
                var cuts=new CombatEvent[3];
                for(int i=0;i<3;i++)cuts[i]=new CombatEvent{id=28+i,time=13.25f,type="jian193",hero="jian",from="me",
                    phase="rDetonate",index=i,fromPoint=blink.fromPoint,toPoint=blink.toPoint};
                Sync(13.3f,new[]{blade},cuts);Read();
                Check(bins[3]==3 && bins[0]==0,"single combined triple cut");
                fx.ReduceFlashes=true;fx.Animate(0);Read();
                Check(bins[3]==1,"single blade in reduced FX");
                fx.ReduceFlashes=false;
                var crowd=new Unit[10];
                for(int i=0;i<crowd.Length;i++)
                {
                    crowd[i]=Hero("p"+i,"talulah");
                    crowd[i].talulah202=new TalulahState{rain=fire,rainActive=true};
                }
                crowd[9]=witness;
                witness.hero="ray";witness.trio209=new CompanionState{aiming=true,aimRemaining=.8f,targetId="p0"};
                crowd[0].team="E";
                fire.active=new[]{new FireWave{born=13.55f,distance=6},new FireWave{born=12.75f,distance=36}};
                Sync(13.7f,crowd);Read();
                Check(count==80 && bins[6]==1,"bounded pool and local priority");
                fx.Sync(new Snapshot{time=14,winner="A",units=crowd},"A","me");Read();
                Check(count==0,"end");
                fx.Prepare("chen");
                int Finishers()
                {
                    int active=0;
                    foreach(var r in parent.GetComponentsInChildren<MeshRenderer>())
                    {
                        if(!r.enabled || r.name!="Skill effect")continue;
                        r.GetPropertyBlock(block);
                        if(block.GetTexture("_MainTex")?.name=="chen_2_hit")active++;
                    }
                    return active;
                }
                for(int n=0;n<10;n++)
                {
                    float now=15+n*.12f;
                    var hit=new CombatEvent{type="hit",from="me",hero="chen",to="foe",id=50+n*2,
                        slot=2,audioSlot=2,n=100,time=now};
                    var detail=new CombatEvent{type="chen152",action="hit",from="me",hero="chen",to="foe",
                        id=51+n*2,slot=2,tick=n,final=n==9,time=now};
                    var packet=n%2==0?new[]{hit,detail}:new[]{detail,hit};
                    Sync(now,new[]{sword,foe},packet);
                    Sync(now,new[]{sword,foe},packet);
                    Read();
                    Check(bins[10]<=2 && (n==9 || bins[10]>0),"sword slash "+n);
                    Check(Finishers()==(n==9?1:0),"tenth hit atlas "+n);
                }
                Sync(16.2f,new[]{sword});Read();
                Check(count==0 && Finishers()==0,"hidden sword target");
                Debug.Log("SKILL_SIGNALS_PASS waves=7 budget=80 cuts=9 finishers=1 renderedPixels="+lit);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(parent.gameObject);
            }
        }
    }
}
#endif
