using System;
using System.IO;
using System.Linq;
using AshLan;
using UnityEditor.SceneManagement;
using UnityEngine;

// Walk from the fountain and engage a camp through the same orders as the
// training UI. Only the gallery uses an unrestricted spectator snapshot.
public static class NeutralCombatSmoke
{
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("NeutralCombatSmoke.Run requires batch mode");
        string output=ReliefAuthoring.Argument("-reliefEvidence",null);
        bool movie=output!=null && Array.IndexOf(Environment.GetCommandLineArgs(),"-neutralFrames")>=0;
        if(output!=null)Directory.CreateDirectory(output);
        if(movie)Directory.CreateDirectory(Path.Combine(output,"fight"));
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        using var match=new EmbeddedMatch();
        var options=new MatchOptions { map="sanctuary-forest-185",hero="chen",training=true };
        var map=match.Begin(options);
        match.Step(2);
        void Send(BattleOrder order)
        {
            if(!match.Order(JsonUtility.ToJson(order)))throw new InvalidOperationException("Rejected "+order.type+" "+order.action);
        }
        Send(new BattleOrder {type="training176",action="controls",jungle=true});
        Send(new BattleOrder {type="training176",action="level",value=18});
        var live=NeutralSmoke.Activate(match);
        var camera=new GameObject("Neutral combat camera").AddComponent<Camera>();
        camera.farClipPlane=1200;
        var field=new Battlefield(camera,map,Texture2D.whiteTexture);
        if(output!=null)
        {
            live.vision=Array.Empty<WorldEffect>();
            field.Sync(live,"A","local");
            Gallery(output,camera,live);
        }
        var me=live.units.Single(u=>u.id=="local");
        var camp=live.units.Where(u=>u.camp=="wolf").OrderBy(u=>Vector2.Distance(new Vector2(me.x,me.z),new Vector2(u.x,u.z))).First();
        var team=match.Step(1);
        field.Sync(team,"A","local");
        if(GameObject.Find(camp.id))throw new InvalidDataException("Camp revealed through fog");
        Send(new BattleOrder {type="moveTo",x=camp.x,z=camp.z});
        int frame=0;
        bool selected=false,retaliation=false,reward=false,death=false;
        var viewport=new Rect(0,0,1280,720);
        for(int tick=0;tick<900;tick++)
        {
            team=match.Step(1);
            field.Sync(team,"A","local");
            var u=Array.Find(team.units,x=>x.id==camp.id);
            if(u==null)continue;
            if(u.alive && (!selected || tick%36==0))
            {
                var sprite=NeutralSmoke.Visible(u,"wolf");
                var screen=camera.WorldToViewportPoint(sprite.bounds.center);
                if(!selected)
                {
                    field.TouchPoint(viewport,new Vector2(screen.x*viewport.width,(1-screen.y)*viewport.height),
                        "A",false,(p,unit)=>selected=unit?.id==u.id);
                    if(!selected)throw new InvalidDataException("Cannot target wolf sprite");
                }
                Send(new BattleOrder {type="attack",target=u.id,p=new Point {x=u.x,z=u.z}});
            }
            foreach(var e in team.events??Array.Empty<CombatEvent>())
            {
                retaliation|=e.from==u.id && e.type=="hit" && e.to=="local" && e.n>0;
                reward|=e.type=="combatReward1517" && e.killedId==u.id && e.to=="local";
            }
            if(!u.alive && !death)
            {
                death=true;
                NeutralSmoke.Visible(u,"wolf");
            }
            if(movie && (frame>0 || u.hp<u.maxHp))
            {
                // Observer camera only. Use the unmodified team view and its fog.
                var hero=team.units.Single(x=>x.id=="local");
                var center=new Vector3((hero.x+camp.x)*.5f,0,(hero.z+camp.z)*.5f);
                SaveFrame(camera,center,10,Path.Combine(output,"fight"),frame++);
            }
            if(death && !GameObject.Find(u.id))break;
        }
        if(!selected || !retaliation || !reward || !death || GameObject.Find(camp.id))
            throw new InvalidDataException($"Camp fight failed. Selected {selected}, hit {retaliation}, reward {reward}, death {death}");
        Send(new BattleOrder {type="training176",action="respawnJungle"});
        var again=match.Step(2);
        field.Sync(again,"A","local");
        var revived=again.units.Single(u=>u.id==camp.id);
        if(!revived.alive || revived.spawnVersion163<=camp.spawnVersion163)throw new InvalidDataException("Camp did not respawn");
        NeutralSmoke.Visible(revived,"wolf");
        Debug.Log($"NEUTRAL_COMBAT_PASS target={camp.id} version={revived.spawnVersion163} fog, pick, hit, reward, death, respawn frames={frame}");

        foreach(var epic in new[]{"dragon","baron"})
        {
            // Start each approach with the same hero at the fountain. The boss
            // roll, path, projectile and native cast all come from the live core.
            match.Begin(options);
            match.Step(2);
            Send(new BattleOrder {type="training176",action="controls",jungle=true});
            Send(new BattleOrder {type="training176",action="level",value=18});
            var target=NeutralSmoke.Activate(match).units.Single(x=>x.epic163==epic);
            field.ResetPresentation();
            Send(new BattleOrder {type="moveTo",x=target.x,z=target.z});
            bool ordered=false,effect=false,damage=false;
            var folder=movie?Directory.CreateDirectory(Path.Combine(output,epic)).FullName:null;
            frame=0;
            for(int tick=0;tick<1100;tick++)
            {
                team=match.Step(1);
                field.Sync(team,"A","local");
                var u=Array.Find(team.units,x=>x.id==target.id);
                if(u==null || !u.alive)continue;
                if(!ordered || tick%36==0)
                {
                    NeutralSmoke.Visible(u,target.role);
                    Send(new BattleOrder {type="attack",target=u.id,p=new Point {x=u.x,z=u.z}});
                    ordered=true;
                }
                effect|=epic=="dragon" ? team.jungle163?.shots?.Any(s=>s.owner==u.id && s.element==u.element163)==true :
                    u.nativeCast170?.seq>0 && u.nativeCast170.role==u.role && team.time<u.nativeCast170.end;
                damage|=team.events?.Any(e=>e.from==u.id && e.type=="hit" && e.to=="local" && e.n>0)==true;
                if(movie && frame<100 && (frame>0 || u.hp<u.maxHp))
                    SaveFrame(camera,new Vector3(target.x,0,target.z),16,folder,frame++);
                if(effect && damage && (!movie || frame==100))break;
            }
            if(!effect || !damage)throw new InvalidDataException($"{target.role} encounter failed. Effect {effect}, hit {damage}");
            Debug.Log($"NEUTRAL_BOSS_PASS {target.role} effect, hit frames={frame}");
        }
    }

    static void SaveFrame(Camera camera,Vector3 center,float size,string folder,int frame)
    {
        var image=new Texture2D(960,540,TextureFormat.RGB24,false);
        try
        {
            Render(camera,image,center,size,0,0,image.width,image.height);
            File.WriteAllBytes(Path.Combine(folder,frame.ToString("D4")+".png"),image.EncodeToPNG());
        }
        finally {UnityEngine.Object.DestroyImmediate(image);}
    }

    static void Gallery(string output,Camera camera,Snapshot sample)
    {
        const int w=448,h=284,gap=4;
        var sheet=new Texture2D(3*w+2*gap,3*h+2*gap,TextureFormat.RGB24,false);
        try
        {
            string[] order={"wolf","red","golem","raptor","blue","gromp","dragon","duck163","baron"};
            for(int i=0;i<order.Length;i++)
            {
                var u=sample.units.First(x=>x.camp==order[i] || x.role==order[i] || x.epic163==order[i]);
                string key=string.IsNullOrEmpty(u.role)?u.camp:u.role;
                var art=NeutralSmoke.Visible(u,key);
                var foot=art.transform.position;
                float size=string.IsNullOrEmpty(u.epic163)?6.8f:11;
                Render(camera,sheet,foot,size,(i%3)*(w+gap),(2-i/3)*(h+gap),w,h);
            }
            File.WriteAllBytes(Path.Combine(output,"camp-gallery.png"),sheet.EncodeToPNG());
        }
        finally { UnityEngine.Object.DestroyImmediate(sheet); }
    }

    static void Render(Camera camera,Texture2D output,Vector3 foot,float size,int x,int y,int w,int h)
    {
        var previous=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
        try
        {
            camera.targetTexture=rt;
            camera.orthographicSize=size;
            camera.transform.position=foot-camera.transform.forward*300+camera.transform.up*(size*.48f);
            camera.Render();
            RenderTexture.active=rt;
            output.ReadPixels(new Rect(0,0,w,h),x,y,false);
        }
        finally
        {
            camera.targetTexture=null;
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(rt);
        }
    }
}
