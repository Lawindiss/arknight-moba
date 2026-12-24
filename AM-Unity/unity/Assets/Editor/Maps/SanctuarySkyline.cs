using System;
using System.Collections.Generic;
using System.IO;
using AshLan;
using UnityEditor;
using UnityEngine;

// A painted roofscape at the edge of the playable map. Each district is one
// opaque, vertex-coloured mesh; the colonnades, balconies and belfries are open.
public static class SanctuarySkyline
{
    static readonly Color Limestone = new Color32(220,213,187,255);
    static readonly Color Cream = new Color32(241,233,210,255);
    static readonly Color Shadow = new Color32(148,157,145,255);
    static readonly Color Copper = new Color32(178,146,91,255);
    static readonly Color Tile = new Color32(51,96,89,255);
    static readonly Color Patina = new Color32(83,130,113,255);
    static readonly Color Shutter = new Color32(42,69,67,255);
    static readonly Color Glass = new Color32(94,154,158,255);
    static readonly Color Foliage = new Color32(65,94,67,255);
    static readonly Color LeafTip = new Color32(115,140,91,255);

    enum Plan { Loggia, Belfry, Almshouses, Orangerie, RoseWalk, Balustrade, CornerCourt }
    readonly struct Site
    {
        public readonly string name;
        public readonly float x,z,yaw,scale,stretch;
        public readonly Plan plan;
        public Site(string name,float x,float z,float yaw,Plan plan,float scale=1,float stretch=1)
        { this.name=name; this.x=x; this.z=z; this.yaw=yaw; this.plan=plan; this.scale=scale; this.stretch=stretch; }
    }

    // The longest wings run tangentially to the map edges. Leave the SW and
    // NE base approaches open; the opposite corners get the two largest silhouettes.
    static readonly Site[] Sites={
        new Site("North lantern court",-111,140,0,Plan.Belfry,1.03f),
        new Site("North cloister",-58,141,0,Plan.Loggia),
        new Site("Chapter houses",-5,140,0,Plan.Almshouses,.96f),
        new Site("Library garden",48,141,0,Plan.Orangerie,.86f),
        new Site("East cloister",141,59,90,Plan.Loggia,.87f),
        new Site("East reading rooms",141,3,90,Plan.Orangerie,1.02f),
        new Site("East residences",140,-63,90,Plan.Almshouses),
        new Site("South observatory",107,-140,180,Plan.Belfry,.95f),
        new Site("South cloister",50,-141,180,Plan.Loggia,1.05f),
        new Site("Pilgrims lodgings",-15,-140,180,Plan.Almshouses,.86f),
        new Site("South glasshouse",-63,-141,180,Plan.Orangerie,.92f),
        new Site("West residences",-140,-47,-90,Plan.Almshouses,.91f),
        new Site("West cloister",-141,7,-90,Plan.Loggia,.97f),
        new Site("Northwest garden",-140,70,-90,Plan.Orangerie,.90f),
        new Site("Northwest rose court",-140,140,0,Plan.CornerCourt),
        new Site("Southeast rose court",140,-140,180,Plan.CornerCourt),
        new Site("Belfry rose walk",-84,141,0,Plan.RoseWalk),
        new Site("Chapter balustrade",-30,141,0,Plan.Balustrade,1,1.18f),
        new Site("Library rose walk",21,141,0,Plan.RoseWalk,1,1.30f),
        new Site("Eastern terrace",141,32,90,Plan.Balustrade,1,1.30f),
        new Site("Marble walk",141,-29,90,Plan.RoseWalk,1,1.63f),
        new Site("Eastern bowling green",140,-101,90,Plan.Balustrade,1,1.82f),
        new Site("West court walk",-141,102.6f,-90,Plan.RoseWalk,1,1.62f),
        new Site("West terrace",-141,39,-90,Plan.Balustrade,1,1.50f),
        new Site("West rose walk",-141,-20,-90,Plan.RoseWalk,1,1.22f),
        new Site("Glasshouse terrace",-40,-141,180,Plan.Balustrade),
        new Site("Pilgrim rose walk",16,-141,180,Plan.RoseWalk,1,1.70f),
        new Site("Observatory terrace",79,-141,180,Plan.Balustrade,1,1.35f)
    };

    static Vector3 P(float x,float y,float z) => new Vector3(x,y,z);

    static void Box(CityPropMesh m,Vector3 p,float x,float y,float z,float w,float h,float d,Color color) =>
        m.Box(p+P(x,y,z),P(w,h,d),color);

    static void HipRoof(CityPropMesh m,Vector3 p,float width,float depth,float rise)
    {
        float x=width*.5f,z=depth*.5f;
        float ridge=Mathf.Max(.12f,x-z*.66f);
        var a=p+P(-x,0,-z); var b=p+P(x,0,-z);
        var c=p+P(x,0,z); var d=p+P(-x,0,z);
        var l=p+P(-ridge,rise,0); var r=p+P(ridge,rise,0);
        m.Quad(a,l,r,b,Tile); m.Quad(c,r,l,d,Patina);
        m.Tri(a,d,l,Patina); m.Tri(b,r,c,Tile);
        m.Beam(l,r,.095f,Copper,6);
        m.Beam(l,a,.059f,Patina,5); m.Beam(b,r,.059f,Patina,5);
        m.Beam(r,c,.059f,Tile,5); m.Beam(d,l,.059f,Tile,5);
        int seams=Mathf.Max(2,Mathf.RoundToInt(width/1.50f));
        for(int i=1;i<seams;i++)
        {
            float t=(float)i/seams;
            var q=Vector3.Lerp(l,r,t);
            m.Beam(Vector3.Lerp(a,b,t),q,.035f,Patina,4);
            m.Beam(Vector3.Lerp(d,c,t),q,.035f,Tile,4);
        }
    }

    static void Pier(CityPropMesh m,Vector3 p,float h)
    {
        m.Frustum(p,.35f,.36f,.18f,Cream,8);
        m.Frustum(p+Vector3.up*.18f,.26f,.20f,h-.47f,Limestone,8);
        m.Frustum(p+Vector3.up*(h-.29f),.21f,.35f,.17f,Cream,8);
        Box(m,p,0,h-.07f,0,.70f,.14f,.67f,Cream);
    }

    // Voussoirs have a real soffit and individual front faces. An open arcade
    // still reads from above because its caps project beyond the columns.
    static void Arch(CityPropMesh m,Vector3 p,float radius,float rise,float thickness)
    {
        const int stones=9;
        for(int i=0;i<stones;i++)
        {
            float a=i*Mathf.PI/stones,b=(i+1)*Mathf.PI/stones;
            var c = i==stones/2 ? Copper : (i%3==1 ? Limestone : Cream);
            float depth= i==stones/2 ? .33f : .265f;
            var n=P(Mathf.Cos(a)*radius,Mathf.Sin(a)*rise,-depth)+p;
            var v=P(Mathf.Cos(b)*radius,Mathf.Sin(b)*rise,-depth)+p;
            var o=P(Mathf.Cos(a)*(radius+thickness),Mathf.Sin(a)*(rise+thickness),-depth)+p;
            var w=P(Mathf.Cos(b)*(radius+thickness),Mathf.Sin(b)*(rise+thickness),-depth)+p;
            var back=Vector3.forward*(depth*2);
            m.Quad(n,v,w,o,c); m.Quad(v+back,n+back,o+back,w+back,c);
            m.Quad(n,n+back,v+back,v,Shadow); m.Quad(o,w,w+back,o+back,Cream);
        }
    }

    static void Loggia(CityPropMesh m,Vector3 p,int bays,bool covered)
    {
        const float pitch=2.80f, spring=1.83f, depth=2.72f;
        float width=bays*pitch;
        Box(m,p,0,.03f,0,width+.73f,.49f,depth+.68f,Limestone);
        Box(m,p,0,.32f,0,width+.84f,.15f,depth+.79f,Cream);
        Box(m,p,0,.32f,-depth*.64f,width-.2f,.18f,.8f,Shadow);
        for(int i=0;i<=bays;i++)
        {
            float x=i*pitch-width*.5f;
            Pier(m,p+P(x,.39f,-depth*.44f),spring-.39f);
            if(covered) Pier(m,p+P(x,.39f,depth*.44f),2.99f);
            if(i==bays) continue;
            Arch(m,p+P(x+pitch*.5f,spring,-depth*.44f),pitch*.5f-.13f,1.22f,.29f);
        }
        if(covered)
        {
            Box(m,p,0,3.32f,0,width+.87f,.27f,depth+.8f,Cream);
            HipRoof(m,p+P(0,3.46f,0),width+1.04f,depth+1.04f,1.04f);
        }
    }

    static void House(CityPropMesh m,Vector3 p,float w,float d,float h)
    {
        Box(m,p,0,.13f,0,w+.53f,.63f,d+.48f,Shadow);
        Box(m,p,0,h*.5f,0,w,h,d,Limestone);
        Box(m,p,0,.63f,0,w+.14f,.18f,d+.16f,Cream);
        Box(m,p,0,h-.18f,0,w+.27f,.16f,d+.24f,Copper);
        Box(m,p,0,h,0,w+.48f,.23f,d+.40f,Cream);
        int bays=Mathf.Max(2,Mathf.RoundToInt(w/2.3f));
        for(int i=0;i<bays;i++)
        {
            float x=(i+.5f)*w/bays-w*.5f; float z=-d*.5f;
            Box(m,p,x,1.62f,z-.015f,1.14f,1.38f,.12f,Shadow);
            Box(m,p,x,1.62f,z-.091f,.82f,1.15f,.06f,Shutter);
            Box(m,p,x,1.61f,z-.14f,.06f,1.16f,.045f,Copper);
            Box(m,p,x,.93f,z-.13f,1.30f,.13f,.36f,Cream);
            if(h>3.65f)
                Box(m,p,x,h-.82f,z-.04f,.65f,.49f,.13f,Glass);
        }
        // The broad front landing and two nosed steps visually seat the facade.
        Box(m,p,0,.18f,-d*.5f-.51f,w*.67f,.30f,1.10f,Limestone);
        Box(m,p,0,.32f,-d*.5f-.31f,w*.62f,.17f,.76f,Cream);
        HipRoof(m,p+P(0,h+.12f,0),w+.83f,d+.75f,1.35f+d*.12f);
        // Dormers interrupt the pitched front slope, rather than floating at its edge.
        int dormers=w>8?2:1;
        for(int i=0;i<dormers;i++)
        {
            float x=(i+.5f)*w/dormers-w*.5f;
            var g=p+P(x,h+.54f,-d*.27f);
            Box(m,g,0,.51f,0,1.32f,1.06f,1.16f,Cream);
            Box(m,g,0,.50f,-.59f,.72f,.69f,.07f,Glass);
            HipRoof(m,g+P(0,1.07f,0),1.63f,1.48f,.64f);
        }
    }

    static void Bell(CityPropMesh m,Vector3 p)
    {
        Box(m,p,0,.25f,0,3.90f,.72f,3.80f,Shadow);
        Box(m,p,0,1.70f,0,3.29f,3.34f,3.22f,Limestone);
        Box(m,p,0,3.34f,0,3.66f,.31f,3.59f,Cream);
        Box(m,p,0,1.85f,-1.60f,.65f,1.63f,.11f,Shutter);
        for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
            Pier(m,p+P(x*1.32f,3.48f,z*1.25f),1.67f);
        Arch(m,p+P(0,5.15f,-1.25f),1.19f,.76f,.23f);
        Arch(m,p+P(0,5.15f,1.25f),1.19f,.76f,.23f);
        m.Ball(p+P(0,4.55f,0),P(.57f,.63f,.57f),Copper,10,5);
        m.Frustum(p+P(0,4.02f,0),.79f,.43f,.68f,Copper,12);
        m.Beam(p+P(0,4.91f,0),p+P(0,6.02f,0),.12f,Shadow,6);
        Box(m,p,0,6.04f,0,3.76f,.20f,3.73f,Cream);
        HipRoof(m,p+P(0,6.16f,0),4.14f,4.08f,1.72f);
        m.Frustum(p+P(0,7.85f,0),.17f,.03f,.46f,Copper,8);
    }

    static void Cypress(CityPropMesh m,Vector3 p,float height,float seed)
    {
        m.Frustum(p,.23f,.11f,height*.48f,Shadow,7);
        const int count=9;
        for(int layer=0;layer<3;layer++)
        {
            float radius=height*(.21f-layer*.052f);
            var basePos=p+P(.08f*layer,height*(.15f+.21f*layer),0);
            var top=basePos+P(.07f,height*(.57f-layer*.035f),.06f);
            for(int i=0;i<count;i++)
            {
                float a=seed+layer*.42f+i*Mathf.PI*2/count;
                float b=a+Mathf.PI*2/count;
                var lo=basePos+P(Mathf.Cos(a)*radius,Mathf.Sin(3*a)*.19f,Mathf.Sin(a)*radius);
                var next=basePos+P(Mathf.Cos(b)*radius,Mathf.Sin(3*b)*.19f,Mathf.Sin(b)*radius);
                var ridge=Vector3.Lerp(lo,top,.37f)+P(.09f*Mathf.Cos(a),0,.09f*Mathf.Sin(a));
                var c=Color.Lerp(Foliage,LeafTip,.31f+.22f*Mathf.Cos(2*a+seed));
                m.Tri(lo,top,ridge,c); m.Tri(lo,ridge,next,c); m.Tri(next,ridge,top,Color.Lerp(c,LeafTip,.26f));
            }
        }
    }

    static void Garden(CityPropMesh m,Vector3 p,float span)
    {
        Box(m,p,0,.11f,0,span,.46f,3.40f,Limestone);
        Box(m,p,0,.38f,0,span-.46f,.12f,2.96f,Foliage);
        Cypress(m,p+P(-span*.28f,.40f,.09f),3.11f,.38f);
        Cypress(m,p+P(span*.14f,.40f,-.11f),3.96f,1.38f);
    }

    static readonly Color Petal = new Color32(216,143,125,255);
    static readonly Color Paver = new Color32(203,198,172,255);

    // Planted ribbon with low earthen sides. The little flower faces share the
    // same mesh as the limestone curb; no extra materials or sprite renderers.
    static void Ribbon(CityPropMesh m,Vector3 p,float width,int flowers)
    {
        Box(m,p,0,.06f,0,width,.48f,2.26f,Shadow);
        Box(m,p,0,.32f,0,width+.10f,.15f,2.35f,Cream);
        Box(m,p,0,.43f,0,width-.46f,.11f,1.89f,Foliage);
        for(int i=0;i<flowers;i++)
        {
            float x=(i+.5f)*width/flowers-width*.5f;
            float angle=i*2.4f;
            var stem=p+P(x,.52f+.08f*Mathf.Sin(angle),.59f*Mathf.Sin(2*angle));
            var side=P(Mathf.Cos(angle)*.42f,.16f,Mathf.Sin(angle)*.42f);
            m.Tri(stem,stem+side+P(.01f,.22f,0),stem+P(.35f,.04f,-.16f),LeafTip);
            var center=stem+Vector3.up*.24f;
            for(int j=0;j<4;j++)
            {
                float t=angle+j*Mathf.PI*.5f;
                var v=P(Mathf.Cos(t),0,Mathf.Sin(t));
                var cross=Vector3.Cross(Vector3.up,v);
                m.Quad(center,center+v*.18f+cross*.13f,center+v*.31f+Vector3.up*.12f,
                       center+v*.18f-cross*.13f,i%3==0?Cream:Petal);
            }
        }
    }

    static void Fence(CityPropMesh m,Vector3 p,float width)
    {
        // Upright piers and wrought-metal straps make a thinner silhouette than
        // the chapter arcade. Gaps in the balustrade preserve diagonal sightlines.
        Box(m,p,0,.10f,0,width,.52f,.69f,Limestone);
        Box(m,p,0,.39f,0,width+.15f,.13f,.77f,Cream);
        Box(m,p,0,1.02f,0,width,.095f,.12f,Copper);
        Box(m,p,0,1.46f,0,width,.14f,.18f,Shutter);
        int bays=Mathf.CeilToInt(width/3.4f);
        for(int j=0;j<=bays;j++)
        {
            float x=width*((float)j/bays-.5f);
            Box(m,p,x,.96f,0,.40f,1.28f,.44f,Limestone);
            Box(m,p,x,1.62f,0,.57f,.18f,.59f,Cream);
            if(j==bays)continue;
            float pitch=width/bays;
            for(int k=1;k<=3;k++) Box(m,p,x+pitch*k/4,.93f,0,.068f,1.01f,.083f,Shutter);
        }
    }

    static void Promenade(CityPropMesh m,bool roses)
    {
        Box(m,Vector3.zero,0,-.07f,.22f,23.8f,.38f,4.60f,Paver);
        Fence(m,P(0,.10f,2.16f),23.8f);
        if(roses)
        {
            Ribbon(m,P(-6.15f,.10f,.40f),9.10f,17);
            Ribbon(m,P(5.62f,.10f,.40f),6.85f,13);
            Cypress(m,P(10.15f,.12f,.43f),2.83f,1.38f);
        }
        else
        {
            Garden(m,P(-4.97f,.12f,.44f),5.82f);
            Box(m,Vector3.zero,4.82f,.62f,.57f,5.01f,.28f,1.12f,Cream);
            for(int i=-1;i<=1;i+=2)
                Box(m,Vector3.zero,4.82f+i*1.65f,.36f,.57f,.49f,.54f,.84f,Shadow);
        }
        for(int j=0;j<5;j++)
            Box(m,Vector3.zero,-9+j*4.6f,.129f,-1.41f,.20f,.025f,.40f,Copper);
    }

    static void Corner(CityPropMesh m)
    {
        // L-shaped garden terminates both long streets. The return arm stays
        // against the map border, leaving the curved lane completely open.
        Box(m,Vector3.zero,7,-.10f,.62f,21,.40f,5.10f,Paver);
        Box(m,Vector3.zero,-.48f,-.10f,-8.0f,5.10f,.40f,19.44f,Paver);
        Fence(m,P(7,.10f,2.95f),21);
        Ribbon(m,P(10.21f,.10f,.54f),9.40f,20);
        for(int j=0;j<3;j++)
        {
            var p=P(-.58f,.10f,-5-j*4.76f);
            m.Frustum(p,1.65f,1.59f,.22f,Cream,8);
            m.Frustum(p+Vector3.up*.20f,1.34f,1.32f,.18f,Foliage,8);
            Cypress(m,p+Vector3.up*.35f,3.17f+.58f*(j%2),j*.43f);
        }
        // A little eight-sided rose parterre with spoke paths and a clipped topiary.
        var hub=P(.15f,.12f,.34f);
        m.Frustum(hub,3.12f,3.12f,.21f,Limestone,16);
        m.Frustum(hub+Vector3.up*.21f,2.86f,2.86f,.12f,Foliage,16);
        for(int j=0;j<8;j++)
        {
            float t=j*Mathf.PI*.25f;
            var ray=P(Mathf.Cos(t),0,Mathf.Sin(t));
            m.Beam(hub+Vector3.up*.34f+ray*.69f,hub+Vector3.up*.34f+ray*2.83f,.11f,Cream,5);
            var pos=hub+Vector3.up*.40f+P(Mathf.Cos(t+.39f),0,Mathf.Sin(t+.39f))*1.93f;
            m.Ball(pos,P(.37f,.18f,.41f),j%3==0?Cream:Petal,6,3);
        }
        m.Frustum(hub+Vector3.up*.31f,.78f,.65f,.45f,Shadow,8);
        Cypress(m,hub+Vector3.up*.68f,4.12f,.29f);
    }

    static void Build(CityPropMesh m,Plan plan)
    {
        switch(plan)
        {
            case Plan.RoseWalk: Promenade(m,true); break;
            case Plan.Balustrade: Promenade(m,false); break;
            case Plan.CornerCourt: Corner(m); break;
            case Plan.Loggia:
                House(m,P(-10,0,1.14f),7.6f,5.2f,3.25f);
                Loggia(m,P(1.35f,0,-.04f),5,true);
                Garden(m,P(12.69f,0,-.85f),6.6f);
                break;
            case Plan.Belfry:
                Bell(m,P(-8.62f,0,.15f));
                Loggia(m,P(-2.20f,0,-1.05f),3,false);
                House(m,P(7.39f,0,1.09f),9.50f,4.78f,3.90f);
                Cypress(m,P(13.94f,0,-.98f),4.04f,2.25f);
                break;
            case Plan.Almshouses:
                House(m,P(-8.24f,0,.52f),9.71f,4.87f,3.10f);
                House(m,P(1.38f,0,1.25f),7.44f,4.21f,3.68f);
                Garden(m,P(9.10f,0,-1.62f),6.4f);
                break;
            case Plan.Orangerie:
                Garden(m,P(-11.25f,0,.58f),6.80f);
                House(m,P(-2.42f,0,.84f),8.71f,4.75f,3.34f);
                Loggia(m,P(6.79f,0,-1.11f),3,false);
                Cypress(m,P(13.30f,0,1.9f),4.52f,1.53f);
                Cypress(m,P(14.47f,0,-.42f),3.29f,2.21f);
                break;
        }
    }

    public static void Bake(ArenaRelief relief,string folder,Material material)
    {
        if(material==null) throw new InvalidDataException("Sanctuary skyline requires its city palette.");
        var group=relief.transform.Find("Skyline");
        if(group==null)
        {
            group=new GameObject("Skyline").transform;
            group.SetParent(relief.transform,false);
        }
        var meshes=new Dictionary<Plan,Mesh>();
        foreach(Plan plan in Enum.GetValues(typeof(Plan)))
        {
            string name="Skyline-"+plan;
            string path=folder+"/"+name+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(mesh==null)
            {
                mesh=new Mesh{name=name};
                AssetDatabase.CreateAsset(mesh,path);
            }
            var geometry=new CityPropMesh(true);
            Build(geometry,plan);
            geometry.Write(mesh);
            EditorUtility.SetDirty(mesh);
            meshes.Add(plan,mesh);
        }
        foreach(var site in Sites)
        {
            var district=group.Find(site.name);
            if(district==null)
            {
                district=new GameObject(site.name,typeof(MeshFilter),typeof(MeshRenderer)).transform;
                district.SetParent(group,false);
            }
            district.localPosition=P(site.x,relief.Height(site.x,site.z),site.z);
            district.localRotation=Quaternion.Euler(0,site.yaw,0);
            district.localScale=P(site.scale*site.stretch,site.scale,site.scale);
            district.GetComponent<MeshFilter>().sharedMesh=meshes[site.plan];
            district.GetComponent<MeshRenderer>().sharedMaterial=material;
        }
    }
}
