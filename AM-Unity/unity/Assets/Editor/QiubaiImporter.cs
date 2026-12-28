#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.AssetImporters;
using System;
using System.IO;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;

// Import only data from the supplied clip. No MonoBehaviours, asset-bundle
// scripts, foreign renderer references or post effects survive this boundary.
[ScriptedImporter(10,"qfx")]
public sealed class QiubaiImporter : ScriptedImporter
{
    [Serializable] class Pack { public string hero; public Group[] groups; public Geometry[] meshes; }
    [Serializable] class Group { public string name; public Part[] nodes; }
    [Serializable] class Geometry { public string name; public Vector3[] vertices; public Vector2[] uv; public int[] tri; }
    [Serializable] class Part
    {
        public int mode,parent,alignment,render,bursts;
        public string name,mesh,settings,material,texture;
        public Quaternion rot;
        public Vector3 pos,scale;
        public Color tint;
        public Vector4 curve,uvFlow;
        public float life,size,vel,stretch;
    }

    static float F(JToken j,string key)=>(float)j[key];
    static Vector3 V(JToken v)=>new Vector3(F(v,"x"),F(v,"y"),F(v,"z"));
    static Color C(JToken v)=>new Color(F(v,"r"),F(v,"g"),F(v,"b"),F(v,"a"));
    static AnimationCurve Keys(JToken j)
    {
        var list=new List<Keyframe>();
        foreach(var key in j["m_Curve"])
            list.Add(new Keyframe(F(key,"time"),F(key,"value"),F(key,"inSlope"),F(key,"outSlope"),F(key,"inWeight"),F(key,"outWeight"))
            {weightedMode=(WeightedMode)(int)key["weightedMode"]});
        return new AnimationCurve(list.ToArray());
    }
    static ParticleSystem.MinMaxCurve Curve(JToken j)
    {
        float v=F(j,"scalar");
        switch((int)j["minMaxState"])
        {
            case 0:return new ParticleSystem.MinMaxCurve(v);
            case 1:return new ParticleSystem.MinMaxCurve(v,Keys(j["maxCurve"]));
            case 2:return new ParticleSystem.MinMaxCurve(v,Keys(j["minCurve"]),Keys(j["maxCurve"]));
            case 3:return new ParticleSystem.MinMaxCurve(F(j,"minScalar"),v);
            default:throw new InvalidDataException("Unexpected curve: "+j.Path);
        }
    }
    static Gradient GradientOf(JToken j)
    {
        var gradient=new Gradient();
        var colors=new GradientColorKey[(int)j["m_NumColorKeys"]];
        var alpha=new GradientAlphaKey[(int)j["m_NumAlphaKeys"]];
        for(int n=0;n<colors.Length;n++)colors[n]=new GradientColorKey(C(j["key"+n]),F(j,"ctime"+n)/65535f);
        for(int n=0;n<alpha.Length;n++)alpha[n]=new GradientAlphaKey(F(j["key"+n],"a"),F(j,"atime"+n)/65535f);
        gradient.SetKeys(colors,alpha);
        return gradient;
    }
    static void ApplySource(ParticleSystem ps,JToken j)
    {
        var p=ps.main;var start=j["InitialModule"];
        p.duration=F(j,"lengthInSec");p.loop=(bool)j["looping"];
        p.startDelay=Curve(j["startDelay"]);p.startSpeed=Curve(start["startSpeed"]);
        p.startLifetime=Curve(start["startLifetime"]);
        p.startSize3D=(bool)start["size3D"];p.startSizeX=Curve(start["startSize"]);
        if(p.startSize3D){p.startSizeY=Curve(start["startSizeY"]);p.startSizeZ=Curve(start["startSizeZ"]);}
        p.startRotation3D=(bool)start["rotation3D"];p.startRotationZ=Curve(start["startRotation"]);
        if(p.startRotation3D){p.startRotationX=Curve(start["startRotationX"]);p.startRotationY=Curve(start["startRotationY"]);}
        var color=start["startColor"];
        p.startColor=(int)color["minMaxState"]==2?new ParticleSystem.MinMaxGradient(C(color["minColor"]),C(color["maxColor"])):new ParticleSystem.MinMaxGradient(C(color["maxColor"]));
        p.maxParticles=(int)start["maxNumParticles"];
        p.gravityModifier=Curve(start["gravityModifier"]);
        p.simulationSpeed=F(j,"simulationSpeed");
        var emission=ps.emission;
        var e=j["EmissionModule"];
        emission.rateOverTime=Curve(e["rateOverTime"]);emission.rateOverDistance=Curve(e["rateOverDistance"]);
        var bursts=new List<ParticleSystem.Burst>();
        foreach(var b in e["m_Bursts"])
            bursts.Add(new ParticleSystem.Burst(F(b,"time"),Curve(b["countCurve"]),(int)b["cycleCount"],F(b,"repeatInterval")){probability=F(b,"probability")});
        emission.SetBursts(bursts.ToArray());
        if(j["UVModule"] is JObject uv)
        {
            var sheet=ps.textureSheetAnimation;sheet.enabled=true;
            sheet.numTilesX=(int)uv["tilesX"];sheet.numTilesY=(int)uv["tilesY"];
            sheet.frameOverTime=Curve(uv["frameOverTime"]);
            sheet.startFrame=Curve(uv["startFrame"]);
            sheet.cycleCount=Math.Max(1,(int)uv["cycles"]);
        }
        var shape=ps.shape;shape.enabled=false;
        if(j["ShapeModule"] is JObject sh)
        {
            shape.enabled=true;shape.shapeType=(ParticleSystemShapeType)(int)sh["type"];
            shape.position=V(sh["m_Position"]);shape.rotation=V(sh["m_Rotation"]);shape.scale=V(sh["m_Scale"]);
            shape.radius=F(sh["radius"],"value");shape.radiusThickness=F(sh,"radiusThickness");
            shape.arc=F(sh["arc"],"value");shape.alignToDirection=(bool)sh["alignToDirection"];
            shape.randomDirectionAmount=F(sh,"randomDirectionAmount");shape.angle=F(sh,"angle");
        }
        if(j["SizeModule"] is JObject size)
        {
            var sizes=ps.sizeOverLifetime;sizes.enabled=true;sizes.separateAxes=(bool)size["separateAxes"];
            sizes.x=Curve(size["curve"]);
            if(sizes.separateAxes){sizes.y=Curve(size["y"]);sizes.z=Curve(size["z"]);}
        }
        if(j["ColorModule"] is JObject cm)
        {
            var colors=ps.colorOverLifetime;colors.enabled=true;colors.color=GradientOf(cm["gradient"]["maxGradient"]);
        }
        if(j["RotationModule"] is JObject rm)
        {
            var rot=ps.rotationOverLifetime;rot.enabled=true;rot.z=Curve(rm["curve"]);
        }
        if(j["VelocityModule"] is JObject vm)
        {
            var vel=ps.velocityOverLifetime;vel.enabled=true;
            vel.x=Curve(vm["x"]);vel.y=Curve(vm["y"]);vel.z=Curve(vm["z"]);vel.speedModifier=Curve(vm["speedModifier"]);
        }
        if(j["ForceModule"] is JObject fm)
        {
            var f=ps.forceOverLifetime;f.enabled=true;f.x=Curve(fm["x"]);f.y=Curve(fm["y"]);f.z=Curve(fm["z"]);
        }
        if(j["ClampVelocityModule"] is JObject lm)
        {
            var limit=ps.limitVelocityOverLifetime;limit.enabled=true;limit.limit=Curve(lm["magnitude"]);limit.dampen=F(lm,"dampen");
        }
    }

    public override void OnImportAsset(AssetImportContext ctx)
    {
        var input=JsonUtility.FromJson<Pack>(File.ReadAllText(ctx.assetPath));
        bool trio=!string.IsNullOrEmpty(input.hero);
        string path=trio?"Assets/Resources/SkillFX/Native19/":"Assets/Resources/SkillFX/Qiubai18/";
        T Ref<T>(string file) where T:UnityEngine.Object
        {
            ctx.DependsOnArtifact(path+file);
            var asset=AssetDatabase.LoadAssetAtPath<T>(path+file);
            if(!asset) throw new InvalidDataException(path+" dependency "+file);
            return asset;
        }
        bool fog=input.hero=="Fog20";
        var noise=fog?Ref<Texture2D>("crosly_09.png"):null;
        var shader=Ref<Shader>(fog?"Fog20.shader":trio?"Native19.shader":"Autumn.shader");
        var meshBank=new Dictionary<string,Mesh>();
        foreach(var d in input.meshes)
        {
            var mesh=new Mesh {name=d.name,vertices=d.vertices,uv=d.uv,triangles=d.tri};
            mesh.RecalculateBounds();
            ctx.AddObjectToAsset("geo/"+d.name,mesh);
            meshBank.Add(d.name,mesh);
        }
        var flow=trio?null:Ref<Texture2D>("flow_02.png");
        var crack=trio?null:Ref<Texture2D>("dilie_46.png");
        var echo=trio?null:Ref<Texture2D>("qiubai_01.png");
        var star=trio?null:Ref<Texture2D>("star_02.png");
        var materials=new Dictionary<string,Material>();
        Material Surface(int mode,Color color,string key,string image=null,Part data=null)
        {
            key=mode+"_"+key+(trio?"_"+image:"");
            if(materials.TryGetValue(key,out var value))return value;
            var mat=new Material(shader){name=key};
            mat.SetFloat("_Kind",mode);
            mat.SetColor("_Tint",color);
            if(trio)
            {
                if(fog)
                {
                    if(data==null || string.IsNullOrEmpty(image))
                        throw new InvalidDataException("Missing field data: "+key);
                    mat.SetTexture("_Noise",noise);
                    mat.SetVector("_Flow",data.uvFlow);
                    mat.SetVector("_Curve",data.curve);
                }
                else mat.SetFloat("_Style",input.hero=="hellagur"?1:input.hero=="chongyue"?2:3);
                if(!string.IsNullOrEmpty(image))
                {
                    var src=Ref<Texture2D>(image+".png");
                    if(EditorUserBuildSettings.activeBuildTarget==BuildTarget.StandaloneWindows64 &&
                       src.format!=TextureFormat.RGBA32)
                        throw new InvalidDataException("Native19 needs RGBA32: "+image+" "+src.format);
                    mat.SetTexture("_MainTex",src);
                }
            }
            else mat.SetTexture("_MainTex",mode==11?crack:mode==8?echo:mode==7?star:flow);
            ctx.AddObjectToAsset("surface/"+key,mat);
            materials[key]=mat;
            return mat;
        }
        var root=new GameObject(trio?input.hero:"Qiubai");
        root.SetActive(false);
        int count=0;
        foreach(var group in input.groups)
        {
            var transforms=new List<Transform>();
            foreach(var n in group.nodes)
            {
                var go=new GameObject(n.parent<0?(trio?group.name:"qiubai_"+group.name):n.name+"_"+transforms.Count);
                var tr=go.transform;
                tr.SetParent(n.parent<0?root.transform:transforms[n.parent],false);
                tr.localPosition=n.pos;tr.localRotation=n.rot;tr.localScale=n.name=="dilie01"?Vector3.one:n.scale; // its mesh scale must not multiply child particle sizes
                transforms.Add(tr);
                if(n.mode<=0)continue;
                if(trio && group.name=="helage_skill_03_range" && (n.name=="baoci" || n.name=="lizi"))n.mode=18;
                if(trio && n.name=="qilang")n.mode=16;
                if(trio && n.name=="wenli")n.mode=17;
                if(trio && string.IsNullOrEmpty(n.settings))
                {
                    go.AddComponent<MeshFilter>().sharedMesh=meshBank[n.mesh];
                    var meshRenderer=go.AddComponent<MeshRenderer>();
                    meshRenderer.sharedMaterial=Surface(n.mode,n.tint,n.material,n.texture,n);
                    meshRenderer.sortingOrder=fog && n.mode==35?8089:fog?-17010+n.mode-20:n.mode==9?8092:n.mode==10?8093:8095;
                    continue;
                }
                // One trail inherits an oversized sword's modelling scale.
                // Keep its position, but express its emission in the group frame.
                if(trio && n.name=="lizi" && group.name=="helage_skill_03_range")
                {
                    tr.SetParent(transforms[0],true);tr.localScale=Vector3.one;
                }
                var ps=go.AddComponent<ParticleSystem>();
                // Preserve gradients, tangents, shape, velocity and burst timing.
                // Validate the version-sensitive keys against the source.
                ApplySource(ps,JObject.Parse(n.settings));
                var main=ps.main;
                // Curves carry a multiplier, not a constant maximum (Helage R).
                var lifetime=main.startLifetime;
                bool curved=lifetime.mode==ParticleSystemCurveMode.Curve || lifetime.mode==ParticleSystemCurveMode.TwoCurves;
                var expected=Curve(JObject.Parse(n.settings)["InitialModule"]["startLifetime"]);
                if(lifetime.mode!=expected.mode || Mathf.Abs((curved?lifetime.curveMultiplier:lifetime.constantMax)-n.life)>.001f ||
                    (curved && (lifetime.curveMax.length!=expected.curveMax.length ||
                       Mathf.Abs(lifetime.Evaluate(.5f,.75f)-expected.Evaluate(.5f,.75f))>.001f)) ||
                    Mathf.Abs(main.startSize.constantMax-n.size)>.001f || ps.emission.burstCount!=n.bursts)
                    throw new InvalidDataException("Unmapped particle module "+group.name+"/"+n.name+" life "+main.startLifetime.constantMax+" size "+main.startSize.constantMax+" bursts "+ps.emission.burstCount);
                main.playOnAwake=false;
                main.scalingMode=ParticleSystemScalingMode.Hierarchy;
                main.simulationSpace=ParticleSystemSimulationSpace.Local;
                // The R pulse is repeated up to four times in the same area.
                main.maxParticles=Mathf.Clamp(main.maxParticles,1,n.mode==18?18:72);
                main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
                var pr=go.GetComponent<ParticleSystemRenderer>();
                pr.renderMode=(ParticleSystemRenderMode)n.render;
                if(n.render==4)pr.mesh=meshBank[n.mesh];
                pr.alignment=(ParticleSystemRenderSpace)n.alignment;
                pr.velocityScale=n.vel;pr.lengthScale=n.stretch;
                if(n.mode==18)
                {
                    pr.lengthScale=.82f;
                    main.startSizeMultiplier*=.68f;
                }
                int mode=n.mode;
                if(n.render==4 && n.mesh=="Plane.051" && mode==10)mode=n.name=="DG_01"?1:2;
                pr.sharedMaterial=Surface(mode,n.tint,n.material,n.texture,n);
                pr.sortingOrder=mode==11?-16986:mode==9?8092:mode==2?8093:mode==8?8094:8097;
                if(fog)pr.sortingOrder=mode==29?8090:mode==32 || mode==34?8093:mode>=30?-16991:-17004;
                else if(trio)pr.sortingOrder=mode==4 || mode==6?8091:mode==3 || mode==10?8093:8097;
                count++;
            }
        }
        // Use the supplied ground plane to span arbitrary distances in MOBA
        // world space. The blade edge and telegraph remain independent of FPS.
        if(!trio)for(int i=0;i<2;i++)
        {
            var go=new GameObject(i==0?"sword":"orbit");
            go.transform.SetParent(root.transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=meshBank[i==0?"Plane002":"general_ring_04"];
            go.AddComponent<MeshRenderer>().sharedMaterial=Surface(13+i,Color.white,go.name);
        }
        ctx.AddObjectToAsset("native",root);
        ctx.SetMainObject(root);
        Debug.Log((trio?input.hero.ToUpperInvariant():"QIUBAI")+$"_IMPORT_PASS layers={count} groups={input.groups.Length} meshes={meshBank.Count}");
    }
}
#endif

