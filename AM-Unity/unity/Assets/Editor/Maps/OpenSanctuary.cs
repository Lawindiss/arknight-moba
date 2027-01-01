using System;
using System.IO;
using AshLan;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public sealed partial class SundialAuthoring
{
    // Keep earlier editions intact. Reuse unchanged Tideworks meshes by
    // reference and bake the replacement walls from the playable map.
    void BuildOpen(MapData map)
    {
        output="Assets/Resources/"+map.DistrictPath;
        root.name=Path.GetFileName(output);
        if(!AssetDatabase.IsValidFolder(output))
            AssetDatabase.CreateFolder("Assets/Resources/Relief",root.name);
        var prior=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+".prefab");
        foreach(Transform child in prior.transform)
        {
            string name=child.name;
            if(name.StartsWith("Reach",StringComparison.Ordinal))
            {
                string id="sr-wall-"+name.Substring(5,3);
                if(!Array.Exists(map.walls23,w=>w.id==id && w.kind!="arcade"))continue;
            }
            else if(name.StartsWith("Spillway-",StringComparison.Ordinal) ||
                    name.StartsWith("Lamps-",StringComparison.Ordinal) || name=="Lantern haze")continue;
            Object.Instantiate(child,root.transform,false).name=name;
        }
        foreach(var wall in map.walls23)
        {
            if(wall.kind!="arcade")continue;
            Works(int.Parse(wall.id.Substring(8)),Array.ConvertAll(wall.layout185.axis,p=>Land(p.x,p.z)));
        }
        foreach(var bed in map.brushes)
            if(bed.id?.StartsWith("garden-",StringComparison.Ordinal)==true)Reeds(bed);

        // The old trees were batched by quadrant. Replant only the surviving
        // strips so opened paths contain neither trunks nor cast shadows.
        var plan=new SanctuaryCourtyard.Seating(Path.GetFullPath(".."),map,scale);
        var rng=new System.Random(3185);
        var groves=new CityPropMesh[4];
        for(int i=0;i<groves.Length;i++)groves[i]=new CityPropMesh(true);
        foreach(var court in plan.courts)
        {
            if(court.gate)continue;
            var p=court.At(.5f);
            SanctuaryCourtyard.Grove(surface,groves[(p.x>0?1:0)+(p.y>0?2:0)],court,plan,rng);
        }
        var walls=SanctuaryCourses.Footprints(map,false);
        var paths=SanctuaryCourses.BakeOpen(map,output,walls,scale);
        SanctuaryGardens.OuterGardens(surface,groves,walls);
        if(map.GardenSanctuary)SanctuaryGardens.Borders(surface,groves,plan,map,scale,walls,paths);
        foreach(var grove in groves)
        {
            Save("Grove",Vector2.zero,grove);
            root.transform.GetChild(root.transform.childCount-1).localScale=Vector3.one*scale;
        }
        BakeLights(map);
        CourtArchitecture(map);
        BakeLightField(map.halfX,map.halfZ);
        LandMask(map);
        PrefabUtility.SaveAsPrefabAsset(root,output+".prefab",out bool saved);
        if(!saved)throw new IOException(output);
        AssetDatabase.SaveAssets();
        Debug.Log("OPEN_SANCTUARY_BAKE_PASS walls="+map.walls23.Length+" parts="+root.transform.childCount);
    }
}

public static partial class SanctuaryCourses
{
    // Scan-convert the actual loops, including the concave perimeter and
    // the two open boss pits. This also includes the ford reeds.
    internal static SanctuaryGardens.Mask Footprints(MapData map,bool brush)
    {
        var pixels=new Color32[Size*Size];
        var row=new System.Collections.Generic.List<float>();
        void Fill(Point[] points)
        {
            for(int y=0;y<Size;y++)
            {
                float z=((y+.5f)*2/Size-1)*map.halfZ;
                row.Clear();
                var a=points[points.Length-1];
                foreach(var b in points)
                {
                    if((a.z>z)!=(b.z>z))
                        row.Add(a.x+(b.x-a.x)*(z-a.z)/(b.z-a.z));
                    a=b;
                }
                row.Sort();
                int Pixel(float x)=>Mathf.Clamp(Mathf.CeilToInt((x/map.halfX+1)*.5f*Size-.5f),0,Size);
                for(int i=1;i<row.Count;i+=2)
                {
                    int end=Pixel(row[i]);
                    for(int x=Pixel(row[i-1]);x<end;x++)pixels[y*Size+x].r=255;
                }
            }
        }
        if(brush)foreach(var bed in map.brushes)Fill(bed.points28);
        else foreach(var wall in map.walls23)Fill(wall.points);
        return new SanctuaryGardens.Mask(pixels,Size);
    }

    internal static SanctuaryGardens.Mask BakeOpen(MapData map,string folder,SanctuaryGardens.Mask walls,float scale)
    {
        var texture=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
        Color32[] data;
        try
        {
            string file="Assets/Resources/Relief/"+map.id+"/Courses.png";
            if(!texture.LoadImage(File.ReadAllBytes(file)) || texture.width!=Size || texture.height!=Size)
                throw new InvalidDataException(file);
            data=texture.GetPixels32();
        }
        finally { Object.DestroyImmediate(texture); }

        // The paving coordinates and bases are unchanged. Replace the fine
        // paths in the jungle alpha channel with broad, connected walks.
        var trails=new float[data.Length];
        float density=Size/(2*map.halfX);
        void Trail(float radius,params (float x,float z)[] path)
        {
            var line=Array.ConvertAll(path,p=>new Vector2(p.x,p.z)*density+Vector2.one*(Size*.5f));
            // Round the bends and preserve both lane junctions.
            for(int pass=0;pass<3;pass++)
            {
                var smooth=new Vector2[line.Length*2];
                smooth[0]=line[0];smooth[smooth.Length-1]=line[line.Length-1];
                for(int i=1;i<line.Length;i++)
                {
                    smooth[2*i-1]=Vector2.Lerp(line[i-1],line[i],.25f);
                    smooth[2*i]=Vector2.Lerp(line[i-1],line[i],.75f);
                }
                line=smooth;
            }
            for(int i=1;i<line.Length;i++)
            {
                var a=line[i-1];var b=line[i];var d=b-a;
                float r=radius*density;
                var lo=Vector2Int.Max(Vector2Int.zero,Vector2Int.FloorToInt(Vector2.Min(a,b)-Vector2.one*r));
                var hi=Vector2Int.Min(Vector2Int.one*(Size-1),Vector2Int.CeilToInt(Vector2.Max(a,b)+Vector2.one*r));
                for(int y=lo.y;y<=hi.y;y++)
                for(int x=lo.x;x<=hi.x;x++)
                {
                    var p=new Vector2(x+.5f,y+.5f)-a;
                    float distance=(p-d*Mathf.Clamp01(Vector2.Dot(d,p)/d.sqrMagnitude)).magnitude;
                    if(distance>=r)continue;
                    int k=y*Size+x;
                    float w=Mathf.SmoothStep(0,1,Mathf.InverseLerp(r,.46f*r,distance));
                    trails[k]=trails[data.Length-1-k]=Mathf.Max(trails[k],w);
                }
            }
        }
        // Red side. Keep one long route from the gate to the river and
        // cross-links to the lane, buff and ford.
        Trail(7,(-96,-87),(-83,-56),(-81,-29),(-85,-16),(-111,-11),(-116,6),(-111,18),(-85,14),(-73,23),(-71,40),(-72,57),(-86,88),(-106,114));
        Trail(6,(-137,-60),(-114,-52),(-82,-54),(-60,-64));
        Trail(6,(-136,-3),(-115,4),(-111,18),(-101,38),(-106,55),(-111,71),(-132,80));
        Trail(5.5f,(-106,48),(-95,42),(-81,45),(-72,39),(-57,47),(-40,55));
        Trail(5.5f,(-86,14),(-96,27),(-102,39),(-106,49));
        Trail(7,(-86,14),(-61,21),(-52,10),(-56,-9),(-40,-28),(-27,-29));
        Trail(6,(-91,-15),(-62,-13),(-45,-5),(-21,1));
        // Blue side. Leave the two approaches around the buff independent.
        Trail(7,(-33,136),(-33,111),(-18,104),(-5,111),(13,109),(26,96),(54,94),(74,90),(90,97));
        Trail(7,(-20,105),(-12,86),(-16,62),(-25,42),(-36,28));
        Trail(6,(-16,60),(4,62),(28,65),(46,63),(64,78),(55,95),(51,114),(55,136));
        Trail(6,(13,109),(10,88),(26,83),(25,68),(38,59),(52,46));
        Trail(6,(-2,62),(-10,41),(7,21));
        for(int y=0;y<Size;y++)
        for(int x=0;x<Size;x++)
        {
            int k=y*Size+x;
            float wx=(x+.5f-Size*.5f)/density,wz=(y+.5f-Size*.5f)/density;
            float edge=Mathf.Max(Mathf.Abs(wx),Mathf.Abs(wz));
            if(edge>=139 || data[k].a>128)continue;
            float weight=Mathf.InverseLerp(139,128,edge)*Mathf.InverseLerp(10,19,Mathf.Abs(wx-wz))*
                Mathf.InverseLerp(192,174,Mathf.Abs(wx+wz));
            float verge=(Mathf.PerlinNoise(wx*.19f+72,wz*.19f+32)-.5f)*.46f;
            data[k].a=(byte)Mathf.RoundToInt(Mathf.Lerp(data[k].a,128*Mathf.Clamp01(trails[k]+verge),weight));
        }
        Save(folder+"/Courses.png",data,Size,true);
        BakeDetails(data,Path.GetFullPath(".."),folder,null,map.halfX/scale,map.halfZ/scale,map,walls);
        return new SanctuaryGardens.Mask(data,Size,true);
    }
}
