using System;
using System.IO;
using AshLan;
using UnityEditor;
using UnityEngine;

// Project static silhouettes once in the editor. The terrain samples the result
// together with the channel coverage, even on clients without real-time shadows.
public static class SanctuaryLighting
{
    internal const int Size=2048;
    const string Folder="Assets/Resources/Relief/sanctuary-forest-185";

    public static void Bake(ArenaRelief relief,string source)
    {
        var shade=new byte[Size*Size];
        var ground=relief.transform.Find("Ground");
        var paving=relief.transform.Find("Paving");
        var harbor=relief.transform.Find("Harbor");
        foreach(var filter in relief.GetComponentsInChildren<MeshFilter>())
        {
            if((harbor && filter.transform.IsChildOf(harbor)) || filter.transform.IsChildOf(ground) || (paving && filter.transform.IsChildOf(paving)) ||
               filter.name=="Contact shadow" || filter.sharedMesh==null) continue;
            var transform=relief.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            var vertices=filter.sharedMesh.vertices;
            var projected=new Vector2[vertices.Length];
            for(int i=0;i<vertices.Length;i++)
            {
                Vector3 p=transform.MultiplyPoint3x4(vertices[i]);
                float h=Mathf.Max(0,p.y-relief.Height(p.x,p.z));
                projected[i]=new Vector2(((p.x+1.22f*h)/relief.halfX+1)*(.5f*Size),
                    ((p.z+.82f*h)/relief.halfZ+1)*(.5f*Size));
            }
            var indices=filter.sharedMesh.triangles;
            for(int i=0;i<indices.Length;i+=3)
                Raster(shade,projected[indices[i]],projected[indices[i+1]],projected[indices[i+2]]);
        }
        var blurred=new byte[shade.Length];
        Blur(shade,blurred,1);
        Blur(blurred,shade,Size);
        // Wider low-contrast penumbra below the sharp, sunlit silhouettes.
        var soft=new byte[shade.Length];
        Blur(shade,blurred,1,3);
        Blur(blurred,soft,Size,3);
        for(int i=0;i<shade.Length;i++) shade[i]=(byte)((shade[i]*3+soft[i])/4);
        var material=ground.GetComponentInChildren<MeshRenderer>().sharedMaterial;
        var channel=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
        var mask=new Texture2D(Size,Size,TextureFormat.RGB24,false,true);
        const string path=Folder+"/GardenMask.png";
        try
        {
            var sourceFile=Path.Combine(source,"art-source/terrain5v5/sanctuary-forest-185/channel.png");
            if(!channel.LoadImage(File.ReadAllBytes(sourceFile)))throw new InvalidDataException(sourceFile);
            var water=channel.GetPixels32();
            int width=channel.width,height=channel.height;
            // The blue channel adds stone grain and a sharpened mortar line at play distance.
            // Reuse the temporary texture rather than enabling read/write on the shipped surface.
            string surface=AssetDatabase.GetAssetPath(relief.surface);
            if(!channel.LoadImage(File.ReadAllBytes(surface))) throw new InvalidDataException(surface);
            var pixels=channel.GetPixels32();
            int w=channel.width,h=channel.height;
            SanctuaryCourses.Bake(relief,material,source,Folder,pixels,w,h);
            var packed=new Color32[shade.Length];
            float Luma(int index) => (pixels[index].r+pixels[index].g*2+pixels[index].b)*.25f;
            for(int z=0;z<Size;z++)
            for(int x=0;x<Size;x++)
            {
                int i=z*Size+x;
                var sample=water[(z*height/Size)*width+x*width/Size];
                int s=Mathf.Clamp(z*h/Size,1,h-2)*w+Mathf.Clamp(x*w/Size,1,w-2);
                float joint=Luma(s)-(Luma(s-w)+Luma(s+w)+Luma(s-1)+Luma(s+1))*.25f;
                float wash=Mathf.PerlinNoise(x*.014f,z*.014f)-.5f;
                float grain=Mathf.PerlinNoise(x*.37f,z*.37f)-.5f;
                int tone=Mathf.RoundToInt(128+Mathf.Clamp(joint,-16,12)*4+74*wash+62*grain);
                packed[i]=new Color32(shade[i],sample.r,(byte)Mathf.Clamp(tone,0,255),255);
            }
            mask.SetPixels32(packed);
            mask.Apply();
            File.WriteAllBytes(path,mask.EncodeToPNG());
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(channel);
            UnityEngine.Object.DestroyImmediate(mask);
        }
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        if(importer.sRGBTexture || importer.wrapMode!=TextureWrapMode.Clamp)
        {
            importer.sRGBTexture=false;
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        material.SetTexture("_GardenMask",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        material.SetFloat("_SunlitCanal",1);
        material.EnableKeyword("_SUNLIT_CANAL");
        EditorUtility.SetDirty(material);
    }

    internal static void Raster(byte[] pixels,Vector2 a,Vector2 b,Vector2 c)
    {
        int minX=Math.Max(0,(int)Math.Min(a.x,Math.Min(b.x,c.x)));
        int maxX=Math.Min(Size-1,(int)Math.Max(a.x,Math.Max(b.x,c.x)));
        int minY=Math.Max(0,(int)Math.Min(a.y,Math.Min(b.y,c.y)));
        int maxY=Math.Min(Size-1,(int)Math.Max(a.y,Math.Max(b.y,c.y)));
        var ab=b-a;
        var ac=c-a;
        float area=ab.x*ac.y-ab.y*ac.x;
        if(Math.Abs(area)<.0001f)return;
        float inverse=1/area;
        for(int y=minY;y<=maxY;y++)
        for(int x=minX;x<=maxX;x++)
        {
            float dx=x+.5f-a.x,dy=y+.5f-a.y;
            float v=(dx*ac.y-dy*ac.x)*inverse;
            float w=(ab.x*dy-ab.y*dx)*inverse;
            if(v>=0 && w>=0 && v+w<=1)pixels[y*Size+x]=255;
        }
    }

    internal static void Blur(byte[] input,byte[] output,int stride,int step=1)
    {
        stride*=step;
        for(int y=2*step;y<Size-2*step;y++)
        for(int x=2*step;x<Size-2*step;x++)
        {
            int i=y*Size+x;
            int sum=input[i-2*stride]+4*input[i-stride]+6*input[i]+4*input[i+stride]+input[i+2*stride];
            output[i]=(byte)(sum/16);
        }
    }
}
