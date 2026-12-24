using System;
using System.Collections.Generic;
using System.IO;
using AshLan;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CityLandmarkAuthoring
{
    const string Folder="Assets/CityLandmarks";
    const string Atelier=Folder+"/BlenderModels";
    static readonly string[] Kinds={"GelatoCart","CakeKiosk","RoseChapel","VotivePavilion","SunStele","RiverExedra","ReedBed"};

    [Serializable] public class Plan { public Placement[] items; }
    [Serializable] public class Placement { public string id,kind; public float x,z,yaw,scale=1; }

    static Mesh MeshAsset(string name)
    {
        var path=Folder+"/"+name+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh!=null) return mesh;
        mesh=new Mesh{name=name};
        AssetDatabase.CreateAsset(mesh,path);
        return mesh;
    }

    static Material MaterialAsset(string name,string shaderName)
    {
        var path=Folder+"/"+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material!=null)
        {
            var shader=Shader.Find(shaderName);
            if(material.shader!=shader) { material.shader=shader; EditorUtility.SetDirty(material); }
            return material;
        }
        material=new Material(Shader.Find(shaderName));
        AssetDatabase.CreateAsset(material,path);
        return material;
    }

    static void RenderMesh(GameObject obj,Mesh mesh,Material material)
    {
        var filter=obj.GetComponent<MeshFilter>();
        if(filter==null) filter=obj.AddComponent<MeshFilter>();
        var renderer=obj.GetComponent<MeshRenderer>();
        if(renderer==null) renderer=obj.AddComponent<MeshRenderer>();
        filter.sharedMesh=mesh;
        if(renderer.sharedMaterial==null) renderer.sharedMaterial=material;
    }

    static Mesh ContactQuad()
    {
        var mesh=MeshAsset("Contact");
        mesh.Clear();
        mesh.vertices=new[]{new Vector3(-.5f,0,-.5f), new Vector3(-.5f,0,.5f), new Vector3(.5f,0,.5f), new Vector3(.5f,0,-.5f)};
        mesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
        mesh.triangles=new[]{0,1,2,0,2,3};
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static Mesh BlenderMesh(string kind)
    {
        string path=Atelier+"/"+kind+".fbx";
        var importer=AssetImporter.GetAtPath(path) as ModelImporter;
        if(importer==null) throw new FileNotFoundException("Missing Blender landmark",path);
        if(!importer.bakeAxisConversion || importer.materialImportMode!=ModelImporterMaterialImportMode.None)
        {
            importer.bakeAxisConversion=true;
            importer.materialImportMode=ModelImporterMaterialImportMode.None;
            importer.importAnimation=false;
            importer.SaveAndReimport();
        }
        foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if(!(asset is Mesh mesh) || mesh.name!=kind) continue;
            var size=mesh.bounds.size;
            if(!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color) ||
                size.y<.7f || size.y>18 || size.x<1 || size.x>25)
                throw new InvalidDataException(kind+" invalid Blender mesh dimensions "+size);
            Debug.Log("BLENDER_LANDMARK "+kind+" bounds="+size+" triangles="+mesh.GetIndexCount(0)/3);
            return mesh;
        }
        throw new InvalidDataException("Missing named mesh in "+path);
    }

    static GameObject BuildModel(string kind,Material palette,Material shade,Mesh shadowMesh,bool blender)
    {
        Mesh mesh;
        if(blender) mesh=BlenderMesh(kind);
        else
        {
            var geometry=new CityPropMesh(kind=="RoseChapel" || kind=="VotivePavilion" || kind=="SunStele" || kind=="RiverExedra");
            if(kind=="CakeKiosk" || kind=="GelatoCart") PatisserieModels.Build(geometry,kind);
            else if(kind=="RoseChapel" || kind=="VotivePavilion") ChapelModels.Build(geometry,kind);
            else RiverCourtModels.Build(geometry,kind);
            mesh=MeshAsset(kind);
            geometry.Write(mesh);
            EditorUtility.SetDirty(mesh);
        }
        string path=(blender?Atelier:Folder)+"/"+kind+".prefab";
        bool exists=AssetDatabase.LoadAssetAtPath<GameObject>(path)!=null;
        var root=exists?PrefabUtility.LoadPrefabContents(path):new GameObject(kind);
        try
        {
            RenderMesh(root,mesh,palette);
            var contact=root.transform.Find("Contact shadow");
            if(contact==null)
            {
                contact=new GameObject("Contact shadow").transform;
                contact.SetParent(root.transform,false);
            }
            var bounds=mesh.bounds;
            contact.localPosition=new Vector3(bounds.center.x+.18f,.04f,bounds.center.z+.21f);
            contact.localScale=new Vector3(bounds.size.x*1.32f,1,bounds.size.z*1.40f);
            RenderMesh(contact.gameObject,shadowMesh,shade);
            var saved=PrefabUtility.SaveAsPrefabAsset(root,path);
            if(saved==null) throw new IOException(path);
            return saved;
        }
        finally
        {
            if(exists) PrefabUtility.UnloadPrefabContents(root);
            else Object.DestroyImmediate(root);
        }
    }

    public static Plan ReadPlan(string source,string map)
    {
        var path=Path.Combine(source,"art-source/terrain5v5",map,"landmarks.json");
        return JsonUtility.FromJson<Plan>(File.ReadAllText(path));
    }

    static void Place(GameObject root,Plan plan,Dictionary<string,GameObject> models)
    {
        var relief=root.GetComponentInChildren<ArenaRelief>();
        var group=relief.transform.Find("Landmarks");
        if(group==null)
        {
            group=new GameObject("Landmarks").transform;
            group.SetParent(relief.transform,false);
        }
        var used=new HashSet<string>();
        foreach(var site in plan.items)
        {
            string name="Landmark-"+site.id;
            if(string.IsNullOrWhiteSpace(site.id) || site.id.Contains("/") || !used.Add(name) ||
                !models.TryGetValue(site.kind,out var model) || site.scale<=0 ||
                Mathf.Abs(site.x)>=relief.halfX || Mathf.Abs(site.z)>=relief.halfZ)
                throw new InvalidDataException(root.name+" invalid landmark "+site.id);
            var child=group.Find(name);
            if(child!=null && PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject)!=model)
            {
                Object.DestroyImmediate(child.gameObject);
                child=null;
            }
            if(child==null) child=((GameObject)PrefabUtility.InstantiatePrefab(model,group)).transform;
            child.name=name;
            child.localPosition=new Vector3(site.x,relief.Height(site.x,site.z),site.z);
            child.localRotation=Quaternion.Euler(0,site.yaw,0);
            child.localScale=Vector3.one*site.scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(child.gameObject);
            PrefabUtility.RecordPrefabInstancePropertyModifications(child);
        }
        for(int i=group.childCount-1;i>=0;i--)
        {
            var child=group.GetChild(i);
            if(child.name.StartsWith("Landmark-",StringComparison.Ordinal) && !used.Contains(child.name))
                Object.DestroyImmediate(child.gameObject);
        }
    }

    [MenuItem("LAN/Rebuild 5v5 city landmarks")]
    public static void Bake()
    {
        string source=ReliefAuthoring.Argument("-reliefSourceRoot",Path.GetFullPath(Path.Combine(Application.dataPath,"../..")));
        AssetDatabase.Refresh();
        var palette=MaterialAsset("Enamel and limestone","Ash/City enamel and limestone");
        if(!palette.enableInstancing){palette.enableInstancing=true;EditorUtility.SetDirty(palette);}
        var shade=MaterialAsset("Contact shadow","Ash/City contact shadow");
        var shadowMesh=ContactQuad();
        string selected=ReliefAuthoring.Argument("-reliefMap",null);
        if(!string.IsNullOrEmpty(selected) && Array.IndexOf(ReliefAuthoring.Maps,selected)<0)
            throw new ArgumentException("Unknown relief map "+selected);
        foreach(string id in ReliefAuthoring.Maps)
        {
            if(!string.IsNullOrEmpty(selected) && selected!=id) continue;
            var models=new Dictionary<string,GameObject>();
            foreach(string kind in Kinds) models.Add(kind,BuildModel(kind,palette,shade,shadowMesh,id=="sanctuary-forest-185"));
            string path="Assets/Resources/Battlefields/"+id+".prefab";
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var plan=ReadPlan(source,id);
                Place(root,plan,models);
                if(id=="sanctuary-forest-185")SanctuaryLighting.Bake(root.GetComponentInChildren<ArenaRelief>(),source);
                if(PrefabUtility.SaveAsPrefabAsset(root,path)==null)throw new IOException(path);
                Debug.Log("CITY_BAKED "+id+" landmarks="+plan.items.Length);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
    }
}
