using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_STANDALONE_WIN
using Unity.Collections;
#endif

namespace AshLan
{
    // All three appearances share a gameplay id. The trial override is a
    // snapshot property; neither a hero pick nor an art preference grants it.
    internal static class DuelArt220
    {
        internal const string Id="prts-duel149h", Sky="laterano216", Steel="legacy183", Court="sanguine231";
        const string Key="ark-duel-art220";
        internal static string Choice
        {
            get
            {
#if UNITY_STANDALONE_WIN
                var v=PlayerPrefs.GetString(Key,Sky);
                return v==Steel || v==Court?v:Sky;
#else
                return Steel;
#endif
            }
        }
        internal static string Title(string value)=>value==Court?"猩红长廊":value==Steel?"机关直道":"天律长廊";
        internal static string Preview(string value)=>value==Court?"Court254/Minimap":
            value==Steel?"Arenas/"+Id:"SkyCourt220/Minimap";
#if UNITY_STANDALONE_WIN
        internal static void Select(string value)
        {
            if(value!=Sky && value!=Court && value!=Steel)return;
            // Keep this preference local to the preview. Older v1 shared
            // profiles reject unknown fields, invalidating unrelated hotkeys.
            PlayerPrefs.SetString(Key,value);
            PlayerPrefs.Save();
        }
        internal static readonly string[] Choices={Sky,Steel,Court};
#endif
    }

#if UNITY_STANDALONE_WIN
    public sealed partial class Battlefield
    {
        const string SkyPath="SkyCourt220/";
        static readonly string[] SkyTextures={"SkyCourt220/Deck","SkyCourt220/Reeds",
            "SkyCourt220/TerraceA","SkyCourt220/TerraceE"};
        static readonly string[] SkyNames={"星仪石嵌","两侧草丛","青铜泉台","赤陶泉台","月桂花台与圣灯","云下街廓与双圣堂","云海"};
        static readonly VertexAttributeDescriptor[] SkyColored={
            new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
            // Packed normals follow the color in this stream. Unity orders
            // NORMAL before COLOR, so pass them through the first UV channel.
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.SNorm8,4)};
        static readonly VertexAttributeDescriptor[] SkyTextured={
            SkyColored[0],SkyColored[1],SkyColored[2],
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,2)};

        string duelStyle;
        GameObject skyRoom;
        Texture2D skyChart;
        List<UnityEngine.Object> skyOwned;
        bool skyVisible;
        byte[] deckMask;
        const float DeckHalfWidth=29.6f,DeckHalfLength=124.2f;

        // Only the playable deck and its coping cast a fog silhouette.
        // Units and brush visibility are still determined by the snapshot.
        void PrepareDeckMask()
        {
            deckMask=new byte[FogSize*FogSize];
            for(int j=0;j<FogSize;j++)for(int i=0;i<FogSize;i++)
            {
                float x=((i+.5f)*2/FogSize-1)*halfX;
                float z=((j+.5f)*2/FogSize-1)*halfZ;
                float side=Mathf.Abs(z-x)*.70710678f,along=Mathf.Abs(x+z)*.70710678f;
                float beyond=Mathf.Max(side-DeckHalfWidth,along-DeckHalfLength);
                deckMask[j*FogSize+i]=(byte)Mathf.RoundToInt(255f*(1-Mathf.Clamp01(beyond*.46f)));
            }
        }

        internal static void QueueSkyCourt(List<ResourceRequest> requests)
        {
            requests.Add(Resources.LoadAsync<TextAsset>(SkyPath+"Scene"));
            requests.Add(Resources.LoadAsync<Shader>(SkyPath+"Surface"));
            requests.Add(Resources.LoadAsync<Texture2D>(SkyPath+"Sky"));
            requests.Add(Resources.LoadAsync<Texture2D>(SkyPath+"Minimap"));
            foreach(string path in SkyTextures)requests.Add(Resources.LoadAsync<Texture2D>(path));
        }

        static int SkyInt(NativeArray<byte> bytes,int pos)
        {
            return bytes[pos] | bytes[pos+1]<<8 | bytes[pos+2]<<16 | bytes[pos+3]<<24;
        }

        // No colliders, nav data, units, tower spawns or interactables live here.
        // Bake script has already applied the original -45 degree world transform.
        internal void PrepareSkyCourt()
        {
            if(duelStyle!=DuelArt220.Sky || skyRoom)return;
            var data=Resources.Load<TextAsset>(SkyPath+"Scene");
            var shader=Resources.Load<Shader>(SkyPath+"Surface");
            var sky=Resources.Load<Texture2D>(SkyPath+"Sky");
            skyChart=Resources.Load<Texture2D>(SkyPath+"Minimap");
            if(!data || !shader || !shader.isSupported || !sky || !skyChart)
                throw new InvalidOperationException("SkyCourt220 scene missing");
            skyRoom=new GameObject("拉特兰 · 天律长廊");
            skyRoom.SetActive(false);
            skyRoom.transform.SetParent(scene.transform,false);
            skyRoom.transform.localPosition=Vector3.down*.08f;
            skyOwned=new List<UnityEngine.Object>(14);
            PrepareDeckMask();
            void Place(int part,Mesh mesh)
            {
                var layer=new GameObject(SkyNames[part]);
                layer.transform.SetParent(skyRoom.transform,false);
                var mat=new Material(shader){name=layer.name};
                skyOwned.Add(mat);
                mat.SetFloat("_Part",part);
                if(part<4)
                {
                    var tex=Resources.Load<Texture2D>(SkyTextures[part]);
                    if(!tex)throw new InvalidOperationException(SkyTextures[part]+" missing");
                    mat.mainTexture=tex;
                }
                if(part>=5)mat.SetTexture("_Clouds",sky);
                layer.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=layer.AddComponent<MeshRenderer>();
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                renderer.lightProbeUsage=LightProbeUsage.Off;
                renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
                renderer.sharedMaterial=mat;
            }
            // The bytes are borrowed from a live TextAsset and copied straight
            // to Unity's buffers. Never retain or Dispose this borrowed view.
            var bytes=data.GetData<byte>();
            int at=0;
            for(int part=0;part<6;part++)
            {
                if(bytes.Length-at<12 || SkyInt(bytes,at)!=part)
                    throw new InvalidOperationException("Bad sky layer header");
                int n=SkyInt(bytes,at+4),indices=SkyInt(bytes,at+8);
                at+=12;
                int stride=part<4?28:20;
                if(n<3 || indices<3 || indices%3!=0 || (long)n*stride+(long)indices*4>bytes.Length-at)
                    throw new InvalidOperationException("Bad sky layer size");
                var mesh=new Mesh{name=SkyNames[part]};
                skyOwned.Add(mesh);
                mesh.SetVertexBufferParams(n,part<4?SkyTextured:SkyColored);
                mesh.SetVertexBufferData(bytes,at,0,n*stride);
                at+=n*stride;
                mesh.SetIndexBufferParams(indices,IndexFormat.UInt32);
                mesh.SetIndexBufferData(bytes,at,0,indices*4);
                at+=indices*4;
                mesh.subMeshCount=1;
                mesh.SetSubMesh(0,new SubMeshDescriptor(0,indices,MeshTopology.Triangles));
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                Place(part,mesh);
            }
            if(at!=bytes.Length)throw new InvalidOperationException("Extra sky layer data");
            var backing=new Mesh{name=SkyNames[6]};
            skyOwned.Add(backing);
            backing.vertices=new[]{new Vector3(-640,-37,-640),new Vector3(640,-37,-640),
                new Vector3(640,-37,640),new Vector3(-640,-37,640)};
            backing.triangles=new[]{0,1,2,0,2,3};
            backing.UploadMeshData(true);
            Place(6,backing);
        }

        void SyncSkyCourt(bool showRed)
        {
            bool enabled=duelStyle==DuelArt220.Sky && !showRed;
            if(enabled==skyVisible)return;
            if(enabled && !skyRoom)PrepareSkyCourt();
            skyVisible=enabled;
            skyRoom.SetActive(enabled);
            // Keep the entire bilinear footprint inside the diagonal deck.
            // The sky beyond the coping is intentionally transparent in the mask.
            float inset=1.41421356f*(halfX+halfZ)/FogSize;
            atmosphere?.SetDeckBounds(enabled ? DeckHalfWidth-inset : 0,enabled ? DeckHalfLength-inset : 0);
            ordinaryGround.enabled=!showRed && !enabled;
            var horizon=scene.transform.Find("Distant water");
            if(horizon)horizon.gameObject.SetActive(ordinaryGround.enabled);
            minimapDirty=true;
        }

        void DisposeSkyCourt()
        {
            if(skyOwned==null)return;
            foreach(var resource in skyOwned)DestroyOwned(resource);
            skyOwned.Clear();
        }
    }
#endif
}
