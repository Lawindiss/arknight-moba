#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace AshLan
{
    // Opt-in only. The fixture stages a fight with the real rules and records
    // the resulting frames. No match, settings or replay files are saved here.
    public sealed class TeamfightSmoke : MonoBehaviour
    {
        [Serializable] public sealed class Asset { public string name,sha256; }
        [Serializable] public sealed class Cast { public string id,team,hero; public int slot; }
        [Serializable] public sealed class Fixture
        {
            public int seed;
            public Asset[] assets;
            public Cast[] casts;
            public Snapshot openingA,openingE,hiddenA,hiddenE,sustainedA,sustainedE,expiredA,expiredE;
            public Snapshot replayA,replayE,replayHiddenA,replayHiddenE;
            public string replayMeta;
            public string[] replayChunks;
        }
        [Serializable] internal sealed class Input { public Fixture fight; }

        internal static void Require(bool ok,string reason)
        {
            if(!ok)throw new InvalidDataException("Teamfight: "+reason);
        }

        internal Action paint;
        internal Exception error;
        internal int repaints;

        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint || paint==null)return;
            try { paint();repaints++; }
            catch(Exception ex){error=ex;paint=null;}
        }
    }

    public sealed partial class Battlefield
    {
        // Inspect the meshes placed by the production renderer. Both persistent
        // fields have the same center, so identify each by its outer radius.
        internal void VerifyResetPlates()
        {
            foreach(var actor in actors.Values)
                TeamfightSmoke.Require(!actor.hudStacked,"stale stacked plate after replay seek");
        }

        public int VerifyTeamfightEffects(string stage,string team,bool clear=false)
        {
            var properties=new MaterialPropertyBlock();
            int active=0,allocated=0,fields=0,charges=0;
            float world=0,pixels=0;
            var matched=new HashSet<string>();
            string hidden=team=="A"?"e4":"a4";
            bool fogged=!actors.ContainsKey(hidden);
            var hiddenAtlas=team=="A"?"mlynar_2_":"exusiai_2_";
            foreach(var r in scene.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(r.name!="Skill effect" && r.name!="Viviana effect")continue;
                allocated++;
                if(!r.enabled || !r.gameObject.activeInHierarchy)continue;
                active++;
                r.GetPropertyBlock(properties);
                var tex=properties.GetTexture("_MainTex");
                if(fogged && tex!=null)
                    TeamfightSmoke.Require(!tex.name.StartsWith(hiddenAtlas,StringComparison.Ordinal),stage+" hidden caster texture");
                var mesh=r.GetComponent<MeshFilter>().sharedMesh;
                bool charge=mesh.name=="Skill charge boundary";
                if(!charge && mesh.name!="Skill field boundary")continue;
                var vertices=mesh.vertices;
                TeamfightSmoke.Require(vertices.Length>=192,stage+" edge samples");
                float x,z,radius;
                string owner;
                if(charge)
                {
                    var state=actors["e2"].unit.viviana196.rCharge;
                    var target=actors[state.target].unit;
                    x=target.x;z=target.z;owner="e2";
                    radius=4+3*Mathf.InverseLerp(state.min,state.max,state.elapsed);
                    charges++;
                }
                else
                {
                    var edge=r.transform.TransformPoint(vertices[0])-r.transform.position;
                    var distance=new Vector2(edge.x,edge.z).magnitude;
                    var f=Array.Find(current.fields23,v=>Mathf.Abs(v.r-distance)<.01f);
                    TeamfightSmoke.Require(f!=null && matched.Add(f.id),stage+" missing or duplicate field");
                    x=f.x;z=f.z;radius=f.r;owner=f.owner;
                    fields++;
                }
                var color=properties.GetColor("_Tint");
                bool hostile=actors[owner].unit.team!=team;
                TeamfightSmoke.Require(color.a>.8f && (hostile?color.r>color.b:color.b>color.r),stage+" edge color "+owner);
                for(int i=0;i<vertices.Length;i+=2)
                {
                    var a=r.transform.TransformPoint(vertices[i]);
                    var b=r.transform.TransformPoint(vertices[(i+2)%vertices.Length]);
                    for(int sample=0;sample<2;sample++)
                    {
                        var p=sample==0?a:(a+b)*.5f;
                        var delta=new Vector2(p.x-x,p.z-z);
                        world=Mathf.Max(world,Mathf.Abs(delta.magnitude-radius));
                        var exact=delta.normalized*radius+new Vector2(x,z);
                        var ground=new Vector3(exact.x,Height(exact.x,exact.y),exact.y);
                        Vector2 offset=camera.WorldToScreenPoint(p)-camera.WorldToScreenPoint(ground);
                        pixels=Mathf.Max(pixels,offset.magnitude);
                    }
                }
            }
            int expected=clear?0:Array.FindAll(current.fields23,f=>f.start<=current.time && current.time<f.end).Length;
            TeamfightSmoke.Require(fields==expected && charges==(clear?0:1),stage+" fields/charges "+fields+"/"+charges);
            TeamfightSmoke.Require(clear?active==0:active>fields+charges,stage+" active effects "+active);
            TeamfightSmoke.Require(world<.011f && pixels<Mathf.Max(1.5f,camera.pixelHeight/900f),stage+" edge projection");
            Debug.Log($"TEAMFIGHT_FX stage={stage} team={team} active={active} pool={allocated} fields={fields} charges={charges} world={world:F5} pixels={pixels:F3}");
            return allocated;
        }

#if UNITY_STANDALONE_WIN
        internal void VerifyTeamfightHud(string team,string self,int expected,Rect area,Rect dock,Rect mini,Texture2D screen)
        {
            TeamfightSmoke.Require(CameraLocked && !Overview && Mathf.Approximately(CameraScale,.82f),"normal camera");
            if(expected==0)return;
            int heroes=0;
            var occupied=new List<Rect>{dock,mini};
            foreach(var plate in hudPlates)
            {
                var unit=plate.actor.unit;
                if(unit.kind!="hero")continue;
                var r=plate.bounds;
                TeamfightSmoke.Require(r.width>0 && area.Contains(r.center) && !occupied.Exists(o=>o.Overlaps(r)),
                    "HUD plate missing/covered "+unit.id);
                occupied.Add(r);
                Color accent=unit.id==self?HudSelf:unit.team==team?HudFriend:HudFoe;
                TeamfightSmoke.Require(plate.accent==accent && plate.health==Mathf.CeilToInt(unit.hp),"HUD team/health "+unit.id);
                // Sample both meters after all nameplates and damage numbers have drawn.
                // Check a short span so a health divider cannot mask the sampled pixel.
                HeroMeters(plate,hudStyleScale,out var badge,out var health,out var mana);
                TeamfightSmoke.Require(badge.width>0 && health.height>mana.height && mana.height>0 &&
                    mana.yMin>health.yMax && badge.xMax<health.xMin,"hero meter layout "+unit.id);
                bool HasFill(Rect bar,float ratio,Color tint)
                {
                    int y=screen.height-1-Mathf.FloorToInt((bar.y+bar.height*.61f)*screen.height/area.height);
                    int start=Mathf.CeilToInt((bar.x+2)*screen.width/area.width);
                    int end=Mathf.FloorToInt((bar.x+bar.width*ratio*.85f)*screen.width/area.width);
                    for(int x=start;x<end;x++)
                    {
                        var pixel=screen.GetPixel(x,y);
                        bool Close(Color c)=>Mathf.Abs(c.r-pixel.r)+Mathf.Abs(c.g-pixel.g)+Mathf.Abs(c.b-pixel.b)<.19f;
                        if(Close(tint) || Close(tint.gamma) || Close(tint.linear))return true;
                    }
                    return false;
                }
                TeamfightSmoke.Require(HasFill(health,unit.hp/unit.maxHp,accent),"health pixels "+unit.id);
                TeamfightSmoke.Require(HasFill(mana,unit.mp/unit.maxMp,HudMana),"energy pixels "+unit.id);
                heroes++;
            }
            TeamfightSmoke.Require(heroes==expected,"hero labels "+heroes+" expected "+expected);
            if(expected==10)
            {
                var hit=Array.Find(current.events,e=>e.type=="hit" && e.from=="local" && e.to=="other");
                TeamfightSmoke.Require(hit!=null && hit.n>0 && hudHits.TryGetValue("other",out var burst) &&
                    burst.personal && Mathf.Approximately(hit.n,burst.damage),"damage aggregated twice or missing");
                int placed=2; // Minimap and bottom dock.
                foreach(var plate in hudPlates)if(plate.bounds.width>0)placed++;
                TeamfightSmoke.Require(occupiedHud.Count>placed,"no space for damage text");
            }
            else TeamfightSmoke.Require(!actors.ContainsKey(team=="A"?"e4":"a4"),"hidden enemy actor");
        }
#endif
    }

#if UNITY_STANDALONE_WIN
    public sealed partial class LanClient
    {
        static void CheckTeamfightAssets(TeamfightSmoke.Fixture f)
        {
            TeamfightSmoke.Require(f?.casts?.Length==10 && f.seed==42205 && f.replayChunks?.Length==2,"fixture/seed");
            using var digest=System.Security.Cryptography.SHA256.Create();
            foreach(var file in new[]{"Match/Core.bytes","Match/Draft.bytes","Match/Studio.bytes","LocalMatch.js.txt","Match/Config.bytes"})
            {
                string name=file.Substring(0,file.LastIndexOf('.'));
                var bytes=Resources.Load<TextAsset>(name).bytes;
                var hash=BitConverter.ToString(digest.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
                TeamfightSmoke.Require(Array.Find(f.assets,a=>a.name==file)?.sha256==hash,"resource mismatch "+file);
                Debug.Log($"TEAMFIGHT_RESOURCE {file} sha256={hash}");
            }
        }

        static void CompareTeamfightFrames(Snapshot live,Snapshot replay,bool opening)
        {
            TeamfightSmoke.Require(replay!=null && Mathf.Approximately(live.time,replay.time) &&
                live.units.Length==replay.units.Length && live.fields23.Length==replay.fields23.Length &&
                live.vision.Length==replay.vision.Length,"replay time, visibility or fields");
            foreach(var u in live.units)
            {
                if(u.kind!="hero")continue;
                var p=Array.Find(replay.units,v=>v.id==u.id);
                TeamfightSmoke.Require(p!=null && p.hero==u.hero && p.team==u.team && p.alive==u.alive &&
                    Mathf.Approximately(p.x,u.x) && Mathf.Approximately(p.z,u.z) && Mathf.Approximately(p.hp,u.hp),
                    "replay unit "+u.id);
            }
            if(!opening)return;
            TeamfightSmoke.Require(live.events.Length==replay.events.Length,"replay opening event count");
            foreach(var e in live.events)
            {
                var p=Array.Find(replay.events,v=>v.id==e.id);
                TeamfightSmoke.Require(p!=null && p.type==e.type && p.from==e.from && p.to==e.to &&
                    Mathf.Approximately(p.n,e.n),"replay event "+e.id);
            }
        }

        // Compare the finished framebuffer, including HUD and minimap, on a
        // fixed grid. Small sprite pose or hover changes may affect a few cells.
        static Color32[] TeamfightPixels(Texture2D screen,Color32[] live,string stage)
        {
            const int columns=160,rows=90;
            int changed=0;
            var samples=live??new Color32[columns*rows];
            for(int i=0;i<samples.Length;i++)
            {
                Color32 pixel=screen.GetPixel((i%columns*2+1)*screen.width/(columns*2),(i/columns*2+1)*screen.height/(rows*2));
                if(live==null){samples[i]=pixel;continue;}
                var p=live[i];
                if(Math.Abs(pixel.r-p.r)+Math.Abs(pixel.g-p.g)+Math.Abs(pixel.b-p.b)>32)changed++;
            }
            if(live!=null)
            {
                Debug.Log($"TEAMFIGHT_PIXELS stage={stage} changed={changed} samples={samples.Length}");
                TeamfightSmoke.Require(changed<samples.Length*.02f,"large replay difference "+stage);
            }
            return samples;
        }

        IEnumerator ExerciseTeamfight(string file,string folder)
        {
            // Disable regular input and persistence. Coroutines, including the
            // front-end asset loader, continue on a disabled MonoBehaviour.
            enabled=false;
            float deadline=Time.realtimeSinceStartup+60;
            while(!frontReady && loadFailure==null && Time.realtimeSinceStartup<deadline)yield return null;
            SimulationCheck(frontReady,"front end "+loadFailure);
            var f=JsonUtility.FromJson<TeamfightSmoke.Input>(File.ReadAllText(file)).fight;
            CheckTeamfightAssets(f);
            controlScheme="lol";
            options.training=options.trial=options.record=options.draft=false;
            options.map="sanctuary-forest-185";
            localMatch=new EmbeddedMatch(true,false,matchSettings);
            activeMap=localMatch.Map(options.map);
            OpenBattlefield(activeMap);
            battlefield.SetCameraLock(true);
            battlefield.SetCameraScale(.82f);
            var area=new Rect(0,0,Screen.width/InterfaceScale,Screen.height/InterfaceScale);
            var mini=MiniRect(area);
            var dock=BattleDock(area);
            var icons=new List<ResourceRequest>();
            foreach(var cast in f.casts)
                if(cast.id=="local" || cast.id=="other")media.QueueDockIcons(icons,cast.hero,options.summons);
            foreach(var request in icons)yield return request;
            var hud=gameObject.AddComponent<TeamfightSmoke>();
            string self="local";
            hud.paint=()=>{
                GUI.matrix=Matrix4x4.Scale(new Vector3(InterfaceScale,InterfaceScale,1));
                if(interfaceFont!=null)GUI.skin.font=interfaceFont;
                PrepareBattleStyles();
                var me=Array.Find(localView.units,u=>u.id==self);
                battlefield.Overlay(area,options.team,self,null,false,null,null,false,dock,mini);
                DrawBattleDock(dock,me,BattleHero(me.hero));
            };
            Directory.CreateDirectory(folder);
            var screen=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            var end=new WaitForEndOfFrame();
            int frames=0,peak=0;
            var samples=new Color32[8][];
            float previousScale=Time.timeScale;
            try
            {
                // Freeze only the wall-clock-driven river shader (_Time.y).
                // Both passes still advance poses from the original snapshot times.
                Time.timeScale=0;
                localView=f.openingA;
                battlefield.Sync(localView,"A",self);
                for(int i=0;i<72;i++)
                {
                    battlefield.AnimateOperators(localView.time+(i%2==0?.04f:.05f));
                    yield return null;
                }
                if(hud.error!=null)throw hud.error;
                foreach(bool replay in new[]{false,true})
                foreach(string team in new[]{"A","E"})
                {
                    bool ally=team=="A";
                    options.team=team;
                    self=ally?"local":"other";
                    var views=ally?new[]{f.openingA,f.hiddenA,f.sustainedA,f.expiredA}:new[]{f.openingE,f.hiddenE,f.sustainedE,f.expiredE};
                    if(replay)
                    {
                        var map=localMatch.OpenReplay(f.replayMeta);
                        SimulationCheck(map.id==activeMap.id,"replay map");
                        localMatch.ReadChunk(f.replayChunks[0]);
                    }
                    battlefield.ResetPresentation();
                    battlefield.VerifyResetPlates();
                    for(int i=0;i<views.Length;i++)
                    {
                        var live=views[i];
                        string phase=i==0?"opening":i==1?"fog":i==2?"fields":"expired";
                        string stage=(replay?"replay-":"live-")+team+"-"+phase;
                        if(replay && i==3)localMatch.ReadChunk(f.replayChunks[1]);
                        localView=replay?localMatch.ReplayFrame(live.time,team):live;
                        if(replay)CompareTeamfightFrames(live,localView,i==0);
                        int before=hud.repaints;
                        battlefield.Sync(localView,team,self);
                        battlefield.Sync(localView,team,self);
                        battlefield.AnimateOperators(localView.time+.035f);
                        yield return null;
                        yield return end;
                        if(hud.error!=null)throw hud.error;
                        SimulationCheck(hud.repaints>before,"no HUD repaint");
                        screen.ReadPixels(new Rect(0,0,screen.width,screen.height),0,0);
                        screen.Apply();
                        File.WriteAllBytes(Path.Combine(folder,"teamfight-"+stage+".png"),screen.EncodeToPNG());
                        int count=i==0?10:i==3?0:8;
                        battlefield.VerifyTeamfightHud(team,self,count,area,dock,mini,screen);
                        int index=frames%8;
                        samples[index]=TeamfightPixels(screen,samples[index],stage);
                        int slots=battlefield.VerifyTeamfightEffects(stage,team,i==3);
                        if(!replay)peak=Math.Max(peak,slots);
                        else SimulationCheck(slots<=peak,"effect pool grew on replay seek");
                        frames++;
                    }
                }
                Debug.Log($"TEAMFIGHT_SMOKE_PASS seed={f.seed} staged=10 live=8 replay=8 frames={frames} size={screen.width}x{screen.height} pool={peak}");
            }
            finally
            {
                Time.timeScale=previousScale;
                hud.paint=null;
                Destroy(hud);
                Destroy(screen);
            }
        }
    }
#endif
}
#endif
