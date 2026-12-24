using AshLan;
using UnityEngine;

// Matched gate chapels on the outer edges of the two spawn courts.
// Positive local Z points into the city. The open piazza stays at grade.
internal static class SanctuaryProcession
{
    static readonly Color Ivory = new Color32(249,242,219,255);
    static readonly Color Stone = new Color32(217,206,178,255);
    static readonly Color Recess = new Color32(121,139,145,255);
    static readonly Color Marine = new Color32(27,76,84,255);
    static readonly Color Jade = new Color32(54,126,120,255);
    static readonly Color Brass = new Color32(222,171,88,255);
    static readonly Color Light = new Color32(255,230,161,255);
    static Vector3 P(float x,float y,float z) => new Vector3(x,y,z);
    static Vector3 Dial(float i,float r,float y)
    {
        float a=i*Mathf.PI/8;
        return P(r*Mathf.Cos(a),y,r*Mathf.Sin(a));
    }

    static void Drum(CityPropMesh m,Color glass)
    {
        void Course(float y,float r,float next,float h,Color tint)
            => m.Frustum(P(0,y,0),r,next,h,tint,16);
        Course(-.36f,4.37f,4.37f,.66f,Stone);
        Course(.3f,4.23f,4.23f,.22f,Ivory);
        Course(.52f,3.99f,3.99f,.22f,Brass);
        Course(.74f,3.56f,3.56f,2.22f,Recess);
        Course(2.96f,3.93f,4.08f,.28f,Ivory);
        Course(3.24f,4.08f,4.08f,.12f,Brass);
        Course(3.36f,3.8f,3.71f,.41f,Stone);
        Course(3.77f,3.97f,3.89f,.17f,Ivory);
        for(int i=0;i<16;i++)
        {
            var pier=Dial(i,3.72f,.74f);
            m.Frustum(pier,.23f,.16f,1.9f,Ivory,6);
            m.Frustum(pier+Vector3.up*1.9f,.18f,.35f,.32f,Stone,6);
            m.Quad(Dial(i+.13f,3.61f,.94f),Dial(i+.87f,3.61f,.94f),
                Dial(i+.87f,3.61f,2.1f),Dial(i+.13f,3.61f,2.1f),Marine);
            m.Tri(Dial(i+.13f,3.61f,2.1f),Dial(i+.87f,3.61f,2.1f),Dial(i+.5f,3.56f,2.81f),glass);
            // Separate facets and raised metal seams remain legible from overhead.
            var tile=i%2==0 ? Marine : Jade;
            var a=Dial(i,3.84f,3.94f); var b=Dial(i,3.09f,4.84f);
            var c=Dial(i,1.16f,5.55f);
            m.Quad(a,b,Dial(i+1,3.09f,4.84f),Dial(i+1,3.84f,3.94f),tile);
            m.Quad(b,c,Dial(i+1,1.16f,5.55f),Dial(i+1,3.09f,4.84f),Color.Lerp(tile,glass,.30f));
            m.Beam(a,b,.062f,Brass,4);
            m.Beam(b,c,.062f,i%2==0 ? Light : Brass,4);
            m.Tri(Dial(i+.18f,2.43f,5.09f),Dial(i+.82f,2.43f,5.09f),Dial(i+.5f,3.13f,4.9f),Ivory);
        }
        Course(5.55f,1.23f,1.23f,.16f,Brass);
        Course(5.71f,.96f,.87f,.38f,Ivory);
        Course(6.09f,.84f,.37f,.3f,glass);
        m.Ball(P(0,6.45f,0),P(.31f,.4f,.31f),Light,8,4);
        m.Ring(P(0,6.78f,0),Vector3.up,1.1f,.078f,Brass,20);
        for(int i=0;i<16;i+=2)
            m.Tri(Dial(i-.32f,1.07f,6.78f),Dial(i+.32f,1.07f,6.78f),
                Dial(i,i%4==0 ? 1.8f : 1.44f,6.78f),Light);
    }

    // Batched cloister with a bent glazed barrel vault on pale arches.
    static void Cloister(CityPropMesh m,System.Func<float,Vector3> path,int bays,
                         float spring,float rise,float width,Color glass)
    {
        var up=Vector3.up;
        Vector3 Roof(int bay,int strip)
        {
            float f=(float)bay/bays, t=strip*Mathf.PI*.25f;
            var axis=path(Mathf.Min(f+.01f,1))-path(Mathf.Max(f-.01f,0));
            return path(f)+Vector3.Cross(up,axis).normalized*(width*Mathf.Cos(t))+
                up*(spring+rise+.59f+.82f*Mathf.Sin(t));
        }
        for(int i=0;i<=bays;i++)
        {
            var a=path((float)i/bays);
            m.Frustum(a-up*.38f,.81f,.79f,.73f,Stone,8);
            m.Frustum(a+up*.35f,.78f,.57f,.23f,Ivory,8);
            m.Frustum(a+up*.58f,.56f,.49f,.14f,Brass,8);
            m.Frustum(a+up*.72f,.43f,.32f,spring-.88f,Ivory,8);
            m.Frustum(a+up*(spring-.16f),.36f,.62f,.25f,Brass,8);
            m.Frustum(a+up*(spring+.09f),.65f,.68f,.14f,Ivory,8);
            if(i==bays)break;
            var b=path((float)(i+1)/bays);
            var normal=Vector3.Cross(up,b-a).normalized;
            Vector3 Arch(int k,float band,float side)
            {
                float theta=k*Mathf.PI/8;
                float u=.5f+(.5f-(.37f-band)/(b-a).magnitude)*Mathf.Cos(theta);
                return Vector3.LerpUnclamped(a,b,u)+normal*side+
                    up*(spring+.16f+(rise+band)*Mathf.Sin(theta));
            }
            for(int k=0;k<8;k++)
            {
                const float e=.47f;
                var tint=k==3||k==4?Brass:Ivory;
                foreach(int sign in new[]{-1,1})
                {
                    float d=e*sign;
                    m.Quad(Arch(k,0,d),Arch(k+1,0,d),Arch(k+1,.45f,d),Arch(k,.45f,d),tint);
                }
                m.Quad(Arch(k,0,-e),Arch(k,0,e),Arch(k+1,0,e),Arch(k+1,0,-e),Recess);
                m.Quad(Arch(k,.45f,-e),Arch(k+1,.45f,-e),Arch(k+1,.45f,e),Arch(k,.45f,e),Ivory);
            }
            for(int k=0;k<4;k++)
            {
                var x=Roof(i,k); var y=Roof(i+1,k);
                var x1=Roof(i,k+1);var y1=Roof(i+1,k+1);
                m.Quad(x,y,y1,x1,Color.Lerp(k==0||k==3?Marine:Jade,glass,.14f));
                m.Beam(x,x1,.092f,Light,4);
                if(k==2)m.Beam(x,y,.108f,Brass,5);
                if(i==bays-1)m.Beam(y,y1,.092f,Light,4);
            }
            foreach(int k in new[]{0,4})
            {
                var edge=Roof(i,k);var end=Roof(i+1,k);
                m.Quad(edge,end,end-up*.34f,edge-up*.34f,Ivory);
                m.Beam(edge,end,.104f,Brass,5);
            }
            m.Quad(Roof(i,0)-up*.34f,Roof(i,4)-up*.34f,Roof(i+1,4)-up*.34f,Roof(i+1,0)-up*.34f,Stone);
        }
    }

    static void Corner(CityPropMesh m,Color glass)
    {
        // The bend sits behind all five spawn positions.
        Vector3 Apse(float t)
        {
            float angle=t*Mathf.PI*.5f;
            return P(13.4f-13.1f*Mathf.Cos(angle),0,13.4f-13.1f*Mathf.Sin(angle));
        }
        Cloister(m,Apse,5,1.47f,1.02f,1.18f,glass);
        foreach(bool rotate in new[]{false,true})
        {
            Vector3 Point(float u,float d)=>rotate?P(d,0,u):P(u,0,d);
            Cloister(m,t=>Point(13.4f+19.25f*t,.30f+2.70f*t*t),5,1.76f,1.14f,1.23f,glass);
            Cloister(m,t=>Point(39.22f+18.24f*t,3.8f+2.1f*t*t),5,2.16f,1.42f,1.55f,glass);
            var cap=Point(57.46f,5.90f);
            m.Frustum(cap+Vector3.up*4.23f,.66f,.5f,.87f,Ivory,8);
            m.Frustum(cap+Vector3.up*5.10f,.54f,0,1.17f,Brass,8);
        }
    }

    // Two pennant piers flank each existing gate tower. The outer four
    // piers sit on the short return walls that merge into the city perimeter.
    static void Standard(CityPropMesh m,Vector3 p,Vector3 along,Color cloth,bool outer)
    {
        var up=Vector3.up;
        var face=Vector3.Cross(up,along);
        float foot=outer?2.78f:1.88f;
        m.Frustum(p-up*.30f,foot,foot,.62f,Stone,8);
        m.Frustum(p+up*.32f,foot,foot*.94f,.12f,Brass,8);
        m.Frustum(p+up*.44f,foot*.94f,1.40f,.34f,Ivory,8);
        m.Frustum(p+up*.78f,1.28f,1.10f,2.35f,Ivory,8);
        m.Frustum(p+up*3.13f,1.10f,1.43f,.24f,Brass,8);
        m.Frustum(p+up*3.37f,1.48f,1.48f,.22f,Ivory,8);
        m.Frustum(p+up*3.59f,1.29f,.64f,.44f,cloth,8);
        m.Frustum(p+up*4.03f,.64f,.65f,.11f,Light,8);
        m.Frustum(p+up*4.14f,.47f,0,.50f,Ivory,8);
        foreach(int side in new[]{-1,1})
        {
            Vector3 At(float x,float height,float depth) => p+along*x+up*height+face*(side*depth);
            m.Beam(At(-1,3.36f,1.44f),At(1,3.36f,1.44f),.075f,Brass,6);
            var tip=At(0,.84f,1.77f);
            foreach(int edge in new[]{-1,1})
            {
                var hem=At(edge*.67f,1.46f,1.55f);
                m.Quad(At(edge*.67f,3.34f,1.44f),At(0,3.34f,1.50f),tip,hem,cloth);
                m.Beam(tip,hem,.054f,Light,4);
                m.Beam(hem,At(edge*.67f,3.34f,1.44f),.044f,Brass,4);
                m.Tri(At(0,2.70f,1.65f),At(edge*.24f,2.17f,1.72f),At(0,1.66f,1.80f),Light);
            }
        }
    }

    internal static void Bake(ArenaRelief relief,string folder,Material material,
                              System.Collections.Generic.List<SanctuaryCourtyard.Court> courts)
    {
        var root=SanctuaryDistricts.Group(relief.transform,"Procession");
        foreach(int sign in new[]{-1,1})
        {
            var geometry=new CityPropMesh(true);
            var glass=sign<0 ? new Color32(95,186,207,255) : new Color32(197,93,74,255);
            Drum(geometry,glass);
            string name=sign<0 ? "Dawn" : "Vespers";
            Transform Place(string title,float x,float z,float rotation)
            {
                var item=SanctuaryDistricts.Group(root,name+" "+title);
                item.localPosition=P(x,relief.Height(x,z),z);
                item.localRotation=Quaternion.Euler(0,rotation,0);
                return item;
            }
            var nave=Place("Nave",110*sign,142*sign,sign<0 ? 0 : 180);
            SanctuaryDistricts.Write(nave.gameObject,geometry,folder+"/"+name+".asset",material);
            var chapel=Place("Transept",142*sign,110*sign,-sign*90);
            if(!chapel.TryGetComponent<MeshFilter>(out var filter))filter=chapel.gameObject.AddComponent<MeshFilter>();
            if(!chapel.TryGetComponent<MeshRenderer>(out var renderer))renderer=chapel.gameObject.AddComponent<MeshRenderer>();
            filter.sharedMesh=nave.GetComponent<MeshFilter>().sharedMesh;
            renderer.sharedMaterial=material;
            var standards=new CityPropMesh(true);
            var cloth=sign<0 ? new Color32(43,123,155,255) : new Color32(179,67,55,255);
            foreach(var court in courts)
            {
                if(!court.gate || court.At(.5f).x*sign<0)continue;
                bool outer=court.length<10;
                // Recess the inner gallery into the collision wall and leave
                // the openings unobstructed on both sides of the gate towers.
                Vector3 Arcade(float t)
                {
                    var p=court.At(Mathf.Lerp(.06f,.94f,t));
                    var center=Vector2.one*(135.66f*sign);
                    p+=(center-p).normalized*2.46f;
                    return P(p.x,relief.Height(p.x,p.y),p.y);
                }
                Cloister(standards,Arcade,outer?2:5,2.15f,1.36f,1.02f,glass);
                foreach(float end in new[]{0f,1f})
                {
                    var post=court.At(end);
                    var edge=(post-court.At(1-end)).normalized;
                    if(outer)
                    {
                        if(Vector2.Dot(post,edge)>0)continue;
                        post+=edge*1.55f;
                    }
                    Standard(standards,P(post.x,relief.Height(post.x,post.y),post.y),
                             P(edge.x,0,edge.y),cloth,outer);
                }
            }
            var gates=SanctuaryDistricts.Group(root,name+" gates");
            SanctuaryDistricts.Write(gates.gameObject,standards,folder+"/"+name+"-gates.asset",material);
            var corner=new CityPropMesh(true);
            Corner(corner,glass);
            var site=Place("Sun arcade",sign*(relief.halfX-1.36f),sign*(relief.halfZ-1.36f),sign<0 ? 0 : 180);
            SanctuaryDistricts.Write(site.gameObject,corner,folder+"/"+name+"-arcade.asset",material);
        }
    }
}
