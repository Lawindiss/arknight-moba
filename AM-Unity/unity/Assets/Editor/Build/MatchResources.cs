using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public sealed class MatchResources : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;
    public void OnPreprocessBuild(BuildReport report) => Sync();
    [InitializeOnLoadMethod] static void Initialize() => EditorApplication.delayCall += Sync;

    [MenuItem("LAN/Sync AM-main battle data")]
    public static void Sync()
    {
        string game = Path.GetFullPath(Path.Combine(Application.dataPath, "../../game"));
        string destination = Path.Combine(Application.dataPath, "Resources/Match");
        if(!File.Exists(Path.Combine(game,"lan-core.cjs")))
        {
            foreach(string name in new[]{"Core.bytes","Config.bytes","Draft.bytes","Studio.bytes"})
                if(!File.Exists(Path.Combine(destination,name)))
                    throw new BuildFailedException("Missing bundled battle resource "+name+". Restore the Unity project resources or the AM-main game directory.");
            return;
        }
        Directory.CreateDirectory(destination);
        string core=Path.Combine(game,"lan-core.cjs"), bundledCore=Path.Combine(destination,"Core.bytes");
        if (!File.Exists(bundledCore) || Digest(core)!=Digest(bundledCore))
        {
            File.Copy(core,bundledCore,true);
            AssetDatabase.ImportAsset("Assets/Resources/Match/Core.bytes");
        }
        SyncConfig(Path.Combine(game,"lan-config.json"),destination);
        string server=File.ReadAllText(Path.Combine(game,"lan-server.cjs"));
        int start=server.IndexOf("const createDraft149s=function",System.StringComparison.Ordinal);
        int end=server.IndexOf("/* DRAFT_PREVIEW149X server */",System.StringComparison.Ordinal);
        if(start<0 || end<start)throw new BuildFailedException("Draft source markers changed");
        string draft=server.Substring(start,end-start).Replace("require('./lan-core.cjs').TheresisTrial","module.exports.TheresisTrial");
        string draftFile=Path.Combine(destination,"Draft.bytes");
        if(!File.Exists(draftFile)||File.ReadAllText(draftFile)!=draft)
        { File.WriteAllText(draftFile,draft);AssetDatabase.ImportAsset("Assets/Resources/Match/Draft.bytes"); }
        start=server.IndexOf("const round=n=>+n.toFixed(8)",System.StringComparison.Ordinal);
        end=server.IndexOf("// Four independent map workspaces.",System.StringComparison.Ordinal);
        if(start<0||end<start)throw new BuildFailedException("MapStudio source markers changed");
        string studio="const unityStudio=(()=>{const module={};\n"+server.Substring(start,end-start)
            +"\nreturn {studioTemplate157,MapStudio157};})();";
        string studioFile=Path.Combine(destination,"Studio.bytes");
        if(!File.Exists(studioFile)||File.ReadAllText(studioFile)!=studio)
        {File.WriteAllText(studioFile,studio);AssetDatabase.ImportAsset("Assets/Resources/Match/Studio.bytes");}
    }

    const string Sanctuary="sanctuary-forest-185";

    static string Digest(string path)
    {
        using var file=File.OpenRead(path);
        using var sha=SHA256.Create();
        return Convert.ToBase64String(sha.ComputeHash(file));
    }

    static void SyncConfig(string source,string destination)
    {
        string overlay=Path.Combine(destination,"TwinMoon.json");
        string towerFile=Path.Combine(destination,"LaneTowers.json");
        string hullFile=Path.Combine(destination,"TowerFootprints254.json");
        string target=Path.Combine(destination,"Config.bytes");
        string stamp=Path.Combine(Application.dataPath,"../Library/AshLan.MatchConfig.hash");
        string inputs="twin-moon-v"+AshLan.MapData.SanctuaryLayout+"-fixed4:"+Digest(source)+":"+Digest(overlay)+":"+Digest(towerFile)+":"+Digest(hullFile)+":";
        string previous=File.Exists(target)?Digest(target):null;
        if(previous!=null && File.Exists(stamp) && File.ReadAllText(stamp)==inputs+previous)return;

        var sanctuary=ReadObject(overlay);
        if((int?)sanctuary["unityJungle"]!=AshLan.MapData.SanctuaryLayout || !(sanctuary["walls23"] is JArray walls) || walls.Count==0)
            throw new BuildFailedException("Invalid TwinMoon layout");
        var config=ReadObject(source);
        var towerMaps=ReadObject(towerFile);
        var hulls=ReadObject(hullFile);
        foreach(string id in ReliefAuthoring.Maps)
        {
            var entry=config["maps17"]?[id] as JObject;
            var sites=towerMaps[id] as JObject;
            if((string)entry?["map"]?["id"]!=id || (id!=Sanctuary && sites==null))
                throw new BuildFailedException("Missing lane layout for "+id);
            ApplyLayout(entry,sites,sanctuary);
            // Share local offsets between the simulator and VM-free guests.
            if(hulls[id]!=null)entry["unityHulls254"]=hulls[id].DeepClone();
            if((string)config["map"]?["id"]==id)ApplyLayout(config,sites,sanctuary);
        }

        string temporary=stamp+".tmp";
        try
        {
            using(var writer=new JsonTextWriter(new StreamWriter(temporary,false,new UTF8Encoding(false))))
                config.WriteTo(writer);
            string result=Digest(temporary);
            if(result!=previous)
            {
                File.Copy(temporary,target,true);
                AssetDatabase.ImportAsset("Assets/Resources/Match/Config.bytes");
            }
            File.WriteAllText(stamp,inputs+result);
        }
        finally { File.Delete(temporary); }
    }

    static JObject ReadObject(string file)
    {
        using var text=File.OpenText(file);
        using var json=new JsonTextReader(text) { DateParseHandling=DateParseHandling.None, FloatParseHandling=FloatParseHandling.Decimal };
        return JObject.Load(json);
    }

    static void ApplyLayout(JObject layer,JObject sites,JObject sanctuary)
    {
        var map=(JObject)layer["map"];
        // The Unity layout supplies complete arrays, including the tower sites.
        // Apply it independently to the default entry and to the map catalogue.
        if((string)map["id"]==Sanctuary)
        {
            foreach(var field in sanctuary.Properties())map[field.Name]=field.Value.DeepClone();
        }
        else ApplyTowerSites(map,sites);

        var solids=SolidsForMap((JArray)map["walls23"]);
        map["solids23"]=solids;
        map["solids149j"]=solids.DeepClone();
        layer["solids"]=solids.DeepClone();
    }

    static void ApplyTowerSites(JObject map,JObject sites)
    {
        var walls=(JArray)map["walls23"];
        // The old terrain includes some tower plinths as permanent walls.
        // Retire only the named footprints, leaving the lane centerline walkable.
        var retired=new HashSet<string>();
        foreach(string team in new[]{"towersA","towersE"})
        foreach(JObject tower in (JArray)map[team])
        {
            if((string)tower["lane"]=="core")continue;
            string id=(string)tower["id"];
            if(!(sites[id] is JObject point) || point["x"]==null || point["z"]==null)
                throw new BuildFailedException("Missing lane tower "+id);
            tower["x"]=point["x"].DeepClone();
            tower["z"]=point["z"].DeepClone();
            if(point["oldFooting"]!=null)retired.Add((string)point["oldFooting"]);
        }
        for(int i=walls.Count-1;i>=0;i--)
            if(retired.Remove((string)walls[i]["id"]))walls.RemoveAt(i);
        if(retired.Count>0)throw new BuildFailedException("Unknown tower footprint "+string.Join(", ",retired));
    }

    static JValue Coordinate(long value) =>
        value%10000==0?new JValue(value/10000):new JValue(value/10000m);

    // Match Number.toFixed(4) on the actual binary value. Multiplying a
    // double by 10000 before rounding can turn a near tie into an exact tie.
    // These are finite map coordinates. 10000 = 625 * 2^4, so the scaled
    // 53-bit significand and rounding bias both fit in a 64-bit integer.
    static long Fixed4(double value)
    {
        ulong bits=(ulong)BitConverter.DoubleToInt64Bits(Math.Abs(value));
        int shift=1023+52-4-(int)(bits>>52);
        if(shift>=64)return 0;
        if(shift<=0)throw new BuildFailedException("Invalid wall coordinate");
        const ulong leading=1UL<<52;
        ulong scaled=((bits&(leading-1))|leading)*625;
        long units=(long)((scaled+(1UL<<(shift-1)))>>shift);
        return value<0?-units:units;
    }

    // Match tools/close-sanctuary-gaps.cjs. The first wall at a rounded
    // perimeter point owns the sample, including across polygon seams.
    static JArray SolidsForMap(JArray walls)
    {
        var seen=new HashSet<(long,long)>();
        var solids=new JArray();
        foreach(var wall in walls)
        {
            if((bool?)wall["collision"]==false || (bool?)wall["blocking28"]==false)continue;
            var points=(JArray)wall["points"];
            for(int i=0;i<points.Count;i++)
            {
                var a=points[i];
                var b=points[(i+1)%points.Count];
                double x0=(double)a["x"],z0=(double)a["z"];
                double dx=(double)b["x"]-x0,dz=(double)b["z"]-z0;
                int count=Math.Max(1,(int)Math.Ceiling(Math.Sqrt(dx*dx+dz*dz)/1.1));
                for(int j=0;j<count;j++)
                {
                    long x=Fixed4(x0+dx*j/count);
                    long z=Fixed4(z0+dz*j/count);
                    if(!seen.Add((x,z)))continue;
                    solids.Add(new JObject { ["x"]=Coordinate(x),["z"]=Coordinate(z),["r"]=.22m,["sourceWall28"]=(string)wall["id"] });
                }
            }
        }
        return solids;
    }
}

public sealed class MatchPluginSettings : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        bool neutral=assetPath.StartsWith("Assets/Resources/Neutrals/");
        if (!neutral && !assetPath.StartsWith("Assets/Resources/Actors/")) return;
        var texture=(TextureImporter)assetImporter;
        // Keep the square cells intact. The longest native timeline uses
        // 32 columns of 256 px, with multiple actions packed vertically.
        if(neutral) texture.maxTextureSize=8192;
        texture.mipmapEnabled=false;
        texture.npotScale=TextureImporterNPOTScale.None;
        texture.alphaIsTransparency=true;
        texture.wrapMode=TextureWrapMode.Clamp;
    }
    void OnPreprocessAsset()
    {
        if (!(assetPath.StartsWith("Assets/Plugins/Android/arm64-v8a/") && assetPath.EndsWith(".so")) &&
            !(assetPath.StartsWith("Assets/Plugins/x86_64/") && assetPath.EndsWith(".dll"))) return;
        var plugin = (PluginImporter)assetImporter;
        bool android = assetPath.EndsWith(".so");
        plugin.SetCompatibleWithAnyPlatform(false);
        plugin.SetCompatibleWithEditor(!android);
        if (!android)
        {
            plugin.SetEditorData("OS","Windows");
            plugin.SetEditorData("CPU","x86_64");
        }
        var platform = android ? BuildTarget.Android : BuildTarget.StandaloneWindows64;
        plugin.SetCompatibleWithPlatform(platform,true);
        plugin.SetPlatformData(platform,"CPU",android ? "ARM64" : "x86_64");
    }
}
