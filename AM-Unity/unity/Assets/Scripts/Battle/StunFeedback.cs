#if UNITY_STANDALONE_WIN
using System.Globalization;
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
    }

    public sealed partial class Battlefield
    {
        // Kept on each actor, so staggered hits don't restart the orbit. Presentation
        // time freezes with replay pause, and reset/seek never resurrects a marker.
        struct StunOrbit
        {
            public float start, duration;

            public void Sample(Unit u, float now, bool ended)
            {
                if (ended || !StunFeedback.Eligible(u) || !StunFeedback.HasTime(u)) { duration = 0; return; }
                if (duration <= 0) start = now;
                duration = Mathf.Max(duration, u.stun);
            }
        }

        Texture2D stunGlyphs;
        static readonly string[] stunTimes = new string[101];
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

        // Reserve only the timer. The orbit follows the head, even if a crowded
        // nameplate was moved up by PlaceHeroHud. Never push small bars off-screen.
        const float StunTimerHeight = 18;
        static bool ShowStun(Actor actor) => actor.orbit.duration > 0 && actor.root.activeSelf;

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

        void DrawStunTimer(HudPlate plate, float scale)
        {
            float left = Mathf.Max(.001f,plate.actor.unit.stun - Mathf.Min(lastAnimatedElapsed,.15f));
            int tenths = Mathf.Clamp(Mathf.CeilToInt(left*10-.0001f),1,1000);
            string label = tenths < stunTimes.Length ? stunTimes[tenths] : null;
            if (label == null)
            {
                label = (tenths*.1f).ToString("0.0",CultureInfo.InvariantCulture)+"s";
                if (tenths < stunTimes.Length) stunTimes[tenths] = label;
            }
            float y = plate.bounds.y + (plate.selected ? 0 : 6)*scale;
            var panel = new Rect(plate.bounds.center.x-34*scale,y,68*scale,17.5f*scale);
            var gold = new Color32(255,195,55,255);
            HudRect(panel,new Color32(22,20,22,244));
            HudRect(new Rect(panel.x,y,2*scale,panel.height),gold);
            HudRect(new Rect(panel.x,panel.yMax-1.25f*scale,panel.width*Mathf.Clamp01(left/plate.actor.orbit.duration),1.25f*scale),gold);
            HudLabel(new Rect(panel.x+4*scale,y,27*scale,16*scale),"眩晕",heroNameStyle,new Color32(255,211,102,255));
            HudLabel(new Rect(panel.x+30*scale,y,37*scale,16*scale),label,heroNameStyle,HudText);
        }
    }
}
#endif
