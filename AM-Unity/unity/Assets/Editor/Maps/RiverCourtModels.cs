using UnityEngine;

// Sanctuary riverbank furniture. Models face -Z; the reed bed's long axis is local X.
public static class RiverCourtModels
{
    static readonly Color Stone = new Color32(216,194,161,255);
    static readonly Color Ivory = new Color32(240,224,195,255);
    static readonly Color Joint = new Color32(159,142,119,255);
    static readonly Color Gold = new Color32(186,135,68,255);
    static readonly Color Brass = new Color32(224,181,105,255);
    static readonly Color Blue = new Color32(103,143,147,255);
    static readonly Color Olive = new Color32(98,108,57,255);
    static readonly Color Green = new Color32(123,142,68,255);
    static readonly Color Pink = new Color32(230,163,149,255);
    static readonly Color Cream = new Color32(251,224,184,255);
    static readonly Vector3 Up = Vector3.up;
    static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);

    public static void Build(CityPropMesh m,string kind)
    {
        switch(kind)
        {
            case "SunStele": SunStele(m); break;
            case "RiverExedra": RiverExedra(m); break;
            case "ReedBed": ReedBed(m); break;
            default: throw new System.ArgumentOutOfRangeException(nameof(kind),kind,"Unknown river landmark");
        }
    }

    // Position across the bevelled front face of the sun stone.
    static Vector3 Face(float x,float y,float offset=0) => V(x,y,1.1f+.21f*y-offset);

    static void SunStele(CityPropMesh m)
    {
        m.Box(V(0,.32f,0),V(12.4f,1.8f,5.5f),Joint);
        m.Box(V(0,1.22f,.04f),V(12.6f,.32f,5.7f),Ivory);
        for(int i=0;i<3;i++)
        {
            float depth=1.05f*(3-i);
            m.Box(V(0,.16f+i*.40f,-1.5f-depth*.5f),V(7.6f,.40f,depth),Stone);
            m.Box(V(0,.40f+i*.40f,-1.54f-depth*.5f),V(7.76f,.12f,depth+.08f),Ivory);
        }
        // Curved crown with a recessed face and projecting limestone moulding.
        const int bays=14;
        for(int i=0;i<bays;i++)
        {
            float x=-3.58f+7.16f*i/bays, next=-3.58f+7.16f*(i+1)/bays;
            float h=4.74f-.063f*x*x, hn=4.74f-.063f*next*next;
            var a=Face(x,1.36f); var b=Face(next,1.36f);
            var c=Face(x,h); var d=Face(next,hn);
            var back=Vector3.forward*1.12f;
            m.Quad(a,c,d,b,Stone); m.Quad(a+back,b+back,d+back,c+back,Joint);
            m.Quad(c,c+back,d+back,d,Ivory);
            if(i==0) m.Quad(a,a+back,c+back,c,Stone);
            if(i==bays-1) m.Quad(b,d,d+back,b+back,Stone);
            m.Beam(c,d,.12f,Ivory,6);
            m.Beam(Face(x,h-.25f,.035f),Face(next,hn-.25f,.035f),.048f,Joint,5);
        }
        foreach(int sign in new[]{-1,1})
        {
            float x=3.55f*sign;
            m.Beam(Face(x,1.44f),Face(x,3.94f),.12f,Ivory,6);
            m.Box(V(sign*4.65f,1.62f,1.36f),V(1.75f,.50f,2.0f),Stone);
            m.Box(V(sign*4.65f,1.91f,1.36f),V(1.88f,.15f,2.13f),Ivory);
            FlowerUrn(m,V(sign*6.35f,.05f,-1.72f),.86f);
        }
        // Gilded sculpted sun: alternating long and short rays around a domed boss.
        var center=Face(0,2.97f,.19f);
        var up=V(0,1,.21f).normalized;
        var normal=Vector3.Cross(up,Vector3.right);
        for(int i=0;i<16;i++)
        {
            float a=i*Mathf.PI/8;
            var spoke=Vector3.right*Mathf.Cos(a)+up*Mathf.Sin(a);
            var tangent=-Vector3.right*Mathf.Sin(a)+up*Mathf.Cos(a);
            var left=center+spoke*.79f+tangent*.22f;
            var right=center+spoke*.79f-tangent*.22f;
            var tip=center+spoke*(i%2==0?1.53f:1.19f)+tangent*.12f;
            var ridge=center+spoke*.92f+normal*.15f;
            m.Tri(left,tip,ridge,Brass); m.Tri(ridge,tip,right,Gold);
        }
        m.Ring(center,normal,.80f,.12f,Gold,24);
        m.Ball(center+normal*.06f,V(.78f,.77f,.29f),Brass,20,8);
        SteppingStone(m,V(.42f,-.13f,-5.50f),1.01f,.66f);
        SteppingStone(m,V(-.78f,-.15f,-7.02f),1.08f,.68f);
    }

    static void FlowerUrn(CityPropMesh m,Vector3 foot,float scale)
    {
        m.Frustum(foot-Up*.27f,1.18f*scale,1.18f*scale,.35f,Joint,8);
        m.Frustum(foot+Up*.08f,.81f*scale,.68f*scale,.34f*scale,Gold,10);
        m.Frustum(foot+Up*(.08f+.34f*scale),.66f*scale,1.22f*scale,.87f*scale,Stone,12);
        var rim=foot+Up*(.08f+1.22f*scale);
        m.Ring(rim,Up,1.16f*scale,.10f*scale,Brass,16);
        m.Ball(rim+Up*.28f*scale,V(1.38f,.89f,1.38f)*scale,Olive,12,5);
        for(int i=0;i<23;i++)
        {
            float r=Mathf.Sqrt((i+.35f)/23), a=i*2.399963f;
            var bloom=rim+V(Mathf.Cos(a)*1.30f*r,.35f+.85f*Mathf.Sqrt(1-r*r),Mathf.Sin(a)*1.30f*r)*scale;
            var color=i%4==0?Cream:Pink;
            for(int j=0;j<4;j++)
            {
                float t=j*Mathf.PI*.5f+a;
                m.Ball(bloom+V(Mathf.Cos(t)*.112f,0,Mathf.Sin(t)*.112f)*scale,V(.18f,.113f,.18f)*scale,color,5,3);
            }
            m.Ball(bloom+Up*.075f*scale,V(.083f,.07f,.083f)*scale,Brass,5,3);
        }
    }

    static Vector3 Arc(float degrees,float radius,float height)
    {
        float a=degrees*Mathf.Deg2Rad;
        return V(Mathf.Sin(a)*radius,height,Mathf.Cos(a)*radius*.78f-1.25f);
    }

    static void ArcBlock(CityPropMesh m,float start,float end,float inner,float outer,float bottom,float top,Color sides,Color cap)
    {
        var a=Arc(start,inner,bottom); var b=Arc(end,inner,bottom);
        var c=Arc(start,outer,bottom); var d=Arc(end,outer,bottom);
        var u=Up*(top-bottom);
        m.Quad(a,a+u,b+u,b,sides); m.Quad(c,d,d+u,c+u,sides);
        m.Quad(a,c,c+u,a+u,sides); m.Quad(b,b+u,d+u,d,sides);
        m.Quad(a+u,c+u,d+u,b+u,cap);
    }

    static void RiverExedra(CityPropMesh m)
    {
        const int bays=18;
        for(int i=0;i<bays;i++)
        {
            float a=-90+180f*i/bays, b=a+180f/bays;
            var hub=Arc(0,0,.33f);
            m.Tri(hub,Arc(a,6.5f,.33f),Arc(b,6.5f,.33f),i%2==0?Stone:Ivory);
            ArcBlock(m,a,b,6.47f,7.18f,-.64f,.39f,Joint,Ivory);
            ArcBlock(m,a,b,4.69f,6.74f,.35f,1.06f,Joint,Stone);
            ArcBlock(m,a+.2f,b-.2f,4.56f,6.83f,1.06f,1.33f,Stone,Ivory);
            ArcBlock(m,a,b,6.12f,6.74f,1.32f,2.61f,Stone,Stone);
            ArcBlock(m,a,b,6.06f,6.86f,2.61f,2.83f,Stone,Ivory);
            // Gold border and repeated inset panels across the inner backrest.
            ArcBlock(m,a+1,b-1,6.08f,6.13f,1.63f,2.32f,Joint,Stone);
            ArcBlock(m,a+2,b-2,6.05f,6.11f,1.74f,2.21f,Stone,Ivory);
            ArcBlock(m,a,b,4.12f,4.28f,.33f,.36f,Blue,Blue);
            ArcBlock(m,a,b,.72f,.86f,.33f,.37f,Gold,Brass);
            m.Tri(Arc(a+1,1.0f,.38f),Arc(a+3,3.93f,.38f),Arc(b-2,2.70f,.38f),i%2==0?Blue:Brass);
        }
        m.Box(V(0,-.10f,-1.24f),V(13.9f,.80f,.32f),Stone);
        foreach(int sign in new[]{-1,1})
        {
            var plinth=V(sign*7.08f,0,-1.32f);
            m.Box(plinth,V(2.9f,1.19f,2.70f),Joint);
            m.Box(plinth+Up*.68f,V(3.02f,.25f,2.80f),Ivory);
            FlowerUrn(m,plinth+Up*.83f,1f);
        }
        SteppingStone(m,V(-1.0f,-.12f,-3.48f),1.46f,.87f);
        SteppingStone(m,V(1.72f,-.13f,-5.17f),1.62f,.98f);
        SteppingStone(m,V(.38f,-.15f,-7.03f),1.16f,.71f);
    }

    static void SteppingStone(CityPropMesh m,Vector3 pos,float width,float depth)
    {
        m.Ball(pos,V(width,.42f,depth),Stone,9,4);
    }

    static readonly Color[] ReedColors={
        new Color32(96,115,47,255), new Color32(121,137,53,255),
        new Color32(148,153,57,255), new Color32(173,168,79,255) };

    static void ReedBed(CityPropMesh m)
    {
        // Deterministic sunflower distribution, clipped to the 5.4 by 2.7 reveal ellipse.
        const int count=71;
        for(int i=0;i<count;i++)
        {
            float radial=Mathf.Sqrt((i+.5f)/count);
            float angle=i*2.399963f;
            var basePoint=V(4.84f*radial*Mathf.Cos(angle),-.29f,2.20f*radial*Mathf.Sin(angle));
            int leaves=7+(i%3);
            for(int j=0;j<leaves;j++)
            {
                float t=angle+j*2*Mathf.PI/leaves;
                var dir=V(Mathf.Cos(t),0,Mathf.Sin(t));
                var side=Vector3.Cross(Up,dir);
                float h=1.08f+(1-radial)*.78f+.53f*((i*13+j*7)%11)/10;
                var foot=basePoint+dir*.12f;
                var fold=foot+Up*(h*.57f)+dir*.23f;
                var tip=foot+Up*h+dir*(.38f+.13f*Mathf.Sin(angle));
                var l=fold-side*.10f; var r=fold+side*.10f; var rib=fold+dir*.065f;
                var shade=ReedColors[(i+j)%4];
                // Folded double-sided blades stay visible from either team's camera.
                m.Tri(foot,l,rib,shade); m.Tri(l,tip,rib,shade);
                m.Tri(foot,rib,r,Green); m.Tri(rib,tip,r,Green);
                m.Tri(rib,l,foot,Green); m.Tri(rib,tip,l,Green);
                m.Tri(r,rib,foot,shade); m.Tri(r,tip,rib,shade);
            }
            if(i%3==0)
            {
                var top=basePoint+V(.19f,2.09f-radial*.40f,.12f);
                m.Beam(basePoint,top,.039f,Olive,5);
                m.Ball(top,V(.085f,.25f,.085f),Gold,6,4);
            }
        }
    }
}
