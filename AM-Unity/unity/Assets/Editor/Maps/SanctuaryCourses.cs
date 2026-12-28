using System.IO;
using AshLan;
using UnityEditor;
using UnityEngine;

// A continuous coordinate field lets the fragment shader cut crisp joints even
// on curved roads. Bake the expensive nearest-lane search once in the editor.
public static partial class SanctuaryCourses
{
    const int Size = 1024;
    const float Width = 9; // radial range decoded by street() in Relief.shader
    const float Repeat = 4.1f;

    internal static void Bake(ArenaRelief relief, Material material, string source, string folder,
        Color32[] surface,int width,int height)
    {
        var art = relief.GetComponentInParent<ArenaArt>();
        var data = new Color32[Size * Size];
        var baseMask = new SanctuaryGardens.Mask(Path.Combine(source,"art-source/terrain5v5",art.mapId,"base.png"));
        for(int y=0;y<Size;y++)
        for(int x=0;x<Size;x++)
        {
            float plaza=baseMask.At((x+.5f)/Size,(y+.5f)/Size);
            // Classify the source before GPU compression can introduce false
            // coloured seams. A is grass (0), paving (.5), plaza (1).
            var c=surface[(y*height/Size)*width+x*width/Size];
            float grass=Mathf.InverseLerp(-1,9,c.g-c.r)*Mathf.InverseLerp(9,22,c.g-c.b);
            int substrate=Mathf.RoundToInt(Mathf.Lerp(128*(1-grass),255,plaza));
            data[y*Size+x]=new Color32(255,128,128,(byte)substrate);
        }
        float dx=relief.halfX*2/Size, dz=relief.halfZ*2/Size;
        foreach(var lane in art.GetComponentsInChildren<ArenaLane>(true))
        {
            // The central avenue is ten percent wider, including the ford.
            // Scale only the distance field so its pavers retain the same length.
            float reach=lane.name=="mid"?Width*1.1f:Width;
            Vector2 Position(Vector3 waypoint)
            {
                var p=relief.transform.InverseTransformPoint(lane.transform.TransformPoint(waypoint));
                return new Vector2(p.x,p.z);
            }
            float station=0;
            for(int i=1;i<lane.waypoints.Length;i++)
            {
                var a=Position(lane.waypoints[i-1]);
                var b=Position(lane.waypoints[i]);
                float length=(b-a).magnitude;
                if(length<.001f) continue;
                var axis=(b-a)/length;
                int x0=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(a.x,b.x)-reach+relief.halfX)/dx));
                int x1=Mathf.Min(Size,Mathf.CeilToInt((Mathf.Max(a.x,b.x)+reach+relief.halfX)/dx));
                int y0=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(a.y,b.y)-reach+relief.halfZ)/dz));
                int y1=Mathf.Min(Size,Mathf.CeilToInt((Mathf.Max(a.y,b.y)+reach+relief.halfZ)/dz));
                for(int y=y0;y<y1;y++)
                for(int x=x0;x<x1;x++)
                {
                    var offset=new Vector2((x+.5f)*dx-relief.halfX,(y+.5f)*dz-relief.halfZ)-a;
                    float t=Mathf.Clamp(Vector2.Dot(offset,axis),0,length);
                    int radius=Mathf.RoundToInt((offset-axis*t).magnitude*(255/reach));
                    int pixel=y*Size+x;
                    if(radius>=data[pixel].r) continue;
                    float angle=(station+t)*(2*Mathf.PI/Repeat);
                    data[pixel]=new Color32((byte)radius,(byte)(128+127*Mathf.Cos(angle)),
                        (byte)(128+127*Mathf.Sin(angle)),data[pixel].a);
                }
                station+=length;
            }
        }
        BakeDetails(data,source,folder,material,relief.halfX,relief.halfZ);
        var path=folder+"/Courses.png";
        Save(path,data,Size,true);
        material.SetTexture("_Courses",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
    }

    // Rebuild from the shipped lane coordinates without regenerating the level meshes.
    public static void RefreshDetails()
    {
        const string folder="Assets/Resources/Relief/sanctuary-forest-185";
        var material=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Meshes/Surface.mat");
        var relief=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Battlefields/sanctuary-forest-185.prefab")
            .GetComponentInChildren<ArenaRelief>(true);
        var texture=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
        try
        {
            if(!texture.LoadImage(File.ReadAllBytes(folder+"/Courses.png")) || texture.width!=Size || texture.height!=Size)
                throw new InvalidDataException("Invalid lane field");
            BakeDetails(texture.GetPixels32(),Path.GetFullPath(".."),folder,material,relief.halfX,relief.halfZ);
            AssetDatabase.SaveAssets();
        }
        finally { Object.DestroyImmediate(texture); }
    }

    static void BakeDetails(Color32[] data,string source,string folder,Material material,float halfX,float halfZ,
        MapData live=null,SanctuaryGardens.Mask walls=null)
    {
        string masks=Path.Combine(source,"art-source/terrain5v5/sanctuary-forest-185");
        var map=JsonUtility.FromJson<MapData>(File.ReadAllText("Assets/Resources/Match/TwinMoon.json"));
        walls??=new SanctuaryGardens.Mask(Path.Combine(masks,"ridge.png"));
        var brush=live==null?new SanctuaryGardens.Mask(Path.Combine(masks,"brush.png")):Footprints(live,true);
        var field=new Color32[Size*Size];
        // Pre-filter the static contact shadows so the terrain needs just one extra sample.
        for(int y=0;y<Size;y++)
        for(int x=0;x<Size;x++)
        {
            float u=(x+.5f)/Size,v=(y+.5f)/Size;
            float shade=0;
            for(int j=-2;j<=2;j++)
            for(int i=-2;i<=2;i++)
                shade+=walls.At(u+2.5f*i/Size,v+2.5f*j/Size)*(3-Mathf.Abs(i))*(3-Mathf.Abs(j));
            field[y*Size+x]=new Color32(128,128,0,(byte)(255*Mathf.Clamp01(shade/81+brush.At(u,v)*.41f)));
        }
        void Court(CampSite site,float radius,byte kind)
        {
            // RG is the local coordinate of the inlay, B identifies its enamel.
            int cx=Mathf.FloorToInt((.5f+.5f*site.x/halfX)*Size);
            int cy=Mathf.FloorToInt((.5f+.5f*site.z/halfZ)*Size);
            int reach=Mathf.CeilToInt(Size*.68f*radius/Mathf.Min(halfX,halfZ))+3;
            for(int y=Mathf.Max(0,cy-reach);y<=Mathf.Min(Size-1,cy+reach);y++)
            for(int x=Mathf.Max(0,cx-reach);x<=Mathf.Min(Size-1,cx+reach);x++)
            {
                float dx=((2*(x+.5f)/Size-1)*halfX-site.x)/radius;
                float dz=((2*(y+.5f)/Size-1)*halfZ-site.z)/radius;
                int k=y*Size+x;
                if(field[k].b!=0)continue;
                byte zone=dx*dx+dz*dz<=1.75f?kind:(byte)0;
                dx=Mathf.Clamp(dx,-1.36f,1.36f);
                dz=Mathf.Clamp(dz,-1.36f,1.36f);
                field[k]=new Color32((byte)Mathf.RoundToInt(128+92*dx),(byte)Mathf.RoundToInt(128+92*dz),zone,field[k].a);
            }
        }
        foreach(var site in map.camps)Court(site,site.kind=="red"||site.kind=="blue"?5.85f:4.75f,
            (byte)(site.kind=="blue"?100:site.kind=="red"?150:50));
        foreach(var site in map.objectives)Court(site,9.5f,(byte)(site.epic163=="dragon"?200:250));
        string path=folder+"/CourtField.png";
        Save(path,field,Size,true);
        if(material!=null)
        {
            material.SetTexture("_CourtField",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            EditorUtility.SetDirty(material);
        }
        BakeMinimap(data,masks,folder,walls,brush,live);
        Debug.Log($"SANCTUARY_DETAIL_PASS camps={map.camps.Length} objectives={map.objectives.Length}");
    }

    // The ground texture alone omits walls, brush and the two pit entrances.
    // Use the same masks as the meshes and leave live information to the HUD.
    static void BakeMinimap(Color32[] courses,string masks,string folder,SanctuaryGardens.Mask walls,
        SanctuaryGardens.Mask brush,MapData live)
    {
        const int side=512;
        var pixels=new Color32[side*side];
        SanctuaryGardens.Mask Mask(string file)=>new SanctuaryGardens.Mask(Path.Combine(masks,file+".png"));
        var river=Mask("channel");
        var camps=Mask("camp");
        var grove=new Color32(32,72,63,255);
        var path=live==null?new Color32(94,111,82,255):new Color32(73,102,78,255);
        var paving=new Color32(179,157,119,255);
        var bank=new Color32(21,108,145,255);
        var rampart=new Color32(12,30,40,255);
        var reed=new Color32(93,175,96,255);
        const float d=2.2f/side;
        for(int y=0;y<side;y++)
        for(int x=0;x<side;x++)
        {
            float u=(x+.5f)/side,v=(y+.5f)/side;
            var plan=courses[(y*Size/side)*Size+x*Size/side];
            float water=river.At(u,v);
            Color color=Color.Lerp(grove,path,Mathf.InverseLerp(28,120,plan.a));
            float shallow=Mathf.Abs(river.At(u+d,v+d)-river.At(u-d,v-d));
            color=Color.Lerp(color,Color.Lerp(bank,new Color32(64,168,172,255),shallow*.8f),water);
            // Base.png includes isolated tower pads. Only the two highlands
            // should remain when a tower falls, regardless of the viewer's team.
            if(plan.a>192 && Mathf.Abs(u+v-1)>.64f)
                color=u+v<1?new Color32(76,124,137,255):new Color32(151,95,87,255);
            else if(plan.r<218)color=Color.Lerp(paving,bank,water*.47f);
            if(live!=null)
            {
                float s=Mathf.Abs(u+v-1)*1.41421356f*live.halfX;
                float t=Mathf.Abs(v-u)*1.41421356f*live.halfX;
                if(s<144 && t<11.4f)color=Color.Lerp(paving,bank,.47f*Mathf.Clamp01((20-s)*.2f));
            }
            color=Color.Lerp(color,reed,brush.At(u,v));
            float wall=walls.At(u,v);
            float bevel=1-walls.At(u-d,v+d);
            color=Color.Lerp(color,Color.Lerp(rampart,new Color32(61,99,91,255),bevel),wall);
            color=Color.Lerp(color,new Color32(105,101,76,255),camps.At(u,v));
            pixels[y*side+x]=color;
        }
        Save(folder+"/Minimap.png",pixels,side,false);
    }

    // Bake only the chart for the wide lane. Original charts remain in use
    // for legacy matches. Distances are measured perpendicular to mid.
    internal static void BakeWideMinimap(MapData map,string folder)
    {
        string source="Assets/Resources/Relief/"+map.id+"/Minimap.png";
        var chart=new Texture2D(2,2,TextureFormat.RGBA32,false);
        try
        {
            if(!chart.LoadImage(File.ReadAllBytes(source)))throw new InvalidDataException(source);
            int n=chart.width;
            var pixels=chart.GetPixels32();
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                float s=Mathf.Abs(x+y+1-n)*1.41421356f*map.halfX/n;
                float t=(y-x)*1.41421356f*map.halfX/n;
                float d=Mathf.Abs(t);
                if(d>=18.5f || s>=162)continue;
                float fade=Mathf.Clamp01((162-s)/16);
                float delta=2.4f*fade*Mathf.Clamp01((s-20)/15);
                float original=d<9.8f+delta ? d-delta*Mathf.Clamp01((d-6)/(3.8f+delta))
                    : d-delta*(18.5f-d)/(8.7f-delta);
                float shift=(d-original)*Mathf.Sign(t)*.35355339f/map.halfX;
                var color=chart.GetPixelBilinear((x+.5f)/n+shift,(y+.5f)/n-shift);
                float edge=Mathf.Lerp(9.5f,11.4f,fade);
                if(d<edge && s<144)
                    color=Color.Lerp(new Color32(179,157,119,255),new Color32(21,108,145,255),
                        .47f*Mathf.Clamp01((20-s)*.2f));
                pixels[y*n+x]=color;
            }
            if(map.unityJungle==MapData.TideLayout)
            {
                var bank=System.Array.Find(map.walls23,w=>w.kind=="headrace").points;
                for(int y=0;y<n;y++)
                for(int x=0;x<n;x++)
                {
                    float wx=((x+.5f)/n*2-1)*map.halfX,wz=((y+.5f)/n*2-1)*map.halfZ;
                    if(wx<90 || wx>120 || wz<-105 || wz>-72)continue;
                    bool inside=false;
                    for(int i=0,j=bank.Length-1;i<bank.Length;j=i++)
                    {
                        var a=bank[i];var b=bank[j];
                        if((a.z>wz)!=(b.z>wz) && wx<(b.x-a.x)*(wz-a.z)/(b.z-a.z)+a.x)inside=!inside;
                    }
                    if(inside)pixels[y*n+x]=new Color32(36,36,55,255);
                }
            }
            Save(folder+"/Minimap.png",pixels,n,false);
        }
        finally { Object.DestroyImmediate(chart); }
    }

    internal static void Save(string path,Color32[] data,int size,bool linear)
    {
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,false,linear);
        try
        {
            texture.SetPixels32(data);
            texture.Apply();
            File.WriteAllBytes(path,texture.EncodeToPNG());
        }
        finally { Object.DestroyImmediate(texture); }
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        if(importer.sRGBTexture==linear || importer.wrapMode!=TextureWrapMode.Clamp ||
            importer.textureCompression!=TextureImporterCompression.Uncompressed)
        {
            importer.sRGBTexture=!linear;
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
