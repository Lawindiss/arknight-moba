using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class SanctuaryWildlife
{
    const string Folder="Assets/Resources/Relief/sanctuary-forest-185/Wildlife";
    static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
    static Color Bronze => new Color32(166,112,57,255);
    static Color Silver => new Color32(212,205,184,255);

    static void Plate(CityPropMesh m,Vector3 root,Vector3 end,float width,float rise,Color color)
    {
        var d=end-root;
        var side=Vector3.Cross(Vector3.up,d).normalized*width;
        var middle=root+d*.40f;
        var ridge=middle+Vector3.up*rise;
        foreach(int s in new[]{-1,1})
        {
            var edge=middle+s*side;
            m.Tri(root,edge,ridge,Color.Lerp(color,Color.white,.12f));
            m.Tri(edge,end,ridge,color);
        }
    }

    static void Guardian(CityPropMesh m,bool ivory)
    {
        var armor=ivory?Silver:Bronze;
        var hide=ivory?new Color32(133,129,117,255):new Color32(100,71,46,255);
        var horn=ivory?new Color32(247,232,197,255):new Color32(224,172,86,255);
        var hoof=new Color32(72,69,65,255);
        m.Ball(V(0,1.64f,.23f),V(1.32f,1.05f,2.05f),hide);
        m.Ball(V(0,1.81f,-.76f),V(1.43f,1.21f,1.18f),armor);
        m.Ball(V(0,1.44f,-1.77f),V(.81f,.77f,1.08f),armor);
        m.Ball(V(0,1.09f,-2.50f),V(.58f,.43f,.57f),hide);
        for(int sign=-1;sign<=1;sign+=2)
        {
            m.Ball(V(sign*.59f,1.70f,-2.32f),V(.14f,.10f,.18f),hoof,12,6);
            m.Ball(V(sign*.675f,1.72f,-2.38f),V(.08f,.065f,.08f),horn,10,6);
            Plate(m,V(sign*.34f,1.96f,-2.3f),V(sign*1.12f,2.66f,-1.45f),.29f,.26f,horn);
            for(int leg=0;leg<2;leg++)
            {
                float z=leg==0?-1.06f:1.33f;
                var knee=V(sign*1.14f,.68f,z+.15f);
                var foot=V(sign*1.22f,.24f,z-.28f);
                m.Ball(V(sign*1.01f,1.24f,z),V(.47f,.76f,.55f),armor,12,7);
                m.Beam(knee,foot,.26f,hide);
                m.Ball(foot,V(.34f,.23f,.46f),hoof,12,6);
            }
            for(int i=0;i<5;i++)
            {
                float z=-1.25f+i*.59f;
                Plate(m,V(sign*.22f,2.76f-Mathf.Abs(z)*.2f,z-.39f),
                    V(sign*(ivory?1.62f:1.36f),1.75f,z+.92f),.43f,.32f,armor);
            }
        }
        for(int i=0;i<6;i++)
        {
            float z=-1.21f+i*.57f;
            float y=2.8f-.20f*Mathf.Abs(z);
            Plate(m,V(0,y,z-.44f),V(0,y-.21f,z+.8f),.58f,.29f,Color.Lerp(armor,horn,.26f));
        }
        m.Beam(V(0,1.33f,1.65f),V(.38f,.7f,2.7f),.23f,hide);
        Plate(m,V(.38f,.73f,2.61f),V(.94f,.36f,3.3f),.27f,.14f,horn);
    }

    static void Grazer(CityPropMesh m,bool bird)
    {
        Color coat=bird?new Color32(216,208,186,255):new Color32(159,132,93,255);
        Color trim=bird?new Color32(92,104,105,255):new Color32(95,81,64,255);
        m.Ball(V(0,1,0),bird?V(.72f,.72f,1.03f):V(.86f,.77f,1.54f),coat);
        m.Ball(V(0,bird?1.97f:1.18f,-.94f),V(.46f,.45f,.60f),coat,12,7);
        m.Beam(V(0,1.18f,-.47f),V(0,bird?1.95f:1.21f,-.88f),.29f,coat);
        for(int side=-1;side<=1;side+=2)
        {
            m.Ball(V(side*.39f,bird?2.07f:1.32f,-1.13f),V(.065f,.075f,.08f),trim,8,5);
            for(int i=0;i<(bird?1:2);i++)
            {
                float z=bird?.14f:(i==0?-.78f:.78f);
                m.Beam(V(side*.48f,.8f,z),V(side*.57f,.10f,z-.11f),bird?.07f:.15f,trim);
            }
            if(bird)
                Plate(m,V(side*.35f,1.50f,-.54f),V(side*.78f,.80f,1.20f),.35f,.14f,trim);
            else
                Plate(m,V(side*.30f,1.50f,-.96f),V(side*.65f,2.12f,-.63f),.17f,.12f,Silver);
        }
        if(bird) Plate(m,V(0,1.96f,-1.30f),V(0,1.88f,-1.95f),.17f,.17f,Bronze);
        else m.Ball(V(0,1.02f,-1.40f),V(.38f,.22f,.32f),trim);
    }

    static readonly Color OldBark = new Color32(88,77,60,255);
    static readonly Color BarkLight = new Color32(142,124,94,255);
    static readonly Color OliveDark = new Color32(58,76,53,255);
    static readonly Color OliveLight = new Color32(158,172,111,255);
    static readonly Color LaurelDark = new Color32(54,82,60,255);
    static readonly Color LaurelLight = new Color32(122,152,88,255);

    static Vector3 Compass(float a) => V(Mathf.Cos(a),0,Mathf.Sin(a));

    // Twisted, tapered limbs. A continuous flank of pale bark catches the light.
    static void Limb(CityPropMesh m,Vector3 foot,Vector3 knee,Vector3 tip,float width)
    {
        const int n=7;
        for(int i=0;i<n;i++)
        {
            float a=2*Mathf.PI*i/n,b=2*Mathf.PI*(i+1)/n;
            var lo=foot+Compass(a)*width;
            var ln=foot+Compass(b)*width;
            var mid=knee+Compass(a+.24f)*(.72f*width);
            var mn=knee+Compass(b+.24f)*(.72f*width);
            var hi=tip+Compass(a+.4f)*(.25f*width);
            var hn=tip+Compass(b+.4f)*(.25f*width);
            var bark=Color.Lerp(OldBark,BarkLight,.20f+.48f*Mathf.Max(0,Mathf.Cos(a+.7f)));
            m.Quad(lo,mid,mn,ln,bark);
            m.Quad(mid,hi,hn,mn,bark);
        }
    }

    // A scalloped skirt, a tilting crown and creases across the leaf mass.
    // At battle distance the ridges remain legible after individual leaves disappear.
    static void Foliage(CityPropMesh m,Vector3 center,Vector3 span,float azimuth,
        Color shade,Color light)
    {
        const int n=11;
        var rim=new Vector3[n];
        var crown=new Vector3[n];
        var peak=center+Vector3.Scale(V(.19f,.97f,-.17f),span);
        var basePoint=center-UpVector(span.y*.60f);
        for(int i=0;i<n;i++)
        {
            float a=azimuth+i*2*Mathf.PI/n;
            float r=.93f+.13f*Mathf.Sin(3*a+azimuth)+.09f*Mathf.Cos(5*a-.3f);
            var dir=Compass(a);
            rim[i]=center+Vector3.Scale(dir*r+UpVector(.14f*Mathf.Sin(3*a)),span);
            crown[i]=center+Vector3.Scale(Compass(a+.13f)*(.52f+.10f*Mathf.Sin(4*a))+
                UpVector(.62f+.14f*Mathf.Cos(2*a+azimuth)),span);
        }
        for(int i=0;i<n;i++)
        {
            int j=(i+1)%n;
            var edge=Color.Lerp(shade,light,.28f+.16f*Mathf.Cos(i*2.4f+azimuth));
            var highlight=Color.Lerp(shade,light,.67f+.20f*Mathf.Cos(i*1.51f+azimuth));
            m.Tri(basePoint,rim[i],rim[j],shade);
            m.Quad(rim[i],crown[i],crown[j],rim[j],edge);
            m.Tri(crown[i],peak,crown[j],highlight);
        }
    }

    static Vector3 UpVector(float height) => Vector3.up*height;

    static void Olive(CityPropMesh m)
    {
        var knot=V(-.21f,.89f,.11f);
        Limb(m,V(0,-.21f,0),knot,V(.01f,1.80f,.03f),.35f);
        for(int i=0;i<5;i++)
        {
            float a=i*2.39996f+.27f;
            var dir=Compass(a);
            var tangent=Compass(a+Mathf.PI*.5f);
            var elbow=knot+dir*(.57f+.15f*(i%2))+UpVector(.38f+i*.035f);
            var tip=dir*(1.00f+.25f*(i%3))+tangent*.15f+UpVector(2.01f+.26f*(i%3));
            Limb(m,knot,elbow,tip,.19f);
            Limb(m,dir*.60f-UpVector(.14f),dir*.26f+UpVector(.16f),knot,.14f);
            var top=tip+tangent*.28f+UpVector(.29f);
            Foliage(m,top,V(.99f,.72f,.88f),a,OliveDark,OliveLight);
            var twig=tip-tangent*.44f+dir*.36f-UpVector(.13f);
            Limb(m,elbow,Vector3.Lerp(elbow,twig,.65f)+dir*.14f,twig,.09f);
            Foliage(m,twig,V(.67f,.43f,.60f),a+.84f,OliveDark,OliveLight);
            // Outer sprays of tapered, silver-backed leaves break the edge silhouette.
            for(int j=0;j<7;j++)
            {
                var outDir=Compass(a+(j-3)*.34f);
                var side=Compass(a+(j-3)*.34f+Mathf.PI*.5f);
                var leaf=top+outDir*(.61f+.04f*(j%3))+UpVector(.06f*(j%2));
                var nose=leaf+outDir*.58f-UpVector(.12f);
                var mid=Vector3.Lerp(leaf,nose,.42f);
                m.Tri(leaf,mid+side*.12f,nose,OliveLight);
                m.Tri(leaf,nose,mid-side*.12f,Color.Lerp(OliveDark,OliveLight,.53f));
            }
        }
        Foliage(m,V(-.24f,3.10f,.09f),V(.91f,.54f,.82f),.59f,OliveDark,OliveLight);
    }

    static void Cypress(CityPropMesh m)
    {
        Limb(m,V(.02f,-.16f,-.03f),V(-.06f,1.35f,.04f),V(.08f,3.5f,0),.23f);
        for(int tier=0;tier<5;tier++)
        {
            float span=1.04f-tier*.15f;
            for(int i=0;i<3;i++)
            {
                float a=tier*1.08f+i*(Mathf.PI*2/3);
                var root=Compass(a)*(.40f*span)+UpVector(.89f+tier*.55f);
                Foliage(m,root,V(span,.79f-tier*.03f,span*.90f),a,LaurelDark,LaurelLight);
            }
        }
        Foliage(m,V(.11f,3.57f,-.07f),V(.34f,.66f,.35f),1.4f,LaurelDark,LaurelLight);
    }

    static GameObject Write(string name,Material palette,string folder=Folder)
    {
        var geo=new CityPropMesh(false);
        if(name=="Olive") Olive(geo);
        else if(name=="Cypress") Cypress(geo);
        else if(name=="CourtRam" || name=="MarshBird") Grazer(geo,name=="MarshBird");
        else Guardian(geo,name=="IvoryGuardian");
        var meshPath=folder+"/"+name+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if(mesh==null){mesh=new Mesh{name=name};AssetDatabase.CreateAsset(mesh,meshPath);}
        geo.Write(mesh);EditorUtility.SetDirty(mesh);
        var path=folder+"/"+name+".prefab";
        var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var obj=existing==null?new GameObject(name):PrefabUtility.LoadPrefabContents(path);
        try
        {
            if(!obj.TryGetComponent<MeshFilter>(out var filter)) filter=obj.AddComponent<MeshFilter>();
            if(!obj.TryGetComponent<MeshRenderer>(out var renderer)) renderer=obj.AddComponent<MeshRenderer>();
            filter.sharedMesh=mesh;renderer.sharedMaterial=palette;
            var prefab=PrefabUtility.SaveAsPrefabAsset(obj,path);
            if(prefab==null)throw new IOException(path);
            return prefab;
        }
        finally { if(existing==null)Object.DestroyImmediate(obj);else PrefabUtility.UnloadPrefabContents(obj); }
    }

    // Retain the old decorative meshes for manual placement without including
    // them in the playable neutral roster or recreating them on a terrain bake.
    [MenuItem("LAN/重建动物雕像")]
    public static void BakeStatues()
    {
        const string dir="Assets/CityLandmarks/Sanctuary/Statues";
        if(!AssetDatabase.IsValidFolder(dir))AssetDatabase.CreateFolder("Assets/CityLandmarks/Sanctuary","Statues");
        var palette=AssetDatabase.LoadAssetAtPath<Material>("Assets/CityLandmarks/Enamel and limestone.mat");
        foreach(string name in new[]{"IvoryGuardian","BronzeGuardian","CourtRam","MarshBird"})
            Write(name,palette,dir);
        AssetDatabase.SaveAssets();
    }

    public static GameObject Bake(out GameObject cypress)
    {
        if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Resources/Relief/sanctuary-forest-185","Wildlife");
        var palette=AssetDatabase.LoadAssetAtPath<Material>("Assets/CityLandmarks/Enamel and limestone.mat");
        cypress=Write("Cypress",palette);
        return Write("Olive",palette);
    }
}
