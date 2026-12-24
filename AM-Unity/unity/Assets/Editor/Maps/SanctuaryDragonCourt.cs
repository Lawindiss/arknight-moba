using System.IO;
using System.Linq;
using AshLan;
using UnityEngine;

// Gilding and open tracery above the collision wall. Each span follows the same
// inner/outer vertex pairs used to bake its masonry and stops at the gate.
public static class SanctuaryDragonCourt
{
    static readonly Color Stone = new Color32(213, 218, 211, 255);
    static readonly Color Ivory = new Color32(241, 237, 216, 255);
    static readonly Color Blue = new Color32(60, 114, 139, 255);
    static readonly Color Glaze = new Color32(112, 177, 183, 255);
    static readonly Color Gold = new Color32(211, 172, 98, 255);
    static readonly Color LightGold = new Color32(238, 206, 139, 255);
    static readonly Vector3 Up = Vector3.up;

    struct Section
    {
        public Vector3 outer, inner;
        public Vector3 At(float fraction, float height)
        {
            return Vector3.Lerp(inner, outer, fraction) + Up * height;
        }

        public static Section Between(Section a, Section b, float t)
        {
            return new Section { outer = Vector3.Lerp(a.outer, b.outer, t), inner = Vector3.Lerp(a.inner, b.inner, t) };
        }
    }

    static Section Sample(Section[] sections, float index)
    {
        int i = Mathf.Clamp(Mathf.FloorToInt(index), 0, sections.Length - 2);
        return Section.Between(sections[i], sections[i + 1], Mathf.Clamp01(index - i));
    }

    static void Face(CityPropMesh m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Color color)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) > 0) m.Quad(a, b, c, d, color);
        else m.Quad(d, c, b, a, color);
    }

    static void Ribbon(CityPropMesh m, Section a, Section b, float inside, float outside,
        float heightA, float heightB, float depth, Color top, Color edge)
    {
        var ai = a.At(inside, heightA);
        var ao = a.At(outside, heightA);
        var bi = b.At(inside, heightB);
        var bo = b.At(outside, heightB);
        var drop = Up * depth;
        Face(m, ai, bi, bo, ao, Up, top);
        Face(m, ai, ai - drop, bi - drop, bi, ai - ao, edge);
        Face(m, ao, bo, bo - drop, ao - drop, ao - ai, edge);
        Face(m, ai - drop, ao - drop, bo - drop, bi - drop, -Up, edge);
        Face(m, ai, ao, ao - drop, ai - drop, ai - bi, edge);
        Face(m, bi, bi - drop, bo - drop, bo, bi - ai, edge);
    }

    // Span three stone courses with one pointed arch. Keep the opening
    // under the arch clear so the boss is visible from the river.
    static void Arcade(CityPropMesh m, Section[] sections, int first)
    {
        const int steps = 8;
        for (int j = 0; j < steps; j++)
        {
            float t = j / (float)steps, u = (j + 1) / (float)steps;
            var a = Sample(sections, first + t * 3);
            var b = Sample(sections, first + u * 3);
            float y = ArchHeight(t), next = ArchHeight(u);
            Ribbon(m, a, b, .32f, .68f, y, next, .34f, Ivory, Stone);
            Ribbon(m, a, b, .29f, .71f, y + .07f, next + .07f, .135f, LightGold, Gold);
        }
        for (int j = 0; j < 3; j++)
        {
            var a=sections[first+j]; var b=sections[first+j+1];
            Ribbon(m,a,b,.33f,.68f,5.97f,5.97f,.45f,Ivory,Stone);
            Ribbon(m,a,b,.26f,.74f,6.08f,6.08f,.12f,LightGold,Gold);
            Ribbon(m,a,b,.22f,.78f,6.29f,6.29f,.22f,Ivory,Stone);
        }
        for (int j = 0; j <= 3; j+=3)
        {
            if(j==3 && first+6<=sections.Length-2)continue;
            var p = sections[first + j].At(.5f, 1.82f);
            m.Frustum(p,.93f,.87f,.36f,Stone,8);
            m.Frustum(p+Up*.35f,.86f,.68f,.16f,Gold,8);
            m.Frustum(p+Up*.5f,.64f,.48f,1.64f,Ivory,8);
            m.Frustum(p+Up*2.12f,.68f,.78f,.22f,Gold,8);
            m.Frustum(p+Up*2.33f,.75f,.67f,2.03f,Ivory,8);
            m.Frustum(p+Up*4.36f,.94f,.83f,.19f,Gold,8);
            m.Frustum(p+Up*4.55f,.87f,.54f,.31f,Ivory,8);
            m.Frustum(p+Up*4.86f,.42f,0,.7f,LightGold,8);
        }
        for (int j = 1; j < 3; j++)
        {
            var seat = sections[first + j].At(.53f, 1.85f);
            float r = .16f;
            m.Frustum(seat, r * 1.35f, r, .17f, Stone, 8);
            m.Frustum(seat + Up * .16f, r * .83f, r * .74f, .31f, Ivory, 8);
            m.Frustum(seat + Up * .45f, r * .85f, r * 1.21f, .13f, Gold, 8);
        }
    }

    static float ArchHeight(float t)
    {
        float p = Mathf.Abs(t * 2f - 1f);
        return 4.14f + 1.53f * Mathf.Sqrt(1f - p);
    }

    static void GatePier(CityPropMesh m, Section end, Section next)
    {
        var travel = next.At(.5f, 0) - end.At(.5f, 0);
        float inset = Mathf.Min(.8f, travel.magnitude * .70f);
        var s = Section.Between(end, next, inset / Mathf.Max(.001f, travel.magnitude));
        var p = s.At(.50f, 1.79f);
        float width = Vector3.Distance(s.inner, s.outer);
        float r = Mathf.Min(.64f, width * .34f, inset * .85f);
        var radial = Vector3.ProjectOnPlane(s.outer - s.inner, Up).normalized;
        var tangent = Vector3.Cross(Up, radial);
        m.Frustum(p, r, r, .19f, Stone, 8);
        m.Frustum(p + Up * .18f, r, r * .76f, .19f, Ivory, 8);
        m.Frustum(p + Up * .35f, r * .75f, r * .70f, .64f, Blue, 8);
        for (int i = 0; i < 6; i++)
        {
            float angle = i * Mathf.PI / 3;
            var rib = (radial * Mathf.Cos(angle) + tangent * Mathf.Sin(angle)) * r * .67f;
            m.Beam(p + rib + Up * .36f, p + rib * .92f + Up * 1.01f, .055f, Ivory, 6);
        }
        m.Frustum(p + Up * .98f, r * .76f, r * .97f, .16f, Ivory, 8);
        m.Frustum(p + Up * 1.12f, r, r, .09f, Gold, 8);
        m.Frustum(p + Up * 1.20f, r * .96f, r * .52f, .22f, Stone, 8);
        var orb = p + Up * 1.69f;
        float halo = r * .57f;
        m.Ring(orb, radial, halo, .055f, LightGold, 20);
        m.Ring(orb, tangent, halo * .83f, .035f, Gold, 16);
        m.Ball(orb, new Vector3(.14f, .20f, .14f), Glaze, 10, 5);
        m.Frustum(orb + Up * halo, .09f, 0, .22f, LightGold, 8);
    }

    public static (Vector2 center,float radius) Bake(ArenaRelief relief, string folder, Material material)
    {
        var config = Resources.Load<TextAsset>("Match/Config");
        var rules = AshRules.RuleCatalog.Parse(config.text);
        var map = rules.GetMap("sanctuary-forest-185")["map"];
        var walls = map["walls23"];
        var m = new CityPropMesh(true);
        foreach (var gate in map["pitEntrances163"])
        {
            var wall = walls.First(w => (string)w["id"] == (string)gate["wall"]);
            BuildArcade(m, relief, wall["points"].ToObject<Point[]>(), (string)gate["wall"]=="sr-wall-025");
        }
        var group = SanctuaryDistricts.Group(relief.transform, "DragonCourt");
        SanctuaryDistricts.Write(group.gameObject, m, folder + "/DragonCourt.asset", material);
        var boss = map["objectives"].First(v => (string)v["epic163"] == "dragon");
        var rim = walls.First(w => (string)w["layout185"]?["objective"] == (string)boss["id"]);
        return (new Vector2((float)boss["x"], (float)boss["z"]), (float)rim["layout185"]["outerRadius"]);
    }

    static void BuildArcade(CityPropMesh m, ArenaRelief relief, Point[] points, bool bronze)
    {
        var enamel = bronze ? (Color)new Color32(161, 92, 40, 255) : Blue;
        if (points.Length < 6 || points.Length % 2 != 0)
            throw new InvalidDataException("Missing paired arc vertices on sanctuary guardian wall");
        var s = new Section[points.Length / 2];
        for (int i = 0; i < s.Length; i++)
        {
            var o = points[i];
            var n = points[points.Length - 1 - i];
            s[i].outer = new Vector3(o.x, relief.Height(o.x, o.z), o.z);
            s[i].inner = new Vector3(n.x, relief.Height(n.x, n.z), n.z);
        }
        for (int i = 0; i + 1 < s.Length; i++)
        {
            var a = s[i];
            var b = s[i + 1];
            Ribbon(m, a, b, .12f, .88f, 1.855f, 1.855f, .065f, enamel, Stone);
            Ribbon(m, a, b, .16f, .22f, 1.88f, 1.88f, .03f, Gold, Gold);
            Ribbon(m, a, b, .76f, .83f, 1.88f, 1.88f, .03f, LightGold, Gold);
            var left = Section.Between(a, b, .32f);
            var mid = Section.Between(a, b, .5f);
            var right = Section.Between(a, b, .68f);
            Face(m, left.At(.50f, 1.87f), mid.At(.30f, 1.87f),
                right.At(.50f, 1.87f), mid.At(.70f, 1.87f), Up, bronze ? LightGold : Glaze);
        }
        for (int i = 3; i + 3 <= s.Length - 2; i += 3) Arcade(m, s, i);
        // Follow the masonry footprint with irregular patches of flowering
        // laurel. Leave the sill and the two approaches completely open.
        var rng=new System.Random(bronze?784:216);
        for(int i=2;i<s.Length-2;i++)
        {
            if(i%8==0 || rng.Next(5)==0)continue;
            var pos=s[i].At(.92f,0);
            float size=.75f+(float)rng.NextDouble()*.84f;
            SanctuaryGardens.Clump(m,rng,pos,size,i%6==1,true);
            if(i%4!=0)continue;
            var vine=s[i].At(.88f,1.66f);
            SanctuaryGardens.Clump(m,rng,vine,.94f,false,true);
        }
        GatePier(m, s[0], s[1]);
        GatePier(m, s[s.Length - 1], s[s.Length - 2]);
    }
}
