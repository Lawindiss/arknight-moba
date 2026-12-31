using System;
using System.Collections.Generic;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        // Interpolate only the changed terrain texels between confirmed frames.
        // Actors, targeting and detection always use the latest team projection.
        readonly List<(int index,byte from,byte to)> fogChanges=new List<(int,byte,byte)>();
        const float TerrainFogStep=.1f;
        float fogFadeStart;
        int fogFadeFrame;

        // Match withinSight in lan-core. The host samples 32 bearings from
        // world +X toward +Z. Only the falloff is interpolated in time.
        static float SightRadius(int[] radii,float dx,float dz)
        {
            double angle=Math.Atan2(dz,dx)*(16/Math.PI);
            int i=(int)Math.Floor(angle);
            double f=angle-i;
            return (float)((radii[i&31]*(1-f)+radii[(i+1)&31]*f)*.1);
        }

        void AdvanceFog(float now)
        {
            if(fogChanges.Count==0)return;
            // Interpolate over the whole interval. Stopping early made the
            // edge hitch between successive poses when walking around a corner.
            float t=UnityEngine.Mathf.Clamp01((now-fogFadeStart)/TerrainFogStep);
            foreach(var cell in fogChanges)
                fogPixels[cell.index].a=(byte)(cell.from+(cell.to-cell.from)*t+.5f);
            if(t>=1)fogChanges.Clear();
            UploadFog();
        }

        void UploadFog()
        {
            fog.SetPixels32(fogPixels);
            fog.Apply(false,false);
            fogUploaded=true;
        }

        // Draw only the team's published eyes. Never reconstruct sight from
        // visible actors (a revealed enemy or a corpse is not a vision source).
        sealed class TerrainVision
        {
            sealed class Outline
            {
                internal readonly Point[] Points;
                internal readonly Brush Brush;
                internal readonly float Winding;
                readonly float left,right,bottom,top;

                internal Outline(Point[] points,Brush brush)
                {
                    Points=points;
                    Brush=brush;
                    left=right=points[0].x;
                    bottom=top=points[0].z;
                    var prev=points[points.Length-1];
                    foreach(var p in points)
                    {
                        Winding+=prev.x*p.z-prev.z*p.x;
                        prev=p;
                        left=Math.Min(left,p.x);
                        right=Math.Max(right,p.x);
                        bottom=Math.Min(bottom,p.z);
                        top=Math.Max(top,p.z);
                    }
                }

                internal bool Overlaps(float x0,float z0,float x1,float z1) =>
                    x0<=right && x1>=left && z0<=top && z1>=bottom;
            }

            readonly Battlefield field;
            readonly List<Outline> outlines=new List<Outline>();
            readonly int size;
            readonly float scaleX,scaleZ,center;
            readonly byte[] shadow;
            readonly (int surface,int ground,float weight)[] rim;
            const byte Grass=1,Wall=2;

            internal TerrainVision(Battlefield field,MapData map,int size)
            {
                this.field=field;
                this.size=size;
                center=(size-1)*.5f;
                scaleX=size/(2*field.halfX);
                scaleZ=size/(2*field.halfZ);
                shadow=new byte[size*size];
                first=new int[size];
                last=new int[size];
                previous=new float[size*size];
                permanentLight=new float[size*size];
                horizontal=new float[size*size];
                radius=size>=384 ? 4 : 3;
                // Grass first, so solid shadows always win over detection.
                foreach(var bed in field.brushes)
                    if(bed?.points28?.Length>=3)outlines.Add(new Outline(bed.points28,bed));
                var ids=new HashSet<string>(map.sightWalls);
                foreach(var wall in map.walls23)
                    if(wall?.points?.Length>=3 && ids.Contains(wall.id))outlines.Add(new Outline(wall.points,null));
                rim=BuildRim();
            }

            // Bake which ground texels can light the near side of each wall
            // and the first blades of a brush. Only the surface receives this
            // light, never the passable ground behind it or a unit standing there.
            (int,int,float)[] BuildRim()
            {
                var samples=new List<(int,int,float)>();
                var crossings=new List<int>();
                foreach(var shape in outlines)
                for(int z=0;z<size;z++)
                {
                    float wz=(z-center)/scaleZ;
                    if(!shape.Overlaps(-field.halfX,wz,field.halfX,wz))continue;
                    crossings.Clear();
                    var a=shape.Points[shape.Points.Length-1];
                    foreach(var b in shape.Points)
                    {
                        if((a.z>wz)!=(b.z>wz))
                        {
                            float x=a.x+(b.x-a.x)*(wz-a.z)/(b.z-a.z);
                            crossings.Add((int)Math.Ceiling(x*scaleX+center));
                        }
                        a=b;
                    }
                    crossings.Sort();
                    for(int j=1;j<crossings.Count;j+=2)
                        for(int x=Math.Max(0,crossings[j-1]);x<Math.Min(size,crossings[j]);x++)
                            shadow[z*size+x]=shape.Brush==null ? Wall : Grass;
                }
                for(int i=0;i<shadow.Length;i++)
                {
                    if(shadow[i]==0)continue;
                    bool wall=shadow[i]==Wall;
                    int x=i%size,z=i/size;
                    for(int dz=-1;dz<=1;dz++)
                    for(int dx=-1;dx<=1;dx++)
                    {
                        if(dx==0 && dz==0)continue;
                        float width=(wall ? 2.5f : 1.7f)*(dx*dz!=0 ? .7071f : 1);
                        int u=x+dx*(int)Math.Round(width*scaleX),v=z+dz*(int)Math.Round(width*scaleZ);
                        if(u<0 || u>=size || v<0 || v>=size)continue;
                        int ground=v*size+u;
                        if(shadow[ground]==0)samples.Add((i,ground,wall ? .94f : .74f));
                    }
                }
                Array.Clear(shadow,0,shadow.Length);
                return samples.ToArray();
            }

            // Building eyes stay put for most of the match. Copy their union
            // before adding moving eyes. Cache values, not mutable snapshot rows.
            readonly List<(float x,float z,float r,float detect)> buildings=new List<(float,float,float,float)>(12);
            readonly float[] permanentLight;

            internal void BeginLight(WorldEffect[] sources,float[] light)
            {
                int count=0;
                bool rebuild=false;
                foreach(var eye in sources)
                {
                    if(eye==null || eye.kind!="tower" && eye.kind!="base")continue;
                    var key=(eye.x,eye.z,eye.r,eye.detectR);
                    if(count==buildings.Count){buildings.Add(key);rebuild=true;}
                    else if(buildings[count]!=key){buildings[count]=key;rebuild=true;}
                    count++;
                }
                if(count<buildings.Count)
                {
                    buildings.RemoveRange(count,buildings.Count-count);
                    rebuild=true;
                }
                if(rebuild)
                {
                    Array.Clear(permanentLight,0,permanentLight.Length);
                    foreach(var eye in sources)
                        if(eye!=null && (eye.kind=="tower" || eye.kind=="base"))field.LightEye(eye,permanentLight);
                }
                Array.Copy(permanentLight,light,light.Length);
            }

            // A lingering ground effect or death animation must not be
            // authorized by a blurred texture sample. Mirror clearSight.
            internal bool Visible(float x,float z,WorldEffect[] sources)
            {
                foreach(var eye in sources)
                {
                    if(eye==null || !(eye.r>0))continue;
                    float dx=x-eye.x,dz=z-eye.z,d2=dx*dx+dz*dz;
                    float range=eye.sightRadii?.Length==32 ? SightRadius(eye.sightRadii,dx,dz) : eye.r;
                    if(d2>range*range)continue;
                    bool detect=eye.detectR>0 && d2<=eye.detectR*eye.detectR;
                    bool clear=true;
                    foreach(var shape in outlines)
                    {
                        if(!shape.Overlaps(Math.Min(eye.x,x),Math.Min(eye.z,z),Math.Max(eye.x,x),Math.Max(eye.z,z)))continue;
                        if(shape.Brush!=null && (detect || field.InsidePlayableBrush(shape.Brush,eye.x,eye.z)))continue;
                        var points=shape.Points;
                        var a=points[points.Length-1];
                        float side=dx*(a.z-eye.z)-dz*(a.x-eye.x);
                        foreach(var b in points)
                        {
                            float next=dx*(b.z-eye.z)-dz*(b.x-eye.x);
                            if((side>0)!=(next>0))
                            {
                                float cross=(a.x-eye.x)*(b.z-eye.z)-(a.z-eye.z)*(b.x-eye.x);
                                float span=next-side;
                                if(span>0 ? cross>0 && cross<span : cross<0 && cross>span){clear=false;break;}
                            }
                            a=b;
                            side=next;
                        }
                        if(!clear)break;
                    }
                    if(clear)return true;
                }
                return false;
            }

            // Clip a scanline to k*x >= limit, with x relative to the eye.
            static bool Clip(float k,float limit,ref float lo,ref float hi)
            {
                if(k==0)return limit<=0;
                float edge=limit/k;
                if(k>0){if(edge>lo)lo=edge;}
                else if(edge<hi)hi=edge;
                return lo<=hi;
            }

            // The shadow behind edge AB lies between rays OA and OB, beyond
            // AB. Intersect these three half-planes with a row of texel centres.
            // This keeps even a thin wall solid without fan sampling or ray gaps.
            void Project(float ax,float az,float bx,float bz,float cx,float cz,
                int x0,int z0,int x1,int z1,byte material)
            {
                float det=ax*bz-az*bx;
                if(det==0)return;
                if(det<0)
                {
                    (ax,bx)=(bx,ax);
                    (az,bz)=(bz,az);
                    det=-det;
                }
                if(az>=0 && bz>=0)z0=Math.Max(z0,(int)Math.Ceiling(cz+Math.Min(az,bz)));
                if(az<=0 && bz<=0)z1=Math.Min(z1,(int)Math.Floor(cz+Math.Max(az,bz)));
                for(int z=z0;z<=z1;z++)
                {
                    float dz=z-cz,lo=x0-cx,hi=x1-cx;
                    if(!Clip(-az,-ax*dz,ref lo,ref hi) || !Clip(bz,bx*dz,ref lo,ref hi) ||
                       !Clip(bz-az,det+(bx-ax)*dz,ref lo,ref hi))continue;
                    int start=(int)Math.Ceiling(cx+lo);
                    int end=(int)Math.Floor(cx+hi);
                    int row=z*size;
                    for(int i=row+start;i<=row+end;i++)shadow[i]=material;
                }
            }

            internal void Cast(WorldEffect eye,float radius,int x0,int z0,int x1,int z1)
            {
                float cx=eye.x*scaleX+center,cz=eye.z*scaleZ+center;
                float rx=radius*scaleX,rz=radius*scaleZ;
                for(int z=z0;z<=z1;z++)Array.Clear(shadow,z*size+x0,x1-x0+1);
                foreach(var shape in outlines)
                {
                    if(!shape.Overlaps(eye.x-radius,eye.z-radius,eye.x+radius,eye.z+radius))continue;
                    // A lane can extend past the nominal radius. Only skip
                    // the brush when detection covers the entire cast.
                    if(shape.Brush!=null && (eye.detectR>=radius || field.InsidePlayableBrush(shape.Brush,eye.x,eye.z)))continue;
                    byte material=shape.Brush==null ? Wall : Grass;
                    // Outside a closed outline the first crossing must enter
                    // the polygon. Keep exit edges for eyes on or inside a hull.
                    float winding=shape.Overlaps(eye.x,eye.z,eye.x,eye.z) ? 0 : shape.Winding;
                    var points=shape.Points;
                    var last=points[points.Length-1];
                    float ax=(last.x-eye.x)*scaleX,az=(last.z-eye.z)*scaleZ;
                    foreach(var p in points)
                    {
                        float bx=(p.x-eye.x)*scaleX,bz=(p.z-eye.z)*scaleZ;
                        if((ax<=rx || bx<=rx) && (ax>=-rx || bx>=-rx) &&
                           (az<=rz || bz<=rz) && (az>=-rz || bz>=-rz) && (ax*bz-az*bx)*winding<=0)
                            Project(ax,az,bx,bz,cx,cz,x0,z0,x1,z1,material);
                        ax=bx;
                        az=bz;
                    }
                }
            }

            internal bool Blocked(int i,float d2,float detection2) =>
                shadow[i]==Wall || shadow[i]==Grass && d2>detection2;

            // Filter the union after occlusion, so adjoining eyes share one
            // continuous edge. Both resolutions use a ~1.5 world-unit sigma.
            readonly int radius;
            readonly float[] horizontal;

            float Blur(float[] src,int i,int stride,int pos)
            {
                int a=i-stride,b=i+stride;
                if(pos>=radius && pos+radius<size)
                {
                    float near=src[a]+src[b],mid=src[a-stride]+src[b+stride];
                    float far=src[a-2*stride]+src[b+2*stride];
                    if(radius==3)return (8*src[i]+7*near+4*mid+far)*(1f/32);
                    return (14*src[i]+12*near+8*mid+4*far+src[a-3*stride]+src[b+3*stride])*(1f/64);
                }
                return BlurEdge(src,i,stride,pos);
            }

            // Clamp at the outer map boundary. Never wrap into another lane.
            float BlurEdge(float[] src,int i,int stride,int pos)
            {
                int min=i-pos*stride,max=min+(size-1)*stride;
                float Pair(int k)=>src[Math.Max(min,i-k*stride)]+src[Math.Min(max,i+k*stride)];
                return radius==3 ? (8*src[i]+7*Pair(1)+4*Pair(2)+Pair(3))*(1f/32) :
                    (14*src[i]+12*Pair(1)+8*Pair(2)+4*Pair(3)+Pair(4))*(1f/64);
            }

            // Only a moved edge and the surrounding filter need new alpha.
            // Keep a value copy: both live deltas and replays can reuse arrays.
            readonly int[] first,last;
            readonly float[] previous;

            internal void ChangedRows(float[] light,bool full)
            {
                // A rim can only sample bare ground. No light can propagate
                // from one rim cell to another or accumulate across frames.
                for(int j=0;j<rim.Length;j++)
                {
                    ref readonly var p=ref rim[j];
                    float lit=light[p.ground]*p.weight;
                    if(lit>light[p.surface])light[p.surface]=lit;
                }
                for(int z=0;z<size;z++)
                {
                    first[z]=full ? z*size : (z+1)*size;
                    last[z]=full ? (z+1)*size : z*size;
                }
                for(int row=0;row<light.Length;row+=size)
                {
                    int left=row,right=row+size-1;
                    if(!full)
                    {
                        while(left<=right && previous[left]==light[left])left++;
                        if(left>right)continue;
                        while(previous[right]==light[right])right--;
                        left=Math.Max(row,left-radius);
                        right=Math.Min(row+size-1,right+radius);
                    }
                    for(int i=left;i<=right;i++)horizontal[i]=Blur(light,i,1,i-row);
                    if(full)continue;
                    int z=row/size;
                    for(int y=Math.Max(0,z-radius);y<=Math.Min(size-1,z+radius);y++)
                    {
                        int offset=(y-z)*size;
                        first[y]=Math.Min(first[y],left+offset);
                        last[y]=Math.Max(last[y],right+offset+1);
                    }
                }
                // A new snapshot may interrupt a blend even if the target
                // mask hasn't changed (brush entry, catch-up or fast replay).
                if(!full)foreach(var cell in field.fogChanges)
                {
                    int z=cell.index/size;
                    first[z]=Math.Min(first[z],cell.index);
                    last[z]=Math.Max(last[z],cell.index+1);
                }
                Array.Copy(light,previous,light.Length);
            }

            internal void Span(int z,out int start,out int end)
            {
                start=first[z];
                end=last[z];
            }

            internal float Feather(int i,int z)=>Blur(horizontal,i,size,z);
        }
    }
}
