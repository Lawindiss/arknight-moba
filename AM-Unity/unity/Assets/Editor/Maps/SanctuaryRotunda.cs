using UnityEngine;

public static class SanctuaryRotunda
{
    const int Bays = 10;
    const float Turn = 2f * Mathf.PI;
    static readonly Color Ivory = new Color32(249, 246, 229, 255);
    static readonly Color Stone = new Color32(223, 226, 216, 255);
    static readonly Color Shade = new Color32(154, 176, 173, 255);
    static readonly Color Gold = new Color32(228, 187, 104, 255);
    static readonly Color Glass = new Color32(49, 151, 165, 255);
    static readonly Color Aqua = new Color32(136, 221, 216, 255);
    static readonly Color Door = new Color32(56, 99, 105, 255);
    static readonly Color Copper = new Color32(172, 129, 69, 255);
    static readonly Color Blue = new Color32(155, 207, 222, 255);
    static readonly Color LightBlue = new Color32(188, 225, 235, 255);

    static Vector3 Outward(float angle) => new Vector3(Mathf.Sin(angle), 0, -Mathf.Cos(angle));

    public static void Build(CityPropMesh m)
    {
        m.Frustum(Vector3.zero, 3.78f, 3.72f, .16f, Shade, 40);
        m.Frustum(Vector3.up * .16f, 3.56f, 3.53f, .18f, Ivory, 40);
        m.Frustum(Vector3.up * .34f, 3.29f, 3.24f, .18f, Stone, 40);
        m.Frustum(Vector3.up * .52f, 2.77f, 2.77f, 3.12f, Stone, 40);
        for (int i = 0; i < Bays; i++) Bay(m, i);
        m.Frustum(Vector3.up * 3.62f, 3.04f, 3.17f, .16f, Ivory, 40);
        m.Frustum(Vector3.up * 3.78f, 3.17f, 3.17f, .085f, Gold, 40);
        m.Frustum(Vector3.up * 3.865f, 3.18f, 3.24f, .13f, Stone, 40);
        m.Frustum(Vector3.up * 3.995f, 3.24f, 3.03f, .12f, Ivory, 40);
        Dome(m);
        m.Frustum(Vector3.up * 5.68f, .53f, .43f, .13f, Gold, 20);
        m.Frustum(Vector3.up * 5.81f, .40f, .31f, .26f, Glass, 10);
        m.Frustum(Vector3.up * 6.07f, .40f, .19f, .19f, Ivory, 10);
        m.Ball(Vector3.up * 6.34f, new Vector3(.135f, .16f, .135f), Gold, 10, 5);
    }

    static void Bay(CityPropMesh m, int index)
    {
        float angle = index * Turn / Bays;
        Vector3 normal = Outward(angle), tangent = Outward(angle + Mathf.PI * .5f);
        Vector3 P(float x, float y, float depth) => tangent * x + Vector3.up * y + normal * depth;
        // The arcade shares a clustered pier between each pair of window bays.
        Vector3 pier = Outward(angle - Turn / (2 * Bays)) * 3.01f;
        m.Frustum(pier + Vector3.up * .52f, .28f, .24f, .23f, Ivory, 8);
        m.Frustum(pier + Vector3.up * .75f, .21f, .16f, 2.31f, Stone, 8);
        m.Frustum(pier + Vector3.up * 3.06f, .17f, .235f, .14f, Gold, 8);
        m.Frustum(pier + Vector3.up * 3.20f, .24f, .19f, .42f, Ivory, 8);
        bool portal = index == 0;
        float sill = portal ? .52f : .81f;
        // Narrow vertical lights converge under the two arcs of the pointed opening.
        const int panes = 8;
        for (int j = 0; j < panes; j++)
        {
            float a = (2f * j / panes - 1f) * .78f;
            float b = (2f * (j + 1) / panes - 1f) * .78f;
            Color tint = portal ? Door : (j == 1 || j == 5 ? Aqua : Glass);
            m.Quad(P(a,sill,2.84f), P(a,Arch(a),2.84f), P(b,Arch(b),2.84f), P(b,sill,2.84f), tint);
            m.Quad(P(a,Arch(a),2.836f), P(a,3.66f,2.836f), P(b,3.66f,2.836f), P(b,Arch(b),2.836f), Stone);
            Vector3 lo = P(a,Arch(a),2.98f), hi = P(b,Arch(b),2.98f);
            m.Quad(lo, lo + Vector3.up*.16f, hi + Vector3.up*.16f, hi, Ivory);
            m.Quad(P(a,Arch(a),2.84f), lo, hi, P(b,Arch(b),2.84f), Shade);
        }
        for (int j = -1; j <= 1; j++)
        {
            float x = j * .40f;
            m.Beam(P(x,sill,2.865f), P(x,Arch(x),2.865f), j == 0 ? .035f : .023f, portal ? Copper : Ivory, 5);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * .78f;
            m.Beam(P(x,sill,2.96f), P(x,Arch(x)+.11f,2.96f), .095f, Ivory, 7);
        }
        m.Beam(P(-.77f,sill,2.89f),P(.77f,sill,2.89f),.055f, portal ? Gold : Ivory, 6);
        m.Ball(P(0,3.48f,3.00f),new Vector3(.09f,.13f,.09f),Gold,8,4);
    }

    static float Arch(float x)
    {
        float offset = .78f - Mathf.Abs(x);
        return 2.12f + 1.17f * Mathf.Sqrt(Mathf.Max(0, 1f - (1f-offset/.78f)*(1f-offset/.78f))) * (.68f + .32f*offset/.78f);
    }

    static Vector3 DomePoint(float a, float t, float lift = 0f)
    {
        float latitude = t * 1.425f;
        float flute = .055f * (1f - Mathf.Cos(Bays * a)) * Mathf.Sin(2f * latitude);
        return Outward(a) * (3.035f * Mathf.Cos(latitude) + flute) +
               Vector3.up * (4.11f + 1.61f * Mathf.Sin(latitude) + lift);
    }

    static void Dome(CityPropMesh m)
    {
        const int courses = 7, strips = Bays * 6;
        for (int j = 0; j < courses; j++)
        {
            float t = (float)j / courses, u = (float)(j + 1) / courses;
            for (int i = 0; i < strips; i++)
            {
                float a = Turn * i / strips, b = Turn * (i + 1) / strips;
                m.Quad(DomePoint(a,t), DomePoint(a,u), DomePoint(b,u), DomePoint(b,t), i % 6 < 2 ? LightBlue : Blue);
                if (i % 6 == 0)
                {
                    const float rib = .014f;
                    m.Quad(DomePoint(a-rib,t,.035f),DomePoint(a-rib,u,.035f),
                           DomePoint(a+rib,u,.035f),DomePoint(a+rib,t,.035f), Gold);
                }
            }
        }
        // A chased circular band binds the ten ribs high on the crown.
        for (int i = 0; i < strips; i++)
        {
            float a = Turn * i / strips, b = Turn * (i + 1) / strips;
            m.Quad(DomePoint(a,.689f,.024f),DomePoint(a,.713f,.024f),
                   DomePoint(b,.713f,.024f),DomePoint(b,.689f,.024f),Gold);
        }
    }
}
