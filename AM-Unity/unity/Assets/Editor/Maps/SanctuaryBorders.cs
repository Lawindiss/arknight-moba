using System.IO;
using AshLan;
using UnityEngine;
using Random = System.Random;

public static partial class SanctuaryGardens
{
    // A broad crown reads in the overhead view between the narrow cypresses.
    // Its trunk and canopy fit inside the same hull used for movement.
    static void LaurelTree(CityPropMesh mesh,Random rng,Vector3 foot,float size)
    {
        var bark=new Color32(82,65,52,255);
        var top=foot+Up(2.05f*size);
        mesh.Beam(foot-Up(.16f),top,.18f*size,bark,6);
        float phase=Range(rng,0,6);
        var sun=Color.Lerp(Laurel,Sage,Range(rng,.12f,.59f));
        var shade=Color.Lerp(Pine,Myrtle,Range(rng,.23f,.69f));
        mesh.Ball(top-Up(size*.13f),new Vector3(.94f,.62f,.94f)*size,shade,8,4);
        for(int i=0;i<6;i++)
        {
            float a=phase+i*2.4f;
            var tip=top+Radial(a,i==5?.08f*size:.54f*size)+Up(size*(i==5?.56f:Range(rng,.02f,.34f)));
            var tint=Color.Lerp(shade,sun,i==5?.92f:Range(rng,.22f,.79f));
            mesh.Ball(tip,new Vector3(.52f,.45f,.52f)*size,tint,6,3);
            if(i%2==1)Blossom(mesh,tip+Up(.42f*size),size*.115f,i==5?Milk:Honey);
        }
    }

    internal static void Borders(ArenaRelief surface,CityPropMesh[] plots,SanctuaryCourtyard.Seating seats,
                                 MapData map,float scale,Mask walls,Mask paths)
    {
        var rng=new Random(61238);
        Vector3 Floor(Vector2 p)=>new Vector3(p.x,surface.Height(p.x,p.y),p.y);
        foreach(var court in seats.courts)
        {
            if(court.gate)continue;
            // Keep the camp lanterns and the belfry visible at the ends.
            for(float distance=Range(rng,6,11);distance<court.length-3;distance+=Range(rng,13,20))
            {
                float t=distance/court.length;
                var tangent=(court.At(t+.02f)-court.At(t-.02f)).normalized;
                var side=new Vector2(-tangent.y,tangent.x);
                var center=court.At(t);
                float size=Range(rng,1.85f,2.47f);
                if(seats.Clear(center,size) && SanctuaryCourtyard.Seating.Contains(court.rim,center,size*1.08f))
                {
                    var foot=Floor(center);
                    LaurelTree(Patch(plots,foot),rng,foot,size);
                    seats.Reserve(center,size);
                }
                // A broken line of stonecrop softens the wall. Avoid a
                // continuous second border that could look like collision.
                foreach(int sign in new[]{-1,1})
                for(int j=0;j<7;j++)
                {
                    var p=center+side*(sign*Range(rng,2.2f,3.35f))+tangent*Range(rng,-4.3f,4.3f);
                    if(!SanctuaryCourtyard.Seating.Contains(court.rim,p,.18f))continue;
                    var foot=Floor(p);
                    Clump(Patch(plots,foot),rng,foot,Range(rng,.73f,1.47f),false,j%3!=0);
                }
            }
        }

        var brush=SanctuaryCourses.Footprints(map,true);
        var water=new Mask(Path.GetFullPath("../art-source/terrain5v5/"+map.id+"/channel.png"));
        float Sample(Mask mask,Vector2 p)=>mask.At(.5f+.5f*p.x/map.halfX,.5f+.5f*p.y/map.halfZ);
        bool OnPath(Vector2 p)
        {
            if(Sample(paths,p)>.16f)return true;
            foreach(var camp in map.camps)
            {
                float r=camp.kind=="red" || camp.kind=="blue" ? 8.6f:7.2f;
                if((p-new Vector2(camp.x,camp.z)).sqrMagnitude<r*r)return true;
            }
            return false;
        }
        // Shallow flowering ground cover outside the walls is walkable.
        // Keep it well below the silhouettes of the concealment reeds.
        void Verge(float x,float z,float angle,float span,float width,bool pool=false)
        {
            var axis=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            var normal=new Vector2(-axis.y,axis.x);
            var origin=new Vector2(x,z);
            for(float u=-1;u<=1;u+=1.6f/span)
            {
                var center=origin+axis*(span*u)+normal*(width*.44f*Mathf.Sin(4.2f*u));
                if(pool && Range(rng)<.28f)continue;
                for(int i=0;i<5;i++)
                {
                    float breadth=width*(1-u*u*.74f);
                    var p=center+axis*Range(rng,-1.25f,1.25f)+normal*Range(rng,-breadth,breadth);
                    if(Sample(walls,p)>.1f || Sample(brush,p)>.1f)continue;
                    var wet=Sample(water,p);
                    if(pool?wet<.95f:wet>.15f || OnPath(p) || OnPath(-p))continue;
                    foreach(int sign in new[]{-1,1})
                    {
                        var foot=Floor(p*(sign/scale));
                        var mesh=Patch(plots,foot);
                        if(pool)
                        {
                            Lily(mesh,rng,foot+Up(.065f+i*.007f),Range(rng,.38f,.94f),i==1);
                            continue;
                        }
                        var tint=Color.Lerp(Myrtle,Laurel,Range(rng,.19f,.94f));
                        float r=Range(rng,.53f,1.1f);
                        mesh.Ball(foot+Up(.08f),new Vector3(1,.29f,.83f)*r,tint,6,3);
                        if(i==0)Blossom(mesh,foot+Up(r*.34f),r*.38f,Range(rng)<.72f?Milk:Honey);
                        else if(i<=2)Rosette(mesh,rng,foot,r*.93f,false);
                    }
                }
            }
        }
        Verge(-132,131,.78f,12,3.6f);
        Verge(-101,-62,-.18f,12,2.3f);
        Verge(-91,6,.1f,8,2.1f);
        Verge(-109,23,.57f,8,3.1f);
        Verge(-70,8,.17f,8,2.3f);
        Verge(-80,33,1.02f,6,2.2f);
        Verge(-84,65,1.1f,7,2.3f);
        Verge(-59,104,-.52f,7,2.2f);
        Verge(10,80,-.16f,6,2);
        Verge(18,99,-.21f,8,2.5f);
        Verge(61,102,.24f,7,2);
        Verge(-71,62,-.82f,10,3.6f,true);
        Verge(-57,72,-.8f,6,1.8f,true);
        Verge(-33,41,-.84f,6,2.3f,true);
    }
}
