using System;
using System.Collections.Generic;
using AshLan;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Bake once in the editor. Each landmark is a static, culled mesh with
// vertex colours and the same vision material as the surrounding district.
public sealed partial class SundialAuthoring
{
    const string Folder="Assets/Resources/Relief/Tideworks";
    string output=Folder;
    const float Tau=2*Mathf.PI;
    static readonly Color32 Ivory=Stone(224,213,184),Gold=Metal(185,153,99);
    static Color32 Stone(byte r,byte g,byte b)=>new Color32(r,g,b,255);
    static Color32 Metal(byte r,byte g,byte b)=>new Color32(r,g,b,0);
    readonly List<Vector3> vertices=new List<Vector3>();
    readonly List<Color32> colors=new List<Color32>();
    readonly List<int> indices=new List<int>();
    readonly ArenaRelief surface;
    readonly float scale;
    readonly Material stone;
    readonly GameObject root=new GameObject("Tideworks");
    int total;
    SundialAuthoring(ArenaRelief surface,float scale)
    {
        this.surface=surface;this.scale=scale;
        stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/CityLandmarks/Enamel and limestone.mat");
        if(!stone)throw new InvalidOperationException("Missing city palette");
    }

    static Vector2 Polar(float angle,float r)=>new Vector2(Mathf.Cos(angle)*r,Mathf.Sin(angle)*r);
    static Vector2 Cross(float s,float t)=>new Vector2(s-t,s+t)*.70710678f;
    static Vector3 Pt(Vector2 p,float h)=>new Vector3(p.x,h,p.y);
    float Ground(Vector2 p)=>surface.Height(p.x/scale,p.y/scale)*scale;
    Vector3 Top(Vector2 p,float offset)=>Pt(p,Ground(p)+offset);

    void Tri(Vector3 a,Vector3 b,Vector3 c,Color32 col)
    {
        int i=vertices.Count;
        vertices.Add(a);vertices.Add(b);vertices.Add(c);
        colors.Add(col);colors.Add(col);colors.Add(col);
        indices.Add(i);indices.Add(i+1);indices.Add(i+2);
    }

    void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 col)
    {
        Tri(a,b,c,col);Tri(a,c,d,col);
    }

    void Causeway()
    {
        // The floor is part of the terrain so the same joints cross both banks.
        // Split the low coping into chipped blocks. Leave the river route clear.
        var rng=new System.Random(891);
        foreach(int side in new[]{-1,1}){
            float s=-18;
            while(s<17.98f){
                float end=Mathf.Min(18,s+2.1f+1.53f*(float)rng.NextDouble());
                if(end>17.1f)end=18;
                float chip=.08f+.28f*(float)rng.NextDouble();
                float inset=10.03f+.13f*(float)rng.NextDouble();
                float edge=10.86f-.17f*(float)rng.NextDouble();
                float height=.18f+.095f*(float)rng.NextDouble();
                var tint=Color32.Lerp(Stone(136,142,133),Stone(201,190,160),(float)rng.NextDouble());
                var outline=new[]{new Vector2(s+.02f,inset+chip),new Vector2(s+chip,inset),
                    new Vector2(end-.15f,inset),new Vector2(end-.02f,inset+.12f),
                    new Vector2(end-.02f,edge-chip*.7f),new Vector2(end-chip,edge),
                    new Vector2(s+.15f,edge),new Vector2(s+.02f,edge-.13f)};
                if(side>0)Array.Reverse(outline);
                var center=new Vector2((s+end)*.5f,(edge+inset)*.5f);
                Vector3 P(Vector2 v,float y)=>Top(Cross(v.x,v.y*side),y);
                for(int k=0;k<outline.Length;k++){
                    var a=outline[k];var b=outline[(k+1)%outline.Length];
                    var c=Vector2.MoveTowards(b,center,.096f);
                    var d=Vector2.MoveTowards(a,center,.096f);
                    Face(P(a,-.16f),P(b,-.16f),P(b,height-.07f),P(a,height-.07f),Stone(87,91,83));
                    Face(P(a,height-.07f),P(b,height-.07f),P(c,height),P(d,height),Ivory);
                    Tri(P(d,height),P(c,height),P(center,height),tint);
                }
                s=end;
            }
        }
        Save("Crossing",Vector2.zero);
    }

    void Reeds(Brush bed)
    {
        var patch=new CityPropMesh(false);
        var center=new Vector2(bed.x,bed.z);
        var rng=new System.Random(239);
        // Rotate the same planted pattern by 180 degrees on the far bank.
        var axis=Polar(bed.a,bed.x>0?1:-1);
        var side=new Vector2(-axis.y,axis.x);
        for(float x=-bed.rx;x<=bed.rx;x+=.76f)
        for(float z=-bed.rz;z<=bed.rz;z+=.71f)
        {
            float u=x+(float)rng.NextDouble()*.5f-.25f;
            float v=z+(float)rng.NextDouble()*.5f-.25f;
            float d=u*u/(bed.rx*bed.rx)+v*v/(bed.rz*bed.rz);
            if(d>.97f)continue;
            var p=axis*u+side*v;
            SanctuaryGardens.Rosette(patch,rng,Pt(p,Ground(center+p)),
                1.32f+(float)rng.NextDouble()*.48f-.45f*d,true);
        }
        Save("Cover",center,patch);
    }

    void Save(string name,Vector2 p,CityPropMesh patch=null)
    {
        string key=name+"-"+total++;
        string path=output+"/"+key+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!mesh){mesh=new Mesh{name=key};AssetDatabase.CreateAsset(mesh,path);}
        if(patch==null && vertices.Count!=colors.Count)
            throw new InvalidOperationException("Missing vertex colours on "+name);
        mesh.Clear();
        var center=Pt(p,0);
        if(patch!=null)patch.Write(mesh);
        else
        {
            for(int i=0;i<vertices.Count;i++)vertices[i]-=center;
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
        }
        EditorUtility.SetDirty(mesh);
        var part=new GameObject(key);
        part.transform.SetParent(root.transform,false);part.transform.localPosition=center;
        part.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=stone;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        vertices.Clear();indices.Clear();colors.Clear();
    }
    void Build(MapData map)
    {
        if(map.OpenSanctuary){BuildOpen(map);return;}
        Causeway();
        SanctuaryCourses.BakeWideMinimap(map,Folder);
        foreach(var bed in map.brushes)
            if(bed.id?.StartsWith("bank-reeds-",StringComparison.Ordinal)==true)Reeds(bed);
        if(total!=3)throw new InvalidOperationException("Missing river cover");
        Districts(map);
        BakeLights(map);
        CourtArchitecture(map);
        BakeLightField(map.halfX,map.halfZ);
        LandMask(map);
        Defences(map);
        PrefabUtility.SaveAsPrefabAsset(root,Folder+".prefab",out bool saved);
        if(!saved)throw new InvalidOperationException("Failed to bake district");
        AssetDatabase.SaveAssets();
        Debug.Log("REED_FORD_BAKE_PASS parts="+total);
    }

    [MenuItem("LAN/Maps/Bake Reed Ford")]
    public static void Bake()
    {
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Resources/Relief","Tideworks");
        using var match=new EmbeddedMatch();
        var map=match.Begin(new MatchOptions {map="sanctuary-forest-185",grandSanctuary=true});
        var relief=Resources.Load<GameObject>("Battlefields/"+map.id).GetComponentInChildren<ArenaRelief>(true);
        var author=new SundialAuthoring(relief,map.halfX/relief.halfX);
        try {author.Build(map);}
        finally {Object.DestroyImmediate(author.root);}
    }
}
