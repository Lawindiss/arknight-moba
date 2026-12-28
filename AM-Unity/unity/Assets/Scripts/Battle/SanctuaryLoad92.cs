#if UNITY_STANDALONE_WIN
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace AshLan
{
    internal sealed class SanctuaryLoad92
    {
        readonly ResourceRequest map,scene,shader,ink,chart,field,keep,cloud,legacy;
        readonly ResourceRequest[] surfaces=new ResourceRequest[8];
        internal Task<Sanctuary92.Geometry> Job {get;private set;}
        internal Shader Shader {get;private set;}
        internal Texture2D Ink {get;private set;}
        internal Texture2D Chart {get;private set;}
        internal Texture2D Keep {get;private set;}
        internal Texture2D Cloud {get;private set;}
        internal Texture2D Field {get;private set;}
        internal readonly Texture2D[] Maps=new Texture2D[8];

        internal SanctuaryLoad92(List<ResourceRequest> assets)
        {
            if(!Sanctuary92.Review)throw Sanctuary92.Damaged();
            map=Resources.LoadAsync<TextAsset>(Sanctuary92.Root+"Map");
            scene=Resources.LoadAsync<TextAsset>(Sanctuary92.Root+"Scene");
            shader=Resources.LoadAsync<Shader>(Sanctuary92.Root+"Laterano");
            assets.Add(shader);
            ResourceRequest Queue(string item)
            {
                var request=Resources.LoadAsync<Texture2D>(Sanctuary92.Root+item);
                assets.Add(request);
                return request;
            }
            // The unmodified historic Battlefield constructor needs this sprite even while
            // staging its replacement. Keep synchronous resource IO off the activation frame.
            legacy=Resources.LoadAsync<Texture2D>("Legacy/Sanctuary185");
            assets.Add(legacy);
            ink=Queue("Ink");chart=Queue("Chart");field=Queue("Field");
            keep=Queue("Keep");cloud=Queue("Cloud");
            int slot=1;
            foreach(string name in new[]{"Leaves","Shrines","Beds","Grass","Column","Unreal","Latelan"})
                surfaces[slot++]=Queue(name);
        }

        internal ResourceRequest MapRequest=>map;
        internal ResourceRequest SceneRequest=>scene;
        static byte[] Bytes(ResourceRequest request)
        {
            if(request==null || !request.isDone || !(request.asset is TextAsset asset))throw Sanctuary92.Damaged();
            return asset.bytes;
        }
        internal byte[] MapBytes()=>Bytes(map);

        internal void StartGeometry()
        {
            var data=Bytes(scene);
            // Only byte arrays cross this boundary. Do not retain a client/scene if deployment is cancelled.
            Job=Task.Run(()=>new Sanctuary92.Geometry(data));
            _=Job.ContinueWith(t=>{_=t.Exception;},TaskContinuationOptions.OnlyOnFaulted);
        }
        internal Sanctuary92.Geometry Finish(MapData geographic)
        {
            if(geographic==null || geographic.id!=Sanctuary92.Id || geographic.unityJungle!=0 ||
                Mathf.Abs(geographic.halfX-147.2f)>.001f || Mathf.Abs(geographic.halfZ-147.2f)>.001f ||
                geographic.walls23?.Length!=94 || geographic.brushes?.Length!=39 || geographic.surfaces28?.Length!=7 ||
                geographic.towersA?.Length!=11 || geographic.towersE?.Length!=11)throw Sanctuary92.Damaged();
            Shader=shader.asset as Shader;
            Ink=ink.asset as Texture2D;
            Chart=chart.asset as Texture2D;
            Field=field.asset as Texture2D;
            Cloud=cloud.asset as Texture2D;
            Keep=keep.asset as Texture2D;
            if(Keep==null || Cloud==null || Keep.width!=1024 || Keep.height!=1024 || Keep.mipmapCount!=1 ||
                Field==null || Field.mipmapCount!=1 || Field.width!=1024 || Field.height!=1024)throw Sanctuary92.Damaged();
            if(!(legacy.asset is Texture2D) || Shader==null || !Shader.isSupported ||
                Ink==null || Ink.width!=2048 || Ink.height!=2048 || Chart==null ||
                Chart.width!=820 || Chart.height!=820 || Cloud.width!=1536 || Cloud.height!=1024)
                throw Sanctuary92.Damaged();
            Maps[0]=Texture2D.whiteTexture;
            for(int i=1;i<surfaces.Length;i++)
            {
                Maps[i]=surfaces[i].asset as Texture2D;
                if(Maps[i]==null)throw Sanctuary92.Damaged();
            }
            return Job.GetAwaiter().GetResult();
        }
    }
}
#endif
