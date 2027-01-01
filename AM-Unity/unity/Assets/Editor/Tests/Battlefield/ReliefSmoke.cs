using System;
using System.IO;
using AshLan;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Batch-only because this check opens a fresh scene for each shipped map.
public static class ReliefSmoke
{
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run with -batchmode -executeMethod ReliefSmoke.Run");
        string output = ReliefAuthoring.Argument("-reliefEvidence",null);
        if (output!=null) Directory.CreateDirectory(output);
        foreach (string id in ReliefAuthoring.Maps)
        {
            if(ReliefAuthoring.Argument("-reliefMap",id)!=id)continue;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            using (var match=new EmbeddedMatch())
            {
                var data=match.Begin(new MatchOptions {map=id,training=output!=null && id=="sanctuary-forest-185"});
                var view=match.Step(2);
                var camera=new GameObject("Battle Camera").AddComponent<Camera>();
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color(.076f,.104f,.103f);
                camera.farClipPlane=1200;
                var battle=new Battlefield(camera,data,Texture2D.whiteTexture);
                battle.Overview=true;
                battle.Sync(view,"A","local");
                var relief=UnityEngine.Object.FindObjectOfType<ArenaRelief>();
                Physics.SyncTransforms();
                if (relief==null || relief.tiles.Length!=16 || Mathf.Abs(relief.halfX-data.halfX)>.01f || Mathf.Abs(relief.halfZ-data.halfZ)>.01f)
                    throw new InvalidDataException(id+" terrain assembly");
                float lo=100, hi=-100, error=0;
                for (int j=0;j<=40;j++)
                for (int i=0;i<=40;i++)
                {
                    float x=relief.halfX*(i-20)/20.04f, z=relief.halfZ*(j-20)/20.04f;
                    float h=relief.Height(x,z);
                    var ray=new Ray(new Vector3(x,55,z),Vector3.down);
                    if (!relief.Pick(ray,out var p)) throw new InvalidDataException(id+" missing collider at "+x+", "+z);
                    lo=Mathf.Min(lo,h); hi=Mathf.Max(hi,h); error=Mathf.Max(error,Mathf.Abs(p.y-h));
                }
                if (lo>=-.10f || lo<-.30f || hi<.40f || hi>1.0f || error>.01f || relief.transform.Find("Cloisters").childCount<8) throw new InvalidDataException(id+" invalid height range or collider deviation "+error);
                VerifyObliquePicks(relief);
                VerifyFollowCamera(battle,camera,relief,view);
                if(id=="sanctuary-forest-185")
                {
                    VerifyTwinMoon(relief,data);
                    VerifyDistricts(relief);
                }
                var landmarks=relief.transform.Find("Landmarks");
                var source=ReliefAuthoring.Argument("-reliefSourceRoot",Path.GetFullPath(Path.Combine(Application.dataPath,"../..")));
                var plan=CityLandmarkAuthoring.ReadPlan(source,id);
                if(landmarks==null || landmarks.GetComponentsInChildren<Collider>().Length!=0)
                    throw new InvalidDataException(id+" landmarks interfere with ground picking");
                foreach(var site in plan.items)
                {
                    var item=landmarks.Find("Landmark-"+site.id);
                    if(item==null || !item.gameObject.activeInHierarchy) throw new InvalidDataException(id+" missing "+site.id);
                    var mesh=item.GetComponent<MeshFilter>().sharedMesh;
                    if(mesh==null || mesh.name!=site.kind || mesh.vertexCount<100 ||
                        Vector3.Distance(item.position,new Vector3(site.x,relief.Height(site.x,site.z),site.z))>.02f)
                        throw new InvalidDataException(id+" invalid landmark "+site.id);
                }
                if (output!=null)
                {
                    foreach(var team in new[]{"A","E"})
                    {
                        var hero=Array.Find(view.units,u=>u.team==team && u.kind=="hero");
                        if(hero!=null)
                            Capture(camera,output,id+"-arrival-"+team,new Vector3(hero.x,relief.Height(hero.x,hero.z),hero.z),56,0,25,1200,720);
                    }
                    // Art review uses full visibility. The first sync above exercises team fog.
                    view.vision=Array.Empty<WorldEffect>();
                    view.time+=1;
                    battle.Sync(view,"A","local");
                    if(id=="sanctuary-forest-185")
                    {
                        var encounter=NeutralSmoke.Activate(match);
                        encounter.vision=Array.Empty<WorldEffect>();
                        battle.Sync(encounter,"A","local");
                        var dragon=Array.Find(encounter.units,u=>u.epic163=="dragon");
                        var baron=Array.Find(encounter.units,u=>u.epic163=="baron");
                        var dragonArt=NeutralSmoke.Visible(dragon,dragon.role);
                        var baronArt=NeutralSmoke.Visible(baron,baron.role);
                        Capture(camera,output,id+"-upper-bank",new Vector3(dragon.x-7,1,dragon.z-7),56,-4,29,1240,800,dragonArt);
                        var focus=new Vector3(dragon.x,1,dragon.z);
                        Capture(camera,output,id+"-dragon-court",focus,56,0,18,1440,960,dragonArt);
                        Capture(camera,output,id+"-dragon-gate",focus,34,38,16,1440,900,dragonArt);
                        Capture(camera,output,id+"-lower-bank",new Vector3(baron.x+7,1,baron.z+7),56,4,29,1240,800,baronArt);
                        Capture(camera,output,id+"-crossing",Vector3.zero,62,0,30,1240,800);
                        Capture(camera,output,id+"-alcove",new Vector3(-103,0,103),56,0,40,1440,960);
                        Capture(camera,output,id+"-alcove-south",new Vector3(103,0,-103),56,0,40,1440,960);
                        Capture(camera,output,id+"-confluence",new Vector3(-67,0,62),59,0,47,1440,960);
                        Capture(camera,output,id+"-blue-jungle",new Vector3(5,0,80),56,0,36,1440,960);
                        Capture(camera,output,id+"-plaza",new Vector3(-106,0,-106),58,0,43,1450,960);
                        Capture(camera,output,id+"-belfry",new Vector3(-110,3,138),32,-10,11,1400,780);
                        Capture(camera,output,id+"-arcade",new Vector3(-55,2,130),45,0,16,1440,850);
                        Capture(camera,output,id+"-rotunda",new Vector3(-61,2,-41),38,-15,11,1440,850);
                        Capture(camera,output,id+"-quay",new Vector3(-59,1,46),48,12,25,1480,880);
                        Capture(camera,output,id+"-riverfront",Vector3.zero,62,0,data.halfZ*.99f,1500,1350);
                    }
                    CaptureDistrict(camera,output,id+"-chapel-quarter",landmarks,plan,"RoseChapel",id=="sanctuary-forest-185"?"CakeKiosk":"VotivePavilion",31,-12);
                    CaptureDistrict(camera,output,id+"-market",landmarks,plan,"GelatoCart","CakeKiosk",30,9);
                    Capture(camera,output,id+"-overview",Vector3.zero,62,0,data.halfZ*1.04f,1920,1760);
                    if(id=="sanctuary-forest-185")
                    {
                        Capture(camera,output,id+"-atlas",Vector3.zero,56,0,data.halfZ*.878f,2048,1694);
                        Capture(camera,output,id+"-woodland",new Vector3(-65,1,-26),52,0,42,1400,1040);
                    }
                    Capture(camera,output,id+"-jungle",new Vector3(-.29f*data.halfX,2,-.10f*data.halfZ),36,18,17,1152,700);
                }
                Debug.Log("RELIEF_VERIFIED "+id+" landmarks="+plan.items.Length+" units="+view.units.Length+" rays=1681 height="+lo+".."+hi+" maxError="+error);
            }
        }
    }

    static void VerifyObliquePicks(ArenaRelief relief)
    {
        // Include exact tile seams, points on either side and off-map misses.
        int count=0;
        foreach(var angle in new[]{Quaternion.Euler(56,0,0),Quaternion.Euler(24,39,0),Quaternion.Euler(12,-77,0)})
        for(int j=-2;j<=2;j++)
        for(int i=-2;i<=2;i++)
        foreach(float offset in new[]{-1f,-.01f,0,.01f,1})
        {
            var p=new Vector3(i*relief.halfX*.5f+offset,0,j*relief.halfZ*.5f-offset);
            var direction=angle*Vector3.forward;
            var ray=new Ray(p-direction*220,direction);
            float closest=float.PositiveInfinity;
            foreach(var tile in relief.tiles)
                if(tile.Raycast(ray,out var hit,closest))closest=hit.distance;
            bool found=relief.Pick(ray,out var actual);
            bool expected=!float.IsInfinity(closest);
            if(found!=expected || found && Vector3.Distance(actual,ray.GetPoint(closest))>.001f)
                throw new InvalidDataException("Tile filter changed a ground hit at "+p);
            count++;
        }
        Debug.Log("RELIEF_OBLIQUE_PASS rays="+count);
    }

    static void VerifyTwinMoon(ArenaRelief relief, MapData map)
    {
        var art=relief.GetComponentInParent<ArenaArt>();
        var chart=Resources.Load<Texture2D>("Relief/"+map.id+"/Minimap");
        if(!chart || chart.width!=512 || chart.height!=512 || chart.wrapMode!=TextureWrapMode.Clamp)
            throw new InvalidDataException("Missing tactical terrain");
        var vertices=relief.transform.Find("Paving/Inlay-Boss-Sanctums").GetComponent<MeshFilter>().sharedMesh.vertices;
        var layout=Newtonsoft.Json.Linq.JObject.Parse(Resources.Load<TextAsset>("Match/TwinMoon").text);
        var camps=(Newtonsoft.Json.Linq.JArray)layout["camps"];
        if(camps.Count!=12)throw new InvalidDataException("Expected 12 jungle camps");
        foreach(var site in camps)
        {
            var center=new Vector2((float)site["x"],(float)site["z"]);
            int quadrants=0;
            foreach(var v in vertices)
            {
                var d=new Vector2(v.x,v.z)-center;
                if(d.sqrMagnitude>36 || d.sqrMagnitude<9)continue;
                if(Mathf.Abs(v.y-relief.Height(v.x,v.z)-.028f)>.015f)
                    throw new InvalidDataException("Floating camp pavement "+center);
                quadrants|=1<<((d.x>0?1:0)+(d.y>0?2:0));
            }
            if(quadrants!=15)throw new InvalidDataException("Missing camp inlay "+center);
        }
        Debug.Log("SANCTUARY_MINIMAP_PASS camps="+camps.Count);
        if(map.unityJungle!=MapData.SanctuaryLayout || map.lanes.Length!=3 || map.brushes.Length!=24)
            throw new InvalidDataException("Missing Twin Moon layout");
        // Counts alone cannot catch stale masks after a layout change.
        // Check that the grass and the two flank inlays actually moved too.
        var plantings=relief.transform.Find("Brush").GetComponentsInChildren<MeshFilter>();
        var plots=Array.ConvertAll(plantings,filter=>filter.sharedMesh.vertices);
        foreach(var bed in map.brushes)
        {
            bool Near(Vector3 v)=>(v.x-bed.x)*(v.x-bed.x)+(v.z-bed.z)*(v.z-bed.z)<1.5f*1.5f;
            if(!Array.Exists(plots,plot=>Array.Exists(plot,Near)))
                throw new InvalidDataException("Missing brush at "+bed.x+", "+bed.z);
        }
        int flanks=0;
        foreach(var wall in layout["walls23"])
        {
            if(!(wall["layout185"]?["flank"] is Newtonsoft.Json.Linq.JArray route))continue;
            var turn=route[route.Count/2];
            var p=new Vector2((float)turn["x"],(float)turn["z"]);
            if(!Array.Exists(vertices,v=>(new Vector2(v.x,v.z)-p).sqrMagnitude<1.1f))
                throw new InvalidDataException("Missing flank inlay at "+p);
            flanks++;
        }
        if(flanks!=2)throw new InvalidDataException("Missing side lane flank");
        Debug.Log("SANCTUARY_FLANKS_PASS flanks="+flanks+" beds="+map.brushes.Length);
        void CheckMarker(string key,MapSite site)
        {
            var image=art.Structure(key);
            var p=new Vector3(site.x,relief.Height(site.x,site.z),site.z);
            if(!image || !image.sprite || Vector3.Distance(image.transform.localPosition,p)>.01f)
                throw new InvalidDataException("Misplaced prefab marker "+key);
        }
        foreach(var team in new[]{"A","E"})
        {
            var towers=team=="A"?map.towersA:map.towersE;
            if(towers.Length!=11)throw new InvalidDataException("Wrong tower count "+team);
            CheckMarker("base"+team,team=="A"?map.allyBase:map.enemyBase);
            for(int i=0;i<towers.Length;i++)CheckMarker("tower"+team+i,towers[i]);
        }
        foreach(var lane in map.lanes)
        {
            var route=art.transform.Find("Lanes/"+lane.id).GetComponent<ArenaLane>();
            if(route.waypoints.Length!=lane.points.Length)throw new InvalidDataException(lane.id+" length");
            for(int i=0;i<lane.points.Length;i++)
            {
                var a=route.waypoints[i]; var b=lane.points[i];
                if(Mathf.Abs(a.x-b.x)>.01f || Mathf.Abs(a.z-b.z)>.01f)
                    throw new InvalidDataException(lane.id+" waypoint "+i);
            }
        }
        Debug.Log("TWIN_MOON_MARKERS_PASS towers=22 bases=2 lanes=3 brush="+map.brushes.Length);
    }

    static void VerifyDistricts(ArenaRelief relief)
    {
        var surface=relief.transform.Find("Ground").GetComponentInChildren<MeshRenderer>().sharedMaterial;
        if(!surface.IsKeywordEnabled("_SUNLIT_CANAL") || !surface.GetTexture("_GardenMask") ||
            !surface.GetTexture("_Courses") || surface.GetTexture("_Courses").width!=1024)
            throw new InvalidDataException("Missing sanctuary lighting or road coordinates");
        long triangles=0;
        int renderers=0;
        foreach(var name in new[]{"Skyline","Paving","Promenade","Orchards","Brush","Riverbanks","DragonCourt","Procession","Canal","Courtyard","Harbor"})
        {
            var group=relief.transform.Find(name);
            if(!group || !group.GetComponentInChildren<MeshRenderer>(true) || group.GetComponentInChildren<Collider>(true)!=null)
                throw new InvalidDataException("Missing or collidable district "+name);
            foreach(var renderer in group.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
                if(!mesh || mesh.vertexCount<3 || !renderer.sharedMaterial || !renderer.sharedMaterial.shader.isSupported)
                    throw new InvalidDataException("Invalid scenery "+renderer.name);
                triangles+=mesh.GetIndexCount(0)/3;
                renderers++;
            }
        }
        Debug.Log("SANCTUARY_DISTRICTS_PASS renderers="+renderers+" triangles="+triangles);
        VerifyPainting();
    }

    // Exercise the same placement path as a click without saving test props to the player's map.
    static void VerifyPainting()
    {
        var root=PrefabUtility.LoadPrefabContents("Assets/Resources/Battlefields/sanctuary-forest-185.prefab");
        try
        {
            var terrain=root.GetComponentInChildren<ArenaRelief>();
            var existing=terrain.transform.Find("Handplaced");
            int before=existing ? existing.childCount : 0;
            Physics.SyncTransforms();
            if(!terrain.Pick(new Ray(new Vector3(-60,25,-10),Vector3.down),out var point))
                throw new InvalidDataException("Prefab ground picking failed");
            foreach(var prop in new[]{"Lamp","Urn","Fountain","Rotunda"})
            {
                var model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityLandmarks/Sanctuary/Promenade/"+prop+".prefab");
                var item=SanctuaryStudio.Place(terrain,model,point,37,1.25f,"Brush test");
                if(item.transform.parent!=terrain.transform.Find("Handplaced") ||
                   Vector3.Distance(item.transform.position,point)>.001f ||
                   Quaternion.Angle(item.transform.rotation,Quaternion.Euler(0,37,0))>.05f ||
                   Mathf.Abs(item.transform.localScale.x-1.25f)>.001f ||
                   PrefabUtility.GetCorrespondingObjectFromSource(item)!=model)
                    throw new InvalidDataException("Incorrect placement "+prop);
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                var group=terrain.transform.Find("Handplaced");
                if(item || (group ? group.childCount : 0)!=before)
                    throw new InvalidDataException("Failed to undo "+prop);
            }
            Debug.Log("SANCTUARY_PAINT_PASS models=4 placement+undo");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void VerifyFollowCamera(Battlefield battle,Camera camera,ArenaRelief relief,Snapshot view)
    {
        var hero=Array.Find(view.units,u=>u.kind=="hero" && u.id=="local");
        if(hero==null)throw new InvalidDataException("Missing local hero");
        float x=hero.x,z=hero.z;
        battle.Overview=false;
        try
        {
            foreach(float aspect in new[]{4f/3,16f/9,21f/9})
            foreach(float sx in new[]{-1f,1f})
            foreach(float sz in new[]{-1f,1f})
            {
                camera.aspect=aspect;
                hero.x=sx*(relief.halfX-8);
                hero.z=sz*(relief.halfZ-8);
                battle.Sync(view,"A","local");
                for(int i=0;i<4;i++)
                {
                    var ray=camera.ViewportPointToRay(new Vector3(i&1,i>>1,0));
                    if(!relief.Pick(ray,out _))throw new InvalidDataException("Camera outside battlefield at aspect "+aspect);
                }
            }
            Debug.Log("FOLLOW_CAMERA_PASS corners=4 aspects=3 rays=48");
        }
        finally
        {
            hero.x=x;
            hero.z=z;
            camera.ResetAspect();
            battle.Overview=true;
            battle.Sync(view,"A","local");
        }
    }

    static void CaptureDistrict(Camera camera,string output,string name,Transform landmarks,CityLandmarkAuthoring.Plan plan,
        string first,string second,float pitch,float yaw)
    {
        float closest=float.PositiveInfinity;
        string left=null,right=null;
        foreach(var a in plan.items)
        foreach(var b in plan.items)
        {
            if(a.kind!=first || b.kind!=second) continue;
            var pa=new Vector3(a.x,0,a.z); var pb=new Vector3(b.x,0,b.z);
            float d=Vector3.Distance(pa,pb);
            if(d<closest) { closest=d; left=a.id; right=b.id; }
        }
        if(float.IsInfinity(closest)) throw new InvalidDataException("Missing district "+name);
        var rotation=Quaternion.Euler(pitch,yaw,0);
        var inverse=Quaternion.Inverse(rotation);
        var low=Vector3.one*float.PositiveInfinity;
        var high=Vector3.one*float.NegativeInfinity;
        foreach(string id in new[]{left,right})
        {
            var target=landmarks.Find("Landmark-"+id);
            var b=target.GetComponent<MeshFilter>().sharedMesh.bounds;
            for(int i=0;i<8;i++)
            {
                var corner=new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z);
                var p=inverse*target.TransformPoint(corner);
                low=Vector3.Min(low,p); high=Vector3.Max(high,p);
            }
        }
        var span=(high-low)*.5f;
        Capture(camera,output,name,rotation*((low+high)*.5f),pitch,yaw,Mathf.Max(span.y,span.x*740/1240)+1.15f,1240,740);
    }

    internal static void Capture(Camera camera,string output,string name,Vector3 center,float pitch,float yaw,float size,int w,int h,SpriteRenderer encounter=null)
    {
        var descriptor=new RenderTextureDescriptor(w,h,RenderTextureFormat.ARGB32,24) {msaaSamples=4};
        descriptor.msaaSamples=SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor);
        var rt=RenderTexture.GetTemporary(descriptor);
        var previous=RenderTexture.active;
        var texture=new Texture2D(w,h,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture=rt;
            camera.orthographicSize=size;
            var rotation=Quaternion.Euler(pitch,yaw,0);
            camera.transform.SetPositionAndRotation(center-rotation*Vector3.forward*340,rotation);
            camera.Render();
            RenderTexture.active=rt;
            texture.ReadPixels(new Rect(0,0,w,h),0,0);
            texture.Apply();
            var png=texture.EncodeToPNG();
            if(encounter!=null)
            {
                // Confirm that the boss contributes visible pixels to this exact saved frame.
                var withBoss=texture.GetPixels32();
                try
                {
                    encounter.enabled=false;
                    camera.Render();
                    RenderTexture.active=rt;
                    texture.ReadPixels(new Rect(0,0,w,h),0,0);
                    var withoutBoss=texture.GetPixels32();
                    int pixels=0;
                    for(int i=0;i<withBoss.Length;i++)
                    {
                        var a=withBoss[i]; var b=withoutBoss[i];
                        if(Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b)>24) pixels++;
                    }
                    if(pixels<30)throw new InvalidDataException(name+" shows only "+pixels+" boss pixels");
                    Debug.Log("RIVER_ENCOUNTER_VISIBLE "+name+" "+encounter.sprite.texture.name+" pixels="+pixels);
                }
                finally { encounter.enabled=true; }
            }
            File.WriteAllBytes(Path.Combine(output,name+".png"),png);
        }
        finally
        {
            RenderTexture.active=previous;
            camera.targetTexture=null;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
