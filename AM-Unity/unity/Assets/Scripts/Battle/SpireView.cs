#if UNITY_STANDALONE_WIN
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Part=AshLan.SpireMesh.Part;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        // Leave the site, life-state callbacks, plate, targeting and simulation alone.
        // Each replacement reuses the authored renderers, including their fog blocks.
        readonly Dictionary<int,Mesh> spireMeshes=new Dictionary<int,Mesh>();
        readonly Dictionary<GameObject,SpireSite> spireSites=new Dictionary<GameObject,SpireSite>();
        Material spireMaterial;
        static readonly int SpireClock=Shader.PropertyToID("_BattleClock");
        sealed class SpireSite
        {
            public GameObject standing,ruin;
            public SpriteRenderer sprite,shadow;
            public MeshRenderer target;
            public Watchman guard;
            public Part previous;
            public readonly List<SpireBinding> layers=new List<SpireBinding>(4);
            public void Apply(bool modern,Material palette,Mesh priorSpire=null)
            {
                if(guard!=null)
                {
                    guard.armour.enabled=modern;
                    if(sprite)sprite.enabled=false;
                    var foundation=layers[0];
                    foundation.filter.sharedMesh=modern?foundation.current:priorSpire;
                    foundation.renderer.sharedMaterial=palette;
                    foundation.renderer.enabled=true;
                    var rubble=layers[1];
                    rubble.filter.sharedMesh=rubble.current;
                    rubble.renderer.sharedMaterial=palette;
                    rubble.renderer.enabled=true;
                    return;
                }
                if(sprite)sprite.enabled=!modern;
                if(shadow)shadow.enabled=modern;
                foreach(var part in layers)
                {
                    part.filter.sharedMesh=modern?part.current:part.original;
                    part.renderer.sharedMaterial=modern?palette:part.material;
                    part.renderer.enabled=modern || part.original;
                }
            }
        }
        sealed class SpireBinding
        {
            public MeshFilter filter;
            public MeshRenderer renderer;
            public Mesh current,original;
            public Material material;
        }

        Mesh SpireGeometry(Part part,bool blue)
        {
            int key=(int)part*2+(blue?1:0);
            if(!spireMeshes.TryGetValue(key,out var mesh))
                spireMeshes[key]=mesh=SpireMesh.Make(blue,part);
            return mesh;
        }

        void DressSpire(Actor a,Unit u)
        {
            if(a.towerHeight<=0 || (!a.standing && !a.image))return;
            if(spireSites.TryGetValue(a.root,out var existing))
            {
                a.standing=existing.standing;a.ruin=existing.ruin;
                return;
            }
            if(!spireMaterial)
            {
                var shader=Resources.Load<Shader>("Spire");
                if(!shader || !shader.isSupported)return;
                spireMaterial=new Material(shader){name="Defences / shared"};
                spireMaterial.SetTexture("_Vision",fog);
                spireMaterial.SetVector("_Extent",new Vector4(halfX,halfZ,0,0));
            }
            bool blue=u.team=="A";
            bool pool=PoolVisible(u);
            var site=new SpireSite{sprite=a.image};
            GameObject Marker(string label)
            {
                var obj=new GameObject(label);
                obj.transform.SetParent(a.root.transform,false);
                obj.transform.rotation=Quaternion.identity;
                obj.transform.localScale=Vector3.one/a.root.transform.lossyScale.x;
                return obj;
            }
            void Bind(GameObject obj,Part part)
            {
                var renderer=obj.GetComponent<MeshRenderer>();
                if(!renderer)
                {
                    obj.AddComponent<MeshFilter>();
                    renderer=obj.AddComponent<MeshRenderer>();
                    renderer.shadowCastingMode=ShadowCastingMode.Off;
                    renderer.receiveShadows=false;
                }
                var filter=obj.GetComponent<MeshFilter>();
                site.layers.Add(new SpireBinding{renderer=renderer,filter=filter,original=filter.sharedMesh,
                    material=renderer.sharedMaterial,current=SpireGeometry(part,blue)});
                if(part==Part.Basin || obj==a.standing)site.target=renderer;
            }
            if(!a.standing)
            {
                // In the legacy sprite maps the parent is already camera-aligned.
                a.standing=Marker("Standing");
                a.ruin=Marker("Ruin");
            }
            if(pool)
            {
                foreach(var layer in a.standing.GetComponentsInChildren<MeshRenderer>(true))
                    Bind(layer.gameObject,layer.transform==poolCrystal?Part.Heart:
                        layer.transform.IsChildOf(poolRotor)?Part.Current:Part.Basin);
                Bind(a.ruin,Part.Dry);
            }
            else
            {
                bool crown=defences!=null && (u.id=="towerA6" || u.id=="towerA7" || u.id=="towerE6" || u.id=="towerE7");
                var previous=crown?Part.Crown:u.inner?Part.Inner:Part.Gate;
                site.guard=AddWatchman(a.standing.transform,blue);
                Bind(a.standing,site.guard==null?previous:crown?Part.Citadel:u.inner?Part.Bastion:Part.Plinth);
                if(site.guard!=null)site.previous=previous;
                Bind(a.ruin,Part.Fallen);
            }
            site.standing=a.standing;site.ruin=a.ruin;
            var shadow=HeroShadow(a.standing.transform);
            shadow.transform.rotation=Quaternion.Euler(90,0,0);
            shadow.transform.localScale=new Vector3(2.54f,4.8f,1)/a.standing.transform.lossyScale.x;
            shadow.transform.position=a.root.transform.position+new Vector3(.82f,.115f,.55f);
            shadow.sortingOrder=-100;
            site.shadow=shadow;
            spireSites.Add(a.root,site);
            site.Apply(true,spireMaterial);
        }

        internal bool ToggleTowerArtPreview(bool modern)
        {
            ClearHover();
            foreach(var site in spireSites.Values)
            {
                if(site.guard==null)continue;
                site.Apply(modern,spireMaterial,modern?null:SpireGeometry(site.previous,site.guard.idle<0));
            }
            return spireSites.Count>0;
        }

        void ReleaseSpires()
        {
            ReleaseWatchmen();
            if(spireMaterial)DestroyOwned(spireMaterial);
            foreach(var mesh in spireMeshes.Values)DestroyOwned(mesh);
            spireMeshes.Clear();spireSites.Clear();
        }
    }
}
#endif
