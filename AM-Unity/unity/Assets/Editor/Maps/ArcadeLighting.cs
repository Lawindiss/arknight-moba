using System;
using System.Collections.Generic;
using AshLan;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// The ruin mesh, rather than the collision outline, determines which
// pillars still have a stone finial that can carry a lamp.
public sealed partial class SundialAuthoring
{
    readonly List<Vector3> lights=new List<Vector3>();
    readonly List<float> radii=new List<float>();
    static readonly Color32 Amber=new Color32(255,180,66,128);
    static readonly Color32 Flame=new Color32(255,236,152,128);
    static readonly Color32 Brass=Metal(154,94,37),Iron=Metal(74,57,42);

    // Forward transform shared by the arcade shader and the lane walls.
    static Vector2 LitPosition(Vector2 p)
    {
        float s=Mathf.Abs(p.x+p.y)*.70710678f,t=(p.y-p.x)*.70710678f;
        float d=Mathf.Abs(t);
        float f=2.4f*Mathf.Clamp01((s-20)/15)*Mathf.Clamp01((162-s)/16);
        return p+Cross(0,Mathf.Sign(t)*f*Mathf.Clamp01(Mathf.Min((d-6)/3.8f,(18.5f-d)/8.7f)));
    }

    void Shell(Vector2 center,float bottom,float top,float r0,float r1,Color32 color)
    {
        for(int i=0;i<8;i++)
        {
            float a=Tau*i/8,b=Tau*(i+1)/8;
            Face(Pt(center+Polar(a,r0),bottom),Pt(center+Polar(a,r1),top),
                 Pt(center+Polar(b,r1),top),Pt(center+Polar(b,r0),bottom),color);
        }
    }

    void Lantern(Vector2 p,float cap)
    {
        // A bronze socket covers the old cone. Narrow ribs leave the glass visible.
        Shell(p,cap-.08f,cap+.13f,.56f,.60f,Iron);
        Shell(p,cap+.13f,cap+.23f,.60f,.45f,Brass);
        Shell(p,cap+.23f,cap+.42f,.43f,.47f,Amber);
        Shell(p,cap+.42f,cap+1.02f,.47f,.39f,Flame);
        Shell(p,cap+1.02f,cap+1.14f,.39f,.54f,Brass);
        Shell(p,cap+1.14f,cap+1.39f,.54f,.12f,Iron);
        Shell(p,cap+1.39f,cap+1.58f,.12f,0,Gold);
        for(int i=0;i<4;i++)
        {
            float a=i*Tau/4;
            var tangent=Polar(a+Tau/4,.044f);
            var b=Pt(p+Polar(a,.48f),cap+.21f);
            var t=Pt(p+Polar(a,.41f),cap+1.08f);
            var side=Pt(tangent,0);
            Face(b-side,b+side,t+side,t-side,Iron);
        }
        lights.Add(Pt(LitPosition(p),cap+.78f));
        radii.Add(8.4f);
    }

    void BakeLights(MapData map)
    {
        var courts=surface.transform.Find("Cloisters").GetComponentsInChildren<MeshFilter>(true);
        Array.Sort(courts,(a,b)=>string.CompareOrdinal(a.name,b.name));
        foreach(var court in courts)
        {
            if(ArenaRelief.RebuiltCourt(court.name) || ArenaRelief.RetiredScenery(map,court.name,default))continue;
            if(!court.name.StartsWith("Court-sr-wall-",StringComparison.Ordinal))continue;
            var toLocal=surface.transform.worldToLocalMatrix*court.transform.localToWorldMatrix;
            var verts=court.sharedMesh.vertices;
            var uv=court.sharedMesh.uv;
            var tips=new List<Vector3>();
            for(int i=0;i<verts.Length;i++)
            {
                // Pier() writes this UV at the centre of each cap, once per face.
                if((uv[i]-new Vector2(.10f,.94f)).sqrMagnitude>.000001f)continue;
                var v=toLocal.MultiplyPoint3x4(verts[i]);
                if(Mathf.Abs(v.y-surface.Height(v.x,v.z)-5.61f)>.035f)continue;
                if(tips.Count==0 || (tips[tips.Count-1]-v).sqrMagnitude>.1f)tips.Add(v);
            }
            // Prefer both broken ends; keep long stretches of stone unlit.
            for(int k=0;k<tips.Count;k++)
            {
                var v=tips[k%2==0?k/2:tips.Count-1-k/2];
                var p=new Vector2(v.x,v.z)*scale;
                var q=LitPosition(p);
                if(lights.Exists(t=>(new Vector2(t.x,t.z)-q).sqrMagnitude<24*24))continue;
                Lantern(p,(v.y-.78f)*scale);
            }
        }
        // Warm points of reference at the two camp entrances on each side.
        if(map.GardenSanctuary)foreach(var wall in map.walls23)
        {
            if(wall.id!="sr-wall-103" && wall.id!="sr-wall-203" &&
               wall.id!="sr-wall-112" && wall.id!="sr-wall-212")continue;
            var start=wall.layout185.axis[0];
            var p=new Vector2(start.x,start.z);
            var y=Ground(p);
            Shell(p,y-.26f,y+4.08f,1.38f,1.12f,Stone(140,132,129));
            Shell(p,y+4.08f,y+4.31f,1.26f,1.38f,Ivory);
            Shell(p,y+4.31f,y+4.49f,1.03f,.91f,Brass);
            Lantern(p,y+4.49f);
        }
        int count=lights.Count;
        if(count<6)throw new InvalidOperationException("Missing arcade caps: "+count);
        // Flush amber eyes in the existing curb, clear of the playable strip.
        foreach(int s in new[]{-1,1})
        foreach(int t in new[]{-1,1})
        {
            var p=Cross(16.6f*s,10.46f*t);
            float y=Ground(p);
            Shell(p,y+.09f,y+.19f,.48f,.43f,Iron);
            Shell(p,y+.19f,y+.22f,.43f,.33f,Gold);
            Shell(p,y+.22f,y+.30f,.33f,0,Flame);
            lights.Add(Pt(p,y+.32f));radii.Add(4.3f);
        }
        Save("Lamps",Vector2.zero);
        BakeGlow(count);
        Debug.Log("ARCADE_LIGHTS_PASS pillars="+count+" curb=4");
    }

    void BakeGlow(int pillars)
    {
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(output+"/Glow.asset");
        if(!mesh){mesh=new Mesh{name="Glow"};AssetDatabase.CreateAsset(mesh,output+"/Glow.asset");}
        var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Glow.mat");
        if(!material)
        {
            var shader=Shader.Find("Ash/Arcade glow");
            if(!shader)throw new InvalidOperationException("Missing glow shader");
            material=new Material(shader);
            AssetDatabase.CreateAsset(material,Folder+"/Glow.mat");
        }
        // Billboards have their own UVs and no stone vertex colours.
        var vertices=new List<Vector3>(lights.Count*4);
        var indices=new List<int>(lights.Count*6);
        var uv=new List<Vector2>();
        var angle=Quaternion.Euler(56,0,0);
        for(int i=0;i<lights.Count;i++)
        {
            int start=vertices.Count;
            float r=i<pillars?3.15f:2.15f;
            var p=lights[i]-angle*Vector3.forward*.54f;
            for(int corner=0;corner<4;corner++)
            {
                var offset=new Vector2(corner==0 || corner==3?-1:1,corner<2?-1:1);
                vertices.Add(p+angle*(Vector3)(offset*r));
                uv.Add(offset);
            }
            indices.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
        }
        mesh.Clear();mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
        mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
        var go=new GameObject("Lantern haze");
        go.transform.SetParent(root.transform,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
    }

    void BakeLightField(float halfX,float halfZ)
    {
        const int n=512;
        var pixels=new byte[n*n];
        for(int i=0;i<lights.Count;i++)
        {
            float cx=(lights[i].x/halfX+1)*(.5f*n)-.5f;
            float cz=(lights[i].z/halfZ+1)*(.5f*n)-.5f;
            float r=radii[i]*n/(2*halfX);
            for(int z=Mathf.Max(0,(int)(cz-r));z<=Mathf.Min(n-1,cz+r);z++)
            for(int x=Mathf.Max(0,(int)(cx-r));x<=Mathf.Min(n-1,cx+r);x++)
            {
                float d=((x-cx)*(x-cx)+(z-cz)*(z-cz))/(r*r);
                if(d>=1)continue;
                float f=(1-d)*(1-d)/(1+3*d);
                pixels[z*n+x]=(byte)Mathf.Max(pixels[z*n+x],Mathf.RoundToInt(f*255));
            }
        }
        string path=output+"/ArcadeLight.asset";
        var field=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(!field)
        {
            field=new Texture2D(n,n,TextureFormat.R8,false,true){name="ArcadeLight",wrapMode=TextureWrapMode.Clamp};
            AssetDatabase.CreateAsset(field,path);
        }
        field.LoadRawTextureData(pixels);
        field.Apply(false,false);
        EditorUtility.SetDirty(field);
    }
}
