#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        // Project independently via the battle camera, then check the final
        // backbuffer. IMGUI uses a top-left origin inside two scaled groups.
        // A correct world shape can still draw disconnected edges on screen.
        internal void CheckAimPixels(Texture2D image, string id, float x, float z, int slot)
        {
            var origin = actors[id].root.transform.position;
            origin.y = 0;
            var forward = (new Vector3(x, 0, z) - origin).normalized;
            var right = Vector3.Cross(Vector3.up, forward);
            int found = 0, total = 0;
            bool Mint(Vector3 world)
            {
                world.y = Height(world.x, world.z) + .15f;
                var p = camera.WorldToScreenPoint(world);
                int px = Mathf.FloorToInt(p.x), py = Mathf.FloorToInt(p.y);
                for (int dy = -3; dy <= 3; dy++)
                    for (int dx = -3; dx <= 3; dx++)
                    {
                        if ((uint)(px + dx) >= image.width || (uint)(py + dy) >= image.height) continue;
                        Color32 c = image.GetPixel(px + dx, py + dy);
                        if (c.g >= 185 && c.b >= 172 && c.g - c.r >= 64 && c.b - c.r >= 45 &&
                            Math.Abs(c.g - c.b) < 40) return true;
                    }
                return false;
            }
            void Trace(string edge, Func<float, Vector3> at)
            {
                int count = 0;
                for (int i = 0; i < 24; i++) if (Mint(at((i + .5f) / 24))) count++;
                found += count;
                total += 24;
                // Unit health bars can obscure a short section of the guide.
                if (count < 16) throw new InvalidOperationException($"Misplaced aim {slot} {edge} {count}/24, " +
                    $"expected {camera.WorldToScreenPoint(at(0))} to {camera.WorldToScreenPoint(at(1))}, rect={camera.pixelRect}");
            }
            if (slot == 0)
            {
                Vector3 Arc(float t) => origin + Quaternion.AngleAxis(90 * t - 45, Vector3.up) * forward * 9;
                Trace("left", t => Vector3.Lerp(origin, Arc(0), t));
                Trace("arc", Arc);
                Trace("right", t => Vector3.Lerp(origin, Arc(1), t));
            }
            else if (slot == 1)
            {
                Vector3 Side(float t) => right * (7 * t - 3.5f);
                Trace("base", t => origin + Side(t));
                Trace("far", t => origin + forward * 12 + Side(t));
                Trace("left", t => origin + Side(0) + forward * (t * 12));
                Trace("right", t => origin + Side(1) + forward * (t * 12));
            }
            else
            {
                var center = new Vector3(x, 0, z);
                Trace("circle", t => center + Quaternion.AngleAxis(360 * t, Vector3.up) * Vector3.right * 5.4f);
            }
            Debug.Log($"DUEL_AIM_PASS slot={slot} covered={found}/{total} screen={image.width}x{image.height}");
        }
    }
}
#endif
