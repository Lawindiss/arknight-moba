using System;
using System.IO;
using System.Linq;
using AshLan;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class BattlefieldAuthoring
{
    const string Folder="Assets/Resources/Battlefields";
    [Serializable] class Size {public float span,pivot;}

    static Sprite ImportSprite(string name,float units,float pivot,bool tower=false)
    {
        string path="Assets/Resources/Arenas/"+name+".png";
        var importer=AssetImporter.GetAtPath(path) as TextureImporter;
        if(importer==null)throw new FileNotFoundException(path);
        var settings=new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        var mesh=tower?SpriteMeshType.Tight:SpriteMeshType.FullRect;
        float ppu=units>0?texture.height/units:1;
        if(settings.textureType!=TextureImporterType.Sprite || settings.spriteMode!=1 || settings.spriteMeshType!=mesh ||
           Mathf.Abs(settings.spritePixelsPerUnit-ppu)>.0001f || settings.spriteAlignment!=(int)SpriteAlignment.Custom ||
           Vector2.Distance(settings.spritePivot,new Vector2(.5f,pivot))>.0001f)
        {
            settings.textureType=TextureImporterType.Sprite;settings.spriteMode=1;
            settings.spritePixelsPerUnit=ppu;settings.spriteAlignment=(int)SpriteAlignment.Custom;
            settings.spritePivot=new Vector2(.5f,pivot);settings.spriteMeshType=mesh;
            settings.mipmapEnabled=false;
            importer.SetTextureSettings(settings);importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
    }

    static GameObject Child(string name,Transform parent)
    {
        var go=new GameObject(name);go.transform.SetParent(parent,false);return go;
    }
    static void Place(Transform parent,string id,MapSite site,Sprite art)
    {
        var image=Child(id,parent).AddComponent<SpriteRenderer>();image.sprite=art;
        image.transform.localPosition=new Vector3(site.x,0,site.z);
        image.transform.localRotation=Quaternion.Euler(56,0,0);
        image.sortingOrder=5000-Mathf.RoundToInt(site.z*10);
    }
    static Sprite Structure(string map,string key)
    {
        string label=map+"-"+key;
        var data=JsonUtility.FromJson<Size>(File.ReadAllText("Assets/Resources/Arenas/"+label+".json"));
        bool tower=key.StartsWith("tower",StringComparison.Ordinal) || key.StartsWith("inner",StringComparison.Ordinal);
        return ImportSprite(label,tower?data.span*ArenaArt.TowerSpanMultiplier:data.span,data.pivot,tower);
    }
    static GameObject CreateMap(string id,MapData map)
    {
        var path=Folder+"/"+id+".prefab";
        var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(existing!=null)return existing;
        var root=new GameObject(id);
        try
        {
            var art=root.AddComponent<ArenaArt>();art.mapId=id;
            var ground=Child("Ground",root.transform).AddComponent<SpriteRenderer>();
            ground.sprite=ImportSprite(id,0,.5f);ground.sortingOrder=-30000;
            ground.transform.localRotation=Quaternion.Euler(90,0,0);
            ground.transform.localScale=new Vector3(2*map.halfX/ground.sprite.rect.width,2*map.halfZ/ground.sprite.rect.height,1);
            art.ground=ground;art.structures=Child("Structures",root.transform).transform;
            foreach(string team in new[]{"A","E"})
            {
                Place(art.structures,"base"+team,team=="A"?map.allyBase:map.enemyBase,Structure(id,"base"+team));
                var outer=Structure(id,"tower"+team);var inner=Structure(id,"inner"+team);
                var towers=team=="A"?map.towersA:map.towersE;
                for(int i=0;i<towers.Length;i++)Place(art.structures,"tower"+team+i,towers[i],towers[i].inner?inner:outer);
            }
            var lanes=Child("Lanes",root.transform).transform;
            foreach(var lane in map.lanes)
            {
                var route=Child(lane.id,lanes).AddComponent<ArenaLane>();
                route.waypoints=Array.ConvertAll(lane.points,p=>new Vector3(p.x,.15f,p.z));
            }
            var obj=PrefabUtility.SaveAsPrefabAsset(root,path);
            if(obj==null)throw new InvalidOperationException("Could not save "+path);
            return obj;
        }
        finally{UnityEngine.Object.DestroyImmediate(root);}
    }

    [MenuItem("LAN/Materialize battlefields in current scene")]
    public static void Materialize()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/LanArena.unity" || Application.isPlaying)throw new InvalidOperationException("Open LanArena in Edit Mode");
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Resources","Battlefields");
        MatchResources.Sync();
        var client=UnityEngine.Object.FindObjectOfType<LanClient>();
        if(client==null)client=new GameObject("灰烬交汇 · Game").AddComponent<LanClient>();
        var cam=Camera.main;
        if(cam==null){cam=new GameObject("Battle Camera").AddComponent<Camera>();cam.tag="MainCamera";}
        if(cam.GetComponent<AudioListener>()==null)cam.gameObject.AddComponent<AudioListener>();
        ArenaArt layout=UnityEngine.Object.FindObjectOfType<ArenaArt>();
        MapData selectedMap=null;
        using(var match=new EmbeddedMatch())
        {
            foreach(var entry in match.Catalog.maps)
            {
                var data=match.Map(entry.id);
                var prefab=CreateMap(entry.id,data);
                if(layout==null && entry.id=="prts-duel149h")
                    layout=((GameObject)PrefabUtility.InstantiatePrefab(prefab,scene)).GetComponent<ArenaArt>();
                if(layout!=null && layout.mapId==entry.id)selectedMap=data;
            }
        }
        if(layout==null || selectedMap==null)throw new InvalidOperationException("Missing scene battlefield");
        var serialized=new SerializedObject(client);
        serialized.FindProperty("sceneMap").objectReferenceValue=layout;
        serialized.FindProperty("arenaCamera").objectReferenceValue=cam;
        serialized.ApplyModifiedProperties();
        float half=Mathf.Max(selectedMap.halfX,selectedMap.halfZ);
        var angle=Quaternion.Euler(56,0,0);
        cam.orthographic=true;cam.orthographicSize=half;cam.farClipPlane=1000;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.055f,.085f,.095f);
        cam.transform.SetPositionAndRotation(-(angle*Vector3.forward)*(half+80),angle);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save "+scene.path);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject=layout.gameObject;
        SceneView.lastActiveSceneView?.LookAt(Vector3.zero,angle,half*1.09f,true);
        SceneView.RepaintAll();
        Debug.Log("AM_SCENE_READY "+layout.mapId+" / "+scene.path);
    }
}
