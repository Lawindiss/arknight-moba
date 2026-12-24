using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// An editor-only palette mesh. Every instance of a model shares this baked geometry.
public sealed class CityPropMesh
{
    readonly List<Vector3> positions = new List<Vector3>();
    readonly List<Vector3> normals = new List<Vector3>();
    readonly List<Color32> colors = new List<Color32>();
    readonly List<int> triangles = new List<int>();

    readonly bool limestone;
    internal bool Illuminated { get; set; }
    public CityPropMesh(bool limestone) { this.limestone=limestone; }

    int Vertex(Vector3 p, Vector3 n, Color c)
    {
        positions.Add(p);
        normals.Add(n);
        c.a=Illuminated ? .5f : limestone && c.r>.79f && Mathf.Abs(c.r-c.g)<.06f && c.g-c.b<.15f ? 1 : 0;
        colors.Add(c);
        return positions.Count - 1;
    }

    void Triangle(int a, int b, int c)
    {
        triangles.Add(a); triangles.Add(b); triangles.Add(c);
    }

    public void Tri(Vector3 a, Vector3 b, Vector3 c, Color color)
    {
        var normal = Vector3.Cross(b-a,c-a).normalized;
        if (normal == Vector3.zero) return;
        Triangle(Vertex(a,normal,color),Vertex(b,normal,color),Vertex(c,normal,color));
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        var normal = Vector3.Cross(b-a,c-a).normalized;
        if (normal == Vector3.zero) { Tri(a,c,d,color); return; }
        int first = Vertex(a,normal,color);
        Vertex(b,normal,color); Vertex(c,normal,color); Vertex(d,normal,color);
        Triangle(first,first+1,first+2); Triangle(first,first+2,first+3);
    }

    public void Box(Vector3 center, Vector3 size, Color color)
    {
        var low=center-size*.5f; var high=center+size*.5f;
        var a=new Vector3(low.x,low.y,low.z); var b=new Vector3(high.x,low.y,low.z);
        var c=new Vector3(high.x,low.y,high.z); var d=new Vector3(low.x,low.y,high.z);
        var up=Vector3.up*size.y;
        Quad(a,a+up,b+up,b,color); Quad(b,b+up,c+up,c,color);
        Quad(c,c+up,d+up,d,color); Quad(d,d+up,a+up,a,color);
        Quad(a+up,d+up,c+up,b+up,color); Quad(a,b,c,d,color);
    }

    public void Frustum(Vector3 bottomCenter,float bottomRadius,float topRadius,float height,Color color,int sides=16)
    {
        Taper(bottomCenter,bottomCenter+Vector3.up*height,bottomRadius,topRadius,color,sides);
    }

    public void Beam(Vector3 a,Vector3 b,float radius,Color color,int sides=8)
    {
        Taper(a,b,radius,radius,color,sides);
    }

    static void Frame(Vector3 axis,out Vector3 right,out Vector3 forward)
    {
        right=Vector3.Cross(Mathf.Abs(axis.y)>.91f?Vector3.forward:Vector3.up,axis).normalized;
        forward=Vector3.Cross(axis,right);
    }

    internal void Taper(Vector3 a,Vector3 b,float lower,float upper,Color color,int sides)
    {
        if ((a-b).sqrMagnitude < .0000001f || sides<3) return;
        var axis=(b-a).normalized;
        Frame(axis,out var x,out var z);
        for(int i=0;i<sides;i++)
        {
            float u=i*2*Mathf.PI/sides,v=(i+1)*2*Mathf.PI/sides;
            var p=x*Mathf.Cos(u)+z*Mathf.Sin(u);
            var q=x*Mathf.Cos(v)+z*Mathf.Sin(v);
            var l=a+lower*p; var r=a+lower*q;
            var t=b+upper*p; var s=b+upper*q;
            if (lower<=0) Tri(a,s,t,color);
            else if (upper<=0) Tri(l,r,b,color);
            else Quad(l,r,s,t,color);
            if (lower>0) Tri(a,r,l,color);
            if (upper>0) Tri(b,t,s,color);
        }
    }

    public void Ball(Vector3 center,Vector3 radii,Color color,int slices=16,int rings=8)
    {
        int start=positions.Count;
        for(int j=0;j<=rings;j++)
        {
            float lat=Mathf.PI*(j/(float)rings-.5f);
            for(int i=0;i<slices;i++)
            {
                float lon=2*Mathf.PI*i/slices;
                var u=new Vector3(Mathf.Cos(lat)*Mathf.Cos(lon),Mathf.Sin(lat),Mathf.Cos(lat)*Mathf.Sin(lon));
                var n=new Vector3(u.x/radii.x,u.y/radii.y,u.z/radii.z).normalized;
                Vertex(center+Vector3.Scale(u,radii),n,color);
            }
        }
        for(int j=0;j<rings;j++)
        for(int i=0;i<slices;i++)
        {
            int a=start+j*slices+i,b=start+j*slices+(i+1)%slices;
            if(j+1<rings) Triangle(a,a+slices,b+slices);
            if(j>0) Triangle(a,b+slices,b);
        }
    }

    public void Ring(Vector3 center,Vector3 normal,float radius,float tube,Color color,int segments=24)
    {
        var axis=normal.normalized;
        Frame(axis,out var x,out var z);
        const int steps=6;
        int start=positions.Count;
        for(int i=0;i<segments;i++)
        {
            float t=2*Mathf.PI*i/segments;
            var radial=x*Mathf.Cos(t)+z*Mathf.Sin(t);
            for(int j=0;j<steps;j++)
            {
                float phase=2*Mathf.PI*j/steps;
                var n=radial*Mathf.Cos(phase)+axis*Mathf.Sin(phase);
                Vertex(center+radial*radius+n*tube,n,color);
            }
        }
        for(int i=0;i<segments;i++)
        for(int j=0;j<steps;j++)
        {
            int next=(i+1)%segments, k=(j+1)%steps;
            int a=start+i*steps+j,b=start+next*steps+j,c=start+next*steps+k,d=start+i*steps+k;
            Triangle(a,b,c); Triangle(a,c,d);
        }
    }

    // Reflection across X changes winding. Keep the authored split normals at material seams.
    internal void AddMirrored(Vector3[] points,Vector3[] shading,Color32[] paint,int[] indices)
    {
        int first=positions.Count;
        positions.AddRange(points);
        normals.AddRange(shading);
        colors.AddRange(paint);
        for(int i=0;i<indices.Length;i+=3)
            Triangle(first+indices[i],first+indices[i+2],first+indices[i+1]);
    }

    public void Write(Mesh mesh)
    {
        mesh.Clear();
        mesh.indexFormat=positions.Count>65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.SetVertices(positions); mesh.SetNormals(normals); mesh.SetColors(colors);
        mesh.SetTriangles(triangles,0);
        mesh.RecalculateBounds();
    }
}
