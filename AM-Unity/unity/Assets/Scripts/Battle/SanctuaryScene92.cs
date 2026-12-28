#if UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        Material[] sanctuaryMaterials92;
        Texture2D sanctuaryChart92;
        static readonly VertexAttributeDescriptor[] LateranoFormat92={
            new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2)
        };

        // This is called only by the single-player deployment coroutine, before the first public frame.
        // The 30-series fog helper uses the exact same 147.2 world plane. Its web room entry
        // remains untouched. Never attach mesh colliders, tower hulls, map labels or hidden units.
        internal IEnumerator StageSanctuary92(SanctuaryLoad92 resources,Sanctuary92.Geometry geometry)
        {
            if(!Sanctuary92.Review || relief!=null || webRelief30!=null || ordinaryGround==null ||
                fogSprite==null || Mathf.Abs(halfX-147.2f)>.001f || Mathf.Abs(halfZ-147.2f)>.001f)
                throw Sanctuary92.Damaged();
            var root=new GameObject("Laterano 2.5.4");
            root.SetActive(false);
            root.transform.SetParent(scene.transform,false);
            webRelief30=root.AddComponent<ArenaRelief>();
            webRelief30.halfX=halfX;webRelief30.halfZ=halfZ;
            webRelief30.surface=resources.Ink;
            webRelief30.tiles=Array.Empty<MeshCollider>();
            webMeshes30=new List<Mesh>(geometry.parts.Length+1);
            sanctuaryMaterials92=new Material[10];
            for(int i=0;i<sanctuaryMaterials92.Length;i++)
            {
                var mat=new Material(resources.Shader){name="Laterano "+i,hideFlags=HideFlags.DontSave};
                sanctuaryMaterials92[i]=mat;
                mat.SetFloat("_Kind",i);
                mat.SetTexture("_Ink",resources.Ink);
                mat.SetTexture("_MainTex",i>=8?resources.Ink:resources.Maps[i]);
                mat.SetTexture("_Cloud",resources.Cloud);
                mat.SetTexture("_Keep",resources.Keep);
                mat.SetTexture("_WaterField",resources.Field);
            }
            // The actual deck is the original 88-point city outline in the sector buffer.
            // Only the screen-aligned cloud layer extends beyond it. No gameplay geometry.
            var sky=new WebGeometry30();
            float rim=halfX*4;
            sky.Face(new Vector3(-rim,-48,-rim),new Vector3(rim,-48,-rim),
                new Vector3(-rim,-48,rim),new Vector3(rim,-48,rim),Color.white,1,0,1);
            sky.Commit(this,"Laterano clouds",sanctuaryMaterials92[9]);
            yield return null;
            double start=Time.realtimeSinceStartupAsDouble;
            var scratch=new Sanctuary92.Vertex[geometry.maxVertices];
            int tile=0;
            foreach(var part in geometry.parts)
            {
                geometry.CopyVertices(part,scratch);
                UploadSector92(root.transform,scratch,part,tile++);
                if(Time.realtimeSinceStartupAsDouble-start<.003)continue;
                yield return null;
                start=Time.realtimeSinceStartupAsDouble;
            }
            // Transfer the one, existing gameplay fog texture. Hide only the flat fallback sprite
            // that refers to this exact texture, not the other sprites on the battlefield.
            webRelief30.BindFog(fog);
            foreach(var element in scene.GetComponentsInChildren<SpriteRenderer>(true))
                if(element.sprite==fogSprite)element.enabled=false;
            ordinaryGround.enabled=false;
            // Keep the PC follow offset and edge clicks. Web-only clamping shifts both spawn points.
            sanctuaryChart92=resources.Chart;
            root.SetActive(true);
        }

        void UploadSector92(Transform parent,Sanctuary92.Vertex[] vertices,Sanctuary92.Part part,int index)
        {
            var mesh=new Mesh{name="Laterano "+index,hideFlags=HideFlags.DontSave};
            webMeshes30.Add(mesh);
            mesh.SetVertexBufferParams(part.count,LateranoFormat92);
            if(mesh.GetVertexBufferStride(0)!=28)throw Sanctuary92.Damaged();
            mesh.SetVertexBufferData(vertices,0,0,part.count);
            mesh.SetIndexBufferParams(part.indices.Length,IndexFormat.UInt16);
            mesh.SetIndexBufferData(part.indices,0,0,part.indices.Length);
            var v=part.bounds;
            var bounds=new Bounds();
            bounds.SetMinMax(new Vector3(v[0],v[1],v[2]),new Vector3(v[3],v[4],v[5]));
            bounds.Expand(.04f);
            mesh.subMeshCount=1;
            mesh.SetSubMesh(0,new SubMeshDescriptor(0,part.indices.Length,MeshTopology.Triangles)
                {firstVertex=0,vertexCount=part.count,bounds=bounds},MeshUpdateFlags.DontRecalculateBounds);
            mesh.bounds=bounds;
            mesh.UploadMeshData(true);
            var tile=new GameObject(mesh.name);
            tile.transform.SetParent(parent,false);
            tile.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=tile.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=sanctuaryMaterials92[part.kind];
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }

        void ReleaseSanctuary92()
        {
            if(sanctuaryMaterials92==null)return;
            foreach(var material in sanctuaryMaterials92)if(material!=null)DestroyOwned(material);
            sanctuaryMaterials92=null;
            sanctuaryChart92=null;
            // Sector meshes are owned by ReleaseWebRelief30, including cancelled openings.
        }
    }
}
#endif
