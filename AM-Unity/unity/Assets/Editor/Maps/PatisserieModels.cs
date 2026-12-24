using UnityEngine;

static class PatisserieModels
{
    static readonly Color Cream = new Color32(255, 237, 204, 255);
    static readonly Color Mint = new Color32(94, 201, 169, 255);
    static readonly Color Pine = new Color32(38, 90, 84, 255);
    static readonly Color Brass = new Color32(217, 165, 87, 255);
    static readonly Color Cocoa = new Color32(92, 55, 51, 255);
    static readonly Color Biscuit = new Color32(210, 143, 82, 255);
    static readonly Color Blush = new Color32(250, 161, 171, 255);
    static readonly Color Berry = new Color32(190, 57, 81, 255);
    static readonly Color Plum = new Color32(98, 44, 70, 255);
    static readonly Color BlueGlass = new Color32(184, 223, 218, 255);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static void Build(CityPropMesh m, string kind)
    {
        switch (kind)
        {
            case "GelatoCart": GelatoCart(m); break;
            case "CakeKiosk": CakeKiosk(m); break;
            default: throw new System.ArgumentException("Unknown patisserie model " + kind, nameof(kind));
        }
    }

    static void Wheel(CityPropMesh m, float x, float z)
    {
        Vector3 hub = V(x, .55f, z);
        m.Ring(hub, Vector3.forward, .47f, .078f, Pine, 20);
        m.Ring(hub, Vector3.forward, .415f, .029f, Brass, 20);
        for (int i = 0; i < 5; i++)
        {
            float angle = i * Mathf.PI / 5;
            Vector3 spoke = V(Mathf.Cos(angle), Mathf.Sin(angle), 0) * .42f;
            m.Beam(hub - spoke, hub + spoke, .022f, Cream);
        }
        m.Ball(hub, V(.10f, .10f, .08f), Brass);
    }

    static void GelatoCart(CityPropMesh m)
    {
        foreach (float x in new[] { -1.42f, 1.42f })
        {
            m.Beam(V(x,.55f,-.98f), V(x,.55f,1.02f), .075f, Pine);
            Wheel(m, x, -.98f);
            Wheel(m, x, 1.02f);
        }
        m.Box(V(0,.88f,.05f), V(3.82f,.34f,1.87f), Pine);
        m.Box(V(0,1.24f,.04f), V(3.95f,.65f,1.94f), Mint);
        m.Box(V(0,1.35f,-.946f), V(3.72f,.22f,.045f), Cream);
        m.Box(V(0,1.13f,-.97f), V(3.78f,.045f,.055f), Brass);
        m.Box(V(0,1.60f,-.16f), V(4.20f,.14f,2.53f), Cream);
        // The folded tubular handle extends beyond the counter on the right.
        foreach (float z in new[] { -.66f, .69f })
            m.Beam(V(1.94f,1.12f,z), V(2.53f,1.40f,z), .055f, Brass);
        m.Beam(V(2.53f,1.40f,-.67f), V(2.53f,1.40f,.70f), .077f, Pine);

        // Six chilled pans sit on the customer side of the canopy.
        Color[] flavours = {Blush, Cream, Cocoa, Mint, Biscuit, Berry};
        for (int i = 0; i < flavours.Length; i++)
        {
            float x = (i - 2.5f) * .58f;
            m.Box(V(x,1.69f,-.81f), V(.55f,.07f,.82f), Pine);
            m.Box(V(x,1.735f,-.81f), V(.46f,.06f,.73f), BlueGlass);
            m.Ball(V(x,1.78f,-.79f), V(.205f,.16f,.31f), flavours[i], 12, 6);
        }
        m.Beam(V(-1.83f,1.72f,-1.28f), V(-1.83f,2.14f,-1.10f), .035f, Brass);
        m.Beam(V(1.83f,1.72f,-1.28f), V(1.83f,2.14f,-1.10f), .035f, Brass);
        m.Beam(V(-1.83f,2.14f,-1.10f), V(1.83f,2.14f,-1.10f), .035f, BlueGlass);
        foreach (float x in new[] { -1.79f, 1.79f })
        {
            m.Beam(V(x,1.66f,.55f), V(x,3.08f,.55f), .058f, Brass);
            m.Beam(V(x,2.71f,.55f), V(x,2.94f,-.55f), .037f, Pine);
        }
        // The roof slopes forward so its alternating panels read at a high camera angle.
        for (int i = 0; i < 9; i++)
        {
            float x = -2.16f + .48f * i;
            Color cloth = i % 2 == 0 ? Mint : Cream;
            m.Quad(V(x,2.91f,-.58f), V(x,3.16f,.55f), V(x+.48f,3.16f,.55f), V(x+.48f,2.91f,-.58f), cloth);
            m.Quad(V(x,3.16f,.55f), V(x,2.98f,1.30f), V(x+.48f,2.98f,1.30f), V(x+.48f,3.16f,.55f), cloth);
            m.Box(V(x+.24f,2.86f,-.58f), V(.48f,.12f,.06f), cloth);
            m.Ball(V(x+.24f,2.80f,-.58f), V(.24f,.13f,.04f), cloth, 12, 6);
        }
        // A large waffle cone serves as a readable silhouette above the fabric.
        m.Frustum(V(-.84f,3.09f,.48f), .08f, .29f, .40f, Biscuit);
        m.Frustum(V(-.84f,3.43f,.48f), .265f, .30f, .065f, Brass);
        m.Ball(V(-.84f,3.53f,.48f), V(.34f,.28f,.34f), Blush);
        m.Ball(V(-.68f,3.71f,.48f), V(.20f,.18f,.20f), Cream);
    }

    static void Strawberry(CityPropMesh m, Vector3 p, float size)
    {
        m.Frustum(p, .06f*size, .25f*size, .29f*size, Berry, 12);
        m.Ball(p+Vector3.up*(.29f*size), V(.25f,.12f,.25f)*size, Berry, 12, 6);
        for (int i = 0; i < 5; i++)
        {
            float a = i * Mathf.PI * .4f;
            Vector3 radial = V(Mathf.Cos(a),0,Mathf.Sin(a));
            Vector3 side = V(-radial.z,0,radial.x);
            Vector3 c = p + Vector3.up*(.405f*size);
            m.Tri(c+side*(.072f*size), c+radial*(.23f*size)-Vector3.up*(.038f*size), c-side*(.072f*size), Pine);
            m.Ball(p+(radial*.207f+Vector3.up*.226f)*size, V(.023f,.034f,.023f)*size, Cream, 8, 4);
        }
    }

    static void CakeKiosk(CityPropMesh m)
    {
        m.Box(V(0,.12f,0), V(5.03f,.24f,3.60f), Cocoa);
        m.Box(V(0,.76f,.05f), V(4.72f,1.07f,3.28f), Blush);
        m.Box(V(0,.34f,-1.62f), V(4.80f,.12f,.09f), Plum);
        for (int i = 0; i < 3; i++)
        {
            float x = (i-1)*1.46f;
            m.Box(V(x,.78f,-1.604f), V(1.34f,.65f,.07f), Cream);
            m.Box(V(x,.78f,-1.648f), V(1.20f,.50f,.035f), Blush);
        }
        m.Box(V(0,1.33f,.02f), V(4.98f,.18f,3.53f), Cream);
        m.Box(V(0,2.01f,1.30f), V(4.51f,1.31f,.28f), Plum);
        foreach (float x in new[] {-2.14f,2.14f})
            m.Box(V(x,2.0f,.66f), V(.22f,1.27f,1.50f), Berry);
        m.Box(V(0,2.69f,.53f), V(4.92f,.20f,2.30f), Plum);
        m.Box(V(0,2.81f,.56f), V(4.75f,.12f,2.20f), Cream);
        // The oversized two-layer strawberry shortcake doubles as the roof sign.
        m.Frustum(V(0,2.87f,.60f), .96f, .96f, .17f, Biscuit, 24);
        m.Frustum(V(0,3.04f,.60f), .97f, .97f, .09f, Berry, 24);
        m.Frustum(V(0,3.13f,.60f), .97f, .93f, .14f, Cream, 24);
        for (int i=0; i<12; i++)
        {
            float a=i*Mathf.PI/6;
            m.Ball(V(Mathf.Cos(a)*.82f,3.28f,.60f+Mathf.Sin(a)*.82f),V(.15f,.12f,.15f),Cream,10,6);
        }
        Strawberry(m,V(-.19f,3.27f,.49f),1.14f);
        Strawberry(m,V(.30f,3.27f,.78f),.93f);
        // Pastries remain visible in front of the eave. A light frame describes
        // the display glazing without an opaque surface across the food.
        m.Box(V(0,1.47f,-.93f), V(4.13f,.10f,1.17f), Brass);
        m.Box(V(0,1.535f,-.93f), V(3.99f,.06f,1.06f), Cream);
        foreach (float x in new[] {-2.02f, 0, 2.02f})
        {
            m.Beam(V(x,1.53f,-1.49f), V(x,2.20f,-1.31f), .035f, Brass);
            m.Beam(V(x,2.20f,-1.31f), V(x,2.25f,-.42f), .029f, BlueGlass);
        }
        m.Beam(V(-2.02f,2.20f,-1.31f), V(2.02f,2.20f,-1.31f), .035f, BlueGlass);
        for (int i = 0; i < 5; i++)
        {
            float x=(i-2)*.72f;
            m.Frustum(V(x,1.57f,-.96f),.26f,.34f,.11f,Biscuit);
            m.Ball(V(x,1.70f,-.96f),V(.285f,.16f,.285f),i%2==0?Cream:Cocoa,12,6);
            Strawberry(m,V(x,1.81f,-.95f),.42f);
        }
        for (int i = 0; i < 10; i++)
        {
            float x=-2.45f+i*.49f;
            Color cloth=i%2==0?Berry:Blush;
            m.Quad(V(x,2.46f,-.96f),V(x,2.77f,-.49f),V(x+.49f,2.77f,-.49f),V(x+.49f,2.46f,-.96f),cloth);
            m.Box(V(x+.245f,2.42f,-.96f),V(.49f,.10f,.055f),cloth);
            m.Ball(V(x+.245f,2.38f,-.96f),V(.245f,.12f,.044f),cloth,12,6);
        }
    }
}
