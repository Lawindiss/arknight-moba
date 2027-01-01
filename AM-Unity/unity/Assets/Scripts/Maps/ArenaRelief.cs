using UnityEngine;

namespace AshLan
{
    public sealed class ArenaRelief : MonoBehaviour
    {
        public TextAsset heights;
        public Texture2D surface;
        public float halfX, halfZ;
        public MeshCollider[] tiles;
        byte[] samples;
        int side;
        float heightScale=1;

        // Same authored samples and collision triangles in larger world units.
        public void ScaleTerrain(float factor)
        {
            halfX*=factor;
            halfZ*=factor;
            heightScale*=factor;
            groundBounds=null;
        }

        public float Height(float x, float z)
        {
            if (samples == null)
            {
                samples = heights.bytes;
                side = Mathf.RoundToInt(Mathf.Sqrt(samples.Length / 2));
            }
            float gx = Mathf.Clamp01((x / halfX + 1) * .5f) * (side - 1);
            float gz = Mathf.Clamp01((z / halfZ + 1) * .5f) * (side - 1);
            int i = Mathf.Min((int)gx, side - 2), j = Mathf.Min((int)gz, side - 2);
            float u = gx - i, v = gz - j;
            int a = j * side + i;
            // Match the triangles in the rendered and picked mesh, including their shared diagonal.
            return u + v <= 1 ? Sample(a) * (1-u-v) + Sample(a+1)*u + Sample(a+side)*v :
                Sample(a+side+1)*(u+v-1) + Sample(a+1)*(1-v) + Sample(a+side)*(1-u);
        }

        float Sample(int i) => (short)(samples[2*i] | samples[2*i+1] << 8) * .01f * heightScale;

        // In a match the ground never moves. Cache world bounds on the first
        // pick, after the asynchronous deployment has activated its colliders.
        // Leave the editor's movable prefab and painting tools uncached.
        struct TileBounds { public Vector3 min,max; }
        TileBounds[] groundBounds;
        bool staticGround;
        float bottom,top;

        void CacheGroundBounds()
        {
            if(!gameObject.activeInHierarchy || tiles.Length==0)return;
            foreach(var tile in tiles)
                if(!tile || !tile.enabled || !tile.gameObject.activeInHierarchy)return;
            // A room host can pick in the same frame that the arena is scaled.
            // Sync once before caching bounds so the outer lanes and spawns stay clickable.
            if(heightScale!=1)Physics.SyncTransforms();
            var bounds=new TileBounds[tiles.Length];
            bottom=float.PositiveInfinity;
            top=float.NegativeInfinity;
            for(int i=0;i<tiles.Length;i++)
            {
                var b=tiles[i].bounds;
                b.Expand(.02f);
                bounds[i]=new TileBounds{min=b.min,max=b.max};
                bottom=Mathf.Min(bottom,b.min.y);
                top=Mathf.Max(top,b.max.y);
            }
            groundBounds=bounds;
        }

        public bool Pick(Ray ray, out Vector3 position)
        {
            if(staticGround && groundBounds==null)CacheGroundBounds();
            // Clip the ray to the terrain's vertical range. Test all tiles
            // touched by this interval so seams and oblique rays stay exact.
            bool filter=groundBounds!=null && Mathf.Abs(ray.direction.y)>.001f;
            Vector3 lo=default,hi=default;
            if(filter)
            {
                var a=ray.GetPoint((top-ray.origin.y)/ray.direction.y);
                var b=ray.GetPoint((bottom-ray.origin.y)/ray.direction.y);
                lo=Vector3.Min(a,b);
                hi=Vector3.Max(a,b);
            }
            float closest = float.PositiveInfinity;
            position = default;
            for(int i=0;i<tiles.Length;i++)
            {
                if(filter)
                {
                    var b=groundBounds[i];
                    if(b.min.x>hi.x || b.max.x<lo.x || b.min.z>hi.z || b.max.z<lo.z)continue;
                }
                var tile=tiles[i];
                if (tile != null && tile.Raycast(ray, out var hit, closest))
                {
                    closest = hit.distance;
                    position = hit.point;
                }
            }
            return !float.IsInfinity(closest);
        }

        Material palette, ink;

        void OnDestroy() => ReleaseFog();

        // Also called explicitly by Battlefield.Dispose. In edit-mode tests
        // Unity does not run MonoBehaviour callbacks on every transient clone.
        internal void ReleaseFog()
        {
            staticGround=false;
            groundBounds=null;
            if (ink!=null) Battlefield.DestroyOwned(ink);
            ink=null;
            palette=null;
        }

        internal void UseLegacyTowerSurface(string mapId)
        {
            var previous=Resources.Load<Texture2D>("Legacy/"+mapId+"-towers");
            if(previous==null)return;
            surface=previous;
            var rings=transform.Find("Paving/Inlay-Foundations");
            if(rings!=null)rings.gameObject.SetActive(false);
            var properties=new MaterialPropertyBlock();
            foreach(var tile in tiles)
            {
                var renderer=tile.GetComponent<MeshRenderer>();
                renderer.GetPropertyBlock(properties);
                properties.SetTexture("_MainTex",surface);
                renderer.SetPropertyBlock(properties);
            }
        }

        // These arcade footprints now carry the broken chapels and eroded banks.
        public static bool RebuiltCourt(string label)
        {
            if(label.Length<17 || !label.StartsWith("Court-sr-wall-",System.StringComparison.Ordinal) ||
                !int.TryParse(label.Substring(14,3),out int id))return false;
            switch(id)
            {
                case 100: case 104: case 107: case 109: case 110: case 112:
                case 113: case 114: case 115: case 200: case 201: case 204:
                case 206: case 207: case 208: case 209: case 212: case 213:
                case 214: case 215:return true;
                default:return false;
            }
        }

        public static bool ReplacedMasonry(string name)
        {
            switch(name){
                case "Dawn Nave": case "Dawn Transept": case "Dawn Sun arcade":
                case "Vespers Nave": case "Vespers Transept": case "Vespers Sun arcade":
                case "Inlay-Foundations":return true;
            }
            return false;
        }

        // The shared battlefield also serves recordings. Hide only the old
        // meshes on the live clone and use the same filter for baked shadows.
        public static bool RetiredScenery(MapData map,string label,Vector3 position)
        {
            if(!map.OpenSanctuary)return false;
            if(label.StartsWith("Citrus-",System.StringComparison.Ordinal) ||
               label.StartsWith("Orchards-",System.StringComparison.Ordinal))return true;
            if(label.Length>=17 && label.StartsWith("Court-sr-wall-",System.StringComparison.Ordinal))
            {
                string id=label.Substring(6,11);
                foreach(var wall in map.walls23)
                    if(wall.id==id)return wall.kind=="arcade";
                return true;
            }
            if(!label.StartsWith("Olive-",System.StringComparison.Ordinal))return false;
            foreach(var wall in map.walls23)
            {
                var a=wall.points[wall.points.Length-1];
                bool inside=false;
                foreach(var b in wall.points)
                {
                    if((a.z>position.z)!=(b.z>position.z) &&
                        position.x<a.x+(b.x-a.x)*(position.z-a.z)/(b.z-a.z))inside=!inside;
                    a=b;
                }
                if(inside)return false;
            }
            return true;
        }

        public void BindFog(Texture2D fog,MapData map)
        {
            staticGround=true;
            bool wideMid=map.WideMid,tideworks=map.Tideworks;
            // Keep object-space stonework and individual frustum culling. Putting
            // the fog texture in a renderer override would split every instance.
            var extent=new Vector4(halfX,halfZ,heightScale,wideMid?1:0);
            var lighting=wideMid?Resources.Load<Texture2D>(map.DistrictPath+"/ArcadeLight"):null;
            var land=tideworks?Resources.Load<Texture2D>(map.DistrictPath+"/Land"):null;
            var courts=map.OpenSanctuary?Resources.Load<Texture2D>(map.DistrictPath+"/CourtField"):null;
            var courses=map.OpenSanctuary?Resources.Load<Texture2D>(map.DistrictPath+"/Courses"):null;
            var properties = new MaterialPropertyBlock();
            foreach (var renderer in GetComponentsInChildren<MeshRenderer>(true))
            {
                // The old ford is covered by the new bridge. Keep the original
                // tower footings circular and only set back the shore foliage.
                Vector4 localExtent=extent;
                if(wideMid)
                {
                    string label=renderer.name;
                    if(tideworks && (ReplacedMasonry(label) || RebuiltCourt(label) || RetiredScenery(map,label,renderer.transform.position) ||
                        label.StartsWith("Inlay-Plaza-",System.StringComparison.Ordinal) || label.StartsWith("Inlay-Lane-",System.StringComparison.Ordinal)))
                    { renderer.enabled=false;continue; }
                    if(label=="Shallow-Ford"){renderer.enabled=false;continue;}
                    if(label=="Inlay-Foundations" || label=="Standing" || label=="Ruin")localExtent.w=2;
                    else if(label.StartsWith("Riverbanks-",System.StringComparison.Ordinal))localExtent.w=3;
                }
                var material=renderer.sharedMaterial;
                if (localExtent.w<=1 && SystemInfo.supportsInstancing && material!=null && material.enableInstancing &&
                    material.shader.name=="Ash/City enamel and limestone" && !renderer.HasPropertyBlock())
                {
                    if (ink==null)
                    {
                        palette=material;
                        ink=new Material(palette) { hideFlags=HideFlags.DontSave };
                    }
                    if (material==palette || material==ink)
                    {
                        renderer.sharedMaterial=ink;
                        continue;
                    }
                }
                renderer.GetPropertyBlock(properties);
                if(courts!=null && renderer.name.StartsWith("Ground-",System.StringComparison.Ordinal))
                {
                    properties.SetTexture("_CourtField",courts);
                    properties.SetTexture("_Courses",courses);
                }
                if(land!=null)
                {
                    properties.SetFloat("_Tideworks",1);
                    properties.SetTexture("_District",land);
                }
                if(lighting!=null)properties.SetTexture("_ArcadeLight",lighting);
                // Ground must remain opaque behind the dithered scenery.
                bool ground=renderer.name.StartsWith("Ground-",System.StringComparison.Ordinal) ||
                    renderer.name=="Server surface" || renderer.GetComponent<MeshCollider>()!=null;
                properties.SetFloat("_Scenery",ground?0:1);
                properties.SetTexture("_Vision", fog);
                properties.SetVector("_Extent",localExtent);
                properties.SetFloat("_FogEnabled", 1f);
                renderer.SetPropertyBlock(properties);
            }
            if (ink!=null)
            {
                if(land!=null){ink.SetFloat("_Tideworks",1);ink.SetTexture("_District",land);}
                if(lighting!=null)ink.SetTexture("_ArcadeLight",lighting);
                ink.SetTexture("_Vision",fog);
                ink.SetVector("_Extent",extent);
                ink.SetFloat("_FogEnabled",1f);
            }
        }
    }
}
