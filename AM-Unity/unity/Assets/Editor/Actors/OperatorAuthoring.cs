using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AshLan;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class OperatorAuthoring
{
    const string Folder="Assets/Resources/Operators";
    static readonly string[] Names={"Idle","Move","Attack","Q","E","R","Defeat","Pose"};
    [Serializable] internal class Motion {public float duration,pivotX,pivotY,scale;}
    [Serializable] class Source {public Motion[] clips;}
    static Queue<string> pending;

    // Measure from the foot pivot to a broad opaque row over the body. The
    // outer silhouette includes weapons, horns and sometimes an entire flag.
    internal static float BodyFraction(string id,out Motion[] motions)
    {
        string path="Assets/Resources/Actors/"+id;
        var clips=JsonUtility.FromJson<Source>(File.ReadAllText(path+".json")).clips;
        motions=clips;
        var atlas=new Texture2D(2,2,TextureFormat.RGBA32,false);
        try
        {
            if(!atlas.LoadImage(File.ReadAllBytes(path+".png")) || atlas.height%Names.Length!=0 ||
                atlas.width%(atlas.height/Names.Length)!=0 || clips.Length!=Names.Length)
                throw new InvalidDataException(id+" invalid actor grid");
            int cell=atlas.height/Names.Length,columns=atlas.width/cell;
            // LoadImage can decode to ARGB32 or RGBA32 depending on the device.
            var pixels=atlas.GetPixels32();
            var heights=new float[columns];
            float Median(int row)
            {
                var clip=clips[row];
                int strip=cell/4,left=Mathf.Clamp(Mathf.RoundToInt(cell*clip.pivotX)-strip/2,0,cell-strip);
                int top=atlas.height-row*cell-1;
                for(int frame=0;frame<columns;frame++)
                {
                    int y=0;
                    for(;y<cell;y++)
                    {
                        int start=(top-y)*atlas.width+frame*cell+left,opaque=0;
                        for(int x=0;x<strip;x++)if(pixels[start+x].a>=128)opaque++;
                        if(opaque>=strip*.6f)break;
                    }
                    heights[frame]=(1-clip.pivotY-(float)y/cell)*clip.scale;
                }
                Array.Sort(heights);
                return (heights[(columns-1)/2]+heights[columns/2])*.5f;
            }
            // A prop can cross the centre in one pose. Both rows are in
            // idle-cell units after applying the original clip scale.
            float fraction=Mathf.Min(Median(0),Median(1));
            if(!(fraction>=.4f && fraction<=1))throw new InvalidDataException(id+" unexpected body height "+fraction);
            return (float)Math.Round(fraction,5);
        }
        finally {UnityEngine.Object.DestroyImmediate(atlas);}
    }

    [MenuItem("LAN/Refresh operator body heights")]
    public static void RefreshHeights()
    {
        if(Application.isPlaying)throw new InvalidOperationException("Finish playback first");
        var heroes=(JObject)JObject.Parse(File.ReadAllText("Assets/Resources/Match/Config.bytes"))["heroes"];
        var ids=heroes.Properties().Select(p=>p.Name).Concat(new[]{"amiyaGuard","amiyaMedic"});
        var data=new JObject();
        foreach(string id in ids.OrderBy(s=>s,StringComparer.Ordinal))data.Add(id,BodyFraction(id,out _));
        const string file="Assets/Resources/OperatorHeights.json";
        string json=data.ToString().Replace("\r\n","\n")+"\n";
        if(!File.Exists(file) || File.ReadAllText(file)!=json)
        {
            File.WriteAllText(file,json);
            AssetDatabase.ImportAsset(file);
        }
        Debug.Log("OPERATOR_HEIGHTS_READY count="+data.Count);
    }

    // Batch import only new atlases. Keep the open scene and previously
    // authored animation curves untouched.
    public static void ImportMissing()
    {
        if (Application.isPlaying || pending != null) throw new InvalidOperationException("Finish playback or import first");
        AssetDatabase.Refresh();
        foreach (string path in Directory.GetFiles("Assets/Resources/Actors", "*.png"))
            Create(Path.GetFileNameWithoutExtension(path));
        RefreshHeights();
        AssetDatabase.SaveAssets();
        Debug.Log("OPERATOR_IMPORT_PASS actors=" + Directory.GetFiles(Folder, "*.prefab").Length);
    }

    [MenuItem("LAN/Materialize operator prefabs and animations")]
    public static void Materialize()
    {
        if(Application.isPlaying || SceneManager.GetActiveScene().path!="Assets/LanArena.unity")throw new InvalidOperationException("Open LanArena in Edit Mode");
        if(pending!=null)return;
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Resources","Operators");
        pending=new Queue<string>(Directory.GetFiles("Assets/Resources/Actors","*.png").Select(Path.GetFileNameWithoutExtension).OrderBy(s=>s));
        EditorApplication.update+=Next;
    }
    static void Next()
    {
        try
        {
            if(pending.Count!=0){Create(pending.Dequeue());return;}
            RefreshHeights();
            AddDeploymentPreview();
            AssetDatabase.SaveAssets();
            Debug.Log("AM_OPERATORS_READY "+Directory.GetFiles(Folder,"*.prefab").Length+" prefabs");
        }
        catch(Exception e){Debug.LogException(e);}
        EditorApplication.update-=Next;pending=null;
    }
    // Explicit rebake updates the generated sprite track in place. Retain clip GUIDs,
    // events, custom curves, and any edits to the individual operator prefabs.
    [MenuItem("LAN/Refresh operator sprite tracks from atlases")]
    public static void RefreshTracks()
    {
        if(Application.isPlaying || pending!=null)throw new InvalidOperationException("Finish playback or the current import first");
        AssetDatabase.Refresh();
        int count=0;
        foreach(string file in Directory.GetFiles("Assets/Resources/Actors","*.png"))
        {
            Create(Path.GetFileNameWithoutExtension(file),true);
            count++;
        }
        RefreshHeights();
        AssetDatabase.SaveAssets();
        Debug.Log("OPERATOR_TRACKS_READY actors="+count);
    }

    // Materialize only the additional 2.5.4 sets. Never overwrite an existing authoring prefab.
    [MenuItem("LAN/Import 2.5.4 operator additions")]
    public static void ImportPort254()
    {
        if(Application.isPlaying || pending!=null)throw new InvalidOperationException("Finish playback or the current import first");
        AssetDatabase.Refresh();
        string[] ids={"qiubai","hellagur","chongyue","crownslayer","talulah","ray","skadi","kaltsit","lee","magallan"};
        foreach(var id in ids)
        {
            Create(id);
            var actor=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+id+".prefab");
            var art=actor.GetComponent<OperatorArt>();
            var count=AssetDatabase.LoadAllAssetsAtPath("Assets/Resources/Actors/"+id+".png").OfType<Sprite>().Count();
            if(count!=192 || art==null || art.motions.Length!=Names.Length || !actor.GetComponent<SpriteRenderer>().sprite ||
                art.motions.Any(clip=>!clip || clip.length<=0 || AnimationUtility.GetObjectReferenceCurveBindings(clip).Length==0))
                throw new InvalidDataException(id+" incomplete 2.5.4 actor");
            Debug.Log("PORT_ACTOR_PASS "+id+" frames="+count+" clips="+art.motions.Length);
        }
        AssetDatabase.SaveAssets();
    }

    static void Create(string id,bool refresh=false)
    {
        string prefabPath=Folder+"/"+id+".prefab";
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if(prefab!=null && !refresh)return;
        string image="Assets/Resources/Actors/"+id+".png";
        var src=JsonUtility.FromJson<Source>(File.ReadAllText(Path.ChangeExtension(image,"json")));
        var importer=(TextureImporter)AssetImporter.GetAtPath(image);
        importer.GetSourceTextureWidthAndHeight(out int width,out int height);
        int h=height/Names.Length;
        if(h==0 || height%Names.Length!=0 || width%h!=0 || src.clips.Length!=Names.Length)
            throw new InvalidDataException(id+" invalid actor grid");
        int columns=width/h;
        var data=new SpriteMetaData[Names.Length*columns];
        for(int row=0;row<Names.Length;row++)
        {
            var metadata=src.clips[row];
            var pivot=metadata.scale>0?new Vector2(metadata.pivotX,metadata.pivotY):new Vector2(.5f,.03f);
            for(int f=0;f<columns;f++)
                data[row*columns+f]=new SpriteMetaData{name=Names[row]+"_"+f,rect=new Rect(f*h,(7-row)*h,h,h),
                    alignment=(int)SpriteAlignment.Custom,pivot=pivot};
        }
        var textureSettings=new TextureImporterSettings();importer.ReadTextureSettings(textureSettings);
        textureSettings.textureType=TextureImporterType.Sprite;textureSettings.spriteMode=2;
        textureSettings.spritePixelsPerUnit=h;textureSettings.spriteMeshType=SpriteMeshType.FullRect;
        importer.SetTextureSettings(textureSettings);
        importer.maxTextureSize=Mathf.Max(importer.maxTextureSize,Mathf.NextPowerOfTwo(width));
        SetSpriteSheet(importer,data);
        importer.SaveAndReimport();
        var frames=AssetDatabase.LoadAllAssetsAtPath(image).OfType<Sprite>().ToDictionary(s=>s.name);
        if(frames.Count!=data.Length)throw new InvalidDataException(id+" imported "+frames.Count+" frames");
        if(prefab!=null)
        {
            var existing=prefab.GetComponent<OperatorArt>();
            if(existing==null || existing.motions.Length!=Names.Length)
                throw new InvalidDataException(id+" invalid motion set");
            for(int row=0;row<Names.Length;row++)
                WriteTrack(existing.motions[row],row,src.clips[row].duration,frames,columns);
            if(prefab.GetComponent<SpriteRenderer>().sprite!=frames["Idle_0"])
                throw new InvalidDataException(id+" idle sprite reference changed on reimport");
            if(!prefab.TryGetComponent<Animator>(out _) || prefab.TryGetComponent<Animation>(out _))
            {
                var contents=PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    if(contents.TryGetComponent<Animation>(out var legacy))UnityEngine.Object.DestroyImmediate(legacy);
                    if(!contents.TryGetComponent<Animator>(out _))contents.AddComponent<Animator>();
                    if(PrefabUtility.SaveAsPrefabAsset(contents,prefabPath)==null)throw new IOException(prefabPath);
                }
                finally { PrefabUtility.UnloadPrefabContents(contents); }
            }
            return;
        }
        var root=new GameObject(id);
        try
        {
            var rig=root.AddComponent<OperatorArt>();var sprite=root.GetComponent<SpriteRenderer>();
            sprite.sprite=frames["Idle_0"];root.transform.localScale=Vector3.one*(id.StartsWith("enemy")?4:OperatorArt.DefaultSpan);
            root.AddComponent<Animator>();
            rig.motions=new AnimationClip[8];
            string animationPath=Folder+"/"+id+".anim";
            for(int r=0;r<8;r++)
            {
                // Preserve a user's clips on a retry if prefab creation was interrupted.
                var clip=AssetDatabase.LoadAllAssetsAtPath(animationPath).OfType<AnimationClip>().FirstOrDefault(c=>c.name==Names[r]);
                if(clip==null)
                {
                    clip=new AnimationClip{name=Names[r],frameRate=60,wrapMode=r==6?WrapMode.ClampForever:WrapMode.Loop};
                    WriteTrack(clip,r,src.clips[r].duration,frames,columns);
                    if(!File.Exists(animationPath))AssetDatabase.CreateAsset(clip,animationPath);else AssetDatabase.AddObjectToAsset(clip,animationPath);
                }
                clip.legacy=false;
                rig.motions[r]=clip;
            }
            if(PrefabUtility.SaveAsPrefabAsset(root,prefabPath)==null)throw new IOException(prefabPath);
        }
        finally{UnityEngine.Object.DestroyImmediate(root);}
    }
    // Unity 2022's spritesheet setter leaves new slices at ID zero when the
    // existing sheet grows. Bind both importer tables before writing clip keys.
    static void SetSpriteSheet(TextureImporter importer,SpriteMetaData[] data)
    {
        var serialized=new SerializedObject(importer);
        var sprites=serialized.FindProperty("m_SpriteSheet.m_Sprites");
        var previous=new Dictionary<string,(long id,string guid)>();
        for(int i=0;i<sprites.arraySize;i++)
        {
            var sprite=sprites.GetArrayElementAtIndex(i);
            long id=sprite.FindPropertyRelative("m_InternalID").longValue;
            if(id!=0)previous[sprite.FindPropertyRelative("m_Name").stringValue]=
                (id,sprite.FindPropertyRelative("m_SpriteID").stringValue);
        }
        importer.spritesheet=data;
        serialized.Update();
        sprites=serialized.FindProperty("m_SpriteSheet.m_Sprites");
        var table=serialized.FindProperty("m_SpriteSheet.m_NameFileIdTable");
        table.arraySize=data.Length;
        for(int i=0;i<data.Length;i++)
        {
            var name=data[i].name;
            if(!previous.TryGetValue(name,out var value))
            {
                string hash=Hash128.Compute(importer.assetPath+"/"+name).ToString();
                value=(Convert.ToInt64(hash.Substring(0,16),16),hash);
            }
            var sprite=sprites.GetArrayElementAtIndex(i);
            sprite.FindPropertyRelative("m_InternalID").longValue=value.id;
            sprite.FindPropertyRelative("m_SpriteID").stringValue=value.guid;
            var entry=table.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("first").stringValue=name;
            entry.FindPropertyRelative("second").longValue=value.id;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    static void WriteTrack(AnimationClip clip,int row,float duration,Dictionary<string,Sprite> frames,int columns)
    {
        // Legacy Animation does not evaluate SpriteRenderer object-reference curves.
        clip.legacy=false;
        duration=Mathf.Max(.12f,duration);
        var keys=new ObjectReferenceKeyframe[columns+1];
        for(int f=0;f<=columns;f++)
            keys[f]=new ObjectReferenceKeyframe{time=duration*f/columns,value=frames[Names[row]+"_"+Math.Min(columns-1,f)]};
        AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys);
        EditorUtility.SetDirty(clip);
    }

    static void AddDeploymentPreview()
    {
        var map=UnityEngine.Object.FindObjectOfType<ArenaArt>();
        if(map==null || map.transform.Find("Deployment Preview")!=null)return;
        var group=new GameObject("Deployment Preview");group.transform.SetParent(map.transform,false);
        var seats=new[]{
            new Seat{id="local",team="A",hero="chen",summons=new[]{"flash","heal"}},
            new Seat{id="guest",team="E",hero="ulpian",summons=new[]{"flash","heal"}}};
        using(var match=new EmbeddedMatch())
        {
            match.Begin(new MatchOptions{map=map.mapId,seats=seats});
            foreach(var seat in seats)
            {
                var snapshot=JsonUtility.FromJson<Snapshot>(match.TeamView(seat.team));
                var unit=Array.Find(snapshot.units,u=>u.id==seat.id);
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+seat.hero+".prefab");
                var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab,group.transform);
                model.name=seat.team+" · "+seat.hero;model.transform.localPosition=new Vector3(unit.x,0,unit.z);
                model.transform.localRotation=Quaternion.Euler(56,0,0);
                model.GetComponent<SpriteRenderer>().sortingOrder=5000-Mathf.RoundToInt(unit.z*10);
            }
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();SceneView.RepaintAll();
    }
}
