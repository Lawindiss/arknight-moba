#if UNITY_EDITOR
using System;
using UnityEngine;

namespace AshLan
{
    public static class UlpianSpineSmoke
    {
        [UnityEditor.MenuItem("Ash/Tests/Ulpian Spine")]
        public static void Verify()
        {
            const string folder = "UlpianSpine/";
            var png = Resources.Load<TextAsset>(folder + "UlpianTexture");
            var shader = Resources.Load<Shader>(folder + "UlpianBody");
            var mesh = new Mesh();
            var texture = new Texture2D(2, 2);
            try
            {
                Check(shader && png && texture.LoadImage(png.bytes), "atlas or shader");
                var rig = new UlpianRig(Resources.Load<TextAsset>(folder + "UlpianRig").text,
                    Resources.Load<TextAsset>(folder + "UlpianAtlas").text, texture.width, texture.height);
                Check(rig.Data.Animations.Count == 26 && rig.Clips[1].Name == "1_行走衔接", "action mapping");
                var builder = new UlpianMesh();
                var first = new UlpianPose(rig);
                var other = new UlpianPose(rig);
                other.Sample(0, 0, 0);
                var anchor = other.Skeleton.FindBone("F_Weapon");
                float x = anchor.WorldX;
                float time = 0;
                int samples = 0;
                foreach (int row in new[] { 0, 1, 0, 2, 3, 4, 5, 1, 6, 0 })
                {
                    int count = Mathf.RoundToInt(rig.Clips[row].Duration * 60);
                    float minX = float.MaxValue, maxX = float.MinValue;
                    for (int i = 0; i < count; i++)
                    {
                        float phase = i / (float)count;
                        first.Sample(row, phase, time);
                        builder.Write(first.Skeleton, mesh);
                        Check(mesh.vertexCount > 0 && mesh.GetIndexCount(0) > 0, "empty row " + row);
                        var bounds = mesh.bounds;
                        Check(bounds.size.sqrMagnitude > .01f && bounds.size.sqrMagnitude < 50, "bounds");
                        if (row == 0 && i == 0 && time == 0)
                            Check(Mathf.Abs(bounds.max.y - .915f) < .03f, "sprite scale");
                        if (row == 1)
                        {
                            float foot = first.Skeleton.FindBone("F_L_Foot").WorldX;
                            minX = Mathf.Min(minX, foot);
                            maxX = Mathf.Max(maxX, foot);
                        }
                        if (i == count - 1)
                            Check(!first.Sample(row, phase, time), "paused pose");
                        time += 1f / 60;
                        samples++;
                    }
                    if (row == 1) Check(maxX - minX > 30, "foot travel");
                }
                Check(anchor.WorldX == x, "shared pose");
                first.Sample(1, .5f, 0);
                first.Reset();
                Check(first.Sample(0, 0, 0), "resume after fallback");
                Debug.Log("ULPIAN_SPINE_OK samples=" + samples);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        static void Check(bool passed, string label)
        {
            if (!passed) throw new InvalidOperationException("Ulpian Spine: " + label);
        }
    }
}
#endif
