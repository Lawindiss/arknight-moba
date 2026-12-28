using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        internal bool HeroesOnly { get; set; }
        internal string HoveredEnemy { get; private set; }
        MeshRenderer hoverRenderer;
        Material hoverMaterial;
        MeshRenderer highlightedStructure;
        readonly MaterialPropertyBlock structureTint=new MaterialPropertyBlock();
        static readonly int StructureHover=Shader.PropertyToID("_DefenceHover");

        void HighlightStructure(MeshRenderer mesh)
        {
            if(highlightedStructure==mesh)return;
            void Tint(MeshRenderer renderer,float amount)
            {
                renderer.GetPropertyBlock(structureTint);
                structureTint.SetFloat(StructureHover,amount);
                renderer.SetPropertyBlock(structureTint);
#if UNITY_STANDALONE_WIN
                var parent=renderer.transform.parent;
                if(parent && spireSites.TryGetValue(parent.gameObject,out var site) && site.guard!=null)
                {
                    var armour=site.guard.armour;
                    armour.GetPropertyBlock(structureTint);
                    structureTint.SetFloat(StructureHover,amount);
                    armour.SetPropertyBlock(structureTint);
                }
#endif
            }
            if(highlightedStructure!=null)Tint(highlightedStructure,0);
            highlightedStructure=mesh;
            if(mesh!=null)Tint(mesh,1);
        }
        static readonly int HoverFrame=Shader.PropertyToID("_Frame");
        static readonly int HoverWidth=Shader.PropertyToID("_Width");

        static bool EnemyTarget(Unit unit,string team,bool heroesOnly)
        {
            if(unit.team==team || unit.VisualCompanion || unit.chess23 || unit.kind=="support1512" || unit.protectedObjective)return false;
            if(heroesOnly)return unit.kind=="hero" && unit.team!="N";
            return unit.team!="N" || NeutralMotion.IsNeutral(unit);
        }

        internal void ClearHover()
        {
            HighlightStructure(null);
            HoveredEnemy=null;
            if(hoverRenderer!=null)hoverRenderer.enabled=false;
        }

        // One reusable quad samples only the current frame. Its screen-space
        // border stays the same width when an animation changes scale.
        internal void HoverEnemy(Rect area,Vector2 cursor,string team)
        {
            var unit=PickTarget(area,cursor,team,false,true);
            if(unit==null || !actors.TryGetValue(unit.id,out var actor)){ClearHover();return;}
            if(actor.standing!=null){
                if(hoverRenderer!=null)hoverRenderer.enabled=false;
#if UNITY_STANDALONE_WIN
                HighlightStructure(spireSites.TryGetValue(actor.root,out var spire)
                    ?spire.target:actor.standing.GetComponent<MeshRenderer>());
#else
                HighlightStructure(actor.standing.GetComponent<MeshRenderer>());
#endif
                HoveredEnemy=unit.id;
                return;
            }
            HighlightStructure(null);
            if(actor.image==null || !actor.image.enabled || actor.image.sprite==null)
            { ClearHover();return; }
            if(hoverRenderer==null)
            {
                var go=new GameObject("Hovered enemy");
                go.transform.SetParent(scene.transform,false);
                go.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                hoverRenderer=go.AddComponent<MeshRenderer>();
                hoverRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                hoverRenderer.receiveShadows=false;
                hoverMaterial=new Material(Resources.Load<Shader>("HoverOutline"));
                hoverRenderer.sharedMaterial=hoverMaterial;
            }
            var source=actor.image;
            var sprite=source.sprite;
            var tex=sprite.texture;
            var rect=sprite.rect;
            float sx=(source.flipX?-1f:1f)/sprite.pixelsPerUnit;
            float sy=(source.flipY?-1f:1f)/sprite.pixelsPerUnit;
            var offset=rect.size*.5f-sprite.pivot;
            var tr=source.transform;
            var face=hoverRenderer.transform;
            face.SetPositionAndRotation(tr.TransformPoint(new Vector3(offset.x*sx,offset.y*sy,0)),tr.rotation);
            face.localScale=new Vector3(rect.width*sx*tr.lossyScale.x,rect.height*sy*tr.lossyScale.y,1);
            hoverMaterial.mainTexture=tex;
            hoverMaterial.SetVector(HoverFrame,new Vector4(rect.x/tex.width,rect.y/tex.height,rect.width/tex.width,rect.height/tex.height));
            hoverMaterial.SetFloat(HoverWidth,Mathf.Clamp(camera.pixelHeight/260f,2.7f,6));
            hoverRenderer.sortingLayerID=source.sortingLayerID;
            hoverRenderer.sortingOrder=source.sortingOrder+1;
            hoverRenderer.enabled=true;
            HoveredEnemy=unit.id;
        }
    }

    public sealed partial class LanClient
    {
        void UpdateEnemyHover()
        {
            if(battlefield==null)return;
            var area=DesktopBattleArea(out var cursor);
            bool active=!Application.isMobilePlatform && Application.isFocused && BattlePointerReady && !dockMenu;
#if UNITY_STANDALONE_WIN
            if(smokeHoverPoint.HasValue){cursor=smokeHoverPoint.Value;active=true;battlefield.HeroesOnly=smokeHeroesOnly;}
#endif
            if(active && aiming!="skill" && aiming!="summon" && WorldInput(area,cursor) && !BattleMini(area).Contains(cursor))
                battlefield.HoverEnemy(area,cursor,options.team);
            else battlefield.ClearHover();
        }
    }
}
