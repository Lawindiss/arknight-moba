#if UNITY_STANDALONE_WIN
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    // Geometry is shared by all sites of one team and rank. No per-frame mesh updates.
    internal sealed class SpireMesh
    {
        internal enum Part { Gate, Inner, Crown, Basin, Current, Heart, Fallen, Dry, Plinth, Bastion, Citadel }
        const int Iron=0x1a2332, Ink=0x091223, Lead=0x435165, Pearl=0xfff6d8, Ivory=0xe9dbc0,
            Shade=0xb4a78c, Brass=0xa96b36, Gold=0xefbb62, Sun=0xffedac, Jet=0x210f20, Wine=0x640f27;
        const float Stone=0, Metal=1, Glass=2, Radiant=3, Liquid=4, Floating=5;
        readonly int enamel,deep,bright,shine;
        readonly List<Vector3> points=new List<Vector3>(4096);
        readonly List<Color32> colors=new List<Color32>(4096);
        readonly List<Vector2> surface=new List<Vector2>(4096);
        readonly List<int> indices=new List<int>(6144);
        static readonly Vector3 U=Vector3.up, X=Vector3.right, Z=Vector3.forward;
        static readonly Vector3 Sky=Quaternion.Euler(56,0,0)*Vector3.up;
        static readonly Vector3 Face=Quaternion.Euler(56,0,0)*Vector3.back;
        const float Tau=2*Mathf.PI;
        static Vector3 Rad(float angle)=>new Vector3(Mathf.Sin(angle),0,-Mathf.Cos(angle));
        static Vector3 Tilt(float angle)=>X*Mathf.Sin(angle)+Sky*Mathf.Cos(angle);

        SpireMesh(bool blue)
        {
            enamel=blue?0x126592:0xac2435;
            deep=blue?0x0b3255:0x5a1527;
            bright=blue?0x20e5ff:0xff493d;
            shine=blue?0xb8ffff:0xffd38a;
        }

        internal static Mesh Make(bool blue,Part part)
        {
            var g=new SpireMesh(blue);
            switch(part)
            {
                case Part.Basin:g.Basin();break;
                case Part.Plinth:case Part.Bastion:case Part.Citadel:g.Dais((int)part-(int)Part.Plinth);break;
                case Part.Current:g.Current();break;
                case Part.Heart:g.Heart();break;
                case Part.Fallen:case Part.Dry:g.Fallen(part==Part.Dry);break;
                default:g.Beacon((int)part);break;
            }
            var mesh=new Mesh{name="Spire "+part+(blue?" A":" E")};
            mesh.SetVertices(g.points);
            mesh.SetColors(g.colors);
            mesh.SetUVs(0,g.surface);
            mesh.SetTriangles(g.indices,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.bounds=new Bounds(mesh.bounds.center,mesh.bounds.size+Vector3.one*.35f);
            mesh.UploadMeshData(true);
            return mesh;
        }

        void V(Vector3 p,int rgb,float kind,float value=1)
        {
            points.Add(p);
            colors.Add(new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
            surface.Add(new Vector2(kind,value));
        }
        void T(Vector3 a,Vector3 b,Vector3 c,int color,float kind=Metal,float from=1,float to=1)
        {
            int i=points.Count;
            V(a,color,kind,from);V(b,color,kind,from);V(c,color,kind,to);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
        }
        void Q(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color,float kind=Metal,float from=1,float to=1)
        {
            int i=points.Count;
            V(a,color,kind,from);V(b,color,kind,from);V(c,color,kind,to);V(d,color,kind,to);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }

        // A lathed profile. Vertical faces are deliberately darker in the reveals.
        void Band(float y,float r,float top,float end,int col,float kind=Metal,int n=12,float phase=.5f)
        {
            for(int i=0;i<n;i++)
            {
                var a=Rad(Tau*(i+phase)/n);var b=Rad(Tau*(i+phase+1)/n);
                var p=a*r+U*y;var q=b*r+U*y;
                if(end<=0)T(p,q,U*top,col,kind);
                else Q(p,q,b*end+U*top,a*end+U*top,col,kind,top>y?.73f:1,1);
            }
        }

        // Faceted moulding with a bright ridge and a dark return edge.
        void Fillet(Vector3 a,Vector3 b,float width,int col,float kind=Metal)
        {
            var d=(b-a).normalized;
            var side=Vector3.Cross(d,Face).normalized*width;
            var ridge=Vector3.Cross(side,d)*.72f;
            Q(a-side,b-side,b+ridge,a+ridge,col,kind,.57f,1);
            Q(a+side,b+side,b+ridge,a+ridge,col,kind,.78f,1);
        }

        // A tapered, folded plate, not a flat polygon. Front and spine have
        // different finishes so each wing remains legible from the game camera.
        void Feather(Vector3 root,Vector3 tip,float half,float fold,int color,int shade,int trim)
        {
            var line=tip-root;
            var across=Vector3.Cross(line.normalized,Face)*half;
            var left=root+line*.32f-across;var right=root+line*.53f+across;
            var spine=root+line*.45f+Face*fold;
            T(root,left,spine,shade,Metal,.44f,.89f);
            T(root,right,spine,color,Metal,.52f,1);
            T(spine,left,tip,color,Metal,.75f,1.21f);
            T(spine,right,tip,shade,Metal,.72f,1.18f);
            Fillet(left,tip,half*.105f,trim);
            Fillet(root,left,half*.11f,Brass);
        }

        void Arch(Vector3 o,float radius,float width,float start,float sweep,int n,int color,float finish)
        {
            for(int i=0;i<n;i++)
            {
                var a=Tilt(start+sweep*i/n);var b=Tilt(start+sweep*(i+1)/n);
                Q(o+a*(radius-width),o+b*(radius-width),o+b*radius,o+a*radius,color,finish,.7f,1.15f);
            }
        }

        void Foot(bool dark)
        {
            int rock=dark?Jet:Iron,stone=dark?0x523143:Ivory;
            Band(-.46f,3.42f,.08f,3.76f,rock);
            Band(.08f,3.76f,.31f,3.76f,rock);
            Band(.31f,3.76f,.49f,3.54f,dark?Brass:Shade);
            Band(.49f,3.54f,.54f,3.34f,Gold);
            Band(.54f,3.34f,.78f,3.34f,rock);
            Band(.78f,3.34f,.89f,3.26f,dark?Wine:enamel);
            Band(.89f,3.26f,1.14f,3.22f,stone,Stone);
            Band(1.14f,3.22f,1.27f,3.1f,dark?Brass:Pearl);
            Band(1.27f,3.1f,1.27f,0,rock);
            for(int i=0;i<12;i++)
            {
                var f=Rad(i*Tau/12);var x=Vector3.Cross(f,U);
                var p=f*3.255f+U*.7f;
                Q(p-x*.39f-U*.08f,p+x*.39f-U*.08f,p+x*.39f+U*.08f,p-x*.39f+U*.08f,
                    dark?0xff273c:bright,Glass);
            }
        }

        void Dais(int grade)
        {
            Foot(false);
            Band(1.27f,3.07f,1.38f,3.01f,Gold);
            Band(1.38f,3.01f,1.4f,2.85f,enamel);
            Band(1.4f,2.85f,1.42f,2.73f,bright,Radiant);
            Band(1.42f,2.73f,1.45f,2.42f,deep);
            Band(1.45f,2.42f,1.46f,2.32f,Gold);
            Band(1.46f,2.32f,1.48f,0,Lead,Stone);
            for(int i=0;i<12;i++)
            {
                var d=Rad(Tau*i/12);var side=Vector3.Cross(d,U);
                var center=d*3.36f+U*.94f;
                var mid=center+d*.11f;
                var edge=center+U*(i%3==0?.62f+grade*.1f:.4f);
                var foot=center-U*.46f;
                Q(center-side*.22f,edge,mid,foot,Gold);
                Q(center+side*.22f,edge,mid,foot,Brass);
            }
        }

        void Beacon(int grade)
        {
            Foot(false);
            // Fluted drum, arched glass, and slanted masonry reveal.
            Band(1.29f,2.95f,1.48f,2.72f,Gold);
            Band(1.48f,2.72f,1.58f,2.5f,Iron);
            Band(1.58f,2.50f,3.62f,2.14f,deep);
            Band(3.62f,2.14f,3.91f,2.55f,Iron);
            Band(3.91f,2.55f,4.08f,2.62f,Gold);
            Band(4.08f,2.62f,4.36f,2.42f,Pearl,Stone);
            Band(4.36f,2.42f,4.43f,2.2f,Brass);
            Band(4.43f,2.2f,4.43f,0,Ink);
            Band(4.45f,1.95f,4.46f,1.79f,bright,Radiant,24);
            Band(4.47f,1.50f,4.63f,1.21f,Gold);
            Band(4.63f,1.21f,4.63f,.96f,deep);
            Band(4.63f,.96f,4.64f,.91f,Gold);
            Band(4.64f,.91f,4.57f,.74f,Iron);
            Band(4.57f,.74f,4.58f,.56f,enamel,Glass);
            Band(4.58f,.56f,4.59f,.51f,bright,Radiant);
            Band(4.59f,.51f,4.61f,0,deep);
            for(int i=0;i<12;i++)
            {
                var f=Rad(i*Tau/12);var x=Vector3.Cross(f,U);
                Vector3 P(float dx,float y,float dz=0)=>f*(2.49f-(y-1.55f)*.18f+dz)+x*dx+U*y;
                Q(P(-.32f,1.75f),P(.32f,1.75f),P(.29f,2.8f),P(-.29f,2.8f),enamel,Glass,.44f,1.1f);
                T(P(-.29f,2.8f),P(.29f,2.8f),P(0,3.48f),bright,Glass,.42f,1);
                Fillet(P(0,1.94f,.03f),P(0,3.18f,.03f),.09f,shine,Glass);
                var b=Rad((i+.5f)*Tau/12);
                var r=Vector3.Cross(b,U);
                var toe=b*2.98f+U*1.33f;var top=b*2.27f+U*3.94f;
                Q(toe-r*.29f,toe+r*.29f,top+r*.16f,top-r*.16f,Ivory,Stone,.58f,1.1f);
                for(int side=-1;side<=1;side+=2)
                    Q(toe+r*(side*.29f),toe-b*.74f+r*(side*.29f),top-b*.34f+r*(side*.16f),top+r*(side*.16f),Shade,Stone);
            }
            var center=U*8.85f+Z*.07f;
            // Interrupted astrolabe, suspended behind the lancet.
            var c=center-Face*1.38f;
            Arch(c,2.51f,.38f,0,Tau,48,Iron,Metal);
            Arch(c+Face*.04f,2.53f,.128f,0,Tau,48,Gold,Metal);
            Arch(c+Face*.06f,2.22f,.085f,0,Tau,48,bright,Glass);
            for(int i=0;i<12;i++)
            {
                float a=i*Tau/12;
                Arch(c+Face*.08f,2.41f,.15f,a-.118f,.236f,3,i%3==0?shine:Brass,Glass);
            }
            if(grade>0)
            {
                for(int i=-1;i<=1;i+=2)
                    Arch(c-Face*.19f,2.8f,.105f,i*.18f,i*1.34f,14,Gold,Metal);
            }
            for(int side=-1;side<=1;side+=2)
            {
                // Gilded wing vanes. The shoulders open away from the bright core.
                var x=side*X;
                var knee=center+x*.88f-Sky*2.47f+Face*.31f;
                Fillet(x*1.9f+U*2.6f,center+x*2.34f-Sky*.15f,.37f,Iron);
                for(int j=0;j<3;j++)
                {
                    var basePt=knee+x*(.05f+j*.23f)-Sky*(j*.25f)+Face*(j*.28f);
                    var tip=center+x*(3.02f+.22f*j+.09f*grade)+Sky*(1.98f-j*1.55f+.15f*grade)+Face*(j*.27f);
                    Feather(basePt,tip,.64f-j*.038f,.39f,j==1?enamel:Ivory,j==1?deep:Shade,Sun);
                }
                var joint=knee+Face*1.24f;
                var end=center+x*1.93f+Sky*.98f+Face*.7f;
                Feather(joint,end,.41f,.29f,Iron,enamel,Gold);
                Fillet(joint+Sky*.49f+Face*.16f,end-Sky*.45f+Face*.19f,.095f,bright,Glass);
            }
            // Crystal is a double-ended spindle, with a white-hot four point seal.
            Spindle(center+Face*1.05f,1.07f,2.02f,false);
            var apex=c+Sky*2.12f+Face*.27f;
            Feather(apex,apex+Sky*(.84f+.14f*grade),.26f,.24f,Gold,Sun,Gold);
            if(grade==2)Fillet(apex+Sky*.58f-X*.38f,apex+Sky*.58f+X*.38f,.084f,Sun);
        }

        void Spindle(Vector3 center,float w,float h,bool blood)
        {
            int[] palette=blood?new[]{0x5e0415,0xd90020,0xfe1444,0x8a0624,0xff484a,0xf70227,0xa20022,0x640012}
                :new[]{deep,enamel,bright,shine,bright,enamel,deep,enamel};
            for(int i=0;i<8;i++)
            {
                Vector3 Waist(int f){
                    float a=(f+.5f)*Tau/8;
                    return center+X*(Mathf.Sin(a)*w)+Face*(Mathf.Cos(a)*w*.82f)+Sky*(blood?-.22f:.04f);
                }
                var a=Waist(i);var b=Waist(i+1);
                T(a,b,center+Sky*h,palette[(i+2)%8],Floating,.84f,1.64f);
                T(b,a,center-Sky*(blood?h*.62f:h),palette[(i+1)%8],Floating,1.31f,.44f);
            }
            var o=center+Face*w*.94f;
            for(int j=0;j<4;j++)
            {
                var a=Tilt(j*Tau/4);var b=Tilt(j*Tau/4+Tau*.25f);
                T(o-b*.11f,o+b*.11f,o+a*(j%2==0?.98f:.56f),0xfffee5,Floating,1.1f,.86f);
            }
        }

        // Crimson court uses the original three transforms: basin, rotating
        // current and buoyant heart. Its dark claws deliberately break the circle.
        void Basin()
        {
            Foot(true);
            Band(1.28f,3.02f,1.85f,3.16f,Jet);
            Band(1.85f,3.16f,2.02f,3.08f,Brass);
            Band(2.02f,3.08f,2.08f,2.76f,Gold);
            Band(2.08f,2.76f,1.76f,2.45f,Wine);
            Band(1.76f,2.45f,1.58f,0,Jet);
            for(int i=0;i<8;i++)
            {
                float a=i*Tau/8;
                var f=Rad(a);var x=Vector3.Cross(f,U);
                float h=3.35f+1.05f*(i%2)+2.35f*Mathf.Max(0,f.z);
                var p=f*3.1f+U*.37f;
                var q=f*3.42f+U*2.13f;
                var tip=f*3.05f+U*h+x*.46f;
                var outer=q+f*.57f;
                for(int side=-1;side<=1;side+=2)
                {
                    var edge=q+x*(side*.41f);
                    T(edge,outer,p,Jet,Metal,1.75f,.8f);
                    T(outer,edge,tip,side==1?Wine:Iron,Metal,.75f,1.27f);
                    Fillet(edge,tip,.065f,Gold);
                    Fillet(p,edge,.058f,Brass);
                }
                Fillet(outer,p+f*.4f+U*.56f,.083f,0xff3859,Glass);
                T(q-x*.41f,q+x*.41f,tip,Jet);
            }
            // Offset eclipse behind the hanging drop.
            var center=U*6.79f+Z*.82f-Face*.69f;
            for(int side=-1;side<=1;side+=2)
            {
                Arch(center,2.44f,.30f,side*.24f,side*2.57f,24,Jet,Metal);
                Arch(center+Face*.04f,2.47f,.074f,side*.24f,side*2.57f,24,Gold,Metal);
                Arch(center+Face*.06f,2.26f,.091f,side*.53f,side*2.13f,24,0xff2643,Radiant);
                for(int i=0;i<3;i++)
                {
                    var f=Tilt(side*(.76f+i*.31f));
                    Feather(center+f*2.24f,center+f*(i==1?3.18f:2.94f),.17f,.18f,Wine,Jet,Gold);
                }
            }
        }

        void Current()
        {
            Band(1.94f,2.61f,1.9f,0,0xff174d,Liquid,40);
            for(int i=0;i<5;i++)
            for(int j=0;j<12;j++)
            {
                Vector3 Spiral(int t,float offset){
                    float f=t/12f;
                    return Rad(i*Tau/5+f*1.74f)*(.49f+1.89f*f+offset)+U*(1.98f+.1f*f);
                }
                Q(Spiral(j,0),Spiral(j+1,0),Spiral(j+1,.12f),Spiral(j,.12f),i%2==0?0xff8392:0xb10b22,Glass);
            }
        }
        void Heart()
        {
            int[] garnet={0xe10832,0x92061f,0x5a0617,0x930422,0xcc0d2a,0xff4e60,0xff1743,0x95021e};
            Vector3 Waist(int i)=>Rad((i+.5f)*Tau/8)*1.27f+U*5.48f;
            Vector3 Cut(int i)=>Rad(i*Tau/8)*1.12f+U*6.35f;
            for(int i=0;i<8;i++)
            {
                var p=Waist(i);var q=Cut(i);
                T(p,Waist(i+1),U*3.51f,garnet[(i+3)%8],Glass,1.18f,.58f);
                T(p,Waist(i+1),Cut(i+1),garnet[(i+6)%8],Glass,.68f,1.42f);
                T(q,Cut(i+1),p,garnet[(i+5)%8],Glass,1.06f,.65f);
                T(q,Cut(i+1),U*9.42f,garnet[i],Glass,.78f,1.39f);
                if(i%2==0)Fillet(p,U*3.49f,.047f,Gold,Metal);
                if(i==7 || i==1)Fillet(q,U*9.42f,.027f,i==7?0xffcdb3:0xff304a,Radiant);
            }
            Band(3.18f,.21f,3.48f,0,0xff5163,Radiant,6);
            Band(2.46f,0,3.18f,.21f,0xff1237,Glass,6);
        }
        void Fallen(bool dark)
        {
            Band(-.32f,3.18f,.09f,3.49f,Iron);
            Band(.09f,3.49f,.27f,3.26f,dark?Jet:Lead);
            Band(.27f,3.26f,.29f,2.94f,Brass);
            Band(.29f,2.94f,.31f,0,dark?Jet:Iron);
            // Recessed, extinguished fragments. Leave the route visually open.
            for(int i=0;i<12;i++)
            {
                if(i%5==0)continue;
                float angle=Tau*i/12, h=.37f+(i*7%11)*.064f;
                var d=Rad(angle);var side=Vector3.Cross(d,U);
                var p=d*(2.55f+.16f*Mathf.Cos(i*5))+U*.26f;
                var a=p-side*.68f;var b=p+side*.66f;
                var c=p+U*h+d*.08f-side*.48f;var e=p+U*(h*.65f)+side*.43f;
                Q(a,b,e,c,dark?Wine:Lead,Stone);
                Q(c,e,e-d*.72f,c-d*.88f,dark?Jet:Shade,Stone);
                Q(e,c,c-d*.88f-U*h,e-d*.72f-U*(h*.65f),Iron,Stone);
                T(c,c-d*.88f,a,Iron);T(e,e-d*.72f,b,Lead);
            }
        }
    }
}
#endif
