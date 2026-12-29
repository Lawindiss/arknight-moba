using System;
using System.Reflection;
using System.Threading.Tasks;
using AshLan;
using AshRules;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BattleSetupSmoke
{
    const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Instance;

    static void Check(bool ok,string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Requires an isolated batch editor");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var source=Resources.Load<TextAsset>("Match/Config").text;
        var rules=RuleCatalog.ParseForMatch(source,out var settings);
        var live=JObject.Parse(Encoding.UTF8.GetString(settings));
        foreach(var key in new[]{"map","solids","archivedMaps171"})
            Check(live[key]==null || !live[key].HasValues,"Unneeded level data in VM payload: "+key);
        foreach(var key in new[]{"maps17","items","heroes"})
            Check(JToken.DeepEquals(live[key],rules.GetSection(key)),"Changed live rules: "+key);
        // Column offsets must never be applied to a different line.
        RuleCatalog.ParseForMatch("\n"+source,out var pretty);
        Check(Encoding.UTF8.GetString(pretty)=="\n"+source,"Multiline configuration was sliced");
        var type=typeof(EmbeddedMatch);
        using var engine=(EmbeddedMatch)Activator.CreateInstance(type,Hidden,null,new object[]{true,true,settings},null);
        var init=(Task)type.GetProperty("Ready",Hidden).GetValue(engine);
        init.GetAwaiter().GetResult();
        var options=new MatchOptions {map="sanctuary-forest-185",hero="chen",team="A"};
        var begin=(Task<(MapData map,Snapshot view)>)type.GetMethod("ScheduleBegin",Hidden).Invoke(engine,new object[]{options,Type.Missing,Type.Missing});
        var (map,view)=begin.GetAwaiter().GetResult();
        Check(JsonUtility.ToJson(map)==JsonUtility.ToJson(engine.Map(options.map)), "MapData differs after projection");
        Check(view.time==0 && view.roster.Length==10 && Array.Exists(view.units,u=>u.id=="local" && u.hero=="chen"),"Wrong opening state");

        var root=Resources.Load<GameObject>("Battlefields/"+options.map);
        var camera=new GameObject("Battle setup smoke").AddComponent<Camera>();
        var material=Array.Find(root.GetComponentsInChildren<MeshRenderer>(true),r=>r.sharedMaterial.shader.name=="Ash/City enamel and limestone").sharedMaterial;
        var oldFog=material.GetTexture("_Vision");
        Material local=null;
        try
        {
            using var field=new Battlefield(camera,map,Texture2D.whiteTexture);
            var relief=(ArenaRelief)typeof(Battlefield).GetField("relief",Hidden).GetValue(field);
            var fog=(Texture2D)typeof(Battlefield).GetField("fog",Hidden).GetValue(field);
            int count=0;
            foreach (var r in relief.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m=r.sharedMaterial;
                if (m.shader!=material.shader || !SystemInfo.supportsInstancing || r.HasPropertyBlock()) continue;
                if (local==null) local=m;
                Check(m!=material && local==m && m.enableInstancing && m.GetTexture("_Vision")==fog &&
                    m.GetFloat("_FogEnabled")==1, "Shared palette lost team fog");
                count++;
            }
            Check(!SystemInfo.supportsInstancing || count>1,"Missing instanced renderers");
            Check(material.GetTexture("_Vision")==oldFog,"Modified the authored palette");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }
        Check(local==null,"Leaked a runtime palette");
        Debug.Log($"BATTLE_SETUP_PASS asynchronous VM, opening view, map projection, {settings.Length} bytes and fog isolation");
    }
}
