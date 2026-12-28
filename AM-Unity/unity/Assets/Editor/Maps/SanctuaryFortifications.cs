using System;
using System.IO;
using AshLan;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Random=System.Random;

// The episcopal seat and the burnt abbey share a masonry scale, not a floor plan.
// Everything is baked. A live building swaps between two shared meshes.
public sealed partial class SundialAuthoring
{
    static readonly Color Deep=C(0x232932),SlateRoof=C(0x334d59),CopperRoof=C(0x73423a),
        Sand=C(0xc9ba9d),Lime=C(0xa59d8b),Soot=C(0x59534e),Flint=C(0x686d6f),
        Gilt=C(0xe4b86d),Umber=C(0x6b513f),Pearl=C(0xefe3c7);
    Color Jewel(bool west)=>west?C(0x50dcff):C(0xff6142);
    Color Cloth(bool west)=>west?C(0x195778):C(0x922f28);
    Color Roof(bool west)=>west?SlateRoof:CopperRoof;
    Color Stonework(bool west)=>west?Sand:C(0x978573);

    void Step(Vector3 p,float r,float h,Color col,int sides=12)
    {
        m.Frustum(p,r,r,h*.68f,col,sides);
        m.Frustum(p+Up*h*.68f,r,r-h*.26f,h*.32f,Color.Lerp(col,Pearl,.22f),sides);
    }

    // Recessed leaded lancet. The apex and tracery project beyond the wall face.
    void LightWindow(Vector3 p,Vector3 outwards,float w,float h,bool west,bool lit)
    {
        var x=Left(outwards);
        Vector3 V(float u,float t,float d)=>p+x*(u*w*.5f)+Up*h*t+outwards*d;
        void Pane(float a,float b,float e,float rise,float offset,Color c)
        {
            m.Quad(V(-a,b,offset),V(a,b,offset),V(a,e,offset),V(-a,e,offset),c);
            m.Tri(V(-a,e,offset),V(a,e,offset),V(0,rise,offset),c);
        }
        Pane(1,0,.7f,1,0,Deep);
        m.Illuminated=lit;
        Pane(.68f,.075f,.65f,.84f,.042f,lit?Jewel(west):Roof(west));
        m.Illuminated=false;
        Rod(V(0,.035f,.08f),V(0,.84f,.08f),w*.049f,Deep);
        Rod(V(-.8f,.53f,.073f),V(.8f,.53f,.073f),w*.044f,Bronze);
        for(int i=-1;i<=1;i+=2){
            Rod(V(i,0,.09f),V(i,.7f,.09f),w*.078f,Rib);
            Rod(V(i,.7f,.09f),V(0,1,.09f),w*.081f,Gilt);
        }
        Block(p,x,w*1.2f,.12f,.28f,Flint);
    }

    void Needle(Vector3 p,float r,float h,bool west,bool broken)
    {
        Step(p,r*1.36f,h*.14f,Flint,8);
        var a=p+Up*h*.14f;
        m.Frustum(a,r,r*.82f,h*.34f,Stonework(west),8);
        a+=Up*h*.34f;
        Step(a,r*1.15f,h*.07f,Bronze,8);
        a+=Up*h*.07f;
        var tip=a+Up*h*(broken?.111f:.45f);
        m.Taper(a,tip,r,broken?r*.66f:.026f,Roof(west),8);
        for(int j=0;j<4;j++){
            var dir=Dir(j*Tau/4);
            Rod(a+dir*r,tip+dir*r*(broken?.66f:0),.053f,Gilt);
        }
        if(broken)m.Taper(tip,tip+Up*.44f-X*.28f,r*.54f,0,Soot,4);
        else m.Ball(tip,Vector3.one*r*.19f,Gilt,6,3);
    }

    // Keep the knight's shoulders and guns clear. The old square plinth fits
    // inside the new chapel steps and its four damaged corner buttresses.
    void Rampart(bool west,int tier,Originals originals)
    {
        originals.Add(m,west,false,Jewel(west));
        var stoneColor=Stonework(west);
        m.Illuminated=true;
        m.Ring(Up*3.56f,Up,2.27f,.096f,Jewel(west),16);
        m.Illuminated=false;
        Block(-Up*.21f,X,6.72f,.56f,6.15f,Deep);
        Block(Up*.34f,X,6.55f,.17f,5.97f,Bronze);
        Block(Up*.5f,X,6.42f,.31f,5.88f,stoneColor);
        for(int side=-1;side<=1;side+=2){
            for(int row=-1;row<=1;row+=2){
                var foot=X*side*2.68f+Z*row*2.43f+Up*.78f;
                float h=row<0?2.85f:4.07f+tier*.52f;
                Needle(foot,.59f,h,west,side==(west?1:-1)&&row==-1);
                var toe=foot+Z*row*.72f;
                m.Taper(toe-Up*.43f,foot+Up*h*.43f,.39f,.17f,Flint,5);
                Rod(toe+Up*.27f,foot+Up*h*.46f,.085f,Gilt);
            }
            LightWindow(X*(side*3.14f)+Up*.89f,X*side,1.21f,2.08f,west,true);
            var step=X*2.29f*side-Z*2.94f+Up*.83f;
            for(int j=0;j<4;j++)
                Block(step+X*R(-.44f,.44f)+Z*R(-.26f,.19f),Dir(j*2.4f),R(.32f,.66f),
                    R(.14f,.36f),R(.21f,.38f),j%2==0?Flint:Lime);
        }
        var face=-Z*2.89f+Up*.8f;
        Block(face,X,4.08f,1.96f,.24f,Soot);
        for(int i=-1;i<=1;i++)
            LightWindow(face-Z*.18f+X*i*1.19f+Up*.12f,-Z,.95f,1.74f,west,true);
        var mantle=face+Up*2.05f;
        Block(mantle,X,4.67f,.26f,.41f,Bronze);
        Block(mantle+Up*.23f,X,4.91f,.22f,.47f,stoneColor);
        var tabard=mantle-Z*.32f+Up*.39f;
        Rod(tabard-X*.74f,tabard+X*.74f,.071f,Gilt);
        for(int i=-1;i<=1;i+=2){
            var edge=tabard+X*i*.63f;
            m.Quad(tabard,edge,edge-Up*1.58f-Z*.27f,tabard-Up*1.95f-Z*.29f,Cloth(west));
            Rod(edge,edge-Up*1.58f-Z*.27f,.046f,Gilt);
        }
        Rod(tabard-Up*.25f-Z*.1f,tabard-Up*1.43f-Z*.32f,.074f,Pearl);
        Rod(tabard-Up*.63f-X*.36f-Z*.21f,tabard-Up*.63f+X*.36f-Z*.21f,.065f,Pearl);
        if(tier>0){
            var f=Up*(5.1f+tier*.55f)+Z*2.41f;
            for(int i=-1;i<=1;i+=2)
                Rod(f,Up*(3.11f+tier*.24f)+X*i*2.62f+Z*2.41f,.2f,Rib);
            if(tier==2)CrossFinial(f,X,1.82f);
        }
    }

    // Retain the octagonal deck, white four-arm cradle and full two-point
    // crystal. Architecture stays behind the relic from the battle camera.
    void SanctuaryHeart(bool west,Originals originals)
    {
        originals.Add(m,west,true,Jewel(west));
        int sides=west?16:8;
        Step(-Up*.23f,6.49f,.46f,Deep,sides);
        Step(Up*.21f,6.18f,.27f,Flint,sides);
        m.Ring(Up*.48f,Up,5.93f,.116f,Gilt,sides);
        for(int i=0;i<8;i++){
            float a=i*Tau/8;
            var d=Dir(a);var foot=d*5.07f+Up*.42f;
            if(i%2==0){
                Block(foot,Left(d),2.37f,.52f,1.12f,Lime);
                Block(foot+Up*.52f,Left(d),2.19f,.18f,1.22f,Bronze);
                m.Illuminated=true;
                Block(foot+Up*.71f,Left(d),1.55f,.078f,.24f,Jewel(west));
                m.Illuminated=false;
            }else{
                Needle(foot,.68f,i<4?5.72f:3.38f,west,i==(west?5:7));
                m.Taper(foot+d*.62f,foot+Up*1.43f,.48f,.23f,Stonework(west),6);
            }
        }
        if(west){
            var apex=Z*3.56f+Up*11.2f;
            for(int side=-1;side<=1;side+=2){
                var foot=X*side*4.67f+Z*1.49f+Up*.46f;
                Needle(foot,.89f,8.63f,west,side<0);
                for(int rib=0;rib<2;rib++){
                    var start=foot+Up*4.55f+Z*rib*1.57f;
                    var prev=start;
                    for(int j=1;j<=9;j++){
                        float t=j/9f;
                        var q=Vector3.Lerp(start,apex,t)+X*side*3.67f*t*(1-t)+Up*1.54f*t*(1-t);
                        if(side>0 || rib==1 || j<=3){
                            Rod(prev,q,.247f,side<0?Lime:Rib);
                            Rod(prev+Up*.23f,q+Up*.23f,.082f,Gilt);
                        }
                        prev=q;
                    }
                }
            }
            CrossFinial(apex,X,2.38f);
            m.Ring(Z*3.15f+Up*8.89f,(Up-Z).normalized,1.76f,.127f,Gilt,20);
        }else{
            var beam=Z*3.85f+Up*11.53f;
            for(int side=-1;side<=1;side+=2){
                var foot=Z*3.35f+X*side*3.51f+Up*.38f;
                Spire(foot,X,side>0?8.16f:5.22f,side<0);
                LightWindow(foot-Z*.93f+Up*1.56f,-Z,1.15f,side>0?5.68f:3.55f,false,true);
                Rod(foot+Up*4.68f,beam+X*side*1.18f,.23f,Bronze);
                Rod(foot+Up*4.44f,beam+X*side*3.46f,.24f,Umber);
            }
            Block(beam,X,7.32f,.54f,.62f,Umber);
            m.Ring(beam-Up*.31f,Z,.41f,.12f,Bronze);
            var lip=beam-Up*2.15f;
            m.Frustum(lip,1.06f,.61f,1.61f,Bronze,12);
            m.Ring(lip+Up*.13f,Up,1.11f,.127f,Gilt);
            m.Ball(lip-Up*.12f,Vector3.one*.28f,Gilt,8,4);
        }
    }

    void Rubble(bool core)
    {
        float r=core?6.43f:3.71f;
        Step(-Up*.29f,r,.62f,Soot,core?16:12);
        Step(Up*.32f,r*.82f,.22f,Flint);
        for(int i=0;i<(core?23:12);i++){
            var d=Dir(i*2.4f);
            Crag(d*r*R(.19f,.88f)+Up*.43f,R(.49f,1.12f),R(.21f,1.05f),i%2==0?Lime:Soot,false);
        }
        var beam=Dir(.63f);
        Block(Up*1.06f,beam,r*.98f,.44f,.76f,Deep);
        Block(Up*1.5f+beam*.72f,Left(beam),2,.14f,.44f,Bronze);
    }

    const string Kiln=Folder+"/Fortifications";
    Mesh StoreModel(string key)
    {
        string path=Kiln+"/"+key+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!mesh){mesh=new Mesh{name=key};AssetDatabase.CreateAsset(mesh,path);}
        m.Write(mesh);
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    void Defences(MapData map)
    {
        if(!AssetDatabase.IsValidFolder(Kiln))AssetDatabase.CreateFolder(Folder,"Fortifications");
        dice=new Random(781);
        var parent=new GameObject("Defences").transform;
        parent.SetParent(root.transform,false);
        Transform Child(Transform owner,string name){
            var t=new GameObject(name).transform;
            t.SetParent(owner,false);return t;
        }
        void Part(Transform owner,Mesh geometry,string label){
            var obj=Child(owner,label).gameObject;
            obj.AddComponent<MeshFilter>().sharedMesh=geometry;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=stone;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }
        using var originals=new Originals();
        var broken=new Mesh[2];
        for(int k=0;k<2;k++){
            m=new CityPropMesh(false);Rubble(k==1);
            broken[k]=StoreModel(k==0?"FallenSpire":"FallenAltar");
        }
        foreach(bool west in new[]{true,false}){
            var sites=west?map.towersA:map.towersE;
            string side=west?"A":"E";
            var model=new Mesh[4];var height=new float[4];
            var project=Quaternion.Euler(56,0,0)*Vector3.up;
            for(int tier=0;tier<4;tier++){
                m=new CityPropMesh(false);
                if(tier==3)SanctuaryHeart(west,originals);else Rampart(west,tier,originals);
                var mesh=model[tier]=StoreModel((tier==3?"Altar":"Spire"+tier)+side);
                foreach(var vertex in mesh.vertices)
                    height[tier]=Mathf.Max(height[tier],Vector3.Dot(project,vertex));
            }
            for(int i=-1;i<sites.Length;i++){
                var site=i<0?(west?map.allyBase:map.enemyBase):sites[i];
                var unit=Child(parent,i<0?"base"+side:"tower"+side+i);
                int tier=i<0?3:i==6||i==7?2:site.inner?1:0;
                unit.localPosition=Land(site.x,site.z);
                Part(unit,model[tier],"Standing");
                Part(unit,broken[i<0?1:0],"Ruin");
                Child(unit,"Plate").localPosition=Up*height[tier];
                unit.gameObject.SetActive(false);
            }
        }
        if(parent.childCount!=24)throw new InvalidDataException("Expected 22 towers and two sanctuaries");
        Debug.Log("FORTIFICATIONS_PASS sites="+parent.childCount+" meshes=10");
    }
    // Stepped, cut ashlar under the altar. Small omissions, chipped corners and
    // missing lead strips are deliberate. No decorative volumes on the exits.
    void SanctuaryFloor(Vector2 center,bool west)
    {
        var stoneColor=Stonework(west);
        var border=west?C(0x48666d):C(0x784e40);
        int n=west?36:32;
        Vector3 PointOn(float f,float r,float y){
            var angle=f*Tau/n;
            if(!west)r*=Mathf.Cos(Tau/16)/Mathf.Cos(Mathf.Repeat(angle,Tau/8)-Tau/16);
            return Top(center+Polar(angle,r),y);
        }
        void Course(float r,float w,int pieces,float y,Color col,bool worn=false){
            for(int k=0;k<pieces;k++){
                if(worn && R()<.117f)continue;
                float a=(k+.012f)*n/pieces,b=(k+.988f)*n/pieces;
                var paint=col*R(.88f,1.06f);
                m.Quad(PointOn(a,r,y),PointOn(b,r,y),PointOn(b,r+w,y),PointOn(a,r+w,y),paint);
                m.Quad(PointOn(a,r+w,y),PointOn(b,r+w,y),PointOn(b,r+w+.09f,y-.04f),PointOn(a,r+w+.09f,y-.04f),Soot);
            }
        }
        Course(5.5f,1.68f,n,.157f,Soot);
        Course(7.17f,.28f,n,.142f,Bronze);
        Course(7.45f,1.01f,n,.121f,stoneColor);
        Course(8.47f,1.14f,n,.114f,Lime);
        Course(9.63f,.36f,n,.104f,border);
        Course(10,3.61f,n,.092f,west?C(0x929289):C(0x87786c));
        Course(13.62f,.42f,n,.11f,border,true);
        Course(14.04f,.88f,n,.104f,stoneColor,true);
        Course(14.95f,.25f,n,.091f,Bronze,true);
        for(int k=0;k<n;k+=west?3:4){
            if(k==6 || k==20)continue;
            float f=k+.5f;
            var a=PointOn(f,10.32f,.14f);var b=PointOn(f,13.37f,.14f);
            var d=b-a;d.y=0;d.Normalize();
            var p=(a+b)*.5f;
            if(k%(west?9:8)!=0){
                var v=Left(d);
                var tip=p+d*1.4f;var end=p-d*1.34f;
                var outer=p+v*.64f;var inside=p-v*.64f;
                m.Quad(end,inside,tip,outer,border);
                m.Tri(p-d*.81f,p+v*.39f,p+d*.92f,Bronze);
                continue;
            }
            Block(p,d,2.84f,.026f,.33f,border);
            Block(p+d*.5f,Left(d),1.85f,.038f,.33f,border);
            m.Quad(b,b-d*.6f+Left(d)*.37f,b-d*.87f,b-d*.6f-Left(d)*.37f,Bronze);
        }
        // Chipped outer steps end in an open fan towards the front of the court.
        for(int k=0;k<n;k++){
            if(k%9==3 || k%11==2)continue;
            float radial=west?15.46f:15.32f;
            int steps=west?3:2;
            for(int j=0;j<steps;j++){
                float f=k+.03f,g=k+.973f;
                float r=radial+j*1.08f;
                var col=Color.Lerp(Flint,Sand,R(.35f,.74f));
                m.Quad(PointOn(f,r,.074f),PointOn(g,r,.074f),PointOn(g,r+1,.074f),PointOn(f,r+1,.074f),col);
                m.Quad(PointOn(f,r+.91f,.076f),PointOn(g,r+.91f,.076f),PointOn(g,r+1.04f,.076f),PointOn(f,r+1.04f,.076f),Soot);
            }
        }
        // Inlaid processional aisle extending towards the first pair of guards.
        var dir=(west?1:-1)*(X+Z).normalized;
        var flank=Left(dir);
        var c=Pt(center,0);
        for(int k=0;k<10;k++){
            var p=Floor(c+dir*(19.64f+3.08f*k));
            for(int j=-1;j<=1;j++){
                var tile=Floor(p+flank*(j*2.65f));
                Block(tile+Up*.034f,dir,3.025f,.027f,2.60f,Color.Lerp(Flint,Lime,R(.62f,.98f)));
            }
            for(int sign=-1;sign<=1;sign+=2){
                var foot=Floor(p+flank*(sign*4.45f));
                if(k!=(west?8:4))Block(foot+Up*.039f,dir,3.038f,.049f,.79f,border);
                Block(foot+Up*.09f,dir,3.007f,.013f,.135f,Bronze);
            }
        }
    }

    void CloisterBay(Vector3 foot,Vector3 d,float width,float h,bool west,int stage)
    {
        var n=Left(d);
        if(n.z>0)n=-n;
        Color stoneColor=Stonework(west);
        for(int j=-1;j<=1;j+=2){
            var a=foot+d*(j*width*.5f);
            bool broken=stage==j;
            float high=broken?h*.43f:h;
            Block(a-Up*.54f,d,1.75f,1.15f,2.04f,Soot);
            Step(a+Up*.61f,1.06f,.47f,stoneColor,8);
            m.Frustum(a+Up, .78f,.56f,high-1,stoneColor,8);
            for(int sign=-1;sign<=1;sign+=2)
                Rod(a+Up+n*sign*.71f,a+Up*high+n*sign*.59f,.17f,Rib);
            Step(a+Up*high,.99f,.35f,Bronze,8);
            if(broken){
                Crag(a+Up*high,.82f,.92f,Flint,false);
                continue;
            }
            var prev=a+Up*(h+.38f);
            for(int l=1;l<=7;l++){
                float f=l/7f;
                var b=foot+Up*(h+.38f+f*width*.68f)+d*(j*width*.5f*(1-f*f));
                Rod(prev,b,.48f,l==3?Soot:stoneColor);
                Rod(prev+n*.43f,b+n*.43f,.103f,Gilt);
                Rod(prev-n*.43f,b-n*.43f,.103f,Gilt);
                prev=b;
            }
        }
        if(stage!=0){
            for(int k=0;k<6;k++){
                var p=foot+d*R(-width*.4f,width*.4f)+n*R(-1.33f,1.22f);
                Block(p,Dir(R(0,Tau)),R(.79f,1.83f),R(.47f,1.21f),.87f,k%2==0?Flint:Lime);
            }
            return;
        }
        Block(foot,d,width,.71f,2.76f,Flint);
        Block(foot+Up*.71f,d,width,.31f,2.36f,Sand);
        Block(foot+Up*1.02f-n*.49f,d,width,h-.79f,.74f,Soot);
        Block(foot+Up*h,d,width,.29f,1.64f,Lime);
        for(int sign=-1;sign<=1;sign+=2){
            var edge=foot+d*sign*(width*.5f-.45f);
            Block(edge+n*.94f,d,1.28f,h*.45f,1.37f,Flint);
            Rod(edge+n*1.54f+Up*h*.4f,edge+n*.59f+Up*(h+.29f),.38f,Sand);
            Step(edge+Up*(h+.26f),.77f,.32f,Lime,6);
        }
        // Sloping ashlar returns give depth to the surviving tracery.
        var peak=foot+Up*(h+width*.67f);
        var heel=foot-d*width*.5f+Up*h;
        var toe=heel+d*width;
        m.Tri(heel-n*.32f,toe-n*.32f,peak-n*.32f,Roof(west));
        for(int j=-1;j<=1;j+=2){
            var e=j==1?toe:heel;
            m.Quad(e-n*.42f,peak-n*.42f,peak-n*2.38f-Up*1.14f,e-n*2.38f-Up*1.14f,Roof(west));
            Rod(e-n*.42f,peak-n*.42f,.11f,Bronze);
        }
        // Narrow lancets and a quatrefoil form the surviving clerestory.
        for(int j=-1;j<=1;j++)
            LightWindow(foot+n*.22f+Up*1.02f+d*(j*width*.215f),n,width*.21f,h+width*(j==0?.22f:.09f)-.71f,west,j==0);
        var boss=foot+n*.19f+Up*(h+width*.395f);
        m.Ring(boss,n,width*.139f,.16f,Bronze,12);
        for(int j=0;j<4;j++){
            var pt=boss+(d*Mathf.Cos(Tau*j/4)+Up*Mathf.Sin(Tau*j/4))*width*.062f;
            m.Ring(pt,n,width*.05f,.073f,Rib,8);
        }
    }

    void CathedralWall(bool west)
    {
        int s=west?-1:1;
        for(int wall=0;wall<2;wall++){
            var d=wall==0?X:Z;
            var axis=wall==0?Z:X;
            var far=axis*s*159.1f;
            for(int k=0;k<7;k++){
                float u=103+8*k;
                var foot=Floor(far+d*(u*s));
                bool gap=(west && k==3+wall) || (!west && (k==1+wall||k==5));
                float h=(west?4.86f:5.22f)+Mathf.Sin(k*.91f+wall)*1.11f;
                if(west && wall==0)h*=.73f;
                CloisterBay(foot,d,8,h,west,gap?(wall==1?-1:1):0);
                var inward=-s*axis;
                // Return the side walls toward the altar with braced chapels.
                if(k==(west?2:3) || k==5){
                    var end=foot+inward*3.06f;
                    Block(end,d,4.71f,.43f,3.92f,Flint);
                    Block(end+Up*.43f,d,3.72f,.38f,3.47f,Lime);
                    if(k==5){
                        var slope=west?3.53f:4.8f;
                        Spire(end+Up*.81f,d,slope,!west);
                        LightWindow(end+Up*1.9f-Z*1.01f,-Z,1.32f,slope-.89f,west,true);
                    }else{
                        for(int j=-1;j<=1;j+=2)
                            Needle(end+d*j*1.23f+Up*.83f,.7f,h*1.28f,west,j<0);
                        CrossFinial(end+Up*.82f,X,3.27f);
                    }
                }
                if(gap || k==2){
                    for(int j=0;j<12;j++){
                        var q=Floor(foot+d*R(-3.8f,3.8f)+inward*R(1.24f,5.4f));
                        Block(q,Dir(R(0,Tau)),R(.29f,1.26f),R(.1f,.48f),R(.23f,.76f),j%2==0?Flint:Lime);
                    }
                }
                if(!gap && k%2==1){
                    var lamp=foot+d*2.91f+inward*1.57f+Up*(h*.5f);
                    Rod(lamp,lamp+Up*.73f-inward*.93f,.09f,Umber);
                    Step(lamp-Up*.77f,.42f,.19f,Bronze,6);
                    m.Illuminated=true;
                    m.Frustum(lamp-Up*.58f,.32f,.35f,.58f,C(0xffce73),6);
                    m.Illuminated=false;
                    m.Frustum(lamp,.42f,0,.43f,Deep,6);
                    lights.Add(lamp-Up*.29f);radii.Add(5.07f);
                }
                var pier=foot-d*s*4+axis*s*1.76f;
                Block(pier,d,1.65f,h*.62f,1.97f,Soot);
                Rod(pier+Up*h*.58f+axis*s,foot-d*s*4+Up*h,.43f,Lime);
                if((k+wall)%3==0)Needle(pier+Up*h*.59f,1.01f,6.63f,west,gap);
                if(k%2==0)Ivy(foot+Left(d)*1.23f+Up*1.34f,6);
            }
        }
        var corner=Land(s*157,s*157);
        if(west){
            Spire(corner,X,6.14f,true);
            Rose(corner+Up*4.53f,X,(Up+Z*.84f).normalized,3.31f,5,true);
        }else{
            Spire(corner,X,8.56f,false);
            Spire(corner-X*3.36f,X,5.25f,true);
        }
    }

    void CourtArchitecture(MapData map)
    {
        foreach(bool west in new[]{true,false}){
            dice=new Random(west?1049:3624);
            var home=west?map.allyBase:map.enemyBase;
            m=new CityPropMesh(false);
            SanctuaryFloor(new Vector2(home.x,home.z),west);
            CathedralWall(west);
            // A new jungle reuses both cathedral meshes but still needs their
            // lamp positions for the combined light field.
            if(output==Folder)Save(west?"NaveWest":"NaveEast",Vector2.zero,m);
        }
    }
}
