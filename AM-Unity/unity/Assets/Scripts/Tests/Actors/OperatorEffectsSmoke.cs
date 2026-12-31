#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
#if UNITY_STANDALONE_WIN
        // Count real bound actor sprites separately. The historical FX mesh metric
        // must stay comparable, including zero for Theresis R without a follow-up Q.
        internal int ShadeSprites21(out int live,out string poses)
        {
            live=0;
            poses="";
            int visible=0;
            foreach(var unit in current.units)
                if(unit.kind=="theresisClone" && unit.alive)live++;
            foreach(var pair in actors)
            {
                var actor=pair.Value;
                if(actor.unit?.kind!="theresisClone" || actor.art!=ShadeArt)continue;
                var sprite=actor.image;
                if(!sprite || !sprite.enabled || !sprite.gameObject.activeInHierarchy ||
                   !sprite.sprite || !sprite.sprite.texture || sprite.color.a<=0 || sprite.bounds.size.sqrMagnitude<=0)continue;
                visible++;
                poses+=pair.Key+":"+actor.lastDrawnRow+":"+actor.lastDrawnFrame+":"+sprite.sortingOrder+" ";
            }
            return visible;
        }
#endif
        internal int EffectSamples254(out string textures)
        {
            int count=0;
            textures="";
            var block=new MaterialPropertyBlock();
            foreach(var r in scene.GetComponentsInChildren<MeshRenderer>())
                if(r.enabled && (r.name=="Skill effect" || r.name=="Viviana effect") &&
                    r.sharedMaterial && r.sharedMaterial.shader.isSupported)
                {
                    count++;
                    r.GetPropertyBlock(block);
                    var texture=block.GetTexture("_MainTex");
                    if(texture)textures+=texture.name+" ";
                }
            foreach(var layer in scene.GetComponentsInChildren<Renderer>())
            {
                if(!layer.enabled || !layer.sharedMaterial)continue;
                var shader=layer.sharedMaterial.shader;
                bool trio=shader.name=="Ash/Native19" || shader.name=="Ash/Fog20";
                if(!trio && shader.name!="Ash/Qiubai Autumn")continue;
                if(!shader.isSupported)throw new InvalidOperationException("Unsupported VFX shader "+shader.name);
                string group="";
                if(trio)
                {
                    var node=layer.transform;
                    while(node!=null && !node.name.StartsWith("helage_",StringComparison.Ordinal) &&
                        !node.name.StartsWith("chyue_",StringComparison.Ordinal) &&
                        !node.name.StartsWith("crosly_",StringComparison.Ordinal))node=node.parent;
                    if(!node)throw new InvalidOperationException("Missing effect root: "+layer.name);
                    group=node.name+"/";
                }
                if(layer is ParticleSystemRenderer)
                {
                    var particles=layer.GetComponent<ParticleSystem>();
                    if(particles.particleCount==0)continue;
                    textures+=group+"ps/"+layer.name+"="+particles.particleCount+" ";
                }
                else textures+=group+"mesh/"+layer.name+" ";
                count++;
            }
            if(courts.TryGetValue("local",out var red) && red.VertexCount>0){count++;textures+="CourtPresenter";}
            return count;
        }
    }

    public sealed partial class LanClient
    {
        [Serializable] sealed class EffectSample254
        {
            public string hero;
            public int slot;
            public Snapshot before,sample;
        }

        // Opt-in sweep after closing the match. Each fixture comes from LocalMatch:
        // no injected cues and no change to a user's live game or saved progression.
        IEnumerator EffectsSmoke254(string folder)
        {
            var input=Path.Combine(Path.GetFullPath(folder),"..","MIG-03","fx-input");
            string output=Path.Combine(folder,"effects");
            Directory.CreateDirectory(output);
            if(!Directory.Exists(input)){FailSmoke("Run tools/probe-vfx254.cjs first");yield break;}
            string[] files=Directory.GetFiles(input,"*.json");
            if(files.Length!=179){FailSmoke("FX samples: "+files.Length);yield break;}
            Array.Sort(files,StringComparer.Ordinal);
            using var match=new EmbeddedMatch();
            var data=match.Begin(new MatchOptions{map="prts-duel149h",hero="chen",training=true,team="A"});
            var cam=new GameObject("Migration FX replay").AddComponent<Camera>();
            cam.enabled=false;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.farClipPlane=1000;
            const int w=640,h=360;
            var rt=RenderTexture.GetTemporary(w,h,24);
            var image=new Texture2D(w,h,TextureFormat.RGB24,false);
            cam.targetTexture=rt;
            int shown=0;
            try
            {
                using var field=new Battlefield(cam,data,Texture2D.whiteTexture);
                field.Viewport(new Rect(0,0,1,1));
                using var csv=new StreamWriter(Path.Combine(output,"samples.csv"));
                csv.WriteLine("hero,slot,t,meshes,textures");
                var catalog=new SkillLibrary();
                foreach(string file in files)
                {
                    var entry=JsonUtility.FromJson<EffectSample254>(File.ReadAllText(file));
                    field.ResetPresentation();
                    field.PrepareCamera(entry.before,"local");
                    field.Sync(entry.before,"A","local");
                    field.Sync(entry.sample,"A","local");
                    var clip=entry.slot<0?catalog.WeaponClip(entry.hero):catalog.Lookup(entry.hero,entry.slot)?.cast;
                    // Let the normal streaming request finish before recording a paused frame.
                    if(clip!=null)yield return Resources.LoadAsync<Texture2D>("SkillFX/"+clip.name);
                    yield return null;
                    field.AnimateOperators(entry.sample.time+(entry.slot<0?.054f:.102f));
                    int active=field.EffectSamples254(out string textures);
                    bool alternate=Path.GetFileNameWithoutExtension(file).StartsWith("qiubai_close",StringComparison.Ordinal);
                    if(alternate && Array.IndexOf(Environment.GetCommandLineArgs(),"-legacyQiubai17")<0 &&
                       (!textures.Contains("ps/DG_01_") || !textures.Contains("ps/DG_02_")))
                    { FailSmoke("Qiubai missing close swing "+file+" "+textures);yield break; }
#if UNITY_STANDALONE_WIN
                    if(entry.hero=="theresis" && entry.slot==2)
                    {
                        int sprites=field.ShadeSprites21(out int live,out string poses);
                        Debug.Log($"PORT_FX_ACTORS21 hero=theresis slot=2 time={entry.sample.time:F3} skillMeshes={active} live={live} sprites={sprites} {poses}");
                        if(live!=3 || sprites!=3){FailSmoke("Theresis R missing clone sprites");yield break;}
                    }
#endif
                    if(active>0)shown++;
                    else Debug.LogWarning("FX_EMPTY "+entry.hero+"/"+entry.slot);
                    csv.WriteLine(FormattableString.Invariant($"{entry.hero},{entry.slot},{entry.sample.time:F3},{active},{textures.Trim()}"));
                    var prior=RenderTexture.active;
                    try
                    {
                        cam.Render();
                        RenderTexture.active=rt;
                        image.ReadPixels(new Rect(0,0,w,h),0,0,false);
                        image.Apply(false,false);
                        File.WriteAllBytes(Path.Combine(output,Path.GetFileNameWithoutExtension(file)+".png"),image.EncodeToPNG());
                    }
                    finally { RenderTexture.active=prior; }
                }
            }
            finally
            {
                cam.targetTexture=null;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.Destroy(image);
                UnityEngine.Object.Destroy(cam.gameObject);
            }
            Debug.Log($"PORT_FX_REPLAY samples={files.Length} withActiveMesh={shown} folder={output}");
        }
    }
}
#endif
