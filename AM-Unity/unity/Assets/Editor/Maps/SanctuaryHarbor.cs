using AshLan;
using UnityEngine;

// Non-playable edge of the city. Coping is entirely outside the pick mesh.
static class SanctuaryHarbor
{
    static readonly Color Travertine=new Color32(235,222,192,255);
    static readonly Color Block=new Color32(177,169,143,255);
    static readonly Color Shadow=new Color32(71,87,94,255);
    static readonly Color Bronze=new Color32(60,114,116,255);
    static readonly Color Gold=new Color32(202,155,84,255);

    // Compact sprays, all part of the existing quay and chapel batches.
    internal static void Roses(CityPropMesh m,Vector3 center,Vector3 axis,float size)
    {
        var across=Vector3.Cross(axis,Vector3.up);
        var leaf=new Color32(67,113,62,255);
        var lime=new Color32(122,151,59,255);
        var petal=new Color32(255,250,225,255);
        for(int k=-1;k<=1;k++)
        {
            var p=center+size*(axis*(k*.75f)+across*(k==0?.15f:-.15f));
            var r=size*(k==0?.82f:.62f);
            m.Ball(p,new Vector3(r,.82f*r,r),k==0?leaf:lime,6,3);
            for(int j=0;j<4;j++)
            {
                float a=(j+.75f*k)*1.57f;
                var bud=p+r*(Vector3.up*.74f+.45f*(axis*Mathf.Cos(a)+across*Mathf.Sin(a)));
                var x=axis*(r*.21f);
                var z=across*(r*.21f);
                m.Quad(bud+x,bud+z,bud-x,bud-z,j==2?Gold:petal);
                m.Tri(bud+x,bud-x,bud+Vector3.up*r*.19f,petal);
            }
        }
    }

    internal static void Bake(ArenaRelief relief,string folder,Material material)
    {
        var root=SanctuaryDistricts.Group(relief.transform,"Harbor");
        var sea=new CityPropMesh(false);
        float x=relief.halfX,z=relief.halfZ;
        var surface=relief.transform.Find("Ground").GetComponentInChildren<MeshRenderer>().sharedMaterial;
        for(int side=0;side<4;side++)
        {
            var wall=new CityPropMesh(true);
            bool alongX=side%2==0;
            var normal=alongX?Vector3.forward:Vector3.right;
            if(side>=2) normal=-normal;
            var tangent=Vector3.Cross(Vector3.up,normal);
            float half=alongX?x:z, edge=alongX?z:x;
            Vector3 At(float u,float h,float depth) => tangent*u+Vector3.up*h+normal*(edge+depth);
            void Stone(float u,float h,float d,float w,float tall,float deep,Color color)
            {
                wall.Box(At(u,h,d),new Vector3(alongX?w:deep,tall,alongX?deep:w),color);
            }
            // The sides meet at mitred corners. The outer ocean uses the same
            // world-space ripples as the channel and never receives clicks.
            sea.Quad(At(-half,-1.95f,0),At(-half-128,-1.95f,128),
                At(half+128,-1.95f,128),At(half,-1.95f,0),Color.white);
            Stone(0,-1.24f,.68f,2*half,2.2f,1.36f,Shadow);
            Stone(0,-.1f,.46f,2*half,.24f,.92f,Travertine);
            Stone(0,.035f,.28f,2*half,.04f,.115f,Gold);
            Stone(0,-1.76f,1.52f,2*half,.48f,.55f,Bronze);
            int bays=Mathf.RoundToInt(half/3.8f);
            float step=2*half/bays;
            for(int j=0;j<bays;j++)
            {
                float u=-half+(j+.5f)*step;
                for(int k=0;k<3;k++)
                    Stone(u,-.33f-k*.435f,1.11f+k*.27f,step-.034f,.425f,.52f,k==0?Travertine:Block);
                if(j%2==0) continue;
                float post=u-step*.5f;
                Stone(post,-.97f,1.26f,1.32f,2.13f,2.17f,Block);
                Stone(post,.15f,1.26f,1.47f,.15f,2.29f,Travertine);
                Stone(post,.24f,1.26f,1.04f,.06f,1.86f,Bronze);
                if(j%6!=3)
                {
                    wall.Frustum(At(post,.28f,1.26f),.39f,.21f,.22f,Gold,8);
                    continue;
                }
                // Shallow projecting stone flower balconies break up the
                // straight seawall, entirely beyond the playable paving.
                wall.Frustum(At(post,-2.04f,1.82f),1.30f,1.67f,1.87f,Block,8);
                wall.Frustum(At(post,-.17f,1.82f),1.74f,1.74f,.33f,Travertine,8);
                wall.Frustum(At(post,.16f,1.82f),1.69f,1.60f,.13f,Gold,8);
                wall.Frustum(At(post,.29f,1.82f),1.57f,1.57f,.16f,Travertine,8);
                Roses(wall,At(post,.55f,2.02f),tangent,1.02f);
            }
            var name="Quay-"+side;
            SanctuaryDistricts.Write(SanctuaryDistricts.Group(root,name).gameObject,
                wall,folder+"/"+name+".asset",material);
        }
        SanctuaryDistricts.Write(SanctuaryDistricts.Group(root,"Sea").gameObject,
            sea,folder+"/Sea.asset",surface);
    }
}
