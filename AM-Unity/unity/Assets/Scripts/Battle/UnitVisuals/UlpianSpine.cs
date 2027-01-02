using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        const string UlpianPath = "UlpianSpine/";
        UlpianRig ulpianRig;
        UlpianMesh ulpianMesh;
        Material ulpianMaterial;
        Texture2D ulpianTexture;
        bool useUlpianSpine = true;
        bool ulpianFailed;

        sealed class UlpianBody
        {
            static readonly int Tint = Shader.PropertyToID("_Color");
            readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
            readonly UlpianPose pose;
            readonly Mesh mesh;
            readonly MeshRenderer renderer;
            Color color = Color.white;

            internal UlpianBody(Actor actor, UlpianRig rig, Material material)
            {
                pose = new UlpianPose(rig);
                var root = new GameObject("Ulpian Spine") { layer = actor.image.gameObject.layer };
                root.transform.SetParent(actor.root.transform, false);
                mesh = new Mesh { name = "Ulpian Pose" };
                mesh.MarkDynamic();
                root.AddComponent<MeshFilter>().sharedMesh = mesh;
                renderer = root.AddComponent<MeshRenderer>();
                renderer.enabled = false;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.sharedMaterial = material;
                renderer.sortingLayerID = actor.image.sortingLayerID;
            }

            internal void Face(bool left, float scale)
            {
                // The parent still compensates for the old sprite row's crop.
                float ratio = 1f / scale;
                renderer.transform.localScale = new Vector3(left ? -ratio : ratio, ratio, ratio);
            }

            internal void Draw(Actor actor, UlpianMesh builder, int row, float phase, float now, Color tint)
            {
                if (pose.Sample(row, phase, now)) builder.Write(pose.Skeleton, mesh);
                Face(actor.image.flipX, actor.drawnScale);
                if (renderer.sortingOrder != actor.image.sortingOrder) renderer.sortingOrder = actor.image.sortingOrder;
                if (!color.Equals(tint))
                {
                    properties.SetColor(Tint, tint);
                    renderer.SetPropertyBlock(properties);
                    color = tint;
                }
                if (!renderer.enabled) renderer.enabled = true;
                if (!actor.image.forceRenderingOff) actor.image.forceRenderingOff = true;
            }

            internal void Hide(SpriteRenderer sprite)
            {
                if (!renderer.enabled) return;
                renderer.enabled = false;
                sprite.forceRenderingOff = false;
                pose.Reset();
            }

            internal void Release() => DestroyOwned(mesh);
        }

        internal string ToggleUlpianSpine()
        {
            if (ulpianFailed) return "乌尔比安动画加载失败，已使用原版";
            useUlpianSpine = !useUlpianSpine;
            lastAnimatedElapsed = float.NaN;
            return useUlpianSpine ? "乌尔比安 · 骨骼动画" : "乌尔比安 · 原版动画";
        }

        bool PrepareUlpianSpine()
        {
            if (ulpianFailed || !useUlpianSpine) return false;
            if (ulpianRig != null) return true;
            try
            {
                var json = Resources.Load<TextAsset>(UlpianPath + "UlpianRig");
                var atlas = Resources.Load<TextAsset>(UlpianPath + "UlpianAtlas");
                var png = Resources.Load<TextAsset>(UlpianPath + "UlpianTexture");
                var shader = Resources.Load<Shader>(UlpianPath + "UlpianBody");
                if (!json || !atlas || !png || !shader || !shader.isSupported)
                    throw new InvalidOperationException("Ulpian assets or shader unavailable");
                ulpianTexture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                if (!ulpianTexture.LoadImage(png.bytes, true))
                    throw new InvalidOperationException("Invalid Ulpian texture");
                ulpianTexture.name = "Ulpian Atlas";
                ulpianTexture.wrapMode = TextureWrapMode.Clamp;
                ulpianTexture.filterMode = FilterMode.Trilinear;
                ulpianTexture.mipMapBias = -.45f;
                ulpianMaterial = new Material(shader) { mainTexture = ulpianTexture };
                ulpianRig = new UlpianRig(json.text, atlas.text, ulpianTexture.width, ulpianTexture.height);
                ulpianMesh = new UlpianMesh();
                return true;
            }
            catch (Exception e)
            {
                FailUlpianSpine(e);
                return false;
            }
        }

        void FailUlpianSpine(Exception error)
        {
            ulpianFailed = true;
            Debug.LogWarning("Ulpian Spine fell back to sprites. " + error);
        }

        bool DrawUlpianSpine(Actor a, int row, float phase, float now, Color tint)
        {
            if (a.unit.kind == "hero" && a.unit.hero == "ulpian" && !a.unit.hexMirror206 &&
                a.image.enabled && (uint)row < 8 && PrepareUlpianSpine())
            {
                try
                {
                    if (a.ulpianBody == null) a.ulpianBody = new UlpianBody(a, ulpianRig, ulpianMaterial);
                    a.ulpianBody.Draw(a, ulpianMesh, row, phase, now, tint);
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                    if (a.idle257 != null && a.idle257.draw.enabled) a.idle257.draw.enabled = false;
#endif
                    return true;
                }
                catch (Exception e) { FailUlpianSpine(e); }
            }
            a.ulpianBody?.Hide(a.image);
            return false;
        }

        void DisposeUlpianSpine()
        {
            foreach (var a in actors.Values) a.ulpianBody?.Release();
            if (ulpianMaterial) DestroyOwned(ulpianMaterial);
            if (ulpianTexture) DestroyOwned(ulpianTexture);
            ulpianMesh = null;
            ulpianRig = null;
        }
    }
}
