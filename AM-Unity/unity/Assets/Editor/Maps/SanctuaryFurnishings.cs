using UnityEngine;

// One palette mesh per furnishing, centred on the ground plane. The lantern banners face -Z.
public static class SanctuaryFurnishings
{
    static readonly Color Stone = new Color32(213,204,179,255);
    static readonly Color Pearl = new Color32(241,231,204,255);
    static readonly Color Vein = new Color32(167,170,154,255);
    static readonly Color Bronze = new Color32(54,72,64,255);
    static readonly Color Verdigris = new Color32(69,113,104,255);
    static readonly Color Brass = new Color32(181,140,71,255);
    static readonly Color Gold = new Color32(241,203,121,255);
    static readonly Color Silk = new Color32(238,216,161,255);
    static readonly Color Jade = new Color32(42,122,113,255);
    static readonly Color Glass = new Color32(226,205,145,255);
    static readonly Color Glow = new Color32(255,240,184,255);
    static readonly Color Foliage = new Color32(72,100,61,255);
    static readonly Color LeafGreen = new Color32(123,148,83,255);
    static readonly Color Rose = new Color32(200,114,115,255);
    static readonly Color Blush = new Color32(237,164,150,255);
    static readonly Color Water = new Color32(114,186,179,255);
    static readonly Color Foam = new Color32(212,237,216,255);
    static readonly Vector3 Up = Vector3.up;

    static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
    static Vector3 Radial(float angle) => V(Mathf.Cos(angle),0,Mathf.Sin(angle));

    public static void Lamp(CityPropMesh m)
    {
        m.Box(V(0,.12f,0),V(.94f,.24f,.94f),Stone);
        m.Frustum(Up*.24f,.48f,.40f,.18f,Pearl,8);
        m.Frustum(Up*.42f,.30f,.24f,.19f,Bronze,10);
        m.Frustum(Up*.61f,.23f,.16f,.38f,Verdigris,10);
        m.Frustum(Up*.99f,.15f,.094f,1.86f,Bronze,12);
        m.Frustum(Up*1.04f,.18f,.155f,.09f,Brass,12);
        m.Beam(V(-.92f,2.69f,0),V(.92f,2.69f,0),.052f,Brass,8);
        for(int sign=-1;sign<=1;sign+=2)
        {
            m.Ball(V(sign*.92f,2.69f,0),V(.080f,.080f,.080f),Gold,8,4);
            m.Beam(V(sign*.10f,2.35f,0),V(sign*.53f,2.68f,0),.044f,Bronze,6);
            Banner(m,sign);
        }

        m.Frustum(Up*2.82f,.17f,.31f,.19f,Bronze,8);
        m.Frustum(Up*3.01f,.30f,.34f,.085f,Brass,8);
        const int panes=8;
        for(int i=0;i<panes;i++)
        {
            float a=(i+.5f)*2*Mathf.PI/panes,b=a+2*Mathf.PI/panes;
            var bottom=Up*3.095f+Radial(a)*.30f; var next=Up*3.095f+Radial(b)*.30f;
            var top=Up*3.69f+Radial(a)*.42f; var end=Up*3.69f+Radial(b)*.42f;
            m.Quad(bottom,top,end,next,Color.Lerp(Glass,Glow,.5f-.45f*Mathf.Sin((a+b)*.5f)));
            m.Beam(bottom,top,.029f,Bronze,6);
            var medallion=Vector3.Lerp((top+end)*.5f,(bottom+next)*.5f,.38f);
            medallion+=Radial((a+b)*.5f)*.014f;
            m.Tri(medallion,Vector3.Lerp(bottom,top,.76f),Vector3.Lerp(next,end,.76f),Gold);
        }
        m.Frustum(Up*3.69f,.46f,.50f,.075f,Brass,8);
        m.Frustum(Up*3.765f,.51f,.27f,.20f,Verdigris,8);
        m.Frustum(Up*3.965f,.27f,.08f,.16f,Bronze,8);
        m.Ball(Up*4.16f,V(.085f,.093f,.085f),Gold,8,4);
        m.Frustum(Up*4.21f,.043f,.004f,.14f,Brass,8);
    }

    static void Banner(CityPropMesh m,int sign)
    {
        float x=sign*.54f, y=sign<0?1.43f:1.54f;
        Color cloth=sign<0?Silk:Jade;
        var left=V(x-.24f,2.66f,-.025f); var right=V(x+.24f,2.66f,-.025f);
        var seam=V(x,2.66f,-.075f);
        var notch=V(x,y+.22f,-.15f);
        var ltip=V(x-.23f,y,-.077f); var rtip=V(x+.23f,y,-.077f);
        m.Quad(left,ltip,notch,seam,cloth);
        m.Quad(seam,notch,rtip,right,Color.Lerp(cloth,Bronze,.12f));
        m.Beam(ltip,notch,.017f,Gold,5); m.Beam(notch,rtip,.017f,Gold,5);
        // Four cut lozenges form a fleur-de-lis visible on each folded banner.
        var center=V(x,2.15f,-.17f);
        for(int i=0;i<4;i++)
        {
            float a=i*Mathf.PI*.5f;
            var axis=V(Mathf.Sin(a),Mathf.Cos(a),0);
            var side=V(axis.y,-axis.x,0);
            var head=center+axis*(i%2==0?.197f:.133f);
            m.Quad(center,center+axis*.076f+side*.041f,head,center+axis*.076f-side*.041f,
                sign<0?Brass:Gold);
        }
    }

    static void Leaf(CityPropMesh m,Vector3 root,Vector3 axis,float width)
    {
        var side=Vector3.Cross(Up,axis).normalized*width;
        var mid=root+axis*.47f+Up*.075f;
        var tip=root+axis;
        var rib=mid+Up*.062f;
        m.Tri(root,mid+side,rib,LeafGreen); m.Tri(mid+side,tip,rib,LeafGreen);
        m.Tri(root,rib,mid-side,Foliage); m.Tri(rib,tip,mid-side,Foliage);
    }

    static void Blossom(CityPropMesh m,Vector3 center,float size,Vector3 normal,Color color)
    {
        var right=Vector3.Cross(Vector3.forward,normal).normalized;
        var forward=Vector3.Cross(normal,right);
        for(int layer=0;layer<2;layer++)
        {
            int n=layer==0?5:4;
            float radius=(layer==0?1f:.57f)*size;
            var basePoint=center+normal*(layer*.24f*size);
            for(int i=0;i<n;i++)
            {
                float a=i*2*Mathf.PI/n+layer*.65f;
                var dir=right*Mathf.Cos(a)+forward*Mathf.Sin(a);
                var side=right*(-Mathf.Sin(a))+forward*Mathf.Cos(a);
                var cup=basePoint+dir*(radius*.53f)+normal*(radius*.10f);
                var left=cup+side*(radius*.37f); var r=cup-side*(radius*.37f);
                var lip=basePoint+dir*radius+normal*(radius*.50f);
                var pleat=cup+normal*(radius*.24f);
                m.Tri(basePoint,left,pleat,color); m.Tri(left,lip,pleat,Color.Lerp(color,Pearl,.27f));
                m.Tri(basePoint,pleat,r,color); m.Tri(pleat,lip,r,color);
            }
        }
        m.Ball(center+normal*size*.48f,Vector3.one*(size*.17f),Gold,6,3);
    }

    public static void Urn(CityPropMesh m)
    {
        m.Box(V(0,.075f,0),V(1.22f,.15f,1.22f),Stone);
        m.Frustum(Up*.15f,.67f,.49f,.17f,Pearl,12);
        m.Frustum(Up*.32f,.44f,.31f,.18f,Vein,12);
        m.Frustum(Up*.50f,.31f,.57f,.19f,Pearl,16);
        m.Frustum(Up*.69f,.57f,.99f,.38f,Stone,16);
        m.Frustum(Up*1.07f,.99f,1.03f,.14f,Pearl,16);
        m.Ring(Up*1.20f,Up,1.0f,.055f,Pearl,20);
        for(int i=0;i<14;i++)
        {
            float a=i*2*Mathf.PI/14;
            m.Beam(Up*.68f+Radial(a)*.57f,Up*1.07f+Radial(a+.06f)*.97f,.031f,Pearl,5);
        }
        m.Ball(Up*1.21f,V(.9f,.24f,.9f),Foliage,12,5);
        for(int i=0;i<13;i++)
        {
            float a=i*2.399963f, radial=Mathf.Sqrt((i+.5f)/13);
            var dir=Radial(a);
            var foot=dir*radial*.54f+Up*1.22f;
            var elbow=dir*radial*.81f+Up*(1.52f+.10f*Mathf.Cos(2*a));
            var head=dir*radial*1.10f+Up*(1.52f+(1-radial)*.65f+.12f*Mathf.Cos(3*a));
            m.Beam(foot,elbow,.030f,Foliage,5); m.Beam(elbow,head,.022f,LeafGreen,5);
            Leaf(m,elbow,Radial(a+.74f)*.47f-Up*.12f,.115f);
            Leaf(m,elbow,Radial(a-.83f)*.42f+Up*.11f,.10f);
            Blossom(m,head,.19f+.04f*Mathf.Sin(a),(Up+dir*.55f).normalized,
                i%4==0?Silk:(i%3==0?Rose:Blush));
        }
    }

    static void Jet(CityPropMesh m,float angle,Vector3 start,float reach,float lift,float fall)
    {
        const int steps=12, sections=5;
        var dir=Radial(angle);
        var lateral=Vector3.Cross(Up,dir);
        var previous=new Vector3[sections];
        var current=new Vector3[sections];
        for(int i=0;i<=steps;i++)
        {
            float t=(float)i/steps;
            var center=start+dir*reach*t+Up*(4*lift*t*(1-t)-fall*t);
            var tangent=(dir*reach+Up*(4*lift*(1-2*t)-fall)).normalized;
            var cross=Vector3.Cross(tangent,lateral).normalized;
            float radius=Mathf.Lerp(.064f,.040f,t);
            for(int j=0;j<sections;j++)
            {
                float a=2*Mathf.PI*j/sections;
                current[j]=center+(lateral*Mathf.Cos(a)+cross*Mathf.Sin(a))*radius;
            }
            if(i>0) for(int j=0;j<sections;j++)
            {
                int k=(j+1)%sections;
                m.Quad(previous[j],previous[k],current[k],current[j],j<2?Foam:Water);
            }
            var swap=previous; previous=current; current=swap;
        }
    }

    public static void Fountain(CityPropMesh m)
    {
        m.Frustum(Vector3.zero,2.97f,2.94f,.16f,Vein,32);
        m.Frustum(Up*.16f,2.88f,2.77f,.18f,Pearl,32);
        m.Frustum(Up*.34f,2.69f,2.82f,.27f,Stone,32);
        m.Ring(Up*.57f,Up,2.77f,.12f,Pearl,36);
        // Concentric shallows keep the centre cooler and the wet lip pale.
        var pool=Up*.625f;
        for(int i=0;i<32;i++)
        {
            var a=Radial(i*2*Mathf.PI/32); var b=Radial((i+1)*2*Mathf.PI/32);
            m.Tri(pool,pool+b*1.50f,pool+a*1.50f,new Color32(103,165,159,255));
            m.Quad(pool+a*1.50f,pool+b*1.50f,pool+b*2.08f,pool+a*2.08f,Water);
            m.Quad(pool+a*2.08f,pool+b*2.08f,pool+b*2.67f,pool+a*2.67f,
                new Color32(156,205,191,255));
        }
        m.Frustum(pool,.69f,.64f,.18f,Brass,16);
        m.Frustum(Up*.805f,.52f,.28f,.37f,Pearl,16);
        m.Frustum(Up*1.175f,.28f,.42f,.32f,Brass,16);
        m.Frustum(Up*1.495f,.42f,.96f,.24f,Gold,20);
        m.Ring(Up*1.74f,Up,.96f,.063f,Brass,24);
        m.Frustum(Up*1.74f,.91f,.91f,.02f,Water,24);
        m.Frustum(Up*1.76f,.29f,.13f,.43f,Pearl,12);
        m.Ball(Up*2.28f,V(.145f,.20f,.145f),Gold,10,5);
        for(int i=0;i<6;i++)
        {
            float a=i*Mathf.PI/3;
            var start=Up*1.73f+Radial(a)*.92f;
            Jet(m,a,start,1.12f,.34f,1.10f);
            var impact=pool+Radial(a)*2.04f+Up*.012f;
            m.Ring(impact,Up,.16f,.014f,Foam,12);
            m.Ring(impact,Up,.28f,.012f,new Color32(166,214,202,255),14);
        }
    }
}
