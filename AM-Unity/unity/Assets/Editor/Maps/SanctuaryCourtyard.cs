using System.Collections.Generic;
using AshLan;
using UnityEngine;

// Individual planting beds sit inside the existing walled islands. They are
// combined by quadrant so the follow camera can cull the other districts.
internal static class SanctuaryCourtyard
{
    static Color Tint(byte r,byte g,byte b) => new Color32(r,g,b,255);
    static Vector3 Up(float h) => Vector3.up*h;
    static Vector3 Ray(float a,float r) => new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);

    static void Plant(CityPropMesh m,Vector3 p,float r,int seed)
    {
        var ivory=Tint(247,237,207);
        var gold=Tint(200,154,74);
        var laurel=Tint(45,88,69);
        m.Frustum(p-Up(.24f),r*.92f,r,.47f,Tint(174,166,146),8);
        m.Frustum(p+Up(.23f),r,r,.1f,gold,8);
        m.Frustum(p+Up(.33f),r,r*.92f,.15f,ivory,8);
        m.Frustum(p+Up(.48f),r*.82f,r*.78f,.1f,laurel,8);
        bool citrus=r>1.75f && seed%4!=1;
        var flower=seed%3==0 ? Tint(249,183,83) : seed%3==1 ? Tint(217,82,81) : Tint(252,228,184);
        for(int i=0;i<8;i++)
        {
            float a=seed+i*Mathf.PI/4;
            var foot=p+Ray(a,r*.55f)+Up(.60f);
            m.Ball(foot,new Vector3(.32f,.26f,.32f)*r,
                i%2==0?Tint(72,113,66):Tint(103,141,75),5,3);
            if(citrus && i%2==0) continue;
            for(int j=0;j<3;j++)
            {
                var q=foot+Up(.23f*r)+Ray(a+j*2.1f,.13f*r);
                var side=Ray(a+j*2,.12f*r);
                var end=Vector3.Cross(Vector3.up,side);
                m.Quad(q-side,q+end,q+side,q-end,j==0?ivory:flower);
                m.Tri(q-side,q+Up(.13f*r),q+side,flower);
            }
        }
        if(citrus)
        {
            m.Frustum(p+Up(.48f),.19f,.12f,1.95f,Tint(113,72,48),6);
            var crown=p+Up(2.55f);
            m.Ball(crown,new Vector3(.71f,.5f,.71f)*r,laurel,7,4);
            for(int i=0;i<6;i++)
            {
                float a=seed+i*2.4f;
                var bud=crown+Ray(a,r*(i==5?.09f:.48f))+Up((i==5?.44f:i%2*.15f)*r);
                m.Ball(bud,new Vector3(.48f,.39f,.48f)*r,
                    i%2==0?Tint(75,124,62):Tint(122,147,57),6,3);
                for(int j=0;j<2;j++)
                {
                    var fruit=bud+Ray(a+j*1.68f,r*.34f)+Up(r*.27f);
                    m.Ball(fruit,Vector3.one*.178f,j==0?Tint(246,138,30):Tint(255,187,51),5,2);
                }
            }
        }
        else if(r>1.2f)
        {
            float h=Mathf.Min(4.5f,1.8f+1.2f*r);
            var start=p+Up(.75f);
            m.Frustum(start,.29f*r,.40f*r,h*.39f,Tint(34,74,65),7);
            m.Frustum(start+Up(h*.29f),.43f*r,.24f*r,h*.46f,Tint(45,97,77),7);
            m.Frustum(start+Up(h*.61f),.32f*r,0,h*.39f,Tint(80,122,77),7);
        }
    }

    static Vector2[] Read(Newtonsoft.Json.Linq.JToken points) =>
        System.Array.ConvertAll(points.ToObject<Point[]>(),p=>new Vector2(p.x,p.z));

    // A wall spine comes from the same blueprint that supplies its collision hull.
    // Fractions are measured along the curve, including on the mirrored side.
    internal sealed class Court
    {
        internal readonly string id;
        internal readonly bool gate;
        internal readonly Vector2[] rim;
        readonly Vector2[] axis;
        internal readonly float length;

        internal Court(Newtonsoft.Json.Linq.JToken wall,PathLine replacement=null,float scale=1)
        {
            id=(string)wall["id"];
            gate=(string)wall["layout185"]["kind"]=="highground";
            Vector2 Local(Point p)=>new Vector2(p.x,p.z)/scale;
            axis=replacement==null?Read(wall["layout185"]["axis"]):System.Array.ConvertAll(replacement.layout185.axis,Local);
            rim=replacement==null?Read(wall["points"]):System.Array.ConvertAll(replacement.points,Local);
            for(int i=1;i<axis.Length;i++)length+=Vector2.Distance(axis[i-1],axis[i]);
        }

        internal Vector2 At(float fraction)
        {
            float distance=length*fraction;
            for(int i=1;i<axis.Length;i++)
            {
                float span=Vector2.Distance(axis[i-1],axis[i]);
                if(span>0 && distance<=span)return Vector2.Lerp(axis[i-1],axis[i],distance/span);
                distance-=span;
            }
            return axis[axis.Length-1];
        }
    }

    internal sealed class Seating
    {
        internal readonly List<Court> courts=new List<Court>();
        readonly List<Vector3> occupied=new List<Vector3>();
        readonly List<Vector2[]> arcades=new List<Vector2[]>();

        internal Seating(string source,MapData live=null,float scale=1)
        {
            var data=Resources.Load<TextAsset>("Match/TwinMoon");
            var map=Newtonsoft.Json.Linq.JObject.Parse(data.text);
            foreach(var wall in map["walls23"])
            {
                string kind=(string)wall["layout185"]?["kind"];
                if(kind!="jungle" && kind!="highground")continue;
                var current=live==null?null:System.Array.Find(live.walls23,w=>w.id==(string)wall["id"]);
                if(live!=null && current==null)continue;
                var court=new Court(wall,current?.kind=="arcade"?current:null,scale);
                courts.Add(court);
                if(!court.gate)continue;
                // Keep the gate standards clear on both sides of all six entrances.
                Reserve(court.At(0),2.5f);
                Reserve(court.At(1),2.5f);
            }
            // A riverbank can clip the visible colonnade well inside its wall.
            var path=System.IO.Path.Combine(source,"art-source/terrain5v5/sanctuary-forest-185/layout.json");
            var layout=Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(path));
            foreach(var arcade in layout["courts"])arcades.Add(Read(arcade["points"]));
            foreach(var site in CityLandmarkAuthoring.ReadPlan(source,"sanctuary-forest-185").items)
                Reserve(new Vector2(site.x,site.z),site.scale*(site.kind=="RoseChapel"?4.5f:3.3f));
        }

        internal void Reserve(Vector2 p,float radius)=>occupied.Add(new Vector3(p.x,p.y,radius));

        internal bool Clear(Vector2 spot,float radius)
        {
            foreach(var other in occupied)
            {
                float gap=radius+other.z+.45f;
                if((new Vector2(other.x,other.y)-spot).sqrMagnitude<gap*gap)return false;
            }
            return true;
        }

        internal bool Place(Court court,float fraction,float radius,out Vector2 spot)
        {
            spot=court.At(fraction);
            if(!Clear(spot,radius) || !Contains(court.rim,spot,radius+.30f))return false;
            foreach(var arcade in arcades)
            {
                if(!Contains(arcade,spot,radius+.5f))continue;
                Reserve(spot,radius);
                return true;
            }
            return false;
        }

        internal static bool Contains(Vector2[] polygon,Vector2 spot,float margin)
        {
            bool inside=false;
            var a=polygon[polygon.Length-1];
            foreach(var b in polygon)
            {
                var edge=b-a;
                float t=Mathf.Clamp01(Vector2.Dot(spot-a,edge)/Mathf.Max(edge.sqrMagnitude,.00001f));
                if((spot-a-t*edge).sqrMagnitude<margin*margin)return false;
                if((a.y>spot.y)!=(b.y>spot.y) && spot.x<a.x+edge.x*(spot.y-a.y)/edge.y)inside=!inside;
                a=b;
            }
            return inside;
        }
    }

    // Plant both flanks of the single wall spine. Tall crowns stay in the
    // blocked strip. Only groundcover extends down the limestone toe.
    internal static void Grove(ArenaRelief relief,CityPropMesh m,Court court,Seating seats,System.Random r)
    {
        float Range(float a,float b)=>Mathf.Lerp(a,b,(float)r.NextDouble());
        Vector3 Ground(Vector2 p)=>new Vector3(p.x,relief.Height(p.x,p.y),p.y);
        Vector2 Flank(float distance,int sign,float offset)
        {
            float t=Mathf.Clamp01(distance/court.length);
            var d=(court.At(Mathf.Min(1,t+.018f))-court.At(Mathf.Max(0,t-.018f))).normalized;
            return court.At(t)+new Vector2(-d.y,d.x)*(sign*offset);
        }
        // Cluster the spires asymmetrically, keeping intervals of open arcade.
        int flank=r.Next(2)==0?1:-1;
        for(float u=Range(0,3);u<court.length;u+=Range(10.5f,16.4f))
        {
            int trees=r.Next(2,4);
            float height=Range(5.4f,7.65f);
            for(int k=0;k<trees;k++)
            {
                float station=u+(k==2?-1.72f:k*1.91f);
                if(station<0 || station>court.length)continue;
                var p=Flank(station,flank,Range(1.73f,2.08f));
                float h=k==0?height:height*Range(.54f,.81f);
                if(!seats.Clear(p,1.28f) || !Seating.Contains(court.rim,p,1.34f))continue;
                SanctuaryGardens.Cypress(m,r,Ground(p),h);
            }
            flank=-flank;
        }
        foreach(int side in new[]{-1,1})
        {
            for(float u=0;u<=court.length;u+=Range(1.55f,2.87f))
            {
                float density=Mathf.PerlinNoise(u*.125f,13+side*5+court.length*.27f);
                var p=Flank(u,side,Range(1.59f,2.32f));
                if(!seats.Clear(p,.86f) || !Seating.Contains(court.rim,p,.58f))continue;
                bool rock=density<.36f || r.Next(8)==0;
                float size=Range(.79f,1.25f)+density*.64f;
                SanctuaryGardens.Clump(m,r,Ground(p),size,rock,r.Next(4)!=0);
                if(density<.4f && !rock)continue;
                var q=Flank(u+Range(-1.23f,1.23f),side,Range(2.46f,2.99f));
                if(!seats.Clear(q,.56f) || !Seating.Contains(court.rim,q,.35f))continue;
                SanctuaryGardens.Clump(m,r,Ground(q),Range(.57f,1.03f),rock && r.Next(2)==0,true);
            }
        }
        // A loose skirt of tumbled stone softens the squared ends of ruins.
        foreach(float t in new[]{0f,1f})
        {
            var end=court.At(t);
            var ahead=(end-court.At(t==0?.08f:.92f)).normalized;
            for(int i=-2;i<=2;i++)
            {
                var p=end+ahead*Range(1.27f,2.31f)+new Vector2(-ahead.y,ahead.x)*i*.94f;
                if(!seats.Clear(p,.9f) || !Seating.Contains(court.rim,p,.45f))continue;
                SanctuaryGardens.Clump(m,r,Ground(p),Range(.72f,1.22f),r.Next(3)==0,true);
            }
        }
    }

    internal static void Bake(ArenaRelief relief,string folder,Material material,Seating seating)
    {
        var root=SanctuaryDistricts.Group(relief.transform,"Courtyard");
        var promenade=relief.transform.Find("Promenade");
        if(promenade!=null)
            foreach(Transform item in promenade)
            {
                var pos=item.localPosition;
                float radius=item.name.StartsWith("Street-Rotunda-")?3.8f:
                    item.name.StartsWith("Street-Fountain-")?3f:1.4f;
                seating.Reserve(new Vector2(pos.x,pos.z),radius*item.localScale.x);
            }
        var plots=new CityPropMesh[4];
        for(int i=0;i<plots.Length;i++) plots[i]=new CityPropMesh(true);
        int seed=0;
        var rng=new System.Random(3185);
        foreach(var court in seating.courts)
        {
            if(!court.gate)
            {
                var mid=court.At(.5f);
                Grove(relief,plots[(mid.x>0?1:0)+(mid.y>0?2:0)],court,seating,rng);
                continue;
            }
            // Vary the spacing with the actual available length, leaving the
            // short wings to their standards and the gate mouths entirely open.
            if(court.length<10)continue;
            int count=Mathf.RoundToInt(court.length/10f);
            for(int j=0;j<count;j++)
            {
                const float radius=1.92f;
                if(!seating.Place(court,(j+.5f)/count,radius,out var bed))continue;
                var p=new Vector3(bed.x,relief.Height(bed.x,bed.y),bed.y);
                Plant(plots[(p.x>0?1:0)+(p.z>0?2:0)],p,radius,seed++);
            }
        }
        for(int i=0;i<plots.Length;i++)
        {
            string name="Citrus-"+(i>1?"North":"South")+(i%2==0?"West":"East");
            var target=SanctuaryDistricts.Group(root,name);
            SanctuaryDistricts.Write(target.gameObject,plots[i],folder+"/"+name+".asset",material);
        }
    }
}
