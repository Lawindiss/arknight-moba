using System;
using UnityEngine;

// All coordinates are local to the asset. The main entrance faces -Z.
public static class ChapelModels
{
    static readonly Color Stone = new Color32(221, 222, 206, 255);
    static readonly Color Marble = new Color32(247, 241, 217, 255);
    static readonly Color Joint = new Color32(137, 157, 151, 255);
    static readonly Color Slate = new Color32(46, 82, 95, 255);
    static readonly Color Tile = new Color32(76, 118, 131, 255);
    static readonly Color Metal = new Color32(51, 68, 72, 255);
    static readonly Color Gold = new Color32(213, 167, 82, 255);
    static readonly Color LightGold = new Color32(248, 210, 116, 255);
    static readonly Color Blue = new Color32(52, 141, 179, 255);
    static readonly Color Jade = new Color32(74, 196, 183, 255);
    static readonly Color Sky = new Color32(154, 223, 232, 255);
    static readonly Color Rose = new Color32(207, 126, 146, 255);
    static readonly Vector3 Up = Vector3.up;

    public static void Build(CityPropMesh m, string kind)
    {
        switch (kind)
        {
            case "RoseChapel": BuildChapel(m); break;
            case "VotivePavilion": BuildPavilion(m); break;
            default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown chapel model");
        }
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static void BuildChapel(CityPropMesh m)
    {
        // The side aisles and recessed upper nave give the roof three distinct levels.
        m.Box(V(0,.12f,0), V(6.16f,.24f,5.5f), Joint);
        m.Box(V(0,.30f,0), V(5.92f,.18f,5.32f), Marble);
        m.Box(V(0,1.61f,0), V(3.56f,2.46f,4.78f), Stone);
        m.Box(V(0,.60f,0), V(5.68f,.43f,4.96f), Stone);
        Gable(m, 1.87f, 2.82f, 4.36f, -2.49f, 2.49f);

        foreach (int side in new[] {-1, 1})
        {
            m.Box(V(side*2.19f,1.22f,0), V(.94f,1.66f,4.66f), Stone);
            m.Box(V(side*2.23f,.73f,0), V(1.19f,.12f,4.86f), Joint);
            m.Box(V(side*2.24f,2.05f,0), V(1.26f,.15f,4.86f), Marble);
            var inner = V(side*1.76f,2.67f,-2.44f);
            var outer = V(side*2.87f,2.09f,-2.44f);
            var depth = Vector3.forward*4.88f;
            if (side < 0) m.Quad(outer,outer+depth,inner+depth,inner,Tile);
            else m.Quad(inner,inner+depth,outer+depth,outer,Tile);
            m.Beam(outer,outer+depth,.055f,Gold,6);
            for (int i=0;i<3;i++)
            {
                float z = (i-1)*1.42f;
                Vector3 outward = Vector3.right*side;
                Window(m,V(side*2.675f,.84f,z),Vector3.forward*side,outward,.57f,1.12f);
                var foot = V(side*2.72f,.43f,z-.65f);
                m.Box(foot+Up*.4f,V(.42f,.80f,.29f),Stone);
                m.Beam(foot+Up*.75f,V(side*2.60f,2.13f,z-.65f),.14f,Marble,4);
                var rib = Vector3.forward*(z+2.44f);
                m.Beam(outer+rib,inner+rib,.025f,Joint,5);
            }
            // A pair of slender corner spires frames the central rose window.
            float x = side*1.64f;
            m.Box(V(x,1.59f,-2.40f),V(.40f,2.41f,.39f),Marble);
            m.Frustum(V(x,2.80f,-2.40f),.35f,.34f,.16f,Gold,8);
            m.Frustum(V(x,2.96f,-2.40f),.31f,.075f,.80f,Slate,8);
            m.Ball(V(x,3.81f,-2.40f),V(.075f,.085f,.075f),LightGold,8,4);
            Window(m,V(side*2.19f,.85f,-2.345f),Vector3.right,Vector3.back,.58f,1.17f);
        }

        // A compact porch under the window leaves the entire rose visible from above.
        m.Box(V(0,.16f,-2.63f),V(2.07f,.20f,.54f),Joint);
        m.Box(V(0,.31f,-2.53f),V(1.82f,.14f,.57f),Marble);
        Window(m,V(0,.39f,-2.402f),Vector3.right,Vector3.back,.96f,1.42f, true);
        foreach (int side in new[] {-1, 1})
        {
            var post=V(side*.73f,.39f,-2.69f);
            m.Frustum(post,.16f,.14f,.16f,Stone,8);
            m.Frustum(post+Up*.16f,.095f,.095f,.85f,Marble,8);
            m.Frustum(post+Up*1.01f,.11f,.17f,.16f,Gold,8);
            m.Beam(V(0,2.00f,-2.80f),V(side*.89f,1.55f,-2.80f),.075f,Marble,6);
        }
        m.Quad(V(-.89f,1.55f,-2.8f),V(-.89f,1.55f,-2.41f),V(0,2f,-2.41f),V(0,2f,-2.8f),Slate);
        m.Quad(V(0,2f,-2.8f),V(0,2f,-2.41f),V(.89f,1.55f,-2.41f),V(.89f,1.55f,-2.8f),Slate);
        RoseWindow(m,V(0,2.87f,-2.512f));

        // Open ridge belfry; the bell remains visible between the four corner piers.
        var bellBase = V(0,4.07f,.95f);
        m.Box(bellBase+Up*.18f,V(1.15f,.36f,1.10f),Stone);
        m.Box(bellBase+Up*.37f,V(1.26f,.11f,1.21f),Gold);
        foreach (int x in new[] {-1, 1}) foreach (int z in new[] {-1, 1})
            m.Frustum(bellBase+V(x*.44f,.42f,z*.42f),.12f,.10f,.73f,Marble,8);
        m.Frustum(bellBase+Up*.55f,.29f,.14f,.35f,Gold,12);
        m.Ball(bellBase+Up*.54f,V(.09f,.10f,.09f),Metal,8,4);
        m.Beam(bellBase+V(0,.9f,0),bellBase+V(0,1.16f,0),.055f,Gold);
        m.Box(bellBase+Up*1.17f,V(1.29f,.12f,1.24f),Stone);
        m.Frustum(bellBase+Up*1.23f,.87f,.12f,.54f,Slate,4);
        m.Frustum(bellBase+Up*1.77f,.12f,.018f,.27f,LightGold,8);
    }

    static void Gable(CityPropMesh m,float half,float eave,float crest,float front,float back)
    {
        var left=V(-half,eave,front);
        var ridge=V(0,crest,front);
        var right=V(half,eave,front);
        Vector3 d=Vector3.forward*(back-front);
        m.Tri(left,ridge,right,Stone);
        m.Tri(left+d,right+d,ridge+d,Stone);
        m.Quad(left,left+d,ridge+d,ridge,Slate);
        m.Quad(ridge,ridge+d,right+d,right,Slate);
        m.Beam(ridge,ridge+d,.075f,Gold);
        for (int side=-1;side<=1;side+=2)
        {
            var edge=side<0?left:right;
            m.Beam(edge,ridge,.085f,Marble);
            m.Beam(edge+d,ridge+d,.085f,Marble);
            m.Beam(edge,edge+d,.065f,Gold);
            // Transverse ribs and a band of pale diamond inlays are visible in plan.
            for (int i=1;i<=6;i++)
            {
                Vector3 along=d*(i/7f);
                m.Beam(edge+along,ridge+along,.030f,Tile,5);
                var face=Vector3.Lerp(edge,ridge,.52f)+along+Up*.015f;
                Vector3 across=(ridge-edge).normalized*.25f, down=Vector3.forward*.16f;
                if (side<0) m.Quad(face-across,face+down,face+across,face-down,i%2==0?Gold:Jade);
                else m.Quad(face-across,face-down,face+across,face+down,i%2==0?Gold:Jade);
            }
        }
    }

    static void Window(CityPropMesh m,Vector3 feet,Vector3 right,Vector3 outward,float width,float height,bool door=false)
    {
        var a=feet-right*(width*.5f);
        var b=feet+right*(width*.5f);
        var c=a+Up*(height*.65f);
        var d=b+Up*(height*.65f);
        var crown=feet+Up*height;
        m.Quad(a,c,d,b,door?Metal:Blue);
        m.Tri(c,crown,d,door?Slate:Sky);
        var mid=feet+Up*(height*.46f);
        if (!door)
        {
            m.Tri(a+outward*.01f,c+outward*.01f,mid+outward*.01f,Jade);
            m.Tri(mid+outward*.01f,d+outward*.01f,b+outward*.01f,Sky);
        }
        m.Beam(a,c,.045f,Marble,6); m.Beam(c,crown,.045f,Marble,6);
        m.Beam(crown,d,.045f,Marble,6); m.Beam(d,b,.045f,Marble,6);
        m.Beam(a,b,.044f,Gold,6);
        m.Beam(feet+outward*.025f,crown+outward*.025f,.018f,Gold,5);
        m.Beam(c+outward*.02f,d+outward*.02f,.017f,Gold,5);
    }

    static Vector3 Dial(float angle) => V(Mathf.Cos(angle),Mathf.Sin(angle),0);

    static void RoseWindow(CityPropMesh m,Vector3 center)
    {
        const int petals=8;
        for (int i=0;i<32;i++)
            m.Tri(center,center+Dial((i+1)*Mathf.PI/16)*.72f,center+Dial(i*Mathf.PI/16)*.72f,Slate);
        m.Ring(center,Vector3.back,.75f,.085f,Marble,32);
        m.Ring(center+Vector3.back*.012f,Vector3.back,.65f,.032f,Gold,32);
        var glass=center+Vector3.back*.022f;
        for (int i=0;i<petals;i++)
        {
            float angle=i*Mathf.PI*2/petals;
            var tip=glass+Dial(angle)*.65f;
            var left=glass+Dial(angle+.30f)*.40f;
            var right=glass+Dial(angle-.30f)*.40f;
            var heart=glass+Dial(angle)*.14f;
            var rim=glass+Dial(angle+Mathf.PI/petals)*.65f;
            m.Tri(heart,left,tip,i%2==0?Sky:Jade);
            m.Tri(heart,tip,right,i%2==0?Blue:Rose);
            m.Tri(left,rim,tip,Blue);
            m.Tri(left,glass+Dial(angle+Mathf.PI/4)*.65f,rim,Jade);
            m.Beam(heart,left,.018f,Gold,5); m.Beam(left,tip,.018f,Gold,5);
            m.Beam(tip,right,.018f,Gold,5); m.Beam(right,heart,.018f,Gold,5);
        }
        m.Ball(glass+Vector3.back*.025f,V(.15f,.15f,.055f),LightGold,12,6);
    }

    // The pavilion is a low stone drum, an octagon of windows and a stained roof lantern.
    static Vector3 Oct(float a) => V(Mathf.Sin(a),0,-Mathf.Cos(a));

    static void BuildPavilion(CityPropMesh m)
    {
        m.Frustum(V(0,0,0),1.89f,1.89f,.16f,Joint,8);
        m.Frustum(V(0,.16f,0),1.76f,1.68f,.20f,Marble,8);
        m.Frustum(V(0,.36f,0),1.54f,1.53f,.52f,Stone,8);
        m.Frustum(V(0,.80f,0),1.58f,1.58f,.10f,Gold,8);
        for (int i=0;i<8;i++)
        {
            float angle=i*Mathf.PI/4;
            Vector3 l=Oct(angle-Mathf.PI/8),r=Oct(angle+Mathf.PI/8),normal=Oct(angle);
            Vector3 side=(r-l).normalized;
            Vector3 foot=(l+r)*(.5f*1.50f)+Up*.86f;
            m.Quad(l*1.50f+Up*.86f,l*1.50f+Up*2.46f,r*1.50f+Up*2.46f,r*1.50f+Up*.86f,Joint);
            Window(m,foot+normal*.018f,side,normal,.95f,1.48f,i==0);
            var pier=l*1.52f;
            m.Frustum(pier+Up*.80f,.15f,.14f,.20f,Marble,8);
            m.Frustum(pier+Up*1.00f,.10f,.10f,1.28f,Marble,8);
            m.Frustum(pier+Up*2.28f,.10f,.18f,.18f,Gold,8);
            var a=l*1.76f+Up*2.52f;
            var b=r*1.76f+Up*2.52f;
            var c=l*.55f+Up*3.31f;
            var d=r*.55f+Up*3.31f;
            m.Quad(a,c,d,b,i%2==0?Tile:Slate);
            m.Beam(a,b,.075f,Marble,6);
            m.Beam(a,c,.055f,Gold,6);
            Vector3 center=(a+b+c+d)*.25f+Up*.02f;
            Vector3 spine=((c+d)-(a+b)).normalized*.38f;
            m.Quad(center-spine,center-side*.21f,center+spine,center+side*.21f,i%3==0?Rose:Sky);
        }
        m.Frustum(V(0,3.26f,0),.65f,.56f,.12f,Gold,8);
        m.Frustum(V(0,3.38f,0),.46f,.40f,.38f,Jade,8);
        m.Frustum(V(0,3.76f,0),.54f,.08f,.43f,Slate,8);
        m.Ring(V(0,4.23f,0),Vector3.back,.14f,.035f,LightGold,16);
        m.Frustum(V(0,4.18f,0),.035f,.015f,.29f,Gold,8);
    }
}
