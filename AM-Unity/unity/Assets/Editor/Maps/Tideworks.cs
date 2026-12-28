using System;
using System.Collections.Generic;
using System.IO;
using AshLan;
using UnityEditor;
using UnityEngine;
using Random=System.Random;

// Local landmarks share the existing static palette, fog and terrain height field.
// All coordinates are in the playable map, with +X/-Z on the Baron side.
public sealed partial class SundialAuthoring
{
    [Serializable] sealed class Plan { public Spine[] courts; }
    [Serializable] sealed class Spine { public string id; public Point[] axis; }
    CityPropMesh m;
    Random dice;
    static readonly Vector3 Up=Vector3.up, X=Vector3.right, Z=Vector3.forward;
    static Color C(int value)=>new Color32((byte)(value>>16),(byte)(value>>8),(byte)value,255);
    static readonly Color Wood=C(0x584346),Bark=C(0x493735),Edge=C(0x58525a),
        Pine=C(0x245c51),Leaf=C(0x545b54),Lichen=C(0x767675),
        Schist=C(0x57576b),Cliff=C(0x57676c),Brick=C(0x817879),Bone=C(0xbcb2a2);
    float R(float a=0,float b=1)=>Mathf.Lerp(a,b,(float)dice.NextDouble());
    Vector3 Land(float x,float z)=>Top(new Vector2(x,z),0);
    Vector3 Floor(Vector3 p)=>Land(p.x,p.z);
    Vector3 Dir(float a)=>new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
    static Vector3 Left(Vector3 axis)=>new Vector3(-axis.z,0,axis.x);
    void Rod(Vector3 a,Vector3 b,float r,Color paint)=>m.Beam(a,b,r,paint,6);
    void Block(Vector3 o,Vector3 axis,float w,float h,float depth,Color tint)
    {
        var back=Left(axis)*(depth*.5f);var end=axis*(w*.5f);var rise=Up*h;
        var a=o-end-back;var b=o+end-back;var c=o+end+back;var d=o-end+back;
        m.Quad(a,a+rise,b+rise,b,tint);m.Quad(c,c+rise,d+rise,d,tint);
        m.Quad(b,b+rise,c+rise,c,tint*.91f);m.Quad(d,d+rise,a+rise,a,tint*.91f);
        m.Quad(d+rise,c+rise,b+rise,a+rise,tint*1.06f);
    }

    // Tilted strata and chipped caps keep each silhouette unique.
    void Crag(Vector3 p,float r,float height,Color rock,bool moss=true)
    {
        int n=dice.Next(6,10);
        float phase=R(0,Tau),tilt=R(.03f,.18f);
        var drift=Dir(phase)*r*R(.07f,.29f);
        var foot=new Vector3[n];var rim=new Vector3[n];var crown=new Vector3[n];
        for(int i=0;i<n;i++){
            var u=Dir(phase+Tau*(i+R(-.17f,.17f))/n);
            var v=u*r*R(.82f,1.1f);
            foot[i]=p+v-Up*.65f;
            rim[i]=p+v*R(.84f,1.02f)+drift*.7f+Up*height*(.73f+u.x*tilt+R(-.12f,.08f));
            crown[i]=p+v*R(.52f,.81f)+drift+Up*height*(.94f+u.x*tilt+R(-.07f,.06f));
        }
        var shade=Color.Lerp(rock,Bark,.21f)*R(.8f,1.17f);
        var cap=moss?Color.Lerp(Leaf,Lichen,R()):rock*1.25f;
        for(int i=0;i<n;i++){
            int j=(i+1)%n;
            m.Quad(foot[i],rim[i],rim[j],foot[j],shade*R(.7f,1));
            m.Quad(rim[i],crown[i],crown[j],rim[j],Color.Lerp(rock,cap,R(.08f,.45f)));
            m.Tri(crown[j],crown[i],p+drift+Up*height,cap*R(.89f,1.1f));
            if(i%3==0 && r>1.6f){
                var a=Vector3.Lerp(rim[i],foot[i],.51f);
                m.Tri(a,crown[i]+Up*.04f,rim[i]+(rim[i]-rim[j])*.065f,Bark);
            }
        }
    }
    void Cedar(Vector3 p,float h)
    {
        var lean=Dir(R(0,Tau))*R(.17f,.55f);
        m.Taper(p-Up*.18f,p+Up*h*.88f+lean,.043f*h,.08f,Bark,7);
        for(int layer=0;layer<5;layer++){
            float t=.20f+.139f*layer;
            var o=p+Up*(h*t)+lean*t;
            float r=h*(.316f-.045f*layer);
            float a=R(0,Tau);
            var col=Color.Lerp(C(0x1d2835),C(0x475c67),layer*.23f);
            var tip=o+Up*h*(.39f-.031f*layer);
            for(int i=0;i<9;i++){
                float f=a+i*Tau/9;
                var b=o+Dir(f)*r*R(.86f,1.17f)-Up*R(0,.52f);
                var l=o+Dir(f-.49f)*r*.68f+Up*.29f;
                var u=o+Dir(f+.49f)*r*.78f+Up*.17f;
                m.Tri(b,l,tip,col*.86f);m.Tri(b,tip,u,col*R(1,1.26f));m.Tri(l,u,tip,col*.75f);
                if(i%3==0)m.Tri(b,u,Vector3.Lerp(b,tip,.37f)+Dir(f)*.16f,col*1.25f);
            }
        }
    }
    // Ruined chapels lean back slightly so their tracery reads at the battle camera angle.
    static readonly Color Ashlar=C(0x858492),Mortar=C(0x474355),Rib=C(0xbbaf9e),
        Bronze=C(0xa88048),Oxide=C(0x4e706e),Grape=C(0x6f334c),Ink=C(0x282739);
    void Thorn(Vector3 p,float h)
    {
        var lean=Dir(R(0,Tau))*.21f;
        var split=p+(Up*.54f+lean)*h;
        m.Taper(p-Up*.4f,split,h*.087f,.23f,Bark,7);
        for(int j=0;j<5;j++){
            var d=Dir(j*2.4f+R(-.3f,.3f));
            var a=split+Up*R(-.33f,.54f);
            var b=split+(d*R(.14f,.31f)+Up*R(.08f,.27f))*h;
            var c=b+(d*.06f+Up*R(.08f,.23f))*h;
            m.Taper(a,b,.22f,.14f,Bark,6);
            m.Taper(b,c,.15f,.05f,Bark,5);
            m.Taper(c,c+(d*.17f+Up*.11f)*h,.06f,0,Ink,5);
            m.Taper(b,b+(d*.24f-Left(d)*.13f+Up*.09f)*h,.12f,0,Ink,5);
            if(j%2==0)Root(p+Up*.82f,p+d*2.55f,.33f);
        }
    }

    void CrossFinial(Vector3 p,Vector3 d,float h,bool fallen=false)
    {
        var up=fallen?(d*.78f+Up*.63f).normalized:Up;
        var span=fallen?(Up*.78f-d*.63f).normalized:d;
        Rod(p,p+up*h,h*.069f,Mortar);
        var top=p+up*h*.68f;
        Rod(top-span*h*.29f,top+span*h*.29f,h*.067f,Rib);
        m.Ring(top,Vector3.Cross(span,up),h*.19f,h*.023f,Bronze,12);
        m.Ball(top,Vector3.one*h*.09f,Bronze,6,3);
    }

    void Spire(Vector3 foot,Vector3 d,float height,bool snapped)
    {
        float h=height;
        Block(foot-Up*.45f,d,2.18f,1.32f,2.12f,Mortar);
        Block(foot+Up*.87f,d,2.04f,.28f,2,Rib);
        Block(foot+Up*1.1f,d,1.42f,h-1.1f,1.47f,Ashlar);
        for(int i=0;i<4;i++){
            var s=(i%2==0?d:Left(d))*(i<2?1:-1);
            var root=foot+s*.74f+Up*1.14f;
            m.Frustum(root,.24f,.15f,h-1.14f,Rib,6);
        }
        var cap=foot+Up*h;
        Block(cap,d,1.98f,.34f,2.03f,Mortar);
        Block(cap+Up*.34f,d,1.78f,.22f,1.83f,Bone);
        if(snapped){Crag(cap+Up*.39f,.83f,.93f,Ashlar,false);Ivy(cap+d*.92f,6);return;}
        m.Frustum(cap+Up*.55f,.98f,.09f,3.58f,Ink,8);
        for(int i=0;i<4;i++){
            var arc=cap+Up*.58f+Dir(i*Tau/4)*.95f;
            Rod(arc,cap+Up*4.1f,.075f,Bronze);
            m.Frustum(arc,.25f,0,1.31f,Rib,5);
        }
        CrossFinial(cap+Up*3.97f,d,2.14f);
    }

    // Leaded petals are made individually. Gaps continue through the outer stone rim.
    void Rose(Vector3 p,Vector3 d,Vector3 v,float r,int lost,bool cold)
    {
        var normal=Vector3.Cross(d,v).normalized;
        var glass=cold?C(0x9763cc):C(0xc65165);
        var trim=cold?C(0x70b1cd):C(0xe5a353);
        Vector3 Ray(float a)=>d*Mathf.Cos(a)+v*Mathf.Sin(a);
        m.Ring(p,normal,r*.22f,r*.054f,Bronze,16);
        m.Ball(p,new Vector3(.16f,.16f,.16f)*r,trim,7,4);
        for(int i=0;i<12;i++){
            float a=i*Tau/12;
            var stem=Ray(a);var side=Ray(a+Tau/4);
            var lo=p+stem*r*.21f;var hi=p+stem*r*.82f;
            var left=p+(stem*.58f+side*.131f)*r;var right=left-side*r*.262f;
            if(i>=lost && i<lost+2){
                Rod(lo,Vector3.Lerp(lo,left,.45f),.11f,Mortar);continue;
            }
            var col=i%3==0?trim:glass;
            if(i!=lost+4){
                m.Tri(lo,left,hi,col*.81f);m.Tri(lo,right,hi,col);
                m.Tri(left,hi,p+stem*r*.45f,col*1.23f);
            }
            Rod(lo,left,r*.026f,Ink);Rod(lo,right,r*.026f,Ink);
            Rod(left,hi,r*.031f,Bronze);Rod(right,hi,r*.031f,Bronze);
            var a0=Ray(a-Tau/24);var a1=Ray(a+Tau/24);
            Rod(p+a0*r*.89f,p+a1*r*.89f,r*.106f,i%3==0?Rib:Ashlar);
            Rod(p+a0*r*.755f,p+a1*r*.755f,r*.03f,Bronze);
        }
    }

    void Lancet(Vector3 p,Vector3 d,float size,int ruin,bool cold,bool tracery=true)
    {
        if(d.x<0)d=-d;
        // Rotate oblique walls toward the lane a little, and brace the feet with rubble.
        d=(d+X*.46f).normalized;
        var n=Left(d);
        var v=(Up+n*.38f).normalized;
        var crown=p+Up*size*1.3f;
        for(int side=-1;side<=1;side+=2){
            bool broken=side==ruin;
            var foot=p+d*side*size;
            Spire(foot,d,size*(broken?.96f:1.32f),broken || side==-1);
            var prev=crown+d*side*size;
            var inner=prev-d*side*.5f;
            for(int k=1;k<=(broken?2:9);k++){
                float t=k/9f;
                var q=crown+(d*(side*(1-t*t))+v*1.71f*t)*size;
                var edge=q-(d*side*(1-t)+v*t)*.54f;
                Rod(prev,q,.51f,k%3==0?Rib:Ashlar);
                Rod(inner,edge,.18f,Bronze);
                prev=q;inner=edge;
            }
            if(!broken) {
                var low=foot+d*side*1.63f+Up*.54f;
                Rod(low,foot+Up*(size*1.02f),.37f,Mortar);
                Block(low,d,1.25f,1.08f,1.32f,Ashlar);
            }
        }
        if(ruin==0){
            Rose(crown+v*size*.56f,d,v,size*.78f,cold?1:4,cold);
            CrossFinial(crown+v*size*1.71f,d,size*.67f);
            for(int i=-1;i<=1;i++){
                var basePt=p+d*(size*i*.43f)+Up*.53f;
                Rod(basePt,basePt+Up*size*1.14f,.115f,Rib);
                if(i==0)continue;
                var q=basePt+Up*size*1.08f;
                m.Quad(q-d*.49f,q+d*.49f,q+d*.45f-Up*2.71f,q-d*.49f-Up*2.23f,cold?C(0x503c79):Grape);
                Rod(q-Up*.34f,q-Up*1.72f,.055f,Bronze);
                Rod(q-Up*.87f-d*.32f,q-Up*.87f+d*.32f,.055f,Bronze);
            }
        }else{
            var q=p+Up*1.65f;
            if(tracery)Rose(q,d,(n*.79f+Up*.62f).normalized,size*.85f,ruin<0?2:5,cold);
            else{
                var snag=q+d*size*.83f+Up*size*.81f;
                Rod(snag,snag-d*size*1.21f,.21f,Bark);
                for(int j=0;j<5;j++){
                    var a=snag-d*(.34f*j+1.21f);
                    m.Quad(a,a-d*.34f,a-d*.32f-Up*R(1.61f,2.53f),a-Up*R(2.27f,3.17f),Grape);
                }
            }
            for(int i=0;i<7;i++)Crag(Floor(p+d*R(-size,size)+n*R(-1.45f,1)),R(.43f,1.16f),R(.39f,1.73f),Ashlar,false);
        }
    }

    void Tomb(Vector3 p,Vector3 d,bool broken)
    {
        Block(p,d,3.79f,.51f,1.94f,Mortar);
        Block(p+Up*.5f,d,3.44f,.8f,1.66f,Ashlar);
        var q=p+Up*1.31f;
        var axis=broken?(d+Left(d)*.27f).normalized:d;
        Block(q,axis,3.64f,.24f,1.93f,Rib);
        Block(q+Up*.245f,axis,2.68f,.078f,.25f,Mortar);
        Block(q+Up*.245f-axis*.63f,axis,.29f,.082f,1.25f,Mortar);
        for(int i=0;i<3;i++){
            var wax=q+axis*(.81f+.29f*i)+Left(axis)*.55f+Up*.25f;
            var wick=wax+Up*R(.32f,.78f);
            Rod(wax,wick,.13f,Bone);
            m.Taper(wick,wick+Up*.43f,.124f,0,C(0xffbe59),6);
        }
        if(broken)CrossFinial(q-axis*1.55f,axis,2.6f,true);
        else Ivy(q+Left(axis)*.93f,5);
    }

    void Root(Vector3 from,Vector3 to,float width)
    {
        var prev=from;
        for(int j=1;j<=7;j++){
            float f=j/7f;
            var q=Vector3.Lerp(from,to,f)+Dir(j*1.4f)*(.24f*Mathf.Sin(f*Mathf.PI))+Up*(.48f*Mathf.Sin(f*Mathf.PI));
            m.Taper(prev,q,width*(1-f+.15f),width*(1-f+.04f),j%2==0?Wood:Bark,6);prev=q;
        }
    }
    void Ivy(Vector3 p,int count)
    {
        for(int i=0;i<count;i++){
            var q=p+Dir(R(0,Tau))*R(0,.79f)-Up*R(0,1.94f);
            m.Ball(q,new Vector3(.38f,.55f,.35f),Color.Lerp(Pine,Leaf,R()),5,3);
        }
    }

    void HeadRace(PathLine wall)
    {
        var poly=wall.points;
        int n=poly.Length/2;
        var slate=C(0x504c69); var plum=C(0x83709b);
        var last=new Vector3[6];
        for(int i=0;i<n;i++){
            var a=poly[i];var b=poly[2*n-1-i];
            var o=Land(a.x,a.z);var q=Land(b.x,b.z);
            float crest=2.8f+2.62f*Mathf.Sin(i*.238f)+R(-.51f,.5f);
            if(i==n-1)crest=1.2f;
            var lip=Vector3.Lerp(q,o,.21f)+Up*crest;
            var spur=Vector3.Lerp(q,o,.74f)+Up*(crest+.58f);
            var v=new[]{o-Up*.4f,spur,lip,q+Up*(crest*.61f+.28f),q+Up*crest*.57f,q-Up*.45f};
            if(i>0)for(int k=0;k<5;k++)
            {
                Color paint=k==0?Cliff:k==1?Color.Lerp(Lichen,Cliff,R()):k==2?plum:k==3?C(0xb599cc):slate;
                m.Quad(last[k],last[k+1],v[k+1],v[k],paint*R(.85f,1.12f));
            }
            last=v;
            if(i%3==1 || i==n-1)Crag(o,R(1.2f,2),crest*.86f,Schist);
            if(i==5||i==9)Cedar(spur-Up*.5f,i==5?5.7f:4.2f);
            if(i==8||i==3||i==10)Root(spur+Up*.31f,q,.41f);
            if(i%2==0)Ivy(lip,6);
            if(i==n-1)Crag(Vector3.Lerp(q,o,.5f),2.29f,2.68f,slate,false);
        }
        Belfry();
    }

    void Belfry()
    {
        // A cracked bell has torn free of the western support.
        var p=Land(105,-81)+Up*3.85f;
        var d=Dir(.32f);
        Lancet(p,d,4.36f,-1,true,false);
        var at=Land(105,-83.38f)+Up*.16f;
        var up=(Up+d*.73f).normalized;
        var rim=at+Up*.86f-d*.84f;
        m.Taper(rim,rim+up*.47f,2.04f,1.62f,Bronze,16);
        m.Taper(rim+up*.47f,rim+up*1.2f,1.62f,1.17f,Oxide,16);
        m.Taper(rim+up*1.2f,rim+up*2.75f,1.17f,.96f,Oxide,16);
        for(int i=0;i<2;i++)m.Ring(rim+up*(1.38f+i*1.06f),up,1.15f-i*.12f,.1f,Bronze,16);
        m.Taper(rim+up*2.75f,rim+up*3.14f,.99f,.38f,Bronze,12);
        m.Ring(rim+up*3.41f,Left(d),.44f,.13f,Bronze);
        var chain=p+d*2.54f+Up*5;
        Rod(chain,p+d*3.92f+Up*5,.21f,Ink);
        for(int i=0;i<7;i++)
            m.Ring(chain-Up*.59f*i,i%2==0?X:Z,.39f,.104f,Ink,8);
        // The spire split on impact. A fan of glass remains trapped in the rock.
        for(int j=0;j<9;j++){
            var basePt=Land(100+R(-1.27f,1.28f),-83+R(-1.46f,1.46f))+Up*3.25f;
            var tip=basePt+Up*R(2.4f,5.88f)+Dir(j*1.72f)*R(.68f,1.54f);
            m.Taper(basePt,tip,.58f,0,C(0x593d72),5);
            m.Tri(basePt-X*.21f-Z*.54f,tip,basePt+X*.42f-Z*.63f,C(0xb882dd));
        }
        for(int i=0;i<18;i++){
            float f=R(.15f,2.72f);
            var q=Floor(Land(106,-91)+Dir(f)*R(6,8));
            Crag(q,R(.29f,.91f),R(.16f,.68f),Schist,false);
        }
    }

    void Baptistry()
    {
        var d=Dir(-.59f);
        var p=Land(-109,81);
        Lancet(p,d,4.2f,0,false);
        var basin=p+Left(d)*2.73f;
        m.Frustum(basin-Up*.35f,2.25f,1.85f,.87f,Mortar,8);
        m.Frustum(basin+Up*.52f,1.63f,2.11f,.54f,Rib,8);
        m.Frustum(basin+Up*1.061f,1.82f,1.81f,.02f,C(0x345571),8);
        m.Ring(basin+Up*1.08f,Up,1.96f,.12f,Bronze,8);
        CrossFinial(basin+Up*.87f,d,2.72f,true);
        Tomb(p-d*6.9f,d,false);
        Thorn(p+d*6.8f,5.51f);
    }

    void Works(Spine court)
    {
        int id=int.Parse(court.id.Substring(14,3));
        Works(id,Array.ConvertAll(court.axis,q=>Land(q.x*scale,q.z*scale)));
    }

    void Works(int id,Vector3[] path)
    {
        dice=new Random(317*id);
        float length=0;
        for(int i=1;i<path.Length;i++)length+=Vector3.Distance(path[i-1],path[i]);
        Vector3 At(float f)
        {
            float distance=f*length;
            for(int i=1;i<path.Length;i++){
                float span=Vector3.Distance(path[i-1],path[i]);
                if(distance<=span)return Floor(Vector3.Lerp(path[i-1],path[i],distance/span));
                distance-=span;
            }
            return path[path.Length-1];
        }
        Vector3 Along(float f){var d=At(f+.026f)-At(f-.026f);d.y=0;return d.normalized;}
        bool high=id>=200;
        bool natural=id==207 || id==200 || id==204 || id==214 || id==208 || id==206 || id==113 || id==104 || id==114;
        bool terrace=id==107 || id==100 || id==110;
        int bays=Mathf.Max(3,Mathf.RoundToInt(length/(natural?3.68f:3.12f)));
        m=new CityPropMesh(false);
        for(int k=0;k<=bays;k++)
        {
            float f=(float)k/bays;
            var p=At(f);var d=Along(f);var side=Left(d);
            bool font=id==107 && f<.44f;
            bool belfry=id==207 && f<.27f;
            float h=font?.64f:belfry?2.27f:R(1.9f,4.45f);
            if(natural)
            {
                float size=id==113?2.47f:R(2.53f,3.6f);
                Crag(p+side*R(-.54f,.67f),size,h,high?Schist:Cliff,k%3!=0);
                if(!belfry && k%3==id%3){
                    var foot=p+side*R(-.76f,.93f)+Up*(h*.71f);
                    if(high)Cedar(foot,R(3.93f,6.34f));else Thorn(foot,R(4.9f,6.2f));
                }
                if(!belfry && k%2==0)Root(p+Up*h,p+side*2.92f,.36f);
            }
            else
            {
                float depth=terrace?3.9f:3.14f;
                var stone=high?Cliff:Brick;
                Block(p-Up*.37f,d,3.58f,1.11f,depth,stone*.77f);
                if(!font)
                {
                    int rows=terrace?1:dice.Next(1,5);
                    for(int j=0;j<rows;j++)
                    {
                        var o=p+Up*(.74f+j*.704f);
                        Block(o,d,3.14f,.68f,depth-.32f-j*.12f,Color.Lerp(stone,Bone,R(.03f,.6f)));
                        if(j==rows-1){
                            if(terrace){
                                for(int slab=-1;slab<=1;slab++){
                                    var q=o+Up*.68f+d*slab*1.06f;
                                    var col=Color.Lerp(Mortar,Ashlar,R(.18f,.88f));
                                    Block(q,d,1.025f,.18f,depth-R(.1f,.37f),col);
                                    if(slab==1 && k%2==0)Ivy(q+side*1.77f,6);
                                }
                            }
                            else{
                                var cap=o+Up*.68f;
                                var wide=depth-.19f-j*.12f;
                                for(int slab=-1;slab<=1;slab++){
                                    var q=cap+d*slab*1.06f+side*R(-.12f,.12f);
                                    var paint=Color.Lerp(stone,Bone,R(.02f,.62f));
                                    Block(q,(d+side*R(-.082f,.082f)).normalized,1.02f,R(.14f,.31f),wide,paint);
                                    if(R()<.31f)Ivy(q+side*wide*.46f,5);
                                }
                            }
                        }
                    }
                    if(!terrace && k%4==0){
                        float r=R(1.5f,3.4f);
                        Block(p,d,1.56f,2+r,1.82f,stone);
                        Block(p+Up*(2+r),d,1.87f,.35f,2.1f,Bone);
                        Ivy(p+Up*(2.25f+r)+side*.92f,8);
                    }
                }
            }
            if(font || belfry)continue;
            for(int j=0;j<4;j++)
            {
                var q=Floor(p+side*R(1.65f,3.05f)*(j%2==0?1:-1)+d*R(-1.32f,1.32f));
                Crag(q,R(.58f,1.46f),R(.42f,1.45f),high?Cliff:Brick,j%2==1);
            }
            if(!natural && k%4==1)
            {
                if(high)Cedar(p+side*1.84f,R(4.3f,7.5f));
                else Thorn(p+side*2.12f,R(4.7f,6.3f));
            }
        }
        // Stonework and toppled memorials follow the existing collision footprints.
        switch(id){
            case 100: Lancet(At(.55f)+Up*1.46f,Along(.55f),4.52f,1,false,false);
                Tomb(At(.82f)+Up*1.55f,Along(.82f),false);break;
            case 107: Baptistry();break;
            case 110: Lancet(At(.26f)+Up*1.59f,Along(.26f),3.71f,0,false);
                for(int j=0;j<3;j++){
                    float f=.56f+.146f*j;
                    Tomb(At(f)+Up*1.61f,Along(f),j==1);
                }
                break;
            case 109: Spire(At(.77f)+Up*1.3f,Along(.77f),4.6f,false);break;
            case 112: Root(At(.13f)+Up*4.1f,At(.54f),.52f);
                CrossFinial(At(.67f)+Up*2,Along(.67f),5,true);break;
            case 113: Tomb(At(.51f)+Up*2.8f,Along(.51f),true);break;
            case 115: Lancet(At(.42f)+Up*2.63f,Along(.42f),3.21f,-1,false);break;
            case 200: Lancet(At(.49f)+Up*2.16f,Along(.49f),4.16f,0,true);break;
            case 201: Spire(At(.17f)+Up*1.93f,Along(.17f),6.48f,false);
                Lancet(At(.64f)+Up*2.44f,Along(.64f),3.23f,-1,true,false);break;
            case 206: Rose(At(.36f)+Up*3.44f,X,(Up+Z).normalized,3.27f,6,true);break;
            case 212: Lancet(At(.44f)+Up*2.47f,Along(.44f),3.19f,1,true);break;
            case 213: Thorn(At(.43f)+Up*1.6f,7.9f);break;
            case 214: CrossFinial(At(.27f)+Up*2.1f,X,4.76f,true);break;
            case 215: Spire(At(.28f)+Up*1.97f,Along(.28f),6.76f,false);break;
        }
        if(id==207 && output!=Folder)Belfry();
        Save("Reach"+id,Vector2.zero,m);
    }

    void Districts(MapData map)
    {
        var file=Path.GetFullPath("../art-source/terrain5v5/"+map.id+"/layout.json");
        var plan=JsonUtility.FromJson<Plan>(File.ReadAllText(file));
        int count=0;
        foreach(var wall in plan.courts)
        {
            if(!ArenaRelief.RebuiltCourt(wall.id))continue;
            Works(wall);count++;
        }
        if(count!=20)throw new InvalidDataException("Missing district footprints "+count);
        m=new CityPropMesh(false);dice=new Random(1924);
        HeadRace(Array.Find(map.walls23,w=>w.kind=="headrace"));
        Save("Spillway",Vector2.zero,m);
        Debug.Log("TIDEWORKS_PASS districts="+count+" belfry=top baptistry=bot");
    }

    // Store hairline fractures in the spare alpha channel of the weather map.
    // Only the broken stone surfaces use the pattern, never actors or HUD.
    byte[] Fissures(int size,float halfX)
    {
        var result=new byte[size*size];
        dice=new Random(43278);
        float density=size/(2*halfX);
        void Crack(Vector2 start,float angle,int steps,float strength,int depth)
        {
            var p=start;
            for(int j=0;j<steps;j++){
                float power=strength*(1-.8f*j/steps);
                angle+=R(-.42f,.42f);
                var next=p+Polar(angle+R(-.63f,.63f),R(.67f,2.04f));
                int count=Mathf.CeilToInt(Vector2.Distance(p,next)*density*2);
                for(int k=0;k<=count;k++){
                    var s=Vector2.Lerp(p,next,k/(float)count)*density+Vector2.one*(size*.5f-.5f);
                    int u=Mathf.RoundToInt(s.x),v=Mathf.RoundToInt(s.y);
                    for(int x=u-1;x<=u+1;x++)
                    for(int y=v-1;y<=v+1;y++){
                        if(x<0 || x>=size || y<0 || y>=size)continue;
                        float w=Mathf.Clamp01(1.16f-1.28f*Vector2.Distance(s,new Vector2(x,y)));
                        int a=y*size+x;
                        result[a]=(byte)Mathf.Max(result[a],255*w*power);
                    }
                }
                if(depth>0 && j%5==2)Crack(next,angle+(R()<.5f?-1:1)*R(.66f,1.18f),dice.Next(3,10),power*.84f,depth-1);
                p=next;
            }
        }
        foreach(var site in new[]{Vector2.zero,new Vector2(105,-83),new Vector2(-109,81)}){
            for(int k=0;k<3;k++)Crack(site,Tau*k/6+R(-.31f,.31f),dice.Next(9,21),R(.66f,1),2);
        }
        for(int j=0;j<72;j++)Crack(new Vector2(R(-161,161),R(-161,161)),R(0,Tau),dice.Next(4,13),R(.41f,.83f),1);
        return result;
    }

    void LandMask(MapData map)
    {
        const int size=SanctuaryLighting.Size;
        const int half=size/2;
        var shade=new byte[size*size];
        // Project only surviving structures. Reusing GardenMask.r here would
        // leave arcade silhouettes over the new paths and double the shade.
        void Cast(MeshFilter mesh,Matrix4x4 toLocal,float factor)
        {
            var vertices=mesh.sharedMesh.vertices;
            var projected=new Vector2[vertices.Length];
            for(int i=0;i<vertices.Length;i++)
            {
                var a=toLocal.MultiplyPoint3x4(vertices[i])*factor;
                var p=new Vector2(a.x,a.z);
                float h=Mathf.Max(0,a.y-Ground(p));
                var pos=LitPosition(p)+new Vector2(.78f,.54f)*h;
                projected[i]=(Vector2.one+pos/map.halfX)*half;
            }
            var idx=mesh.sharedMesh.triangles;
            for(int k=0;k<idx.Length;k+=3)
                SanctuaryLighting.Raster(shade,projected[idx[k]],projected[idx[k+1]],projected[idx[k+2]]);
        }
        var shore=surface.transform;
        var ground=shore.Find("Ground");
        var paving=shore.Find("Paving");
        var harbor=shore.Find("Harbor");
        foreach(var mesh in surface.GetComponentsInChildren<MeshFilter>())
        {
            var part=mesh.transform;
            if(!mesh.sharedMesh || part.IsChildOf(ground) || (paving && part.IsChildOf(paving)) ||
               (harbor && part.IsChildOf(harbor)) || ArenaRelief.RebuiltCourt(mesh.name) || ArenaRelief.ReplacedMasonry(mesh.name) ||
               ArenaRelief.RetiredScenery(map,mesh.name,shore.InverseTransformPoint(part.position)*scale) ||
               mesh.name=="Contact shadow" || mesh.name=="Shallow-Ford")continue;
            Cast(mesh,shore.worldToLocalMatrix*part.localToWorldMatrix,scale);
        }
        foreach(var mesh in root.GetComponentsInChildren<MeshFilter>())
        {
            if(mesh.name.StartsWith("Crossing-",StringComparison.Ordinal) ||
               mesh.name.StartsWith("Lamps-",StringComparison.Ordinal) || mesh.name=="Lantern haze")continue;
            Cast(mesh,root.transform.worldToLocalMatrix*mesh.transform.localToWorldMatrix,1);
        }
        // A small permanent contact shadow remains under the fallen masonry.
        void Contact(MapSite site,float radius){
            float density=half/map.halfX;
            var center=new Vector2(site.x+.72f,site.z+.49f)*density+Vector2.one*half;
            int r=Mathf.CeilToInt(density*radius);
            for(int y=-r;y<=r;y++)for(int x=-r;x<=r;x++){
                int i=(int)center.x+x,j=(int)center.y+y;
                if(i<0||j<0||i>=size||j>=size)continue;
                float a=Mathf.Clamp01(1-(x*x+y*y)/(float)(r*r));
                int index=j*size+i;
                shade[index]=(byte)Mathf.Max(shade[index],Mathf.Min(255,423*a));
            }
        }
        foreach(var tower in map.towersA)Contact(tower,5.19f);
        foreach(var tower in map.towersE)Contact(tower,5.19f);
        Contact(map.allyBase,8.43f);Contact(map.enemyBase,8.43f);
        var temp=new byte[shade.Length];
        SanctuaryLighting.Blur(shade,temp,1,4);
        SanctuaryLighting.Blur(temp,shade,size,4);
        SanctuaryLighting.Blur(shade,temp,1,2);
        SanctuaryLighting.Blur(temp,shade,size,2);
        var fissures=Fissures(half,map.halfX);
        var field=new Color32[half*half];
        for(int z=0;z<half;z++)
        for(int x=0;x<half;x++)
        {
            var p=new Vector2(((x+.5f)/half*2-1)*map.halfX,((z+.5f)/half*2-1)*map.halfZ);
            float soil=Mathf.PerlinNoise(30+p.x*.123f,70+p.y*.123f);
            float split=Mathf.PerlinNoise(50+p.x*.54f+soil,110+p.y*.54f);
            float wash=Mathf.PerlinNoise(23+p.y*.27f,90+p.x*.31f);
            var a=shade[2*z*size+2*x];
            field[z*half+x]=new Color32(a,(byte)(Mathf.Clamp01(soil*.75f+split*.25f)*255),
                (byte)(Mathf.Clamp01(split*.61f+wash*.39f)*255),fissures[z*half+x]);
        }
        SanctuaryCourses.Save(output+"/Land.png",field,half,true);
    }
}
