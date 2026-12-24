using System;
using System.Collections.Generic;
using System.IO;
using AshLan;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Bake in the editor so a match only loads the authored prefab and its shared meshes.
public static class SanctuaryDistricts
{
    const string Map = "sanctuary-forest-185";
    const string Battlefield = "Assets/Resources/Battlefields/"+Map+".prefab";
    const string City = "Assets/CityLandmarks";
    const string Folder = City+"/Sanctuary";

    static string Subfolder(string name)
    {
        if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(City,"Sanctuary");
        var path=Folder+"/"+name;
        if(!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(Folder,name);
        return path;
    }

    [MenuItem("LAN/重建圣堂街区与投影",false,61)]
    public static void Bake() => Rebuild(false);

    [MenuItem("LAN/更新圣堂水岸、花园与铺装光影",false,62)]
    public static void BakeScenery() => Rebuild(true);

    static void Rebuild(bool sceneryOnly)
    {
        if(PrefabStageUtility.GetCurrentPrefabStage()?.assetPath==Battlefield)
        {
            EditorUtility.DisplayDialog("圣堂遗迹","请先保存并退出圣堂预制体编辑，再更新街区与投影。","知道了");
            return;
        }
        string source=ReliefAuthoring.Argument("-reliefSourceRoot",Path.GetFullPath(Path.Combine(Application.dataPath,"../..")));
        var root=PrefabUtility.LoadPrefabContents(Battlefield);
        try
        {
            var relief=root.GetComponentInChildren<ArenaRelief>();
            if(sceneryOnly) Scenery(relief,source);
            else Populate(relief,source);
            if(PrefabUtility.SaveAsPrefabAsset(root,Battlefield)==null) throw new IOException(Battlefield);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
    }

    public static void Populate(ArenaRelief relief,string source)
    {
        var material=AssetDatabase.LoadAssetAtPath<Material>(City+"/Enamel and limestone.mat");
        if(!material) throw new FileNotFoundException("Missing city enamel palette");
        SanctuarySkyline.Bake(relief,Subfolder("Skyline"),material);
        var dragon=SanctuaryDragonCourt.Bake(relief,Subfolder("DragonCourt"),material);
        var masks=Path.Combine(source,"art-source/terrain5v5",Map);
        var brush=new SanctuaryGardens.Mask(Path.Combine(masks,"brush.png"));
        Promenade(relief,Subfolder("Promenade"),material,new SanctuaryCourtyard.Seating(source));
        SanctuaryGardens.Bake(relief,Subfolder("Gardens"),material,masks,brush,dragon);
        Scenery(relief,source);
        Debug.Log("SANCTUARY_DISTRICTS_BAKED");
    }

    static void Scenery(ArenaRelief relief,string source)
    {
        var material=AssetDatabase.LoadAssetAtPath<Material>(City+"/Enamel and limestone.mat");
        if(!material) throw new FileNotFoundException("Missing city enamel palette");
        SanctuaryPaving.Bake(relief,Subfolder("Paving"),material);
        var seating=new SanctuaryCourtyard.Seating(source);
        SanctuaryProcession.Bake(relief,Subfolder("Procession"),material,seating.courts);
        SanctuaryCanal.Bake(relief,Subfolder("Canal"),material);
        SanctuaryCourtyard.Bake(relief,Subfolder("Courtyard"),material,seating);
        SanctuaryHarbor.Bake(relief,Subfolder("Harbor"),material);
        SanctuaryLighting.Bake(relief,source);
        Debug.Log("SANCTUARY_SCENERY_BAKED");
    }

    internal static Transform Group(Transform parent,string name)
    {
        var child=parent.Find(name);
        if(child!=null)return child;
        child=new GameObject(name).transform;
        child.SetParent(parent,false);
        return child;
    }

    internal static void Write(GameObject obj, CityPropMesh geometry, string path, Material material)
    {
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!mesh)
        {
            mesh=new Mesh { name=Path.GetFileNameWithoutExtension(path) };
            AssetDatabase.CreateAsset(mesh,path);
        }
        geometry.Write(mesh);
        EditorUtility.SetDirty(mesh);
        if(!obj.TryGetComponent<MeshFilter>(out var filter))filter=obj.AddComponent<MeshFilter>();
        if(!obj.TryGetComponent<MeshRenderer>(out var renderer))renderer=obj.AddComponent<MeshRenderer>();
        filter.sharedMesh=mesh;
        renderer.sharedMaterial=material;
    }

    static GameObject Model(string folder,string name,Action<CityPropMesh> build, Material material)
    {
        var geometry=new CityPropMesh(true);
        build(geometry);
        var path=folder+"/"+name;
        bool exists=AssetDatabase.LoadAssetAtPath<GameObject>(path+".prefab")!=null;
        var obj=exists?PrefabUtility.LoadPrefabContents(path+".prefab"):new GameObject(name);
        try
        {
            Write(obj,geometry,path+".asset",material);
            var prefab=PrefabUtility.SaveAsPrefabAsset(obj,path+".prefab");
            if(!prefab)throw new IOException(path);
            return prefab;
        }
        finally
        {
            if(exists)PrefabUtility.UnloadPrefabContents(obj);
            else Object.DestroyImmediate(obj);
        }
    }

    static void Promenade(ArenaRelief relief, string folder,Material material,SanctuaryCourtyard.Seating seating)
    {
        Model(folder,"Lamp",SanctuaryFurnishings.Lamp,material);
        Model(folder,"Urn",SanctuaryFurnishings.Urn,material);
        Model(folder,"Fountain",SanctuaryFurnishings.Fountain,material);
        var chapel=Model(folder,"Rotunda",SanctuaryRotunda.Build,material);
        var root=Group(relief.transform,"Promenade");
        var used=new HashSet<string>();

        void Place(GameObject prefab,string key,Vector2 p,float yaw=0,float size=1)
        {
            string name="Street-"+prefab.name+"-"+key;
            used.Add(name);
            var item=root.Find(name);
            if(item==null)item=((GameObject)PrefabUtility.InstantiatePrefab(prefab,root)).transform;
            item.name=name;
            item.localPosition=new Vector3(p.x,relief.Height(p.x,p.y),p.y);
            item.localRotation=Quaternion.Euler(0,yaw,0);
            item.localScale=Vector3.one*size;
            PrefabUtility.RecordPrefabInstancePropertyModifications(item.gameObject);
            PrefabUtility.RecordPrefabInstancePropertyModifications(item);
        }

        // A single rotunda on the opposite arm from the patisserie.
        // All jungle spines are now reserved for broken arches and gardens.
        foreach(var court in seating.courts)
        {
            if(court.id!="sr-wall-302" && court.id!="sr-wall-312")continue;
            const float scale=.41f;
            if(seating.Place(court,.5f,3.8f*scale,out var site))
                Place(chapel,court.id,site,site.x<0?64:244,scale);
        }
        for(int i=root.childCount-1;i>=0;i--)
        {
            var obj=root.GetChild(i);
            if(obj.name.StartsWith("Street-",StringComparison.Ordinal) && !used.Contains(obj.name))
                Object.DestroyImmediate(obj.gameObject);
        }
    }
}
