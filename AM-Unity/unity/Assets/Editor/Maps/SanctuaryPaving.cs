using System.Collections.Generic;
using System.Linq;
using AshLan;
using UnityEngine;
using UnityEngine.Rendering;

public static class SanctuaryPaving
{
    static readonly Color Ivory = new Color32(245, 238, 218, 255);
    static readonly Color Blue = new Color32(100, 133, 134, 255);
    static readonly Color Teal = new Color32(142, 174, 160, 255);
    static readonly Color Brass = new Color32(178, 128, 60, 255);
    static readonly Color Highlight = new Color32(236, 194, 118, 255);
    const float Lift = .028f;

    // Each inlay is clipped against the same two triangles per cell as the
    // walkable terrain. Long borders therefore follow relief exactly between vertices.
    internal sealed class Inlay
    {
        readonly ArenaRelief terrain;
        readonly CityPropMesh geometry = new CityPropMesh(false);
        readonly List<Vector2> polygon = new List<Vector2>(10);
        readonly List<Vector2> clipped = new List<Vector2>(10);
        readonly float dx, dz;
        readonly List<Vector2> towers;
        public Inlay(ArenaRelief terrain,List<Vector2> towers)
        {
            this.terrain = terrain;
            this.towers=towers;
            int cells = Mathf.RoundToInt(Mathf.Sqrt(terrain.heights.bytes.Length / 2)) - 1;
            dx = 2 * terrain.halfX / cells;
            dz = 2 * terrain.halfZ / cells;
        }

        void Cut(Vector2 n, float limit)
        {
            if (polygon.Count == 0) return;
            clipped.Clear();
            var a = polygon[polygon.Count - 1];
            float da = Vector2.Dot(n, a) - limit;
            foreach (var b in polygon)
            {
                float db = Vector2.Dot(n,b) - limit;
                if ((da <= 0) != (db <= 0)) clipped.Add(Vector2.LerpUnclamped(a,b,da/(da-db)));
                if (db <= 0) clipped.Add(b);
                a=b; da=db;
            }
            polygon.Clear();
            polygon.AddRange(clipped);
        }

        Vector3 Point(Vector2 p,float lift) => new Vector3(p.x,terrain.Height(p.x,p.y)+lift,p.y);

        void Surface(Color color,float lift,params Vector2[] corners)
        {
            var lo=corners[0]; var hi=lo;
            foreach(var p in corners) { lo=Vector2.Min(lo,p); hi=Vector2.Max(hi,p); }
            int i0=Mathf.FloorToInt((lo.x+terrain.halfX)/dx), i1=Mathf.FloorToInt((hi.x+terrain.halfX)/dx);
            int j0=Mathf.FloorToInt((lo.y+terrain.halfZ)/dz), j1=Mathf.FloorToInt((hi.y+terrain.halfZ)/dz);
            var diagonal=new Vector2(1/dx,1/dz);
            for(int i=i0;i<=i1;i++) for(int j=j0;j<=j1;j++)
            {
                float x=i*dx-terrain.halfX, z=j*dz-terrain.halfZ;
                float split=1+x/dx+z/dz;
                for(int half=0;half<2;half++)
                {
                    polygon.Clear(); polygon.AddRange(corners);
                    Cut(Vector2.left,-x); Cut(Vector2.right,x+dx);
                    Cut(Vector2.down,-z); Cut(Vector2.up,z+dz);
                    Cut(half==0?diagonal:-diagonal,half==0?split:-split);
                    if(polygon.Count<3) continue;
                    var a=Point(polygon[0],lift);
                    for(int k=1;k+1<polygon.Count;k++)
                    {
                        var b=Point(polygon[k],lift); var c=Point(polygon[k+1],lift);
                        float winding=Vector3.Cross(b-a,c-a).y;
                        if(Mathf.Abs(winding)<.00001f)continue;
                        if(winding>0)geometry.Tri(a,b,c,color);
                        else geometry.Tri(a,c,b,color);
                    }
                }
            }
        }

        public void Band(Vector2 a,Vector2 b,float width,Color color,float lift=Lift)
        {
            ClearBand(a,b,width,color,lift,0);
        }

        void ClearBand(Vector2 a,Vector2 b,float width,Color color,float lift,int first)
        {
            float length=Vector2.Distance(a,b);
            if(length<.015f)return;
            var axis=(b-a)/length;
            float radius=4.11f+width*.5f;
            for(int i=first;i<towers.Count;i++)
            {
                var delta=towers[i]-a;
                float along=Vector2.Dot(delta,axis);
                float across=Vector2.Dot(delta,Left(axis));
                if(Mathf.Abs(across)>=radius)continue;
                float half=Mathf.Sqrt(radius*radius-across*across);
                float start=along-half,end=along+half;
                if(end<=0 || start>=length)continue;
                if(start>0)ClearBand(a,a+axis*start,width,color,lift,i+1);
                if(end<length)ClearBand(a+axis*end,b,width,color,lift,i+1);
                return;
            }
            var normal=Left(axis)*(width*.5f);
            Surface(color,lift,a+normal,b+normal,b-normal,a-normal);
        }

        bool OnTower(Vector2 center,float extent)
        {
            foreach(var tower in towers)
                if(Vector2.Distance(center,tower)<4.11f+extent)return true;
            return false;
        }

        public void Lozenge(Vector2 center,Vector2 axis,float length,float width,Color color,float lift=Lift)
        {
            if(OnTower(center,Mathf.Max(length,width)))return;
            var side=Left(axis)*width;
            Surface(color,lift,center+axis*length,center+side,center-axis*length,center-side);
        }

        public void Ring(Vector2 center,float inner,float outer,Color color,int segments=80,float lift=Lift)
        {
            Arc(center,inner,outer,0,2*Mathf.PI,color,segments,lift);
        }

        public void Arc(Vector2 center,float inner,float outer,float start,float sweep,Color color,int segments,float lift=Lift)
        {
            for(int i=0;i<segments;i++)
            {
                var a=Dial(start+sweep*i/segments); var b=Dial(start+sweep*(i+1)/segments);
                if(OnTower(center+(a+b)*(.25f*(inner+outer)),(a-b).magnitude*outer*.5f+(outer-inner)*.5f))continue;
                Surface(color,lift,center+a*inner,center+b*inner,center+b*outer,center+a*outer);
            }
        }

        // Eight two-tone rays. On the core dial the central ring is the seat
        // of the existing nexus, leaving space beside it for both guard towers.
        public void Sun(Vector2 center,float radius,float seat=0,bool submerged=false)
        {
            if(OnTower(center,radius))return;
            var gold=submerged?Color.Lerp(Brass,Teal,.28f):Brass;
            var glint=submerged?Color.Lerp(Highlight,Teal,.30f):Highlight;
            float hub=seat>0?seat:radius*.14f;
            int segments=seat>0?80:32;
            float rim=seat>0?.36f:.19f;
            Ring(center,radius-rim,radius,gold,segments);
            Ring(center,hub,hub+rim,gold,segments);
            for(int i=0;i<8;i++)
            {
                Vector2 axis=Dial(i*Mathf.PI/4);
                Vector2 side=Left(axis);
                float reach=i%2==0?1f:.82f;
                float extent=radius-hub;
                Vector2 foot=center+axis*(hub+rim);
                Vector2 shoulder=center+axis*(hub+extent*.28f);
                Vector2 tip=center+axis*(hub+extent*reach-rim);
                float spread=extent*(i%2==0?.165f:.129f);
                Surface(gold,Lift,foot,shoulder-side*spread,tip);
                Surface(glint,Lift,foot,tip,shoulder+side*spread);
                if(seat<=0)continue;
                var accent=Dial((i+.5f)*Mathf.PI/4);
                Lozenge(center+accent*(radius*.77f),accent,1.16f,.39f,gold);
                Lozenge(center+accent*(radius*.77f),accent,.79f,.19f,glint,Lift+.012f);
            }
            if(seat<=0)Lozenge(center,Vector2.right,hub*.92f,hub*.92f,gold);
        }

        static Vector2 Rim(Vector2 center,Vector2 boundary,float inset)
        {
            return Vector2.MoveTowards(boundary,center,inset);
        }

        public void DragonDais(Vector2 center,List<Vector2> inner)
        {
            var pearl=new Color32(239,232,212,255);
            var chalk=new Color32(228,225,207,255);
            var ash=new Color32(219,219,204,255);
            var first=inner[0]; var last=inner[inner.Count-1];
            var mid=(first+last)*.5f;
            var towardsWater=(mid-center).normalized;
            var tangent=(first-last).normalized;
            float span=Vector2.Distance(first,last);

            // Fan the cut stones about the actual spawn point. Between the
            // gateposts the pavement bows towards the river, without a closed rim.
            var perimeter=new List<Vector2>(inner);
            // Recess the dry sill into the mouth so the wet fan takes its
            // place inside the court, instead of extending the entire dais.
            var gateControl=mid+towardsWater*(span*.075f);
            const int thresholdBays=14;
            for(int j=1;j<thresholdBays;j++)
            {
                float t=j/(float)thresholdBays;
                perimeter.Add((1-t)*(1-t)*last+2*t*(1-t)*gateControl+t*t*first);
            }
            float[] courses={0f,.38f,.64f,.83f,1f};
            for(int i=0;i<perimeter.Count;i++)
            {
                var a=perimeter[i]; var b=perimeter[(i+1)%perimeter.Count];
                var ra=Rim(center,a,.87f); var rb=Rim(center,b,.87f);
                for(int row=0;row+1<courses.Length;row++)
                {
                    var nearA=Vector2.Lerp(center,ra,courses[row]);
                    var nearB=Vector2.Lerp(center,rb,courses[row]);
                    var farA=Vector2.Lerp(center,ra,courses[row+1]);
                    var farB=Vector2.Lerp(center,rb,courses[row+1]);
                    var stone=(i+row)%5==0?ash:(i+2*row)%3==0?chalk:pearl;
                    // A small grout reveal exposes the ground between adjacent slabs.
                    var middle=(nearA+nearB+farA+farB)*.25f;
                    Surface(stone,Lift,Vector2.MoveTowards(nearA,middle,.025f),
                        Vector2.MoveTowards(nearB,middle,.025f),Vector2.MoveTowards(farB,middle,.025f),
                        Vector2.MoveTowards(farA,middle,.025f));
                }
                if(i>=inner.Count-1)continue;
                Surface(Blue,Lift,Rim(center,a,.84f),Rim(center,b,.84f),Rim(center,b,.60f),Rim(center,a,.60f));
                Surface(Brass,Lift,Rim(center,a,.58f),Rim(center,b,.58f),Rim(center,b,.47f),Rim(center,a,.47f));
                Surface(Teal,Lift,Rim(center,a,.44f),Rim(center,b,.44f),Rim(center,b,.29f),Rim(center,a,.29f));
                if(i%3==1)
                {
                    var axis=((a+b)*.5f-center).normalized;
                    var marker=Rim(center,(a+b)*.5f,1.45f);
                    Lozenge(marker,axis,.46f,.21f,Teal,Lift+.012f);
                    Lozenge(marker,axis,.21f,.085f,Brass,Lift+.023f);
                }
            }
            // A broken sun motif surrounds the guardian, below the wall's visual weight.
            float dial=span*.26f;
            var pewter=Color.Lerp(Blue,chalk,.48f);
            Ring(center,dial-.14f,dial+.035f,pewter,80,Lift+.012f);
            Ring(center,dial+.15f,dial+.35f,Brass,80,Lift+.012f);
            Ring(center,dial+3.10f,dial+3.42f,Teal,80,Lift+.012f);
            Ring(center,dial+3.48f,dial+3.64f,Brass,80,Lift+.012f);
            for(int k=0;k<16;k++)
            {
                var axis=Dial(k*Mathf.PI/8);
                float size=k%4==0?1.15f:k%2==0?.72f:.42f;
                var p=center+axis*(dial+.40f+size);
                Lozenge(p,axis,size,.39f,k%2==0?Brass:pewter,Lift+.012f);
                Lozenge(p,axis,size*.68f,.18f,k%2==0?Highlight:Ivory,Lift+.023f);
                var gem=center+axis*(dial+3.25f);
                Lozenge(gem,axis,.47f,.26f,Brass,Lift+.023f);
                Lozenge(gem,axis,.27f,.13f,Ivory,Lift+.033f);
            }
            // Shallow fan of stone thresholds, all flush with the walkable river ramp.
            Vector2 Step(float t,float depth)
            {
                var p=(1-t)*(1-t)*last+2*t*(1-t)*gateControl+t*t*first;
                return Rim(center,p,.87f)+towardsWater*(depth*(.42f+2.32f*t*(1-t)));
            }
            // Each successive tread takes on more of the canal colour.
            // A fine warm lip and dark riser suggest depth on the walkable mesh.
            var tide=new Color32(38,143,144,255);
            for(int bay=0;bay<thresholdBays;bay++)
            for(int step=0;step<4;step++)
            {
                float a=(bay+.007f)/thresholdBays,b=(bay+.993f)/thresholdBays;
                float start=.02f+step*1.13f,end=start+1.11f;
                float water=step*step*.071f;
                var stone=Color.Lerp((bay+step)%2==0?Ivory:chalk,tide,water);
                Surface(stone,Lift,Step(a,start),Step(b,start),Step(b,end),Step(a,end));
                Surface(Color.Lerp(step==0?Brass:Highlight,tide,water),Lift+.012f,
                    Step(a,end-.40f),Step(b,end-.40f),Step(b,end-.20f),Step(a,end-.20f));
                Surface(Color.Lerp(Blue,tide,water),Lift+.012f,Step(a,end-.20f),Step(b,end-.20f),
                    Step(b,end),Step(a,end));
            }
            var sill=Vector2.Lerp(mid,gateControl,.5f)-towardsWater*1.43f;
            foreach(int side in new[]{-1,1})
            {
                var foot=sill+tangent*(side*span*.22f);
                for(int j=0;j<3;j++)
                {
                    var p=foot+towardsWater*(j*.86f);
                    Lozenge(p,towardsWater,.40f,.31f,Teal,Lift+.014f);
                    Lozenge(p,towardsWater,.19f,.12f,Brass,Lift+.025f);
                }
            }
        }

        // Broken, flush courses leave the approaches open. Only buff camps
        // have a coloured enamel band. The paving persists between spawns.
        public void Camp(Vector2 center,float radius,string kind)
        {
            bool buff=kind=="red" || kind=="blue";
            var enamel=kind=="red" ? new Color32(184,81,53,255) : new Color32(49,127,161,255);
            var sand=new Color32(200,171,126,255);
            var chalk=new Color32(227,207,168,255);
            float r=radius*(buff?1.24f:1.02f);
            for(int i=0;i<4;i++)
            {
                float angle=i*Mathf.PI*.5f;
                var axis=Dial(angle);
                var gem=center+axis*r;
                Lozenge(gem,axis,r*.175f,r*.126f,Brass);
                Lozenge(gem,axis,r*.129f,r*.085f,buff?(Color)enamel:Teal,Lift+.012f);
                for(int j=0;j<4;j++)
                {
                    float start=angle+.157f+j*.32f;
                    var a=Dial(start); var b=Dial(start+.30f);
                    float outer=r*(j==0 || j==3?1.115f:1.06f);
                    Surface((i+j)%2==0?sand:chalk,Lift,center+a*(r*.87f),center+b*(r*.87f),
                        center+b*outer,center+a*outer);
                }
                Arc(center,r*.78f,r*.845f,angle+.10f,1.37f,buff?(Color)enamel:Brass,7);
                if(buff) Arc(center,r*1.125f,r*1.163f,angle+.19f,1.19f,Brass,6);
            }
        }

        // Cover the low-resolution source emblems with stone and brass laid
        // directly on the terrain. No raised geometry to hide a unit's feet.
        public void Foundation(Vector2 center,bool core,Color enamel)
        {
            int segments=core?48:24;
            float r=core?7.05f:3.95f;
            var alabaster=new Color32(242,233,207,255);
            var grey=new Color32(198,196,177,255);
            var edge=new Color32(161,129,80,255);
            const float h=.062f;
            for(int i=0;i<segments;i++)
            {
                var a=Dial(i*2*Mathf.PI/segments);
                var b=Dial((i+1)*2*Mathf.PI/segments);
                var mid=(a+b).normalized;
                Surface(Color.Lerp(grey,alabaster,i%2==0?.78f:.47f),h,center,center+a*r*.675f,center+b*r*.675f);
                Surface(i%2==0?enamel:Color.Lerp(enamel,edge,.22f),h,center+a*r*.675f,
                    center+b*r*.675f,center+b*r*.85f,center+a*r*.85f);
                Surface(i%2==0?alabaster:Ivory,h,center+a*r*.85f,
                    center+b*r*.85f,center+b*r*.945f,center+a*r*.945f);
                if(i%2==0)Lozenge(center+mid*(r*.753f),mid,r*.065f,r*.042f,
                    i%4==0?alabaster:Brass,h+.012f);
            }
            Ring(center,r*.945f,r,edge,segments,h);
            Ring(center,r*.608f,r*.65f,Brass,segments,h+.012f);
            Ring(center,r*.837f,r*.867f,Brass,segments,h+.012f);
            if(!core)return;
            for(int i=0;i<12;i++)
            {
                var ray=Dial(i*Mathf.PI/6);
                Lozenge(center+ray*2.7f,ray,1.41f,.38f,enamel,h+.015f);
                Lozenge(center+ray*2.85f,ray,1.06f,.19f,Brass,h+.027f);
            }
        }

        public void Save(Transform parent,string folder,string name,Material material)
        {
            string path=folder+"/"+name+".asset";
            var child=SanctuaryDistricts.Group(parent,name);
            SanctuaryDistricts.Write(child.gameObject,geometry,path,material);
            child.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
    }

    static Vector2 Left(Vector2 v) => new Vector2(-v.y,v.x);
    static Vector2 Dial(float a) => new Vector2(Mathf.Cos(a),Mathf.Sin(a));
    static Vector2 XZ(Vector3 p) => new Vector2(p.x,p.z);

    // Both faces of the collision wall connect the same two entrance anchors.
    // Follow the connected outline with the lower mean distance to the boss.
    static List<Vector2> PitInnerFace(List<Vector2> wall,List<Vector2> anchors,Vector2 center)
    {
        if(wall.Count<4 || anchors.Count!=2)throw new System.IO.InvalidDataException("Missing dragon pit wall or gate anchors");
        int[] ends={0,0};
        for(int j=0;j<2;j++)
            for(int i=1;i<wall.Count;i++)
                if((wall[i]-anchors[j]).sqrMagnitude<(wall[ends[j]]-anchors[j]).sqrMagnitude)ends[j]=i;
        if(ends[0]==ends[1])throw new System.IO.InvalidDataException("Dragon gate anchors coincide");
        var inner=new List<Vector2>();
        float best=float.PositiveInfinity;
        foreach(int direction in new[]{1,-1})
        {
            var chain=new List<Vector2>{wall[ends[0]]};
            float integral=0,length=0;
            for(int i=ends[0];i!=ends[1];)
            {
                int next=(i+direction+wall.Count)%wall.Count;
                float ds=Vector2.Distance(wall[i],wall[next]);
                integral+=ds*(Vector2.Distance(wall[i],center)+Vector2.Distance(wall[next],center))*.5f;
                length+=ds; chain.Add(wall[next]); i=next;
            }
            if(length>0 && integral/length<best) {best=integral/length; inner=chain;}
        }
        return inner;
    }

    struct Gate { public Vector2 point, direction; }

    static Gate GateAt(Vector2 inside,Vector2 next,List<Vector2> towers)
    {
        // Creep routes begin inside the base. Snap the end of the aisle to
        // the actual gate tower, leaving its artwork and offsets untouched.
        var point=towers[0];
        foreach(var tower in towers)
            if((tower-inside).sqrMagnitude<(point-inside).sqrMagnitude)point=tower;
        return new Gate{point=point,direction=(next-inside).normalized};
    }

    static void Aisle(Inlay inlay,Vector2 nexus,Gate gate,Vector2 origin,float radius)
    {
        var axis=(gate.point-nexus).normalized;
        // Start at the rim, clear of the guard towers. The two inlaid rays
        // meet the inner gallery circle, leaving its marble band unbroken.
        var side=Left(axis);
        foreach(int sign in new[]{-1,1})
        {
            var start=nexus+axis*24.91f+side*(sign*3.36f);
            var end=origin+(gate.point+Left(gate.direction)*(sign*5.95f)-origin).normalized*radius;
            var control=Vector2.Lerp(start,end,.66f)-gate.direction*3;
            var previous=start;
            for(int i=1;i<=10;i++)
            {
                float t=i*.1f;
                var next=Vector2.Lerp(Vector2.Lerp(start,control,t),Vector2.Lerp(control,end,t),t);
                inlay.Band(previous,next,.27f,Brass);
                previous=next;
            }
        }
    }

    static void Plaza(Inlay inlay,Vector2 nexus,Vector2 forward,List<Gate> gates)
    {
        inlay.Sun(nexus,14.38f,7.23f);
        // A second course of radial slabs encircles both core guards.
        // Clip the spokes against their real footprints, just as for the aisles.
        inlay.Ring(nexus,14.66f,14.87f,Brass,96);
        inlay.Ring(nexus,24.11f,24.49f,Brass,112);
        inlay.Ring(nexus,24.98f,25.19f,Brass,112);
        for(int i=0;i<16;i++)
        {
            var spoke=Dial((i+.5f)*Mathf.PI/8);
            inlay.Band(nexus+spoke*14.84f,nexus+spoke*24.15f,.20f,Brass);
            var leaf=nexus+spoke*24.3f;
            inlay.Lozenge(leaf,spoke,1.23f,.48f,Brass,Lift+.009f);
            inlay.Lozenge(leaf,spoke,.77f,.23f,Highlight,Lift+.018f);
        }
        // The gate towers lie on one circular wall. Recover its center
        // from the symmetric side gate and the central one for either team.
        var centerGate=gates[0].point;
        foreach(var g in gates)
            if(Mathf.Abs(Vector2.Dot(g.point-nexus,Left(forward)))<.5f)centerGate=g.point;
        var flank=gates[0].point;
        foreach(var g in gates)
            if((g.point-centerGate).sqrMagnitude>1)flank=g.point;
        float depth=((flank-nexus).sqrMagnitude-(centerGate-nexus).sqrMagnitude)/
            (2*Vector2.Dot(centerGate-flank,forward));
        var origin=nexus-forward*depth;
        float r=Vector2.Distance(centerGate,origin);
        float start=Mathf.Atan2(forward.y,forward.x)-Mathf.PI*.25f;
        // Round off each end below the side gallery, enclosing the last
        // marble bay instead of leaving three straight, cut-off gold lines.
        const float margin=.034f;
        float sweep=Mathf.PI*.5f+margin*2;
        inlay.Arc(origin,r-13.4f,r-13.03f,start-margin,sweep,Brass,64);
        inlay.Arc(origin,r-12.76f,r-12.56f,start-margin,sweep,Brass,64);
        inlay.Arc(origin,r-5.61f,r-5.29f,start-margin,sweep,Brass,64);
        foreach(int side in new[]{-1,1})
        {
            var radial=Dial(start+Mathf.PI*(.25f+side*.105f));
            inlay.Sun(origin+radial*(r-9.05f),2.83f);
            float edge=start-margin+(side>0?sweep:0);
            var cap=origin+Dial(edge)*(r-9.33f);
            inlay.Arc(cap,3.71f,4.05f,edge,side*Mathf.PI,Brass,24);
            inlay.Arc(cap,3.25f,3.43f,edge,side*Mathf.PI,Brass,24);
            inlay.Sun(cap,1.96f);
        }
        foreach(var gate in gates)Aisle(inlay,nexus,gate,origin,r-13.22f);
    }

    static void Lane(Inlay inlay,List<Vector2> points,bool middle)
    {
        float total=0;
        for(int i=1;i<points.Count;i++)total+=Vector2.Distance(points[i],points[i-1]);
        // Space the small solar dials symmetrically about the midpoint. Keep
        // the ford free for the water-specific details baked by SanctuaryCanal.
        int panels=middle?6:Mathf.Max(2,2*Mathf.RoundToInt(total/78));
        float stride=total/panels;
        float station=0,next=stride;
        for(int i=1;i<points.Count;i++)
        {
            var a=points[i-1]; var b=points[i];
            float length=Vector2.Distance(a,b);
            if(length<.01f)continue;
            var axis=(b-a)/length;
            for(;next<=station+length && next<total-.01f;next+=stride)
            {
                var p=a+axis*(next-station);
                if(middle && p.sqrMagnitude<20*20)continue;
                inlay.Sun(p,middle?3.52f:3.18f);
            }
            station+=length;
        }
    }

    // A crescent on the outside of each bend and paired stones leading
    // towards the exits. Everything follows the walkable terrain triangles.
    static void Flank(Inlay inlay,Point[] route)
    {
        var path=route.Select(p=>new Vector2(p.x,p.z)).ToArray();
        int mid=path.Length/2;
        var center=path[mid];
        var axis=center.normalized;
        float start=Mathf.Atan2(axis.y,axis.x)-Mathf.PI*.62f;
        inlay.Arc(center,1.64f,2.05f,start,Mathf.PI*1.24f,Brass,28);
        inlay.Arc(center,1.31f,1.54f,start,Mathf.PI*1.24f,Ivory,28);
        inlay.Lozenge(center,axis,1.03f,.68f,Blue);
        inlay.Lozenge(center,axis,.71f,.35f,Highlight,Lift+.012f);
        for(int i=2;i<path.Length-2;i++)
        {
            if(i==mid)continue;
            var along=(path[i+1]-path[i-1]).normalized;
            inlay.Lozenge(path[i],along,1.32f,.56f,Ivory);
            inlay.Lozenge(path[i],along,.94f,.29f,Blue,Lift+.012f);
        }
    }

    public static void Bake(ArenaRelief relief,string folder,Material material)
    {
        var art=relief.GetComponentInParent<ArenaArt>();
        if(art==null || art.mapId!="sanctuary-forest-185")return;
        var root=SanctuaryDistricts.Group(relief.transform,"Paving");
        var home=XZ(relief.transform.InverseTransformPoint(art.structures.Find("baseA").position));
        var away=XZ(relief.transform.InverseTransformPoint(art.structures.Find("baseE").position));
        var forward=(away-home).normalized;
        var homeGates=new List<Gate>(); var awayGates=new List<Gate>();
        var towers=new List<Vector2>();
        foreach(Transform marker in art.structures)
            if(marker.name.StartsWith("tower",System.StringComparison.Ordinal))
                towers.Add(XZ(relief.transform.InverseTransformPoint(marker.position)));
        foreach(var lane in art.GetComponentsInChildren<ArenaLane>(true))
        {
            var points=new List<Vector2>();
            foreach(var p in lane.waypoints)
                points.Add(XZ(relief.transform.InverseTransformPoint(lane.transform.TransformPoint(p))));
            if(points.Count<2)continue;
            if((points[0]-home).sqrMagnitude>(points[points.Count-1]-home).sqrMagnitude)points.Reverse();
            int last=points.Count-1;
            homeGates.Add(GateAt(points[0],points[1],towers));
            awayGates.Add(GateAt(points[last],points[last-1],towers));
            var path=new Inlay(relief,towers);
            Lane(path,points,lane.name=="mid");
            path.Save(root,folder,"Inlay-Lane-"+lane.name,material);
        }
        var footings=new Inlay(relief,new List<Vector2>());
        var dawn=new Color32(84,140,156,255);
        var sunset=new Color32(177,108,86,255);
        footings.Foundation(home,true,dawn);
        footings.Foundation(away,true,sunset);
        foreach(var tower in towers)
            footings.Foundation(tower,false,(tower-home).sqrMagnitude<(tower-away).sqrMagnitude?dawn:sunset);
        footings.Save(root,folder,"Inlay-Foundations",material);
        var west=new Inlay(relief,towers); Plaza(west,home,forward,homeGates);
        west.Save(root,folder,"Inlay-Plaza-A",material);
        var east=new Inlay(relief,towers); Plaza(east,away,-forward,awayGates);
        east.Save(root,folder,"Inlay-Plaza-E",material);
        var sanctums=new Inlay(relief,towers);
        // Both guardians have a compact waterside court. Read the exact
        // collider and mouth of each one so the two landings face the river.
        var rules=AshRules.RuleCatalog.Parse(Resources.Load<TextAsset>("Match/Config").text);
        var map=rules.GetMap(art.mapId)["map"];
        foreach(var wall in map["walls23"])
            if(wall["layout185"]?["flank"] is Newtonsoft.Json.Linq.JArray route)
                Flank(sanctums,route.ToObject<Point[]>());
        foreach(var site in map["objectives"])
        {
            var center=new Vector2((float)site["x"],(float)site["z"]);
            var wall=map["walls23"].First(w=>(string)w["layout185"]?["objective"]==(string)site["id"]);
            var gate=map["pitEntrances163"].First(g=>(string)g["wall"]==(string)wall["id"]);
            Vector2 XZPoint(Point p)=>new Vector2(p.x,p.z);
            var outline=wall["points"].ToObject<Point[]>().Select(XZPoint).ToList();
            var anchors=gate["anchors"].ToObject<Point[]>().Select(XZPoint).ToList();
            sanctums.DragonDais(center,PitInnerFace(outline,anchors,center));
        }
        foreach(var camp in map["camps"])
            sanctums.Camp(new Vector2((float)camp["x"],(float)camp["z"]),(float)camp["pitRadius"],(string)camp["kind"]);
        sanctums.Save(root,folder,"Inlay-Boss-Sanctums",material);
    }
}
