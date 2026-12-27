#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        internal bool PortEffect(string id, bool mist) =>
            courts.TryGetValue(id,out var fx) && fx.VertexCount>0 && (!mist || fx.ActiveMists>0);
    }

    public sealed partial class LanClient
    {
        // Uses the regular map, bridge and scheduled match. Only the test session has the trial entitlement.
        IEnumerator VerifyPort254()
        {
            float limit=Time.realtimeSinceStartup+45;
            while(!frontReady && loadFailure==null && Time.realtimeSinceStartup<limit)yield return null;
            if(!frontReady || frontCatalog?.heroes?.Length!=45) {FailSmoke("Port roster "+loadFailure);yield break;}
            var duke=Array.Find(frontCatalog.heroes,x=>x.id=="duke234");
            if(duke==null || duke.unavailable!=(PlayerPrefs.GetInt("dukeTrial234")!=1))
            {FailSmoke("Duke trial gate");yield break;}
            Debug.Log("PORT_ROSTER_PASS 45 cards dukeLocked="+duke.unavailable);
            OpenLocal();
            if(localMatch==null){FailSmoke(notice);yield break;}
            options.map="sanctuary-forest-185";
            options.record=false;
            options.training=true;
            options.dukeTrialUnlocked=true;
            options.hero="duke234";
            options.team="A";
            BeginLocal();
            if(localView==null){FailSmoke("Port begin "+notice);yield break;}
            // Use the actual movement and training commands to leave the crowded spawn.
            Order(new BattleOrder{type="training176",action="controls",ai=false,minions=false,jungle=true});
            Order(new BattleOrder{type="moveTo",x=-67,z=-72});
            while(localView.time<14.6f && Time.realtimeSinceStartup<limit)yield return null;
            float castTime=localView.time;
            var initial=Array.Find(localView.units,u=>u.id=="local");
            if(initial==null || initial.x < -76 || initial.hero!="duke234" || !initial.HasBloodInfo)
            {FailSmoke("Missing blood reserve on spawn");yield break;}
            var actor=GameObject.Find("local")?.GetComponentInChildren<MeshRenderer>();
            if(actor==null){FailSmoke("Duke mesh missing");yield break;}
            float max=initial.ResourceLimit;
            var point=new Point{x=initial.x+7,z=initial.z+2};
            Order(new BattleOrder{type="training176",action="level",value=18});
            Order(new BattleOrder{type="learn",i=0});
            Order(new BattleOrder{type="learn",i=1});
            Order(new BattleOrder{type="training176",action="dummyAdd",x=point.x,z=point.z});
            Order(new BattleOrder{type="skill",i=0,p=point});
            bool hit=false,q=false,e=false;
            float timer=Time.realtimeSinceStartup+12;
            while(Time.realtimeSinceStartup<timer)
            {
                yield return null;
                var me=Array.Find(localView.units,u=>u.id=="local");
                var dummy=Array.Find(localView.units,u=>u.hero=="trainingDummy176");
                hit|=dummy!=null && Array.Exists(localView.events??Array.Empty<CombatEvent>(),
                    ev=>ev.type=="hit" && ev.from=="local" && ev.to==dummy.id && ev.n>0);
                if(me==null || !me.HasBloodInfo || me.ResourceLimit<=max)continue;
                if(!q && hit && battlefield.PortEffect("local",true) && localView.time>castTime+.52f)
                {
                    q=true;
                    Debug.Log("PORT_Q_PASS bloodCap="+max+"->"+me.ResourceLimit+" blood="+me.ResourceValue+" t="+localView.time);
                    SavePortFrame("duke-q");
                    Order(new BattleOrder{type="skill",i=1,p=point});
                }
                if(q && me.duke234.charges<2 && Array.Exists(localView.units,u=>u.kind=="spawn234"))
                {
                    if(!e){e=true; Debug.Log("PORT_E_PASS charges="+me.duke234.charges+" t="+localView.time);}
                    if(localView.time>castTime+.87f){SavePortFrame("duke-e");break;}
                }
            }
            if(!hit || !q || !e){FailSmoke("Port 254 Q/E hit="+hit+" mist="+q+" summon="+e+" time="+localView.time);yield break;}
            Debug.Log("PORT_PLAY_PASS 254, real Q hit, blood growth, E summon");
            EditorApplication.Exit(0);
        }

        void SavePortFrame(string id)
        {
            var rt=RenderTexture.GetTemporary(1440,810,24);
            var last=RenderTexture.active;
            var prior=arenaCamera.targetTexture;
            var area=arenaCamera.rect;
            var image=new Texture2D(1440,810,TextureFormat.RGB24,false);
            try
            {
                arenaCamera.targetTexture=rt;battlefield.Viewport(new Rect(0,0,1,1));
                arenaCamera.Render();
                RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,1440,810),0,0);
                image.Apply();
                var folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../.local/unity-mig02"));
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder,id+".png"),image.EncodeToPNG());
            }
            finally
            {
                arenaCamera.targetTexture=prior;battlefield.Viewport(area);RenderTexture.active=last;
                Destroy(image);RenderTexture.ReleaseTemporary(rt);
            }
        }
    }
}
#endif
