using System;
using System.IO;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using AshLan;

// Run with -batchmode -executeMethod SkillEffectsSmoke.Run. A fixture file
// recorded by tools/tests/unity-skill-effects.cjs enables the full cast sweep.
public static class SkillEffectsSmoke
{
    [Serializable] sealed class Clip { public string hero,name,phase; public int slot; public float span,duration; }
    [Serializable] sealed class Index { public Clip[] entries; }
    [Serializable] sealed class ActorSheet { public Clip[] clips; public float attackPoint; }
    [Serializable] sealed class Fixture { public string hero; public int slot; public Snapshot[] frames; }
    [Serializable] sealed class FieldSequence
    {
        public Snapshot pending,activeA,activeE,interrupted,defeated,expired,replayA,replayE;
    }
    [Serializable] sealed class SustainSequence
    {
        public Snapshot opening,activeA,activeE,doubles,interrupted,hidden,revealed,last,sectorEnd,expired,replay,early,cancelled;
    }
    [Serializable] sealed class LinkSequence
    {
        public Snapshot opening,movingA,movingE,late,interrupted,last,expired,replay,cancelled,hidden;
    }
    [Serializable] sealed class EyjaSequence
    {
        public Snapshot openingA,openingE,moved,transition,activeA,activeE,last,cleared,expired,replay,replaced,defeated,hidden;
    }
    [Serializable] sealed class UlpianSequence
    {
        public Snapshot readyA,armedA,armedE,heldA,heldE,returnedE,expiredA,replay,defeated;
    }
    [Serializable] sealed class Sweep
    {
        public Fixture[] cases;
        public FieldSequence fields;
        public TeamfightSmoke.Fixture fight;
        public SustainSequence sustain;
        public LinkSequence links;
        public EyjaSequence eyja;
        public UlpianSequence ulpian;
    }
    const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
    static void Check(bool ok,string what)
    {
        if(!ok)throw new InvalidDataException("Skill FX: "+what);
    }
    static bool IsEffect(MeshRenderer r)=>r.enabled && r.name=="Skill effect";
    static bool IsBoundary(MeshRenderer r)=>IsEffect(r) && r.GetComponent<MeshFilter>().sharedMesh.name=="Skill field boundary";
    static bool IsSustained(MeshRenderer r)
    {
        if(!IsEffect(r))return false;
        string name=r.GetComponent<MeshFilter>().sharedMesh.name;
        return name=="Skill aura boundary" || name=="Skill sector boundary";
    }
    static bool IsCharge(MeshRenderer r)=>r.enabled && r.name=="Viviana effect" &&
        r.GetComponent<MeshFilter>().sharedMesh.name=="Skill charge boundary";

    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch mode required");
        var shader=Resources.Load<Shader>("VivianaFX/VivianaEffect");
        Check(shader && shader.isSupported && !ShaderUtil.ShaderHasError(shader),"Shader");
        var trail=Resources.Load<Texture2D>("SkillLinks/trail_65");
        Check(trail && trail.width==128 && trail.height==128 && trail.wrapModeU==TextureWrapMode.Repeat &&
            trail.wrapModeV==TextureWrapMode.Clamp,"Logos E trail import");
        var path=Path.Combine(Application.dataPath,"..",AssetDatabase.GetAssetPath(trail));
        using(var sha=System.Security.Cryptography.SHA256.Create())
        {
            var digest=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","");
            Check(digest=="DA15F750AFBF2364A672A6B028CCA9375874EC1DCF51CAC31407F26C4E775965","Logos E trail SHA-256");
        }
        var styles=JsonUtility.FromJson<Index>(Resources.Load<TextAsset>("SkillFX/styles").text).entries;
        var clips=JsonUtility.FromJson<Index>(Resources.Load<TextAsset>("SkillFX/index").text).entries;
        var keys=new HashSet<string>();
        var four=new HashSet<string>{"talulah","chongyue","crownslayer"};
        foreach(var s in styles)Check((uint)s.slot<(four.Contains(s.hero)?4:3) && keys.Add(s.hero+"."+s.slot),"Style "+s.hero);
        foreach(var id in four)Check(keys.Contains(id+".3"),"Fourth skill "+id);
        var names=new HashSet<string>();
        foreach(var c in clips)
        {
            Check(names.Add(c.name) && keys.Contains(c.hero+"."+c.slot) &&
                (c.phase=="cast" || c.phase=="hit" || c.phase=="shift" && c.slot==0 && c.hero.StartsWith("amiya")) && c.span>0 && c.duration>0,"Clip "+c.name);
            var atlas=Resources.Load<Texture2D>("SkillFX/"+c.name);
            Check(atlas && atlas.width==atlas.height*2 && atlas.width%8==0 && atlas.mipmapCount==1,"Atlas "+c.name);
        }
        Debug.Log($"SKILL_FX_INDEX styles={styles.Length} clips={clips.Length}");
        string input=ReliefAuthoring.Argument("-skillFixtures",null);
        string output=ReliefAuthoring.Argument("-skillEvidence",null);
        if(output!=null)Directory.CreateDirectory(output);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var camera=new GameObject("Skill camera").AddComponent<Camera>();
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.farClipPlane=1000;
        using var match=new EmbeddedMatch();
        var data=match.Begin(new MatchOptions {map="sanctuary-forest-185",hero="chen",training=true});
        foreach(var hero in match.Catalog.heroes)
            for(int slot=0;slot<3;slot++)Check(keys.Contains(hero.id+"."+slot),hero.id+" style missing");
        using var battle=new Battlefield(camera,data,Texture2D.whiteTexture);
        var root=GameObject.Find("Battlefield");
        var fx=typeof(Battlefield).GetField("skills",Private).GetValue(battle);
        var bursts=(IList)fx.GetType().GetField("bursts",Private).GetValue(fx);
        var first=match.Step(1);
        var local=Array.Find(first.units,u=>u.id=="local");
        typeof(Battlefield).GetMethod("PrepareCamera",Private).Invoke(battle,new object[]{first,"local"});
        typeof(Battlefield).GetMethod("PrepareEffects",Private).Invoke(battle,null);
        var primed=Array.FindAll(root.GetComponentsInChildren<MeshRenderer>(true),r=>r.name=="Skill effect");
#if UNITY_STANDALONE_WIN
        const int preparedSlots=20;
#else
        const int preparedSlots=1;
#endif
        Check(primed.Length==preparedSlots && Array.TrueForAll(primed,r=>!r.enabled) && bursts.Count==0,
            "Loading exposed an effect or event, prepared slots "+primed.Length);
        var p=new Point{x=local.x+3,z=local.z+1};
        bool Order(BattleOrder command)=>match.Order(JsonUtility.ToJson(command));
        Check(Order(new BattleOrder{type="learn",i=0}),"Learn Q");
        Check(Order(new BattleOrder{type="training176",action="dummyAdd",x=p.x,z=p.z}),"Spawn dummy");
        var dummy=Array.Find(match.Step(1).units,u=>u.hero=="trainingDummy176");
        Check(Order(new BattleOrder{type="skill",i=0,p=p,target=dummy.id}),"Cast Q");
        var cast=match.Step(1);
        var hit=match.Step(3);
        // Allied bots can also cast at the dummy on the very same tick.
        foreach(var frame in new[]{cast,hit})frame.events=Array.FindAll(frame.events,e=>e.from=="local");
        battle.Sync(cast,"A","local");
        Check(bursts.Count==1,"Chen Q cast count "+bursts.Count);
        Check(primed[0].enabled,"First cast did not reuse the prepared renderer");
        battle.Sync(cast,"A","local");
        Check(bursts.Count==1,"Repeated snapshot");
        battle.Sync(new Snapshot{time=cast.time+.05f,units=cast.units,events=cast.events,winner="A"},"A","local");
        Check(bursts.Count==0 && !Array.Exists(root.GetComponentsInChildren<MeshRenderer>(),IsEffect),"Cast survived result");
        battle.Sync(cast,"A","local");
        Check(bursts.Count==1,"Cast missing after reversing the result");
        battle.Sync(hit,"A","local");
        Check(bursts.Count==2,"Chen hit count "+bursts.Count);
        var block=new MaterialPropertyBlock();
        bool seenCast=false,seenHit=false;
        foreach(var r in root.GetComponentsInChildren<MeshRenderer>())
        {
            if(!IsEffect(r))continue;
            r.GetPropertyBlock(block);
            var tex=block.GetTexture("_MainTex");
            if(tex==null)continue;
            seenCast|=tex.name=="chen_0_cast";
            seenHit|=tex.name=="chen_0_hit";
        }
        Check(seenCast && seenHit,"Missing Chen source pixels");
        var hidden=new Snapshot{time=hit.time+.05f,units=Array.FindAll(hit.units,u=>u.id!="local"),events=hit.events};
        battle.Sync(hidden,"A","local");
        Check(bursts.Count==0 && !Array.Exists(root.GetComponentsInChildren<MeshRenderer>(),IsEffect),"Hidden owner");
        battle.Sync(cast,"A","local");
        Check(bursts.Count==1,"Rewind");
        battle.Sync(new Snapshot{time=hit.time+2f,units=hit.units},"A","local");
        Check(bursts.Count==0,"Expired cues");
        battle.ResetPresentation();
        Check(!Array.Exists(root.GetComponentsInChildren<MeshRenderer>(),IsEffect),"Reset");
        var attack=new CombatEvent{type="hit",from="local",to=dummy.id,hero="chen",audioSlot=-1,n=50,time=hit.time};
        battle.Sync(new Snapshot{time=hit.time,units=hit.units,events=new[]{attack}},"A","local");
        Check(bursts.Count==0,"Basic attack mistaken for Q");
        var ordinary=new CombatEvent{type="combatHeal160",kind="regen",from="local",to="local",n=40,time=hit.time};
        battle.Sync(new Snapshot{time=hit.time,units=hit.units,events=new[]{ordinary}},"A","local");
        Check(bursts.Count==0,"Regeneration mistaken for a skill");
        var shot=new WorldEffect{x=local.x+2,z=local.z,ox=local.x,oz=local.z,team="A"};
        var zone=new WorldEffect{x=local.x,z=local.z,r=5,i=1,start=hit.time,end=hit.time+1};
        battle.Sync(new Snapshot{time=hit.time,units=hit.units,flyingProjectiles195=new[]{shot},fields23=new[]{zone}},"A","local");
        Check(Array.FindAll(root.GetComponentsInChildren<MeshRenderer>(),IsEffect).Length==3,"Projectile, field and boundary");
        battle.Sync(new Snapshot{time=zone.end,units=hit.units,fields23=new[]{zone}},"A","local");
        Check(!Array.Exists(root.GetComponentsInChildren<MeshRenderer>(),IsEffect),"Expired field");
        VerifyWeapons(match,battle,root,camera,output);
        if(!string.IsNullOrEmpty(input))VerifyFixtures(input,output,battle,root,camera,bursts,match.Catalog);
        battle.ResetPresentation();
        battle.Sync(cast,"A","local");
        var active=Array.FindAll(root.GetComponentsInChildren<MeshRenderer>(),IsEffect);
        Check(active.Length>0,"No active FX for shutdown");
        foreach(var r in active)UnityEngine.Object.DestroyImmediate(r.gameObject);
        // Simulate a player closing while the cast is still on screen.
        battle.ResetPresentation();
        VerifyUlpianAim(match.Catalog,battle);
        Debug.Log("SKILL_FX_PASS live cast, hit, visibility, expiry, rewind and shutdown");
    }

    static void VerifyWeapons(EmbeddedMatch match,Battlefield battle,GameObject root,Camera camera,string output)
    {
        var block=new MaterialPropertyBlock();
        int CountShape(int shape,Texture atlas=null)
        {
            int count=0;
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if(!r.enabled || (r.name!="Skill effect" && r.name!="Hit sparks"))continue;
                r.GetPropertyBlock(block);
                if(block.GetVector("_Shape").x==shape && (!atlas || block.GetTexture("_MainTex")==atlas))count++;
            }
            return count;
        }
        foreach(var hero in new[]{"chen","gladiia","eyja","exusiai","saria","ulpian","texas2","logos","schwarz","haruka"})
        {
            battle.ResetPresentation();
            match.Begin(new MatchOptions{map="sanctuary-forest-185",hero=hero,training=true});
            var me=Array.Find(match.Step(0).units,u=>u.id=="local");
            var pos=new Point{x=me.x+6,z=me.z};
            Check(match.Order(new BattleOrder{type="training176",action="dummyAdd",x=pos.x,z=pos.z}.CommandJson()),"Dummy "+hero);
            var dummy=Array.Find(match.Step(1).units,u=>u.hero=="trainingDummy176");
            Check(match.Order(new BattleOrder{type="attack",target=dummy.id,p=pos}.CommandJson()),"Attack "+hero);
            var launch=Resources.Load<Texture2D>("SkillFX/"+hero+"_basic");
            Check(launch,"Missing basic attack atlas "+hero);
            bool windup=false,fired=false,contact=false;
            for(int i=0;i<22;i++)
            {
                var frame=match.Step(1);
                frame.units=Array.FindAll(frame.units,u=>u.id=="local" || u.id==dummy.id);
                frame.events=Array.FindAll(frame.events,e=>e.from=="local");
                frame.flyingProjectiles195=Array.FindAll(frame.flyingProjectiles195??Array.Empty<WorldEffect>(),s=>s.owner=="local");
                battle.Sync(frame,"A","local");
                if(CountShape(20)==1)windup=true;
                if(!fired && CountShape(0,launch)>0)
                {
                    battle.Sync(frame,"A","local");
                    Check(CountShape(0,launch)==1 && CountShape(20)==0,"Repeated launch "+hero);
                    if(output!=null)
                    {
                        battle.AnimateOperators(frame.time+.036f);
                        var saved=camera.transform.position;
                        camera.transform.position=new Vector3(me.x+3,2,me.z)-camera.transform.forward*90;
                        Capture(camera,root,Path.Combine(output,"attack-"+hero+".png"));
                        camera.transform.position=saved;
                    }
                    fired=true;
                }
                if(Array.Exists(frame.events,e=>e.type=="hit" && e.n>0 && e.to==dummy.id))contact=true;
                if(contact && fired)break;
            }
            Check(windup && fired && contact,"Missing attack stages "+hero+" "+windup+"/"+fired+"/"+contact);
            battle.ResetPresentation();
            Check(CountShape(0,launch)==0 && CountShape(19)==0 && CountShape(20)==0,"Attack reset "+hero);
        }
        Debug.Log("SCRIM_WEAPONS_PASS operators=10");
    }

    static void VerifyUlpianAim(MatchCatalog catalog,Battlefield battle)
    {
        var select=typeof(LanClient).GetMethod("SkillGuide",BindingFlags.NonPublic|BindingFlags.Static);
        var outline=typeof(Battlefield).GetMethod("AimCapsule",Private);
        var project=typeof(Battlefield).GetMethod("GroundScreen",Private);
        AimShape guide=null;
        foreach(var hero in catalog.heroes)
        for(int i=0;i<hero.aim.Length;i++)
        {
            var original=hero.aim[i];
            var shape=(AimShape)select.Invoke(null,new object[]{hero,i});
            Check(ReferenceEquals(original,hero.aim[i]),"Mutated shared aim catalogue");
            if(hero.id=="ulpian" && i==0)guide=shape;
            else Check(ReferenceEquals(shape,original),"Unexpected aim change "+hero.id+"/"+i);
        }
        Check(guide?.shape=="capsule" && guide.range==18 && guide.radius==2.7f,"Ulpian Q aim");
        battle.LookAtGround(0,0);
        var area=new Rect(0,0,900,540);
        Vector2 Screen(Vector3 v)=>(Vector2)project.Invoke(battle,new object[]{area,v.x,v.z});
        var start=new Vector3(-8,0,0);
        Vector3[] first=null;
        float world=0,pixels=0;
        foreach(var cursor in new[]{start,Vector3.zero,new Vector3(-2,0,4),new Vector3(40,0,0)})
        {
            var shell=(Vector3[])outline.Invoke(battle,new object[]{start,cursor,guide});
            first??=shell;
            Check(ReferenceEquals(first,shell),"Aim allocated a new outline");
            var direction=cursor==start?Vector3.right:(cursor-start).normalized;
            float length=Mathf.Min(18,Vector3.Distance(start,cursor)),rear=0,front=0;
            for(int i=0;i<shell.Length;i++)
            {
                var a=shell[i];
                var b=shell[(i+1)%shell.Length];
                float along=Vector3.Dot(a-start,direction);
                rear=Mathf.Min(rear,along);
                front=Mathf.Max(front,along);
                foreach(float t in new[]{0f,.5f})
                {
                    var sample=Vector3.Lerp(a,b,t);
                    var foot=start+direction*Mathf.Clamp(Vector3.Dot(sample-start,direction),0,length);
                    var delta=sample-foot;
                    world=Mathf.Max(world,Mathf.Abs(delta.magnitude-2.7f));
                    var exact=Screen(foot+delta.normalized*2.7f);
                    pixels=Mathf.Max(pixels,Vector2.Distance(exact,Vector2.Lerp(Screen(a),Screen(b),t)));
                }
            }
            Check(Mathf.Abs(rear+2.7f)<.001f && Mathf.Abs(front-length-2.7f)<.001f,"Ulpian Q cap or range");
        }
        Check(world<.006f && pixels<1.5f,$"Ulpian Q outline {world} units, {pixels} px");
        battle.SetCameraLock(true);
        Debug.Log($"SKILL_AIM_ULPIAN_PASS cases=4 range=18 radius=2.7 world={world:F5} projection900x540={pixels:F3}px");
    }

    static void VerifyFixtures(string input,string output,Battlefield battle,GameObject root,Camera camera,IList bursts,MatchCatalog catalog)
    {
        var sweep=JsonUtility.FromJson<Sweep>(File.ReadAllText(input));
        var tests=sweep.cases;
        int mapped=0,hitCount=0,textured=0,heals=0;
        var block=new MaterialPropertyBlock();
        var captures=new HashSet<string>{"chen_0","chen_1","chen_2","logos_2","ulpian_2",
            "dusk_0","surtr_0","saria_0","hsguma_0","gdglow_0","texas2_0","texas2_2","saria_1","surtr_2","eyja_2","nearl2_2","gladiia_2","wang_2","theresis_0"};
        foreach(var test in tests)
        {
            battle.ResetPresentation();
            var key=test.hero+"_"+test.slot;
            int biggest=0,casts=0;
            bool captured=false,hasAtlas=false,hasHeal=false;
            foreach(var frame in test.frames)
            {
                battle.Sync(frame,"A","local");
                int count=bursts.Count;
                battle.Sync(frame,"A","local");
                Check(bursts.Count==count,key+" duplicate");
                biggest=Mathf.Max(count,biggest);
                int activeCasts=0;
                foreach(var burst in bursts)
                {
                    var cue=burst.GetType().GetField("cue").GetValue(burst);
                    object Get(string name)=>cue.GetType().GetField(name).GetValue(cue);
                    if(!(bool)Get("hit") && (string)Get("hero")==test.hero && (int)Get("slot")==test.slot)
                        activeCasts++;
                }
                casts=Mathf.Max(casts,activeCasts);
                if(!hasAtlas || test.hero=="saria" || test.hero=="swire2")foreach(var r in root.GetComponentsInChildren<MeshRenderer>())
                {
                    if(!IsEffect(r))continue;
                    r.GetPropertyBlock(block);
                    var texture=block.GetTexture("_MainTex");
                    if(texture && texture.name.StartsWith(key+"_",StringComparison.Ordinal))hasAtlas=true;
                    if(texture && texture.name==key+"_hit")hasHeal=true;
                }
                if(!captured && count>0 && output!=null && captures.Contains(key))
                {
                    captured=true;
                    battle.AnimateOperators(frame.time+.083f);
                    Capture(camera,root,Path.Combine(output,key+".png"));
                }
            }
            if(test.hero=="viviana")Check(biggest==0,key+" duplicated Viviana FX");
            else
            {
                Check(casts==1,key+" cast count "+casts);
                Check(hasAtlas,key+" no original texture");
                if(key=="saria_0" || key=="swire2_0")
                {
                    Check(hasHeal,key+" heal did not reach its recipient");
                    heals++;
                }
                textured++;
                mapped++;
                if(biggest>1)hitCount++;
            }
        }
        Debug.Log($"SKILL_FX_SWEEP cases={tests.Length} generic={mapped} textured={textured} multi={hitCount} heals={heals}");
        VerifyActions(tests);
        if(sweep.fields!=null)VerifyFields(sweep.fields,output,battle,root,camera);
        if(sweep.fight!=null)VerifyTeamfight(sweep.fight,battle,bursts);
        if(sweep.sustain!=null)VerifySustain(sweep.sustain,output,battle,root,camera,bursts);
        if(sweep.links!=null)VerifyLinks(sweep.links,output,battle,root,camera);
        if(sweep.eyja!=null)VerifyEyja(sweep.eyja,output,battle,root,camera);
        if(sweep.ulpian!=null)VerifyUlpianReturn(sweep.ulpian,output,battle,root,camera,catalog);
    }

    static ActorSheet Sheet(string hero)=>JsonUtility.FromJson<ActorSheet>(Resources.Load<TextAsset>("Actors/"+hero).text);

    static void VerifyActions(Fixture[] tests)
    {
        int independent=0;
        var seen=new HashSet<string>();
        foreach(var test in tests)
        {
            if(test.hero!="logos" && test.hero!="jian" && test.hero!="ines")continue;
            string key=test.hero+"_"+test.slot;
            var frame=test.frames[0];
            var caster=Array.Find(frame.units,u=>u.id=="local");
            var sheet=Sheet(test.hero);
            var lengths=Array.ConvertAll(sheet.clips,c=>c.duration);
            var motion=new OperatorMotion();
            int row=3+test.slot;
            OperatorMotion.Pose Pose(Unit actor,float age)=>motion.Sample(actor,frame.events,frame.time+age,lengths,sheet.attackPoint);
            Check(seen.Add(key) && caster.hero==test.hero && Pose(caster,0).row==row,"Missing action "+key);
            var repeated=Pose(caster,.08f);
            Check(repeated.row==row && Mathf.Abs(repeated.normalized-.08f/lengths[row])<.0001f,"Action restarted "+key);
            if(sheet.clips[row].name!=sheet.clips[2].name)independent++;
            else Check(key=="ines_0","Unexpected basic attack clip "+key);
            var mover=new Unit{id=caster.id,hero=caster.hero,alive=true,anim="move"};
            Check(Pose(mover,.1f).row==1,"Move did not interrupt "+key);
            mover.anim="idle";
            Check(Pose(mover,.12f).row==0,"Action resumed after move "+key);
            motion.Reset();
            mover.id="another";
            Check(Pose(mover,.05f).row==0,"Another instance played "+key);
        }
        Check(seen.Count==9 && independent==8,"Special action coverage");
        Debug.Log($"SKILL_ACTION_PASS slots={seen.Count} independent={independent}");
    }

    static void VerifyTeamfight(TeamfightSmoke.Fixture f,Battlefield battle,IList bursts)
    {
        Check(f.casts?.Length==10 && f.seed==42205,"Teamfight fixture");
        float scale=battle.CameraScale;
        battle.SetCameraLock(true);
        battle.SetCameraScale(.82f);
        int peak=0;
        foreach(bool replay in new[]{false,true})
        foreach(string team in new[]{"A","E"})
        {
            bool ally=team=="A";
            string self=ally?"local":"other",hidden=ally?"e4":"a4";
            var opening=replay?(ally?f.replayA:f.replayE):(ally?f.openingA:f.openingE);
            var fog=replay?(ally?f.replayHiddenA:f.replayHiddenE):(ally?f.hiddenA:f.hiddenE);
            string stage=replay?"seek":"opening";
            void Sync(Snapshot frame)
            {
                battle.Sync(frame,team,self);
                int count=bursts.Count;
                battle.Sync(frame,team,self);
                Check(bursts.Count==count,"Duplicate teamfight events");
                battle.AnimateOperators(frame.time+.035f);
            }
            void Inspect(bool all)
            {
                var seen=new HashSet<string>();
                foreach(var burst in bursts)
                {
                    var cue=burst.GetType().GetField("cue").GetValue(burst);
                    object Get(string key)=>cue.GetType().GetField(key).GetValue(cue);
                    string from=(string)Get("from");
                    Check(all || (from!=hidden && (string)Get("to")!=hidden),"Hidden cast or hit "+from);
                    if((bool)Get("hit"))continue;
                    var cast=Array.Find(f.casts,c=>c.id==from);
                    Check(cast!=null && cast.hero==(string)Get("hero") && cast.slot==(int)Get("slot") &&
                        cast.hero!="viviana" && seen.Add(from),"Duplicate/wrong cast "+from);
                }
                // Viviana uses its own charge renderer, checked separately below.
                if(all)Check(seen.Count==9,"Simultaneous generic casts "+seen.Count);
            }
            battle.ResetPresentation();
            Sync(opening);
            Inspect(true);
            int slots=battle.VerifyTeamfightEffects(stage,team);
            if(replay)Check(slots<=peak,"Pool grew on seek");
            peak=Math.Max(peak,slots);
            if(replay)battle.ResetPresentation(); // seek straight into fog with older visible events
            Sync(fog);
            Inspect(false);
            battle.VerifyTeamfightEffects(stage+"-fog",team);
            if(replay)continue;
            var fields=ally?f.sustainedA:f.sustainedE;
            Sync(fields);
            peak=Math.Max(peak,battle.VerifyTeamfightEffects("fields",team));
            Sync(ally?f.expiredA:f.expiredE);
            Check(bursts.Count==0,"Teamfight bursts survived timeout");
            battle.VerifyTeamfightEffects("expired",team,true);
        }
        battle.ResetPresentation();
        battle.SetCameraScale(scale);
        Debug.Log($"SKILL_FX_TEAMFIGHT_PASS seed={f.seed} casts=10 teams=2 pool={peak}");
    }

    static void VerifyFields(FieldSequence f,string output,Battlefield battle,GameObject root,Camera camera)
    {
        battle.ResetPresentation();
        battle.LookAtGround(0,0);
        var relief=(ArenaRelief)typeof(Battlefield).GetField("relief",Private).GetValue(battle);
        Check(relief!=null,"Expected sanctuary relief");
        var properties=new MaterialPropertyBlock();
        MeshRenderer[] Edges()=>Array.FindAll(root.GetComponentsInChildren<MeshRenderer>(),IsBoundary);
        MeshRenderer ChargeRing()=>Array.Find(root.GetComponentsInChildren<MeshRenderer>(),IsCharge);
        void Sync(Snapshot s,string team)=>battle.Sync(s,team,team=="A"?"local":"other");
        float worldError=0,screenError=0;
        void CheckEdge(MeshRenderer renderer,WorldEffect field,bool hostile)
        {
            renderer.GetPropertyBlock(properties);
            var color=properties.GetColor("_Tint");
            Check(color.a>.8f && (hostile?color.r>color.b:color.b>color.r),"Team boundary color");
            Check(properties.GetVector("_Shape").x==1,"Persistent ring");
            var vertices=renderer.GetComponent<MeshFilter>().sharedMesh.vertices;
            Check(vertices.Length>=192,"Insufficient field samples");
            for(int i=0;i<vertices.Length;i+=2)
            {
                var a=renderer.transform.TransformPoint(vertices[i]);
                var b=renderer.transform.TransformPoint(vertices[(i+2)%vertices.Length]);
                foreach(var p in new[]{a,(a+b)*.5f})
                {
                    var offset=new Vector2(p.x-field.x,p.z-field.z);
                    worldError=Mathf.Max(worldError,Mathf.Abs(offset.magnitude-field.r));
                    var exact=offset.normalized*field.r+new Vector2(field.x,field.z);
                    var at=new Vector3(exact.x,relief.Height(exact.x,exact.y),exact.y);
                    Vector2 delta=camera.WorldToViewportPoint(at)-camera.WorldToViewportPoint(p);
                    // Keep the pixel scale of a 540-pixel-tall capture regardless
                    // of the host editor's Game view aspect ratio.
                    screenError=Mathf.Max(screenError,Vector2.Scale(delta,new Vector2(540*camera.aspect,540)).magnitude);
                }
            }
        }
        void CheckActive(Snapshot frame,string team)
        {
            Sync(frame,team);
            // A moment before the decorative pulse becomes transparent.
            battle.AnimateOperators(frame.time+.099f);
            var edges=Edges();
            Check(edges.Length==2,"Overlapping fields "+team);
            foreach(var field in frame.fields23)
            {
                var edge=Array.Find(edges,r=>Mathf.Abs(r.transform.position.x-field.x)<.0001f &&
                    Mathf.Abs(r.transform.position.z-field.z)<.0001f);
                Check(edge!=null,"Field center "+field.id);
                CheckEdge(edge,field,Array.Find(frame.roster,u=>u.id==field.owner).team!=team);
            }
            var candle=Array.Find(frame.units,u=>u.id=="candle").viviana196.rCharge;
            var target=Array.Find(frame.units,u=>u.id==candle.target);
            var ring=ChargeRing();
            float radius=4+3*Mathf.InverseLerp(candle.min,candle.max,candle.elapsed);
            Check(ring && radius>4 && ring.GetComponent<MeshFilter>().sharedMesh.triangles.Length==16*4*6 &&
                Mathf.Abs(ring.transform.position.x-target.x)<.001f &&
                Mathf.Abs(ring.transform.position.z-target.z)<.001f,"Charge target and radius");
            CheckEdge(ring,new WorldEffect{x=target.x,z=target.z,r=radius},team!="E");
        }
        Sync(f.pending,"A");
        Check(Edges().Length==0,"Premature field");
        var early=ChargeRing();
        var initialTarget=Array.Find(f.pending.units,u=>u.id=="local");
        Check(early!=null,"Initial charge");
        var chargeMesh=early.GetComponent<MeshFilter>().sharedMesh;
        CheckEdge(early,new WorldEffect{x=initialTarget.x,z=initialTarget.z,r=4},true);
        CheckActive(f.activeA,"A");
        Check(ChargeRing().GetComponent<MeshFilter>().sharedMesh==chargeMesh,"Growing charge allocated a new mesh");
        var first=Edges()[0].GetComponent<MeshFilter>().sharedMesh;
        if(output!=null)Capture(camera,root,Path.Combine(output,"fields-A.png"),true);
        CheckActive(f.activeE,"E");
        if(output!=null)Capture(camera,root,Path.Combine(output,"fields-E.png"),true);
        var hidden=new Snapshot{time=f.activeE.time+.01f,roster=f.activeE.roster,fields23=f.activeE.fields23,
            units=Array.FindAll(f.activeE.units,u=>u.id!="local")};
        Sync(hidden,"E");
        Check(!ChargeRing() && Edges().Length==2,"Hidden charge target and visible field");
        CheckEdge(Array.Find(Edges(),r=>r.transform.position.x<0),f.activeE.fields23[0],true);
        Sync(f.interrupted,"A");
        Check(!ChargeRing() && Edges().Length==2,"Interrupted charge");
        Sync(f.defeated,"E");
        Check(Edges().Length==1,"Dead caster's field survived");
        Sync(f.expired,"E");
        Check(Edges().Length==0,"Expired R survived");
        CheckActive(f.replayE,"E");
        var terminal=new Snapshot{winner="A",time=f.replayE.time+.05f,units=f.replayE.units,fields23=f.replayE.fields23,
            events=f.replayE.events,flyingProjectiles195=new[]{new WorldEffect()},vivianaProjectiles196=new[]{new WorldEffect()}};
        Sync(terminal,"E");
        battle.AnimateOperators(terminal.time+.1f);
        Check(!Array.Exists(root.GetComponentsInChildren<MeshRenderer>(),r=>IsEffect(r) ||
            r.enabled && r.name=="Viviana effect"),"Effects survived result");
        CheckActive(f.replayE,"E");
        CheckActive(f.replayA,"A");
        Check(Edges()[0].GetComponent<MeshFilter>().sharedMesh==first,"Boundary mesh reused across seeks");
        Check(worldError<.011f && screenError<1.5f,$"Field radius error {worldError}, screen {screenError} px");
        Debug.Log($"SKILL_FX_FIELDS_PASS world={worldError:F5} projection900x540={screenError:F3}px");
        battle.SetCameraLock(true);
    }

    static void VerifySustain(SustainSequence f,string output,Battlefield battle,GameObject root,Camera camera,IList bursts)
    {
        battle.ResetPresentation();
        battle.LookAtGround(0,0);
        var relief=(ArenaRelief)typeof(Battlefield).GetField("relief",Private).GetValue(battle);
        var properties=new MaterialPropertyBlock();
        float worldError=0,screenError=0;
        MeshRenderer[] Edges()=>Array.FindAll(root.GetComponentsInChildren<MeshRenderer>(),IsSustained);
        void Point(Vector3 p,Vector2 exact)
        {
            worldError=Mathf.Max(worldError,Vector2.Distance(new Vector2(p.x,p.z),exact));
            var at=new Vector3(exact.x,relief.Height(exact.x,exact.y),exact.y);
            Vector2 delta=camera.WorldToViewportPoint(at)-camera.WorldToViewportPoint(p);
            screenError=Mathf.Max(screenError,Vector2.Scale(delta,new Vector2(540*camera.aspect,540)).magnitude);
        }
        void CheckEdge(MeshRenderer renderer,Unit caster,string team)
        {
            bool sector=caster.hero=="logos";
            var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
            var vertices=mesh.vertices;
            renderer.GetPropertyBlock(properties);
            var color=properties.GetColor("_Tint");
            Check(color.a>.8f && (caster.team==team?color.b>color.r:color.r>color.b),"Moving area color "+caster.id);
            Check(mesh.name==(sector?"Skill sector boundary":"Skill aura boundary"),"Area assigned to wrong owner");
            var field=caster.logos195?.field;
            var center=new Vector2(caster.x,caster.z);
            float angle=sector?field.arc*Mathf.Deg2Rad:2*Mathf.PI;
            float start=sector?field.dir-angle*.5f:0;
            float radius=sector?field.rad:14.4f;
            if(sector)Check(field.owner==caster.id && field.arc==240 && field.rad==18,"Logos R state");
            else Check(caster.buffs?.saria2?.t>0,"Saria R state");
            Vector2 Ray(float t)=>radius*new Vector2(Mathf.Cos(start+t*angle),Mathf.Sin(start+t*angle));
            Vector3 Vertex(int i)=>renderer.transform.TransformPoint(vertices[2*i]);
            // Check every knot and chord midpoint, including both ends of each
            // radial edge. The fixture crosses the -pi / +pi angle seam.
            Check(vertices.Length==(sector?294:192),"Moving area sample count");
            for(int i=0;i<96;i++)
            {
                var a=Vertex(i);
                var b=Vertex(sector?i+1:(i+1)%96);
                Point(a,center+Ray(i/96f));
                Point((a+b)*.5f,center+Ray((i+.5f)/96));
            }
            if(!sector)return;
            Point(Vertex(96),center+Ray(1));
            for(int side=0;side<2;side++)
            for(int i=0;i<=24;i++)
            {
                int n=97+side*25+i;
                Point(Vertex(n),center+Ray(side)*(i/24f));
                if(i<24)Point((Vertex(n)+Vertex(n+1))*.5f,center+Ray(side)*((i+.5f)/24));
            }
        }
        void View(Snapshot frame,string team,params string[] owners)
        {
            string self=team=="A"?"local":"other";
            battle.Sync(frame,team,self);
            battle.AnimateOperators(frame.time+.035f);
            var edges=Edges();
            Check(edges.Length==owners.Length,$"Moving areas {team} at {frame.time} found {edges.Length}, expected {owners.Length}");
            foreach(string id in owners)
            {
                var u=Array.Find(frame.units,v=>v.id==id);
                var edge=Array.Find(edges,r=>Mathf.Abs(r.transform.position.x-u.x)<.001f && Mathf.Abs(r.transform.position.z-u.z)<.001f);
                Check(u.alive && edge,"Missing mobile boundary "+id);
                CheckEdge(edge,u,team);
            }
            foreach(var burst in bursts)
            {
                var cue=burst.GetType().GetField("cue").GetValue(burst);
                object Get(string name)=>cue.GetType().GetField(name).GetValue(cue);
                if(!(bool)Get("hit"))Check(Array.IndexOf(owners,(string)Get("from"))>=0,"Stale sustained cast");
            }
        }
        Mesh Sector()=>Array.Find(Edges(),r=>r.GetComponent<MeshFilter>().sharedMesh.name=="Skill sector boundary")
            .GetComponent<MeshFilter>().sharedMesh;
        View(f.opening,"A","local","other");
        var first=Sector();
        View(f.activeA,"A","local","other");
        Check(Sector()==first,"Sector mesh replaced on move");
        if(output!=null)Capture(camera,root,Path.Combine(output,"sustain-A.png"),true);
        View(f.activeE,"E","local","other");
        if(output!=null)Capture(camera,root,Path.Combine(output,"sustain-E.png"),true);
        View(f.doubles,"A","local","other","friend","mirror");
        View(f.interrupted,"A","local","other");
        View(f.hidden,"A","local");
        View(f.revealed,"A","local","other");
        View(f.last,"A","local","other");
        battle.AnimateOperators(f.last.time+.15f);
        var final=Edges();
        Check(final.Length==1 && final[0].GetComponent<MeshFilter>().sharedMesh.name=="Skill aura boundary","Interpolated expiry");
        View(f.sectorEnd,"A","other");
        View(f.expired,"A");
        View(f.replay,"A","local","other");
        View(new Snapshot{winner="E",units=f.replay.units,events=f.replay.events,time=f.replay.time+.1f},"A");
        View(f.replay,"A","local","other");
        Check(Sector()==first,"Sector mesh replaced on seek");
        View(f.early,"A","local");
        View(f.cancelled,"A");
        battle.ResetPresentation();
        View(f.cancelled,"A");
        Check(!Array.Exists(root.GetComponentsInChildren<MeshRenderer>(),IsEffect),"Cancelled cast survived a seek");
        var sheet=Sheet("logos");
        var lengths=Array.ConvertAll(sheet.clips,c=>c.duration);
        var motion=new OperatorMotion();
        int Row(Snapshot s)=>motion.Sample(Array.Find(s.units,u=>u.id=="local"),s.events,s.time,lengths,sheet.attackPoint).row;
        Check(Row(f.early)==5 && Row(f.cancelled)!=5,"Manual cancellation did not stop the cast pose");
        motion.Reset();
        Check(Row(f.cancelled)!=5,"Cancelled cast pose replayed on seek");
        Check(worldError<.011f && screenError<1.5f,$"Moving area error {worldError}, screen {screenError} px");
        battle.SetCameraLock(true);
        Debug.Log($"SKILL_FX_SUSTAIN_PASS views=13 world={worldError:F5} projection900x540={screenError:F3}px");
    }

    static void VerifyLinks(LinkSequence f,string output,Battlefield battle,GameObject root,Camera camera)
    {
        battle.ResetPresentation();
        battle.LookAtGround(0,0);
        var relief=(ArenaRelief)typeof(Battlefield).GetField("relief",Private).GetValue(battle);
        var block=new MaterialPropertyBlock();
        MeshRenderer[] Images(string name)=>Array.FindAll(root.GetComponentsInChildren<MeshRenderer>(),r=>
        {
            if(!IsEffect(r))return false;
            r.GetPropertyBlock(block);
            return block.GetTexture("_MainTex")?.name==name;
        });
        float worldError=0,screenError=0;
        Vector3 Anchor(Unit u)=>new Vector3(u.x,relief.Height(u.x,u.z)+3,u.z);
        Vector3 End(MeshRenderer line,float x)=>line.transform.TransformPoint(new Vector3(x,0,0));
        void Endpoint(Vector3 actual,Vector3 expected)
        {
            worldError=Mathf.Max(worldError,Vector3.Distance(actual,expected));
            Vector2 delta=camera.WorldToViewportPoint(actual)-camera.WorldToViewportPoint(expected);
            screenError=Mathf.Max(screenError,Vector2.Scale(delta,new Vector2(540*camera.aspect,540)).magnitude);
        }
        void View(Snapshot frame,string team,bool casting,params string[] owners)
        {
            battle.Sync(frame,team,team=="A"?"local":"other");
            battle.AnimateOperators(frame.time+.035f);
            var lines=Images("trail_65");
            var casts=Images("logos_1_cast");
            Check(lines.Length==owners.Length,$"Links at {frame.time} found {lines.Length}, expected {owners.Length}");
            Check(casts.Length==(casting?owners.Length:0),"Stale or missing E particles "+frame.time);
            foreach(var id in owners)
            {
                var owner=Array.Find(frame.units,u=>u.id==id);
                var target=Array.Find(frame.units,u=>u.id==(id=="local"?"other":"friend"));
                Check(owner.alive && target.alive && owner.logos195.Eactive && owner.logos195.ETarget==target.id,
                    "Wrong E target "+id);
                var line=Array.Find(lines,r=>Vector3.Distance(End(r,-.5f),Anchor(owner))<.01f);
                Check(line,"E link start "+id);
                Endpoint(End(line,-.5f),Anchor(owner));
                Endpoint(End(line,.5f),Anchor(target));
                line.GetPropertyBlock(block);
                var color=block.GetColor("_Tint");
                var shape=block.GetVector("_Shape");
                Check(owner.team==team?color.b>color.r:color.r>color.b,"Link affiliation "+id);
                Check(shape.x==11 && Mathf.Abs(shape.y-Mathf.Repeat(2*(frame.time+.035f),1))<.0001f,"Link clock");
                if(casting)Check(Array.Exists(casts,r=>Mathf.Abs(r.transform.position.x-owner.x)<.001f &&
                    Mathf.Abs(r.transform.position.z-owner.z)<.001f),"Cast did not follow owner "+id);
            }
        }
        View(f.opening,"A",true,"local","mirror");
        View(f.movingA,"A",true,"local","mirror");
        if(output!=null)Capture(camera,root,Path.Combine(output,"link-A.png"),true,Images("trail_65"));
        View(f.movingE,"E",true,"local","mirror");
        if(output!=null)Capture(camera,root,Path.Combine(output,"link-E.png"),true,Images("trail_65"));
        View(f.late,"A",false,"local","mirror");
        View(f.interrupted,"A",false,"local");
        View(f.last,"A",false,"local");
        battle.AnimateOperators(f.last.time+.15f);
        Check(Images("trail_65").Length==0,"Link survived interpolated expiry");
        View(f.expired,"A",false);
        View(f.replay,"A",true,"local","mirror");
        // A partial team view may still contain the caster's active flag or
        // the earlier event. It must never reconstruct the missing endpoint.
        foreach(string hidden in new[]{"local","other"})
        {
            battle.ResetPresentation();
            View(new Snapshot{time=f.movingA.time,events=f.movingA.events,
                units=Array.FindAll(f.movingA.units,u=>u.id!=hidden)},"A",true,"mirror");
        }
        View(f.opening,"A",true,"local","mirror");
        View(f.cancelled,"A",false);
        battle.ResetPresentation();
        View(f.cancelled,"A",false);
        battle.ResetPresentation();
        View(f.hidden,"A",false);
        battle.ResetPresentation();
        View(f.replay,"A",true,"local","mirror");
        View(new Snapshot{winner="A",time=f.replay.time+.05f,units=f.replay.units,events=f.replay.events},"A",false);
        View(f.replay,"A",true,"local","mirror");
        Check(worldError<.001f && screenError<.05f,$"Link error {worldError}, screen {screenError} px");
        battle.SetCameraLock(true);
        Debug.Log($"SKILL_FX_LINK_PASS views=10 world={worldError:F6} projection900x540={screenError:F4}px");
    }

    static void VerifyEyja(EyjaSequence f,string output,Battlefield battle,GameObject root,Camera camera)
    {
        battle.ResetPresentation();
        battle.LookAtGround(0,0);
        var relief=(ArenaRelief)typeof(Battlefield).GetField("relief",Private).GetValue(battle);
        var art=typeof(Battlefield).GetMethod("UnitArt",BindingFlags.NonPublic|BindingFlags.Static);
        var actors=(IDictionary)typeof(Battlefield).GetField("actors",Private).GetValue(battle);
        var block=new MaterialPropertyBlock();
        float worldError=0,screenError=0;
        MeshRenderer[] Edges()=>Array.FindAll(root.GetComponentsInChildren<MeshRenderer>(),IsBoundary);
        MeshRenderer[] Marks()=>Array.FindAll(root.GetComponentsInChildren<MeshRenderer>(),r=>
        {
            if(!IsEffect(r))return false;
            r.GetPropertyBlock(block);
            return block.GetVector("_Shape").x==12;
        });
        void TeamColor(MeshRenderer renderer,bool hostile)
        {
            renderer.GetPropertyBlock(block);
            var c=block.GetColor("_Tint");
            Check(hostile?c.r>c.b:c.b>c.r,"Eyja team tint");
        }
        void View(Snapshot frame,string team,int count,int impacts=0)
        {
            string self=team=="A"?"local":"other";
            battle.Sync(frame,team,self);
            battle.Sync(frame,team,self);
            battle.AnimateOperators(frame.time+.035f);
            var marks=Marks();
            var edges=Edges();
            Check(marks.Length==count && edges.Length==impacts,
                $"Eyja {team} at {frame.time} marks {marks.Length}/{count}, impacts {edges.Length}/{impacts}");
            if(!string.IsNullOrEmpty(frame.winner))return;
            foreach(var u in frame.units)
            {
                if(!u.alive)continue;
                bool star=u.eyjaSummon149f;
                int slot=star?u.eyjaSlot159F:u.buffs?.eyja2?.t>0?2:u.buffs?.eyja0?.t>0?0:-1;
                if(slot<0)continue;
                if(star)Check(u.kind=="summon" && u.role=="costStar" && actors.Contains(u.id) &&
                    (string)art.Invoke(null,new object[]{u})=="Units/costStar","Missing star actor "+u.id);
                var p=new Vector3(u.x,relief.Height(u.x,u.z)+1.2f,u.z)+camera.transform.right*(star?1.5f:-2.1f);
                var mark=Array.Find(marks,r=>Vector3.Distance(r.transform.position,p)<.001f);
                Check(mark && mark.sortingOrder>8100,"Occluded or missing badge "+u.id);
                TeamColor(mark,u.team!=team);
                float remaining=star?u.expires149f-frame.time:slot==0?u.buffs.eyja0.t:u.buffs.eyja2.t;
                var shape=block.GetVector("_Shape");
                Check(shape.z==slot && block.GetTexture("_MainTex")?.name=="eyja_"+slot &&
                    Mathf.Abs(shape.y-(remaining-.035f)/(slot==2?10:7))<.0001f,"Badge slot or clock "+u.id);
            }
            foreach(var edge in edges)
            {
                var at=edge.transform.position;
                var cast=Array.Find(frame.events,e=>e.type=="skill" && e.slot==1 &&
                    Mathf.Abs(e.x-at.x)<.001f && Mathf.Abs(e.z-at.z)<.001f);
                Check(cast!=null,"E impact left its resolved center");
                TeamColor(edge,Array.Find(frame.units,u=>u.id==cast.from).team!=team);
                Check(edge.sortingOrder>8000 && block.GetVector("_Shape").y*5.4f>=.199f,"Faint E edge");
                var vertices=edge.GetComponent<MeshFilter>().sharedMesh.vertices;
                for(int i=0;i<vertices.Length;i+=2)
                {
                    var a=edge.transform.TransformPoint(vertices[i]);
                    var b=edge.transform.TransformPoint(vertices[(i+2)%vertices.Length]);
                    foreach(var v in new[]{a,(a+b)*.5f})
                    {
                        var offset=new Vector2(v.x-cast.x,v.z-cast.z);
                        worldError=Mathf.Max(worldError,Mathf.Abs(offset.magnitude-5.4f));
                        var q=new Vector2(cast.x,cast.z)+offset.normalized*5.4f;
                        var exact=new Vector3(q.x,relief.Height(q.x,q.y),q.y);
                        Vector2 delta=camera.WorldToViewportPoint(exact)-camera.WorldToViewportPoint(v);
                        screenError=Mathf.Max(screenError,Vector2.Scale(delta,new Vector2(540*camera.aspect,540)).magnitude);
                    }
                }
            }
        }
        View(f.openingA,"A",6,2);
        if(output!=null)Capture(camera,root,Path.Combine(output,"eyja-impact-A.png"),true,Edges());
        View(f.openingE,"E",6,2);
        View(f.moved,"A",6);
        View(f.transition,"A",5);
        View(f.activeA,"A",5);
        if(output!=null)Capture(camera,root,Path.Combine(output,"eyja-marks-A.png"),true,Marks());
        View(f.activeE,"E",5);
        if(output!=null)Capture(camera,root,Path.Combine(output,"eyja-marks-E.png"),true,Marks());
        View(f.last,"A",5);
        battle.AnimateOperators(f.last.time+.15f);
        Check(Marks().Length==1,"Q and E expiry between snapshots");
        View(f.cleared,"A",1);
        foreach(var u in f.last.units)if(u.eyjaSummon149f)Check(!actors.Contains(u.id),"Expired star retained "+u.id);
        View(f.expired,"A",0);
        View(f.replay,"A",5);
        View(new Snapshot{time=f.replay.time+.05f,units=f.replay.units,events=f.replay.events,winner="A"},"A",0);
        View(f.replay,"A",5);
        View(f.replaced,"A",2,1);
        foreach(var r in root.GetComponentsInChildren<MeshRenderer>())
            if(IsEffect(r))
            {
                r.GetPropertyBlock(block);
                Check(block.GetTexture("_MainTex")?.name!="eyja_0_cast","Q cast survived R");
            }
        View(f.defeated,"A",0);
        View(f.hidden,"E",1);
        Check(!actors.Contains("local"),"Hidden owner retained");
        Check(worldError<.004f && screenError<1.5f,$"Eyja E radius error {worldError}, screen {screenError} px");
        battle.SetCameraLock(true);
        Debug.Log($"SKILL_FX_EYJA_PASS views=13 radius=5.4 world={worldError:F5} projection900x540={screenError:F3}px");
    }

    static void VerifyUlpianReturn(UlpianSequence f,string output,Battlefield battle,GameObject root,Camera camera,MatchCatalog catalog)
    {
        battle.ResetPresentation();
        var hero=Array.Find(catalog.heroes,h=>h.id=="ulpian");
        var guide=typeof(LanClient).GetMethod("VisibleSkillGuide",BindingFlags.NonPublic|BindingFlags.Static);
        var send=typeof(LanClient).GetMethod("ReturnOrder",BindingFlags.NonPublic|BindingFlags.Static);
        AimShape Guide(Unit u)=>(AimShape)guide.Invoke(null,new object[]{hero,2,u,"A"});
        BattleOrder Order(Unit u,string team="A")=>(BattleOrder)send.Invoke(null,new object[]{u,team});
        Unit Local(Snapshot frame)=>Array.Find(frame.units,u=>u.id=="local");
        var first=Guide(Local(f.readyA));
        Check(first?.shape=="capsule" && first.range==21.6f && first.radius==3.15f,"Ulpian throw footprint");
        var armed=Local(f.armedA);
        var order=Order(armed);
        Check(Guide(armed)==null && order?.type=="skill" && order.i==2 && order.p?.x==armed.anchor.x &&
            order.p.z==armed.anchor.z && !ReferenceEquals(order.p,armed.anchor),"Return order missed the fixed point");
        var legacy=new Unit{kind="hero",hero="ulpian",team="A",alive=true,anchor=armed.anchor};
        Check(ReferenceEquals(Guide(legacy),hero.aim[2]) && Order(legacy)==null && Order(armed,"E")==null &&
            Order(armed,"all")==null && Order(Local(f.expiredA))==null,"Unexpected return on unscoped point");
        var relief=(ArenaRelief)typeof(Battlefield).GetField("relief",Private).GetValue(battle);
        var block=new MaterialPropertyBlock();
        float world=0,pixels=0;
        void View(Snapshot frame,string team,bool active,bool capture=false)
        {
            bool a=team=="A";
            string id=a?"local":"other";
            battle.LookAtGround(a?-8:2,a?-28:-10);
            battle.Sync(frame,team,id);
            battle.Sync(frame,team,id);
            battle.AnimateOperators(frame.time+.035f);
            var all=root.GetComponentsInChildren<MeshRenderer>();
            var edges=Array.FindAll(all,r=>IsEffect(r) && r.GetComponent<MeshFilter>().sharedMesh.name=="Skill return boundary");
            var icons=Array.FindAll(all,r=>
            {
                if(!IsEffect(r))return false;
                r.GetPropertyBlock(block);
                return block.GetVector("_Shape").x==12 && block.GetTexture("_MainTex")?.name=="ulpian_2";
            });
            Check(edges.Length==(active?1:0) && icons.Length==edges.Length,
                $"Ulpian {team} at {frame.time} edges={edges.Length} icons={icons.Length} expected={active}");
            if(!active)return;
            var p=Array.Find(frame.units,u=>u.id==id).anchor;
            var center=new Vector3(p.x,relief.Height(p.x,p.z),p.z);
            var edge=edges[0];
            edge.GetPropertyBlock(block);
            var tint=block.GetColor("_Tint");
            var mesh=edge.GetComponent<MeshFilter>().sharedMesh;
            Check(tint.b>tint.r && edge.sortingOrder>8000 && icons[0].sortingOrder>edge.sortingOrder &&
                mesh.triangles.Length==16*4*6 && Vector3.Distance(center,edge.transform.position)<.001f &&
                Vector3.Distance(center+Vector3.up*1.2f,icons[0].transform.position)<.001f,"Ulpian return center or style");
            var vertices=mesh.vertices;
            for(int i=0;i<vertices.Length;i+=2)
            {
                var begin=edge.transform.TransformPoint(vertices[i]);
                var end=edge.transform.TransformPoint(vertices[(i+2)%vertices.Length]);
                foreach(var v in new[]{begin,(begin+end)*.5f})
                {
                    var d=new Vector2(v.x-p.x,v.z-p.z);
                    world=Mathf.Max(world,Mathf.Abs(d.magnitude-6.3f));
                    var q=new Vector2(p.x,p.z)+d.normalized*6.3f;
                    var exact=new Vector3(q.x,relief.Height(q.x,q.y),q.y);
                    Vector2 delta=camera.WorldToViewportPoint(exact)-camera.WorldToViewportPoint(v);
                    pixels=Mathf.Max(pixels,Vector2.Scale(delta,new Vector2(540*camera.aspect,540)).magnitude);
                }
            }
            if(capture && output!=null)
                Capture(camera,root,Path.Combine(output,"ulpian-return-"+team+".png"),true,new[]{edge,icons[0]});
        }
        View(f.readyA,"A",false);
        View(f.armedA,"A",true);
        View(f.armedE,"E",true);
        View(f.heldA,"A",true,true);
        View(f.heldE,"E",true,true);
        View(f.returnedE,"E",false);
        View(f.expiredA,"A",false);
        View(f.defeated,"A",false);
        View(f.replay,"A",true);
        View(new Snapshot{time=f.replay.time+.1f,winner="A",units=f.replay.units,events=f.replay.events},"A",false);
        View(f.replay,"A",true);
        Check(world<.004f && pixels<1.5f,$"Ulpian return radius error {world}, screen {pixels} px");
        battle.SetCameraLock(true);
        Debug.Log($"SKILL_FX_ULPIAN_RETURN_PASS views=9 radius=6.3 world={world:F5} projection900x540={pixels:F3}px");
    }

    static void Capture(Camera camera,GameObject root,string path,bool boundaries=false,MeshRenderer[] focus=null)
    {
        const int w=900,h=540;
        var rt=RenderTexture.GetTemporary(w,h,24);
        var prior=RenderTexture.active;
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        var active=focus??Array.FindAll(root.GetComponentsInChildren<MeshRenderer>(),r=>boundaries?IsBoundary(r)||IsCharge(r)||IsSustained(r):IsEffect(r));
        var old=camera.targetTexture;
        float size=camera.orthographicSize;
        try
        {
            camera.targetTexture=rt;
            if(!boundaries)camera.orthographicSize=11;
            camera.Render();
            RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,w,h),0,0);
            tex.Apply();
            File.WriteAllBytes(path,tex.EncodeToPNG());
            var before=tex.GetPixels32();
            foreach(var r in active)r.enabled=false;
            camera.Render();
            RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,w,h),0,0);
            var after=tex.GetPixels32();
            int pixels=0;
            for(int i=0;i<before.Length;i++)
                if(Math.Abs(before[i].r-after[i].r)+Math.Abs(before[i].g-after[i].g)+
                    Math.Abs(before[i].b-after[i].b)>24)pixels++;
            Check(pixels>50,"No visible particles in "+path);
            Debug.Log($"SKILL_FX_SCREEN {Path.GetFileName(path)} changed={pixels}");
        }
        finally
        {
            foreach(var r in active)r.enabled=true;
            camera.targetTexture=old;
            camera.orthographicSize=size;
            RenderTexture.active=prior;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
