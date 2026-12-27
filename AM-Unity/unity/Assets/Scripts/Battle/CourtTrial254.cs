using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshLan
{
    [Serializable] public class CourtTrialMarker { public int version; }
    public partial class Snapshot { public CourtTrialMarker dukeChests234; }
    public partial class Unit { public string dukeWave234; public bool dukePool234; }

    public sealed partial class Battlefield
    {
        SpriteRenderer ordinaryGround;
        GameObject courtRoom, poolTower, poolStanding, poolRuin;
        Transform poolRotor,poolCrystal;
        Texture2D courtChart;
        bool PoolVisible(Unit u)=>courtVisible && u.dukePool234 && u.kind=="tower" && u.team=="E";
        List<UnityEngine.Object> courtOwned;
        bool courtVisible;

        static string TrialArt(Unit u)
        {
            if(u.kind=="trialChest" && u.id!=null && u.id.StartsWith("duke-trial-chest-",StringComparison.Ordinal))
                return "Units/dukeChest234";
            if(u.kind!="minion" || u.team!="E")return null;
            if(u.dukeWave234=="touch")return "Units/dukeTouch234";
            if(u.dukeWave234=="gift")return "Units/dukeGift234";
            return null;
        }

        void SyncCourt(Snapshot view)
        {
            bool show=artMap=="prts-duel149h" && view.dukeChests234?.version==1;
#if UNITY_STANDALONE_WIN
            show|=duelStyle==DuelArt220.Court;
#endif
            if(show!=courtVisible)
            {
                if(show && !courtRoom)LoadCourt();
                courtVisible=show;
                ordinaryGround.enabled=!show;
                var horizon=scene.transform.Find("Distant water");
                if(horizon)horizon.gameObject.SetActive(!show);
                courtRoom.SetActive(show);
                poolTower.SetActive(false);
                minimapDirty=true;
            }
#if UNITY_STANDALONE_WIN
            SyncSkyCourt(show);
#endif
            if(show)
            {
                poolRotor.localRotation=Quaternion.Euler(0,-view.time*46,0);
                if(poolCrystal)poolCrystal.localPosition=Vector3.up*(.18f*Mathf.Sin(view.time*46*Mathf.Deg2Rad*3.8f));
            }
        }

        Actor SpawnPool(Unit u,string art)
        {
            poolTower.name=u.id;
            poolTower.transform.position=new Vector3(u.x,Height(u.x,u.z),u.z);
            return new Actor{art=art,root=poolTower,standing=poolStanding,ruin=poolRuin,towerHeight=7,
                spawnVersion=u.spawnVersion163};
        }

        void LoadCourt()
        {
            GameObject Child(string name,Transform parent)
            {
                var child=new GameObject(name);
                child.transform.SetParent(parent,false);
                return child;
            }
            courtRoom=Child("猩红长廊",scene.transform);
            courtRoom.transform.localPosition=Vector3.down*.08f;
            poolTower=Child("血池防御塔",scene.transform);
            poolStanding=Child("Standing",poolTower.transform);
            poolRuin=Child("Ruin",poolTower.transform);
            poolRotor=Child("Blood core",poolStanding.transform).transform;
            courtOwned=new List<UnityEngine.Object>();
            courtChart=Resources.Load<Texture2D>("Court254/Minimap");
            var shader=Resources.Load<Shader>("Court254/Surface");
            var bytes=Resources.Load<TextAsset>("Court254/Scene").bytes;
            using(var r=new BinaryReader(new MemoryStream(bytes,false)))
            {
                while(r.BaseStream.Position<bytes.Length)
                {
                    int group=r.ReadInt32(),count=r.ReadInt32(),texture=r.ReadInt32();
                    var parent=group==0?courtRoom.transform:group==1?poolStanding.transform:poolRotor;
                    var node=Child("Court layer "+courtOwned.Count,parent);
                    var mesh=new Mesh{name=node.name};
                    courtOwned.Add(mesh);
                    mesh.indexFormat=count>=65536?IndexFormat.UInt32:IndexFormat.UInt16;
                    mesh.SetVertexBufferParams(count,new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                        new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
                        new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
                    mesh.SetVertexBufferData(bytes,(int)r.BaseStream.Position,0,count*24);
                    r.BaseStream.Position+=count*24;
                    int[] indices=new int[count];for(int i=0;i<count;i++)indices[i]=i;
                    mesh.triangles=indices;
                    mesh.RecalculateBounds();
                    if(group==2 && mesh.bounds.center.y>3)poolCrystal=node.transform;
                    mesh.UploadMeshData(true);
                    node.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var mat=new Material(shader);
                    courtOwned.Add(mat);
                    if(texture>=0)mat.mainTexture=Resources.Load<Texture2D>("Court254/Layer"+texture);
                    node.AddComponent<MeshRenderer>().sharedMaterial=mat;
                }
            }
        }

        void DisposeCourt()
        {
            if(courtOwned==null)return;
            foreach(var resource in courtOwned)DestroyOwned(resource);
            courtOwned.Clear();
        }
    }
}