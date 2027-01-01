using UnityEngine;

namespace AshLan
{
    // The projected unit, not a skill hit, decides whether control actually landed.
    // Equipment revival also borrows stun for four seconds while playing the death pose.
    static class StunFeedback
    {
        public static bool Eligible(Unit u) => u != null && u.alive && u.anim != "die" &&
            u.respawn <= 0 && u.kind != "tower" && u.kind != "base" &&
            !(u.equipment160?.stasis > 0) && !(u.gear30?.stasis > 0) && !string.IsNullOrEmpty(u.id);

        public static bool HasTime(Unit u) => u.stun > .001f && !float.IsInfinity(u.stun);

        public static bool Active(Unit u) => u != null && HasTime(u) && Eligible(u);

        // For rigs without an authored stun. Recoil once, settle into a
        // forward slump, and recover just before the projected stun expires.
        // Use the match clock so pause, rewind and low frame rates agree.
        public static Quaternion Sway(float elapsed, float left, bool facingLeft)
        {
            float t = Mathf.Max(0, elapsed);
            float flinch = 6.5f * Mathf.Exp(-10f * t) * Mathf.Sin(24f * t);
            float settle = Mathf.SmoothStep(0, 1, t / .23f);
            float slump = settle * (6f + 2.4f * Mathf.Sin(7.4f * t) + .8f * Mathf.Sin(12.1f * t));
            float angle = (flinch - slump) * Mathf.SmoothStep(0, 1, left / .13f);
            return Quaternion.AngleAxis(facingLeft ? -angle : angle, Vector3.forward);
        }
    }

#if UNITY_STANDALONE_WIN || UNITY_ANDROID
    public sealed partial class Battlefield
    {
        // Kept on each actor, so staggered hits don't restart the orbit. Presentation
        // time freezes with replay pause, and reset/seek never resurrects a marker.
        struct StunOrbit
        {
            public float start;
            public bool active;

            public void Sample(Unit u, float now, bool ended)
            {
                if (ended || !StunFeedback.Active(u)) { active = false; return; }
                if (!active || now < start) start = now;
                active = true;
            }
        }

        Texture2D stunGlyphs;
        static readonly Rect stunRingUV = new Rect(0, 0, .75f, 1);
        static readonly Rect stunStarUV = new Rect(.75f, 0, .25f, 1);

        // One small, reusable, alpha-edged atlas for the elliptical orbit and star.
        // All geometry is evaluated at setup, never per affected unit or per frame.
        static Texture2D MakeStunGlyphs()
        {
            const int w = 256, h = 64;
            var pixels = new Color32[w*h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float v = (y + .5f - 32) / 32;
                float u = x < 192 ? (x + .5f - 96) / 96 : (x + .5f - 224) / 32;
                float a = Mathf.Abs(u), b = Mathf.Abs(v);
                Color c;
                if (x < 192)
                {
                    float d = Mathf.Abs(Mathf.Sqrt(u*u + 1.55f*v*v) - .80f);
                    float rim = Mathf.Clamp01((.109f-d)*29);
                    float line = Mathf.Clamp01((.065f-d)*36);
                    c = Color.Lerp(new Color(.22f,.10f,.015f), new Color(1,.73f,.19f), line);
                    c.a = rim*(.70f-.30f*v);
                }
                else
                {
                    // Four long points, a white-hot centre and dark keyline on daylight terrain.
                    float d = a + b + 5*a*b;
                    float glow = Mathf.Clamp01(1.05f - Mathf.Sqrt(u*u+v*v));
                    c = Color.Lerp(new Color(.29f,.12f,.02f), new Color(1,.70f,.12f), Mathf.Clamp01((.9f-d)*7));
                    c = Color.Lerp(c, new Color(1,1,.87f), Mathf.Clamp01((.67f-d)*3));
                    c.a = Mathf.Max(.28f*glow*glow, Mathf.Clamp01((1.14f-d)*7)) *
                        Mathf.Clamp01((1-Mathf.Max(a,b))*8);
                }
                pixels[y*w+x] = c;
            }
            var tex = new Texture2D(w,h,TextureFormat.RGBA32,true)
            {
                name = "Status / orbit", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear
            };
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            return tex;
        }

        // Keep the orbit on the head without moving or resizing the normal nameplate.
        static bool ShowStun(Actor actor) => actor.orbit.active && actor.root.activeSelf;

        void DrawStunOrbit(HudPlate plate, float scale)
        {
            var state = plate.actor.orbit;
            float age = Mathf.Max(0,current.time + Mathf.Min(lastAnimatedElapsed,.15f) - state.start);
            float flash = Mathf.Clamp01(1 - age/.16f);
            float cx = plate.anchor.x;
            float cy = plate.anchor.y + (plate.hero ? 2.25f : .5f)*scale;
            float rx = (plate.hero ? 18 : 8.25f)*scale;
            float ry = (plate.hero ? 4.25f : 2.7f)*scale;
            float width = 2.5f*rx, height = 3.12f*ry;
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(new Rect(cx-width*.5f,cy-height*.5f,width,height),stunGlyphs,stunRingUV);
            for (int i=0; i<3; ++i)
            {
                float angle = age*6.4f + i*(2*Mathf.PI/3) - .85f;
                float depth = Mathf.Sin(angle);
                float size = (plate.hero ? 11.5f : 8.4f)*scale*(1 + .23f*depth + .26f*flash);
                float x = cx + Mathf.Cos(angle)*rx, y = cy + ry*depth;
                if (plate.hero)
                {
                    float tail = angle-.38f;
                    float tx = cx+Mathf.Cos(tail)*rx, ty = cy+Mathf.Sin(tail)*ry;
                    GUI.color = new Color(1,.81f,.42f,.75f);
                    GUI.DrawTextureWithTexCoords(new Rect(tx-.19f*size,ty-.19f*size,.38f*size,.38f*size),stunGlyphs,stunStarUV);
                    GUI.color = Color.white;
                }
                GUI.DrawTextureWithTexCoords(new Rect(x-size*.5f,y-size*.5f,size,size),stunGlyphs,stunStarUV);
            }
        }
    }
#endif
}
